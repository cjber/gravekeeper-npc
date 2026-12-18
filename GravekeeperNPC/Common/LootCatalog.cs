using System;
using System.Collections.Generic;
using System.Linq;

namespace GravekeeperNPC.Common;

/// <summary>One item the Gravekeeper can sell, with the best chance any unlocked enemy has of dropping it. BossOnly is true when only bosses drop it.</summary>
public readonly record struct LootEntry(int ItemId, float DropRate, bool BossOnly = false);

/// <summary>The price settings that turn a drop into a buy price.</summary>
public readonly record struct PriceRules(float Multiplier, float BossMultiplier, int MinBasePrice, bool RarityMarkup);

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
    /// <summary>Stock items per shop page; the 40th shop slot always holds the Writ of Burial.</summary>
    public const int SlotsPerPage = 39;
    public const int WritCharges = 12;
    public const int WritMultiplier = 3;
    public const int WritPrice = 10_000; // 1 gold
    public const int DefaultMinPriceSilver = 5;
    public const int MinBasePrice = DefaultMinPriceSilver * 100; // 5 silver, so worthless drops still cost something
    public const int DefaultKillsToUnlock = 10;
    public const int DefaultBossKillsToUnlock = 1;
    public const float DefaultPriceMultiplier = 2f;
    public const float DefaultBossPriceMultiplier = 1f;

    /// <summary>A kill override of 0 keeps that enemy's loot off the shelves for good.</summary>
    public const int NeverSold = 0;

    // Drops at 1 in 10 or better sell at base price; rarer ones scale up with each tenfold of rarity, capped.
    const float CommonRate = 0.1f;
    const double RarityStepFactor = 1.5;
    const double MaxRarityFactor = 6;

    /// <summary>A required count of NeverSold (0) never unlocks.</summary>
    public static bool IsUnlocked(int kills, int required) => required > NeverSold && kills >= required;

    /// <summary>
    /// Kills an enemy needs before its drops are sold. A per-enemy override wins (0 hides it); otherwise bosses use
    /// the boss count and everything else uses the normal count.
    /// </summary>
    public static int KillsRequired(bool isBoss, int killsToUnlock, int bossKillsToUnlock, int? killsOverride = null)
    {
        if (killsOverride is int forced) return Math.Max(NeverSold, forced);
        return Math.Max(1, isBoss ? bossKillsToUnlock : killsToUnlock);
    }

    /// <summary>
    /// Kills to count for one enemy. The player's own Bestiary count is used alone unless shared kills are on,
    /// when the world's tally of every player's kills counts too; the higher of the two wins.
    /// </summary>
    public static int Kills(int bestiaryKills, int tallyKills, bool useTally, int writBonus = 0) =>
        (useTally ? Math.Max(bestiaryKills, tallyKills) : bestiaryKills) + Math.Max(0, writBonus);

    /// <summary>
    /// One kill of the enemy a writ is bound to: the extra kills it credits (so the kill counts WritMultiplier times)
    /// and the charges left. A writ with no charges credits nothing.
    /// </summary>
    public static (int Extra, int ChargesLeft) WritKill(int charges) =>
        charges <= 0 ? (0, 0) : (WritMultiplier - 1, charges - 1);

    /// <summary>Merges drops reported by many enemies into one entry per item, keeping the best rate, sorted by item id. An item is boss-only unless a normal enemy drops it too.</summary>
    public static List<LootEntry> Merge(IEnumerable<LootEntry> drops)
    {
        var best = new Dictionary<int, LootEntry>();
        foreach (LootEntry drop in drops)
        {
            if (drop.ItemId <= 0 || drop.DropRate <= 0) continue;
            best[drop.ItemId] = best.TryGetValue(drop.ItemId, out LootEntry seen)
                ? new LootEntry(drop.ItemId, Math.Max(seen.DropRate, drop.DropRate), seen.BossOnly && drop.BossOnly)
                : drop;
        }
        return best.OrderBy(p => p.Key).Select(p => p.Value with { DropRate = Math.Min(1f, p.Value.DropRate) }).ToList();
    }

    public static double RarityFactor(float dropRate)
    {
        if (dropRate >= CommonRate) return 1;
        double rate = Math.Max(dropRate, 1e-6f);
        return Math.Min(MaxRarityFactor, 1 + Math.Log10(CommonRate / rate) * RarityStepFactor);
    }

    /// <summary>Buy price in copper coins. Boss-only items also take the boss multiplier.</summary>
    public static int Price(int itemValue, LootEntry entry, PriceRules rules)
    {
        double basePrice = Math.Max(itemValue, Math.Max(0, rules.MinBasePrice));
        double factor = rules.RarityMarkup ? RarityFactor(entry.DropRate) : 1;
        double multiplier = Math.Max(0, rules.Multiplier) * (entry.BossOnly ? Math.Max(0, rules.BossMultiplier) : 1);
        return (int)Math.Clamp(Math.Round(basePrice * multiplier * factor), 1, int.MaxValue);
    }

    /// <summary>Orders stock for the shop pages by the price the shopper will pay. Ties keep the lower item id, and the input order is left alone.</summary>
    public static List<LootEntry> Sort(IEnumerable<LootEntry> entries, StockSort order, Func<LootEntry, int> price)
    {
        var sorted = entries.ToList();
        Comparison<LootEntry> compare = order switch
        {
            StockSort.CheapestFirst => (a, b) => Tie(price(a).CompareTo(price(b)), a.ItemId, b.ItemId),
            StockSort.MostExpensiveFirst => (a, b) => Tie(price(b).CompareTo(price(a)), a.ItemId, b.ItemId),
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
