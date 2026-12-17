using System.Collections.Generic;
using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace GravekeeperNPC.Common;

public class GravekeeperConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [Header("Unlocking")]
    [Range(1, 1000)]
    [DefaultValue(LootCatalog.DefaultKillsToUnlock)]
    public int KillsToUnlock { get; set; } = LootCatalog.DefaultKillsToUnlock;

    [DefaultValue(false)]
    public bool IncludeBossLoot { get; set; }

    [Range(1, 100)]
    [DefaultValue(LootCatalog.DefaultBossKillsToUnlock)]
    public int BossKillsToUnlock { get; set; } = LootCatalog.DefaultBossKillsToUnlock;

    public Dictionary<NPCDefinition, int> EnemyKillOverrides { get; set; } = new();

    [DefaultValue(false)]
    public bool SharedKills { get; set; }

    [Header("Prices")]
    [Range(0.1f, 10f)]
    [Increment(0.1f)]
    [DefaultValue(LootCatalog.DefaultPriceMultiplier)]
    public float PriceMultiplier { get; set; } = LootCatalog.DefaultPriceMultiplier;

    [Range(0.1f, 10f)]
    [Increment(0.1f)]
    [DefaultValue(LootCatalog.DefaultBossPriceMultiplier)]
    public float BossPriceMultiplier { get; set; } = LootCatalog.DefaultBossPriceMultiplier;

    [Range(0, 100)]
    [Increment(1)]
    [DefaultValue(LootCatalog.DefaultMinPriceSilver)]
    public int MinPriceSilver { get; set; } = LootCatalog.DefaultMinPriceSilver;

    [DefaultValue(true)]
    public bool RarityMarkup { get; set; } = true;

    [Header("Shop")]
    [DefaultValue(StockSort.ItemId)]
    public StockSort SortOrder { get; set; } = StockSort.ItemId;

    public PriceRules ToPriceRules() => new(PriceMultiplier, BossPriceMultiplier, MinPriceSilver * 100, RarityMarkup);
}
