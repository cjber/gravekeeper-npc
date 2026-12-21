using GravekeeperNPC.Common;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace GravekeeperNPC.Content.Items;

/// <summary>Sold by the Gravekeeper. Binds to the nearest enemy so its next kills count extra towards the shop.</summary>
public class WritOfBurial : ModItem
{
    const int RangeTiles = 35;
    const float Range = RangeTiles * 16f;

    public override LocalizedText Tooltip => base.Tooltip.WithFormatArgs(LootCatalog.WritCharges, LootCatalog.WritMultiplier, RangeTiles);

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 30;
        Item.maxStack = Item.CommonMaxStack;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 30;
        Item.UseSound = SoundID.Item29;
        Item.consumable = true;
        Item.rare = ItemRarityID.Blue;
        Item.value = LootCatalog.WritPrice / 5; // sells back for a fifth of its shop price
    }

    public override bool CanUseItem(Player player) => player.GetModPlayer<WritPlayer>().CanBind;

    // Only an unbound player can start a use. Spend a writ only if that use actually bound it.
    public override bool ConsumeItem(Player player) => !player.GetModPlayer<WritPlayer>().CanBind;

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer) return true;
        int index = WritPlayer.NearestEnemy(player, Range);
        if (index < 0)
        {
            CombatText.NewText(player.getRect(), Colors.RarityRed, this.GetLocalization("NoEnemy").Format(RangeTiles));
            return true; // Apply normal item time so the message appears once per use.
        }
        NPC target = Main.npc[index];
        player.GetModPlayer<WritPlayer>().Bind(target.netID, GravekeeperStock.KillKey(target.netID));
        CombatText.NewText(player.getRect(), Colors.RarityBlue, Lang.GetNPCNameValue(target.netID));
        for (int i = 0; i < 16; i++)
            Dust.NewDust(target.position, target.width, target.height, DustID.Shadowflame, 0f, -2f);
        return true;
    }

    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
    {
        var writ = Main.LocalPlayer.GetModPlayer<WritPlayer>();
        string line = writ.Charges > 0
            ? this.GetLocalization("Bound").Format(Lang.GetNPCNameValue(writ.BoundType), writ.Charges)
            : this.GetLocalization("Unbound").Value;
        tooltips.Add(new TooltipLine(Mod, "WritState", line));
    }
}
