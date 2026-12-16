using System;
using GravekeeperNPC.Content.NPCs;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace GravekeeperNPC.Common;

/// <summary>
/// Server-side checks run by scripts/smoke.sh when GRAVEKEEPER_NPC_TEST=1. They log PASS/FAIL
/// lines that the smoke script reads; the normal game never sets the variable.
/// </summary>
public class GravekeeperTestSystem : ModSystem
{
    private const string Prefix = "GRAVEKEEPER_NPC_TEST";

    public override void OnWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("GRAVEKEEPER_NPC_TEST") != "1")
            return;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int passed = 0;
        int failed = 0;

        void Check(string name, bool ok)
        {
            if (ok)
                passed++;
            else
                failed++;
            Mod.Logger.Info($"{Prefix} {(ok ? "PASS" : "FAIL")} {name}");
        }

        GravekeeperConfig config = ModContent.GetInstance<GravekeeperConfig>();
        Check("config loaded", config != null);
        if (config == null)
        {
            Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
            return;
        }

        Check("default kills to unlock is 10", config.KillsToUnlock == LootCatalog.DefaultKillsToUnlock);
        Check("default price multiplier is 2", config.PriceMultiplier == LootCatalog.DefaultPriceMultiplier);
        Check("default minimum price is 5 silver", config.MinPriceSilver == LootCatalog.DefaultMinPriceSilver);
        Check("rarity markup is on by default", config.RarityMarkup);
        Check("boss loot is off by default", !config.IncludeBossLoot);
        Check("stock is sorted by item id by default", config.SortOrder == StockSort.ItemId);

        int npcType = ModContent.NPCType<Gravekeeper>();
        Check("Gravekeeper NPC is registered", npcType > 0 && ContentSamples.NpcsByNetId.TryGetValue(npcType, out NPC sample) && sample.townNPC);

        string root = "Mods.GravekeeperNPC.NPCs.Gravekeeper.";
        Check("NPC name is localised", IsLocalised(root + "DisplayName"));
        Check("bestiary text is localised", IsLocalised(root + "Bestiary"));
        Check("empty shop text is localised", IsLocalised(root + "NoStock"));
        Check("unlock hint text is localised", IsLocalised(root + "NoStockProgress"));
        Check("next page button text is localised", IsLocalised(root + "NextPage"));
        for (int i = 0; i < 4; i++)
            Check($"dialogue line {i} is localised", IsLocalised(root + $"Dialogue{i}"));
        Check("mood content text is localised", IsLocalised(root + "TownNPCMood.Content"));
        Check("mood no home text is localised", IsLocalised(root + "TownNPCMood.NoHome"));

        string configs = "Mods.GravekeeperNPC.Configs.GravekeeperConfig.";
        Check("config name is localised", IsLocalised(configs + "DisplayName"));
        foreach (string option in new[] { "KillsToUnlock", "PriceMultiplier", "MinPriceSilver", "RarityMarkup", "IncludeBossLoot", "SortOrder" })
        {
            Check($"{option} label is localised", IsLocalised(configs + option + ".Label"));
            Check($"{option} tooltip is localised", IsLocalised(configs + option + ".Tooltip"));
        }
        Check("sort option ItemId is localised", IsLocalised(configs + "SortOrder.ItemId"));
        Check("sort option CheapestFirst is localised", IsLocalised(configs + "SortOrder.CheapestFirst"));
        Check("sort option MostExpensiveFirst is localised", IsLocalised(configs + "SortOrder.MostExpensiveFirst"));
        Check("sort option RarestFirst is localised", IsLocalised(configs + "SortOrder.RarestFirst"));

        Check("Gravekeeper shop is registered", NPCShopDatabase.TryGetNPCShop(NPCShopDatabase.GetShopName(npcType, Gravekeeper.ShopName), out _));

        bool stockValid = true;
        foreach (LootEntry entry in GravekeeperStock.Build(config, npcType))
        {
            stockValid &= entry.ItemId > ItemID.None && entry.DropRate > 0
                && !ItemID.Sets.CommonCoin[entry.ItemId] && !ItemID.Sets.IsAPickup[entry.ItemId] && !ItemID.Sets.BossBag[entry.ItemId];
        }
        Check("built stock only holds sellable drops", stockValid);

        UnlockHint? hint = GravekeeperStock.FindClosestUnlock(config, npcType);
        Check("unlock hint scan runs", hint == null || (hint.Value.Kills > 0 && hint.Value.RemainingKills > 0));

        Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
    }

    // Language.Exists is true for a key with an empty value, so a missing translation that tModLoader filled in
    // with "" would pass; compare the text instead.
    private static bool IsLocalised(string key)
    {
        string text = Language.GetTextValue(key);
        return !string.IsNullOrWhiteSpace(text) && text != key;
    }
}
