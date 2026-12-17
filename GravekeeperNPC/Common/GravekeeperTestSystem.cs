using System;
using System.IO;
using System.Linq;
using GravekeeperNPC.Content.NPCs;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.ModLoader.IO;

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
        Check("default boss kills to unlock is 1", config.BossKillsToUnlock == LootCatalog.DefaultBossKillsToUnlock);
        Check("default boss price multiplier is 1", config.BossPriceMultiplier == LootCatalog.DefaultBossPriceMultiplier);
        Check("no per-enemy overrides by default", config.EnemyKillOverrides.Count == 0);
        Check("shared kills are off by default", !config.SharedKills);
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
        foreach (string header in new[] { "Unlocking", "Prices", "Shop" })
            Check($"{header} header is localised", IsLocalised(configs + "Headers." + header));
        foreach (string option in new[] { "KillsToUnlock", "PriceMultiplier", "MinPriceSilver", "RarityMarkup", "IncludeBossLoot", "BossKillsToUnlock", "BossPriceMultiplier", "EnemyKillOverrides", "SharedKills", "SortOrder" })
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

        CheckBossRules(Check, config, npcType);
        CheckTally(Check);

        UnlockHint? hint = GravekeeperStock.FindClosestUnlock(config, npcType);
        Check("unlock hint scan runs", hint == null || (hint.Value.Kills > 0 && hint.Value.RemainingKills > 0));

        Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
    }

    // Expert worlds only list a boss's treasure bag in the Bestiary, so the shop has to look inside it.
    private static void CheckBossRules(Action<string, bool> check, GravekeeperConfig config, int npcType)
    {
        int mode = Main.GameMode;
        try
        {
            Main.GameMode = GameModeID.Normal;
            check("classic Eye of Cthulhu sells no Expert-only loot", !GravekeeperStock.DropsOf(NPCID.EyeofCthulhu, true).Exists(e => e.ItemId == ItemID.EoCShield));
            Main.GameMode = GameModeID.Expert;
            check("Expert Eye of Cthulhu sells the loot inside its bag", GravekeeperStock.DropsOf(NPCID.EyeofCthulhu, true).Exists(e => e.ItemId == ItemID.EoCShield));
            check("Expert drops are marked boss-only", GravekeeperStock.DropsOf(NPCID.EyeofCthulhu, true).TrueForAll(e => e.BossOnly));
        }
        finally
        {
            Main.GameMode = mode;
        }

        var bossOn = new GravekeeperConfig { IncludeBossLoot = true, BossKillsToUnlock = 3 };
        check("boss loot off hides bosses", !GravekeeperStock.Candidates(config, npcType).Any(c => c.IsBoss));
        check("boss loot on uses the boss kill count", GravekeeperStock.Candidates(bossOn, npcType).Any(c => c.NpcType == NPCID.EyeofCthulhu && c.Required == 3));

        var overridden = new GravekeeperConfig();
        overridden.EnemyKillOverrides[new NPCDefinition(NPCID.EyeofCthulhu)] = 2;
        overridden.EnemyKillOverrides[new NPCDefinition(NPCID.BlueSlime)] = 0;
        var candidates = GravekeeperStock.Candidates(overridden, npcType).ToList();
        check("an override sells a boss even with boss loot off", candidates.Any(c => c.NpcType == NPCID.EyeofCthulhu && c.Required == 2));
        check("an override of zero hides an enemy", !candidates.Any(c => c.NpcType == NPCID.BlueSlime));
        check("other enemies keep the normal count", candidates.Any(c => c.NpcType == NPCID.Zombie && c.Required == LootCatalog.DefaultKillsToUnlock));
    }

    // The tally is saved with the world and sent to joining clients as one block, so check both round trips.
    private static void CheckTally(Action<string, bool> check)
    {
        KillTally.Clear();
        try
        {
            KillTally.Add("Test/A");
            KillTally.Add("Test/A");
            KillTally.Add("Test/B");
            var system = ModContent.GetInstance<KillTallySystem>();

            var tag = new TagCompound();
            system.SaveWorldData(tag);
            KillTally.Clear();
            system.LoadWorldData(tag);
            check("tally survives a world save and load", KillTally.Get("Test/A") == 2 && KillTally.Get("Test/B") == 1);

            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
                system.NetSend(writer);
            KillTally.Clear();
            stream.Position = 0;
            using (var reader = new BinaryReader(stream))
                system.NetReceive(reader);
            check("tally survives the join sync", KillTally.Get("Test/A") == 2 && KillTally.Get("Test/B") == 1);

            check("vanilla enemies have a kill key", GravekeeperStock.KillKey(NPCID.BlueSlime) != null);
        }
        finally
        {
            KillTally.Clear();
        }
    }

    // Language.Exists is true for a key with an empty value, so a missing translation that tModLoader filled in
    // with "" would pass; compare the text instead.
    private static bool IsLocalised(string key)
    {
        string text = Language.GetTextValue(key);
        return !string.IsNullOrWhiteSpace(text) && text != key;
    }
}
