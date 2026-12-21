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
        Check("writ chat line is localised", IsLocalised(root + "WritBound"));
        Check("writ item is registered", ModContent.ItemType<Content.Items.WritOfBurial>() > 0);
        Check("writ name is localised", IsLocalised("Mods.GravekeeperNPC.Items.WritOfBurial.DisplayName"));
        Check("writ tooltip is localised", IsLocalised("Mods.GravekeeperNPC.Items.WritOfBurial.Tooltip"));
        Check("writ bound text is localised", IsLocalised("Mods.GravekeeperNPC.Items.WritOfBurial.Bound"));
        Check("writ unbound text is localised", IsLocalised("Mods.GravekeeperNPC.Items.WritOfBurial.Unbound"));
        Check("writ no enemy text is localised", IsLocalised("Mods.GravekeeperNPC.Items.WritOfBurial.NoEnemy"));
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
        CheckWrit(Check, config, npcType);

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

    // A bound writ triples the next kills of one enemy, then runs out; the credit lands in the shop's kill count and survives a save.
    private static void CheckWrit(Action<string, bool> check, GravekeeperConfig config, int npcType)
    {
        var writ = Main.LocalPlayer.GetModPlayer<WritPlayer>();
        string key = GravekeeperStock.KillKey(NPCID.BlueSlime);
        int Kills() => GravekeeperStock.Candidates(config, npcType).First(c => c.NpcType == NPCID.BlueSlime).Kills;
        int before = Kills();
        check("a fresh writ is unbound", writ.CanBind && writ.BonusFor(key) == 0);
        var item = new Item(ModContent.ItemType<Content.Items.WritOfBurial>()).ModItem;
        writ.RecordKill(key);
        check("a kill with no writ credits nothing", writ.BonusFor(key) == 0);
        // These checks run before natural spawns. Keep the server free of client dust and floating text.
        NPC original = Main.npc[0];
        try
        {
            var target = new NPC { active = true, damage = 10, realLife = -1, Center = Main.LocalPlayer.Center };
            Main.npc[0] = target;
            foreach (int type in new[] { NPCID.EaterofWorldsHead, NPCID.EaterofWorldsBody, NPCID.EaterofWorldsTail })
            {
                target.type = target.netID = type;
                check($"a writ skips boss segment {type}", writ.TryBindNearest() == null);
            }
            target.type = target.netID = NPCID.BlueSlime;
            target.position.X += 35 * 16 + 1;
            check("a writ skips distant enemies", writ.TryBindNearest() == null);
            check("a failed bind keeps the writ usable", item.CanUseItem(Main.LocalPlayer) && !item.ConsumeItem(Main.LocalPlayer));
            target.position.X -= 1f;
            check("a writ binds at 35 tiles", writ.TryBindNearest() == target && writ.BoundKey == key);
        }
        finally
        {
            Main.npc[0] = original;
        }
        check("binding fills the writ", writ.Charges == LootCatalog.WritCharges && !writ.CanBind);
        check("a successful bind spends the writ and blocks another", item.Item.consumable && item.ConsumeItem(Main.LocalPlayer) && !item.CanUseItem(Main.LocalPlayer));
        writ.RecordKill(GravekeeperStock.KillKey(NPCID.Zombie));
        check("another enemy's kill leaves the writ alone", writ.Charges == LootCatalog.WritCharges);
        writ.RecordKill(key);
        check("a bound kill counts three times in the shop", Kills() == before + LootCatalog.WritMultiplier - 1 && writ.Charges == LootCatalog.WritCharges - 1);

        var tag = new TagCompound();
        writ.SaveData(tag);
        writ.LoadData(new TagCompound());
        check("a cleared writ is unbound", writ.CanBind && writ.BonusFor(key) == 0);
        writ.LoadData(tag);
        check("the writ survives a save and load", writ.BoundType == NPCID.BlueSlime && writ.Charges == LootCatalog.WritCharges - 1 && Kills() == before + 2);

        writ.Bind(NPCID.GreenSlime, GravekeeperStock.KillKey(NPCID.GreenSlime));
        var slimeTag = new TagCompound();
        writ.SaveData(slimeTag);
        writ.LoadData(slimeTag);
        check("a writ bound to a negative-id variant survives a save", writ.BoundType == NPCID.GreenSlime && writ.Charges == LootCatalog.WritCharges);
        writ.LoadData(tag);

        for (int i = 0; i < LootCatalog.WritCharges; i++) writ.RecordKill(key);
        check("a spent writ is free to bind again", writ.CanBind && writ.BoundKey == null);
        check("a spent writ credits twelve kills only", Kills() == before + LootCatalog.WritCharges * (LootCatalog.WritMultiplier - 1));
        writ.LoadData(new TagCompound());

        var items = new Item[LootCatalog.SlotsPerPage + 1];
        ModContent.GetInstance<Content.NPCs.Gravekeeper>().ModifyActiveShop(Content.NPCs.Gravekeeper.ShopName, items);
        Item stock = items[LootCatalog.SlotsPerPage];
        check("the shop always sells the writ in its last slot", stock?.type == ModContent.ItemType<Content.Items.WritOfBurial>());
        check("the writ costs one gold before shop adjustments", stock?.shopCustomPrice == Item.buyPrice(gold: 1));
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
