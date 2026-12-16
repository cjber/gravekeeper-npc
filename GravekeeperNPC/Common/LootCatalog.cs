using System;
using System.Collections.Generic;
using System.Linq;

namespace GravekeeperNPC.Common;

/// <summary>One item the Gravekeeper can sell, with the best chance any unlocked enemy has of dropping it.</summary>
public readonly record struct LootEntry(int ItemId, float DropRate);

/// <summary>How the Gravekeeper's stock is ordered across shop pages.</summary>
public enum StockSort
{
    ItemId,
    CheapestFirst,
    MostExpensiveFirst,
    RarestFirst,
}

/// <summary>How far a partially killed enemy is towards having its drops sold.</summary>
public readonly record struct UnlockProgress(int Kills, int Required);

/// <summary>Terraria-free rules for the Gravekeeper's stock: unlocking, merging, pricing, sorting, paging and unlock hints.</summary>
public static class LootCatalog
{
    public const int SlotsPerPage = 40;
    public const int DefaultMinPriceSilver = 5;
    public const int MinBasePrice = DefaultMinPriceSilver * 100; // 5 silver, so worthless drops still cost something
    public const int DefaultKillsToUnlock = 10;
    public const float DefaultPriceMultiplier = 2f;

    // Drops at 1 in 10 or better sell at base price; rarer ones scale up with each tenfold of rarity, capped.
    const float CommonRate = 0.1f;
    const double RarityStepFactor = 1.5;
    const double MaxRarityFactor = 6;

    public static bool IsUnlocked(int kills, int killsToUnlock) => kills >= Math.Max(1, killsToUnlock);

    /// <summary>Normal enemies need the configured kill count; bosses unlock on their first defeat.</summary>
    public static int KillsRequired(bool isBoss, int killsToUnlock) => isBoss ? 1 : Math.Max(1, killsToUnlock);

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
    public static int Price(int itemValue, float dropRate, float multiplier, int minBasePrice = MinBasePrice, bool rarityMarkup = true)
    {
        double basePrice = Math.Max(itemValue, Math.Max(0, minBasePrice));
        double factor = rarityMarkup ? RarityFactor(dropRate) : 1;
        double price = basePrice * Math.Max(0, multiplier) * factor;
        return (int)Math.Clamp(Math.Round(price), 1, int.MaxValue);
    }

    /// <summary>Orders stock for the shop pages. Ties keep the lower item id, and the input order is left alone.</summary>
    public static List<LootEntry> Sort(IEnumerable<LootEntry> entries, StockSort order, Func<int, int> itemValue)
    {
        var sorted = entries.ToList();
        Comparison<LootEntry> compare = order switch
        {
            StockSort.CheapestFirst => (a, b) => Tie(Price(itemValue(a.ItemId), a.DropRate, 1f).CompareTo(Price(itemValue(b.ItemId), b.DropRate, 1f)), a.ItemId, b.ItemId),
            StockSort.MostExpensiveFirst => (a, b) => Tie(Price(itemValue(b.ItemId), b.DropRate, 1f).CompareTo(Price(itemValue(a.ItemId), a.DropRate, 1f)), a.ItemId, b.ItemId),
            StockSort.RarestFirst => (a, b) => Tie(a.DropRate.CompareTo(b.DropRate), a.ItemId, b.ItemId),
            _ => (a, b) => a.ItemId.CompareTo(b.ItemId),
        };
        sorted.Sort(compare);
        return sorted;
    }

    static int Tie(int comparison, int leftId, int rightId) => comparison != 0 ? comparison : leftId.CompareTo(rightId);

    /// <summary>Index of the partially killed enemy closest to going on sale, or -1 when none is part way there.</summary>
    public static int ClosestIndex(IReadOnlyList<UnlockProgress> candidates)
    {
        int best = -1;
        double bestFraction = -1;
        int bestRemaining = int.MaxValue;
        for (int i = 0; i < candidates.Count; i++)
        {
            UnlockProgress candidate = candidates[i];
            int required = Math.Max(1, candidate.Required);
            if (candidate.Kills <= 0 || candidate.Kills >= required) continue;
            double fraction = candidate.Kills / (double)required;
            int remaining = required - candidate.Kills;
            if (fraction > bestFraction || (fraction == bestFraction && remaining < bestRemaining))
            {
                bestFraction = fraction;
                bestRemaining = remaining;
                best = i;
            }
        }
        return best;
    }

    public static int PageCount(int entries) => Math.Max(1, (entries + SlotsPerPage - 1) / SlotsPerPage);

    public static int NextPage(int page, int entries) => (ClampPage(page, entries) + 1) % PageCount(entries);

    public static int ClampPage(int page, int entries) => Math.Clamp(page, 0, PageCount(entries) - 1);

    public static IEnumerable<T> Page<T>(IReadOnlyList<T> entries, int page) =>
        entries.Skip(ClampPage(page, entries.Count) * SlotsPerPage).Take(SlotsPerPage);
}
