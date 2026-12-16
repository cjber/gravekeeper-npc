using System;
using System.Collections.Generic;
using System.Linq;

namespace GravekeeperNPC.Common;

/// <summary>One item the Gravekeeper can sell, with the best chance any unlocked enemy has of dropping it.</summary>
public readonly record struct LootEntry(int ItemId, float DropRate);

/// <summary>Terraria-free rules for the Gravekeeper's stock: unlocking, merging, pricing and paging.</summary>
public static class LootCatalog
{
    public const int SlotsPerPage = 40;
    public const int MinBasePrice = 500; // 5 silver, so worthless drops still cost something
    public const int DefaultKillsToUnlock = 10;
    public const float DefaultPriceMultiplier = 2f;

    // Drops at 1 in 10 or better sell at base price; rarer ones scale up with each tenfold of rarity, capped.
    const float CommonRate = 0.1f;
    const double RarityStepFactor = 1.5;
    const double MaxRarityFactor = 6;

    public static bool IsUnlocked(int kills, int killsToUnlock) => kills >= Math.Max(1, killsToUnlock);

    /// <summary>Merges drops reported by many enemies into one entry per item, keeping the best rate, sorted by item id.</summary>
    public static List<LootEntry> Merge(IEnumerable<LootEntry> drops)
    {
        var best = new Dictionary<int, float>();
        foreach (var (itemId, rate) in drops)
        {
            if (itemId <= 0 || rate <= 0) continue;
            best[itemId] = best.TryGetValue(itemId, out var seen) ? Math.Max(seen, rate) : rate;
        }
        return best.OrderBy(p => p.Key).Select(p => new LootEntry(p.Key, Math.Min(1f, p.Value))).ToList();
    }

    public static double RarityFactor(float dropRate)
    {
        if (dropRate >= CommonRate) return 1;
        double rate = Math.Max(dropRate, 1e-6f);
        return Math.Min(MaxRarityFactor, 1 + Math.Log10(CommonRate / rate) * RarityStepFactor);
    }

    /// <summary>Buy price in copper coins.</summary>
    public static int Price(int itemValue, float dropRate, float multiplier)
    {
        double price = Math.Max(itemValue, MinBasePrice) * Math.Max(0, multiplier) * RarityFactor(dropRate);
        return (int)Math.Clamp(Math.Round(price), 1, int.MaxValue);
    }

    public static int PageCount(int entries) => Math.Max(1, (entries + SlotsPerPage - 1) / SlotsPerPage);

    public static int NextPage(int page, int entries) => (ClampPage(page, entries) + 1) % PageCount(entries);

    public static int ClampPage(int page, int entries) => Math.Clamp(page, 0, PageCount(entries) - 1);

    public static IEnumerable<T> Page<T>(IReadOnlyList<T> entries, int page) =>
        entries.Skip(ClampPage(page, entries.Count) * SlotsPerPage).Take(SlotsPerPage);
}
