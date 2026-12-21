using System.Collections.Generic;
using GravekeeperNPC.Common;
using GravekeeperNPC.Content.Items;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace GravekeeperNPC.Content.NPCs;

[AutoloadHead]
public class Gravekeeper : ModNPC
{
    public const string ShopName = "Shop";
    const int DialogueLines = 4;

    // Client-local: the stock is rebuilt each time the player starts talking, and the page persists between visits.
    static List<LootEntry> stock = new();
    static int page;

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 25;
        NPCID.Sets.ExtraFramesCount[Type] = 9;
        NPCID.Sets.AttackFrameCount[Type] = 4;
        NPCID.Sets.DangerDetectRange[Type] = 500;
        NPCID.Sets.HatOffsetY[Type] = 4;
    }

    public override void SetDefaults()
    {
        NPC.townNPC = true;
        NPC.friendly = true;
        NPC.width = 18;
        NPC.height = 40;
        NPC.aiStyle = NPCAIStyleID.Passive;
        NPC.damage = 10;
        NPC.defense = 15;
        NPC.lifeMax = 250;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.knockBackResist = 0.5f;
        AnimationType = NPCID.Guide;
    }

    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
    {
        bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
        {
            BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Surface,
            new FlavorTextBestiaryInfoElement(this.GetLocalizationKey("Bestiary")),
        });
    }

    public override bool CanTownNPCSpawn(int numTownNPCs) => NPC.downedBoss1;

    public override List<string> SetNPCNameList() => new() { "Mortimer", "Ezekiel", "Agatha", "Morwenna", "Silas", "Ichabod" };

    public override string GetChat()
    {
        var config = ModContent.GetInstance<GravekeeperConfig>();
        stock = GravekeeperStock.Build(config, Type);
        page = LootCatalog.ClampPage(page, stock.Count);
        if (stock.Count == 0)
        {
            if (GravekeeperStock.FindClosestUnlock(config, Type) is UnlockHint closest)
                return this.GetLocalization("NoStockProgress").Format(closest.Kills, Lang.GetNPCNameValue(closest.NpcType), closest.RemainingKills) + WritLine();
            return this.GetLocalization("NoStock").Format(config.KillsToUnlock) + WritLine();
        }
        return this.GetLocalization($"Dialogue{Main.rand.Next(DialogueLines)}").Value + WritLine();
    }

    /// <summary>A line naming the enemy the player's writ is bound to, or nothing when no writ is bound.</summary>
    string WritLine()
    {
        var writ = Main.LocalPlayer.GetModPlayer<WritPlayer>();
        if (writ.Charges <= 0) return "";
        return "\n" + this.GetLocalization("WritBound").Format(Lang.GetNPCNameValue(writ.BoundType), writ.Charges, LootCatalog.WritMultiplier, LootCatalog.WritCharges);
    }

    public override void SetChatButtons(ref string button, ref string button2)
    {
        button = Language.GetTextValue("LegacyInterface.28"); // "Shop"
        int pages = LootCatalog.PageCount(stock.Count);
        if (pages > 1)
            button2 = this.GetLocalization("NextPage").Format(LootCatalog.NextPage(page, stock.Count) + 1, pages);
    }

    public override void OnChatButtonClicked(bool firstButton, ref string shopName)
    {
        if (!firstButton) page = LootCatalog.NextPage(page, stock.Count);
        shopName = ShopName;
    }

    public override void AddShops() => new NPCShop(Type, ShopName).Register();

    public override void ModifyActiveShop(string shopName, Item[] items)
    {
        PriceRules rules = ModContent.GetInstance<GravekeeperConfig>().ToPriceRules();
        for (int i = 0; i < items.Length; i++) items[i] = null;
        int slot = 0;
        foreach (LootEntry entry in LootCatalog.Page(stock, page))
        {
            if (slot >= items.Length) break;
            var item = new Item(entry.ItemId);
            item.shopCustomPrice = LootCatalog.Price(item.value, entry, rules);
            items[slot++] = item;
        }
        // The writ keeps the last slot on every page.
        if (items.Length > LootCatalog.SlotsPerPage)
        {
            var writ = new Item(ModContent.ItemType<WritOfBurial>());
            writ.shopCustomPrice = LootCatalog.WritPrice;
            items[LootCatalog.SlotsPerPage] = writ;
        }
    }
}
