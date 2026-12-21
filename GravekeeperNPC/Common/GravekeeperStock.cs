using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace GravekeeperNPC.Common;

/// <summary>An enemy partway to going on sale, with the enemy type and kills still needed.</summary>
public readonly record struct UnlockHint(int NpcType, int Kills, int RemainingKills);

/// <summary>An enemy the shop could sell from: its kills so far and the kills it needs.</summary>
public readonly record struct Candidate(int NpcType, bool IsBoss, int Kills, int Required);

/// <summary>Reads the world's Bestiary kill counts and every enemy's own drop rules to list what the Gravekeeper sells.</summary>
public static class GravekeeperStock
{
    public static List<LootEntry> Build(GravekeeperConfig config, int excludeNpcType)
    {
        var drops = new List<LootEntry>();
        foreach (Candidate candidate in Candidates(config, excludeNpcType))
        {
            if (LootCatalog.IsUnlocked(candidate.Kills, candidate.Required))
                drops.AddRange(DropsOf(candidate.NpcType, candidate.IsBoss));
        }
        PriceRules rules = config.ToPriceRules();
        return LootCatalog.Sort(LootCatalog.Merge(drops), config.SortOrder, entry => PriceOf(entry, rules));
    }

    public static int PriceOf(LootEntry entry, PriceRules rules) => LootCatalog.Price(ContentSamples.ItemsByType[entry.ItemId].value, entry, rules);

    /// <summary>
    /// Every enemy the config allows the shop to sell from, with its kills and the kills it needs. Enemies set to
    /// never sell are left out, and bosses are left out unless boss loot is on or the enemy has its own override.
    /// </summary>
    public static IEnumerable<Candidate> Candidates(GravekeeperConfig config, int excludeNpcType)
    {
        var overrides = new Dictionary<int, int>();
        foreach (var (definition, kills) in config.EnemyKillOverrides)
        {
            if (!definition.IsUnloaded) overrides[definition.Type] = kills;
        }
        var writ = Main.LocalPlayer.GetModPlayer<WritPlayer>();
        for (int type = 1; type < NPCLoader.NPCCount; type++)
        {
            if (type == excludeNpcType || !ContentSamples.NpcsByNetId.TryGetValue(type, out NPC sample)) continue;
            bool isBoss = IsBoss(sample);
            int? forced = overrides.TryGetValue(type, out int value) ? value : null;
            if (isBoss && !config.IncludeBossLoot && forced == null) continue;
            int required = LootCatalog.KillsRequired(isBoss, config.KillsToUnlock, config.BossKillsToUnlock, forced);
            if (required == LootCatalog.NeverSold) continue;
            string credit = ContentSamples.NpcBestiaryCreditIdsByNpcNetIds.GetValueOrDefault(type);
            string key = KillKey(type, credit);
            if (key == null) continue;
            // An enemy with no Bestiary entry can only be counted by the world tally.
            int bestiary = credit == null ? 0 : Main.BestiaryTracker.Kills.GetKillCount(credit);
            int kills = LootCatalog.Kills(bestiary, KillTally.Get(key), config.SharedKills || credit == null, writ.BonusFor(key));
            yield return new Candidate(type, isBoss, kills, required);
        }
    }

    /// <summary>
    /// Whether an enemy counts as a boss. The Eater of Worlds' head is in ShouldBeCountedAsBoss, but its body
    /// and tail are not; they share the head's Bestiary credit.
    /// </summary>
    internal static bool IsBoss(NPC npc) =>
        npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type]
        || npc.type == NPCID.EaterofWorldsBody || npc.type == NPCID.EaterofWorldsTail;

    /// <summary>The key the world tally uses for an enemy: its Bestiary credit id, or a modded enemy's own name when it has none.</summary>
    public static string KillKey(int npcType, string credit = null)
    {
        credit ??= ContentSamples.NpcBestiaryCreditIdsByNpcNetIds.GetValueOrDefault(npcType);
        if (credit != null) return credit;
        return npcType >= NPCID.Count ? NPCLoader.GetNPC(npcType)?.FullName : null;
    }

    /// <summary>
    /// Everything one enemy can drop. A treasure bag is replaced by what is inside it, so bosses sell their
    /// real loot in Expert and Master worlds, where the Bestiary only lists the bag.
    /// </summary>
    public static List<LootEntry> DropsOf(int npcType, bool isBoss)
    {
        var drops = new List<LootEntry>();
        // Only the enemy's own rules: biome-wide global drops (souls, keys, event loot) are not tied to one enemy.
        Collect(Main.ItemDropsDB.GetRulesForNPCID(npcType, includeGlobalDrops: false), isBoss, expandBags: true, drops);
        return drops;
    }

    static void Collect(IEnumerable<IItemDropRule> rules, bool isBoss, bool expandBags, List<LootEntry> into)
    {
        var rates = new List<DropRateInfo>();
        var feed = new DropRateInfoChainFeed(1f);
        foreach (IItemDropRule rule in rules) rule.ReportDroprates(rates, feed);
        foreach (DropRateInfo info in rates)
        {
            // Same test the Bestiary uses to hide drops that cannot happen (for example, expert-only loot in a classic world).
            if (info.conditions != null && info.conditions.Any(c => !c.CanShowItemDropInUI())) continue;
            if (ItemID.Sets.BossBag[info.itemId])
            {
                if (expandBags) Collect(Main.ItemDropsDB.GetRulesForItemID(info.itemId), isBoss, expandBags: false, into);
            }
            else if (Sellable(info.itemId))
            {
                into.Add(new LootEntry(info.itemId, info.dropRate, isBoss));
            }
        }
    }

    /// <summary>The partially killed enemy closest to going on sale, for the empty-shop chat line.</summary>
    public static UnlockHint? FindClosestUnlock(GravekeeperConfig config, int excludeNpcType)
    {
        var progress = new List<UnlockProgress>();
        var types = new List<int>();
        foreach (Candidate candidate in Candidates(config, excludeNpcType))
        {
            if (candidate.Kills <= 0 || candidate.Kills >= candidate.Required) continue;
            if (!Main.ItemDropsDB.GetRulesForNPCID(candidate.NpcType, includeGlobalDrops: false).Any()) continue;
            progress.Add(new UnlockProgress(candidate.Kills, candidate.Required));
            types.Add(candidate.NpcType);
        }
        int index = LootCatalog.ClosestIndex(progress);
        if (index < 0) return null;
        UnlockProgress closest = progress[index];
        return new UnlockHint(types[index], closest.Kills, closest.Required - closest.Kills);
    }

    static bool Sellable(int itemId) =>
        itemId > ItemID.None && itemId < ItemLoader.ItemCount
        && !ItemID.Sets.CommonCoin[itemId]
        && !ItemID.Sets.IsAPickup[itemId];
}
