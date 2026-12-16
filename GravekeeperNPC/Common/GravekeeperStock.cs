using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace GravekeeperNPC.Common;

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
            if (!config.IncludeBossLoot && (sample.boss || NPCID.Sets.ShouldBeCountedAsBoss[type])) continue;
            if (!ContentSamples.NpcBestiaryCreditIdsByNpcNetIds.TryGetValue(type, out string credit)) continue;
            if (!LootCatalog.IsUnlocked(Main.BestiaryTracker.Kills.GetKillCount(credit), config.KillsToUnlock)) continue;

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
        return LootCatalog.Merge(drops);
    }

    static bool Sellable(int itemId) =>
        itemId > ItemID.None && itemId < ItemLoader.ItemCount
        && !ItemID.Sets.CommonCoin[itemId]
        && !ItemID.Sets.IsAPickup[itemId]
        && !ItemID.Sets.BossBag[itemId];
}
