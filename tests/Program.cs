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
Check("normal enemies use the configured kill count", LootCatalog.KillsRequired(false, 25), 25);
Check("bosses unlock after one defeat", LootCatalog.KillsRequired(true, 25), 1);
Check("configured kill count never drops below one", LootCatalog.KillsRequired(false, 0), 1);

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
Check("custom minimum price raises the floor", LootCatalog.Price(0, 1f, 1f, 1_000), 1_000);
Check("zero minimum price still costs one copper", LootCatalog.Price(0, 1f, 1f, 0), 1);
Check("rarity markup can be turned off", LootCatalog.Price(10_000, 0.01f, 1f, LootCatalog.MinBasePrice, false), 10_000);

var unsorted = new LootEntry[] { new(30, 0.01f), new(10, 0.5f), new(20, 0.05f), new(40, 0.5f) };
int Value(int id) => id switch { 10 => 100, 20 => 2_000, 30 => 500, 40 => 100, _ => 0 };
string Ids(IEnumerable<LootEntry> entries) => string.Join(",", entries.Select(e => e.ItemId));
Check("sort by item id is ascending", Ids(LootCatalog.Sort(unsorted, StockSort.ItemId, Value)), "10,20,30,40");
Check("cheapest first orders by price then id", Ids(LootCatalog.Sort(unsorted, StockSort.CheapestFirst, Value)), "10,40,30,20");
Check("most expensive first orders by price then id", Ids(LootCatalog.Sort(unsorted, StockSort.MostExpensiveFirst, Value)), "20,30,10,40");
Check("rarest first orders by drop rate then id", Ids(LootCatalog.Sort(unsorted, StockSort.RarestFirst, Value)), "30,20,10,40");
Check("sort leaves the input list alone", Ids(unsorted), "30,10,20,40");

Check("closest unlock picks highest progress", LootCatalog.ClosestIndex(new UnlockProgress[] { new(0, 10), new(5, 10), new(2, 3), new(10, 10) }), 2);
Check("closest unlock ignores enemies with no kills or already unlocked", LootCatalog.ClosestIndex(new UnlockProgress[] { new(0, 10), new(10, 10), new(12, 10) }), -1);
Check("closest unlock breaks ties by fewer kills left", LootCatalog.ClosestIndex(new UnlockProgress[] { new(1, 4), new(2, 8) }), 0);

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
