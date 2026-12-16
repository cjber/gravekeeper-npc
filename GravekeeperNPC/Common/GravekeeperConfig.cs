using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace GravekeeperNPC.Common;

public class GravekeeperConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [Range(1, 1000)]
    [DefaultValue(LootCatalog.DefaultKillsToUnlock)]
    public int KillsToUnlock { get; set; } = LootCatalog.DefaultKillsToUnlock;

    [Range(0.1f, 10f)]
    [Increment(0.1f)]
    [DefaultValue(LootCatalog.DefaultPriceMultiplier)]
    public float PriceMultiplier { get; set; } = LootCatalog.DefaultPriceMultiplier;

    [DefaultValue(false)]
    public bool IncludeBossLoot { get; set; }
}
