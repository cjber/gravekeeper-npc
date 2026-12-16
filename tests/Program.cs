using GravekeeperNPC.Common;

var failures = 0;
void Check<T>(string name, T actual, T expected)
{
    if (EqualityComparer<T>.Default.Equals(actual, expected)) { Console.WriteLine($"ok   {name}"); return; }
    Console.WriteLine($"FAIL {name}: expected {expected}, got {actual}");
    failures++;
}

Check("unlocks at the kill count", LootCatalog.IsUnlocked(10, 10), true);
Check("locked below the kill count", LootCatalog.IsUnlocked(9, 10), false);
Check("never unlocks with zero kills", LootCatalog.IsUnlocked(0, 0), false);

var merged = LootCatalog.Merge(new LootEntry[] { new(5, 0.01f), new(3, 0.5f), new(5, 0.2f), new(0, 1f), new(7, 0f), new(9, 3f) });
Check("merge drops invalid items and rates", merged.Count, 3);
Check("merge sorts by item id", string.Join(",", merged.Select(e => e.ItemId)), "3,5,9");
Check("merge keeps the best rate", merged[1].DropRate, 0.2f);
Check("merge caps rates at certain", merged[2].DropRate, 1f);

Check("common drops have no rarity markup", LootCatalog.RarityFactor(0.5f), 1d);
Check("1 in 100 costs 2.5x", Math.Round(LootCatalog.RarityFactor(0.01f), 6), 2.5);
Check("rarity markup is capped", LootCatalog.RarityFactor(1e-9f), 6d);
Check("price uses item value and multiplier", LootCatalog.Price(10_000, 1f, 2f), 20_000);
Check("worthless drops cost the minimum", LootCatalog.Price(0, 1f, 1f), LootCatalog.MinBasePrice);
Check("rare drops cost more", LootCatalog.Price(10_000, 0.01f, 1f), 25_000);
Check("price never overflows", LootCatalog.Price(int.MaxValue, 1e-6f, 10f), int.MaxValue);
Check("price is at least one copper", LootCatalog.Price(0, 1f, 0f), 1);

Check("empty stock has one page", LootCatalog.PageCount(0), 1);
Check("40 entries fit one page", LootCatalog.PageCount(40), 1);
Check("41 entries need two pages", LootCatalog.PageCount(41), 2);
Check("next page advances", LootCatalog.NextPage(0, 100), 1);
Check("next page wraps", LootCatalog.NextPage(2, 100), 0);
Check("stale page is clamped", LootCatalog.ClampPage(5, 50), 1);
var items = Enumerable.Range(0, 100).ToList();
Check("page slices 40 items", LootCatalog.Page(items, 1).First(), 40);
Check("last page holds the rest", LootCatalog.Page(items, 2).Count(), 20);

Console.WriteLine(failures == 0 ? "all tests passed" : $"{failures} test(s) failed");
return failures == 0 ? 0 : 1;
