using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace GravekeeperNPC.Common;

/// <summary>An enemy partway to going on sale, with the enemy type and kills still needed.</summary>
public readonly record struct UnlockHint(int NpcType, int Kills, int RemainingKills);

/// <summary>Reads the world's Bestiary kill counts and every enemy's own drop rules to list what the Gravekeeper sells.</summary>
public static class GravekeeperStock
{
    public static List<LootEntry> Build(GravekeeperConfig config, int excludeNpcType)
    {
        var drops = new List<LootEntry>();
        var rates = new List<DropRateInfo>();
        for (int type = 1; type < NPCLoader.NPCCount; type++)
        {
            if (type == excludeNpcType || !ContentSamples.NpcsByNetId.TryGetValue(type, out NPC sample)) continue;
            bool isBoss = sample.boss || NPCID.Sets.ShouldBeCountedAsBoss[type];
            if (!config.IncludeBossLoot && isBoss) continue;
            if (!ContentSamples.NpcBestiaryCreditIdsByNpcNetIds.TryGetValue(type, out string credit)) continue;
            int kills = Main.BestiaryTracker.Kills.GetKillCount(credit);
            if (!LootCatalog.IsUnlocked(kills, LootCatalog.KillsRequired(isBoss, config.KillsToUnlock))) continue;

            // Only the enemy's own rules: biome-wide global drops (souls, keys, event loot) are not tied to one enemy.
            rates.Clear();
            var feed = new DropRateInfoChainFeed(1f);
            foreach (IItemDropRule rule in Main.ItemDropsDB.GetRulesForNPCID(type, includeGlobalDrops: false))
                rule.ReportDroprates(rates, feed);

            foreach (DropRateInfo info in rates)
            {
                // Same test the Bestiary uses to hide drops that cannot happen (for example, expert-only loot in a classic world).
                if (info.conditions != null && info.conditions.Any(c => !c.CanShowItemDropInUI())) continue;
                if (Sellable(info.itemId)) drops.Add(new LootEntry(info.itemId, info.dropRate));
            }
        }
        List<LootEntry> stock = LootCatalog.Merge(drops);
        return LootCatalog.Sort(stock, config.SortOrder, itemId => ContentSamples.ItemsByType[itemId].value);
    }

    /// <summary>The partially killed enemy closest to going on sale, for the empty-shop chat line.</summary>
    public static UnlockHint? FindClosestUnlock(GravekeeperConfig config, int excludeNpcType)
    {
        var progress = new List<UnlockProgress>();
        var types = new List<int>();
        for (int type = 1; type < NPCLoader.NPCCount; type++)
        {
            if (type == excludeNpcType || !ContentSamples.NpcsByNetId.TryGetValue(type, out NPC sample)) continue;
            bool isBoss = sample.boss || NPCID.Sets.ShouldBeCountedAsBoss[type];
            if (isBoss && !config.IncludeBossLoot) continue;
            if (!ContentSamples.NpcBestiaryCreditIdsByNpcNetIds.TryGetValue(type, out string credit)) continue;
            int kills = Main.BestiaryTracker.Kills.GetKillCount(credit);
            int required = LootCatalog.KillsRequired(isBoss, config.KillsToUnlock);
            if (kills <= 0 || kills >= required) continue;
            if (!Main.ItemDropsDB.GetRulesForNPCID(type, includeGlobalDrops: false).Any()) continue;
            progress.Add(new UnlockProgress(kills, required));
            types.Add(type);
        }
        int index = LootCatalog.ClosestIndex(progress);
        if (index < 0) return null;
        UnlockProgress closest = progress[index];
        return new UnlockHint(types[index], closest.Kills, closest.Required - closest.Kills);
    }

    static bool Sellable(int itemId) =>
        itemId > ItemID.None && itemId < ItemLoader.ItemCount
        && !ItemID.Sets.CommonCoin[itemId]
        && !ItemID.Sets.IsAPickup[itemId]
        && !ItemID.Sets.BossBag[itemId];
}
