using GravekeeperNPC.Common;

var failures = 0;
void Check<T>(string name, T actual, T expected)
{
    if (EqualityComparer<T>.Default.Equals(actual, expected)) { Console.WriteLine($"ok   {name}"); return; }
    Console.WriteLine($"FAIL {name}: expected {expected}, got {actual}");
    failures++;
}

Check("unlocks at the required count", LootCatalog.IsUnlocked(10, 10), true);
Check("locked below the required count", LootCatalog.IsUnlocked(9, 10), false);
Check("a required count of zero never unlocks", LootCatalog.IsUnlocked(500, LootCatalog.NeverSold), false);
Check("normal enemies use the configured kill count", LootCatalog.KillsRequired(false, 25, 3), 25);
Check("bosses use the boss kill count", LootCatalog.KillsRequired(true, 25, 3), 3);
Check("kill counts never drop below one", LootCatalog.KillsRequired(false, 0, 0), 1);
Check("boss kill count never drops below one", LootCatalog.KillsRequired(true, 10, 0), 1);
Check("an override replaces the normal count", LootCatalog.KillsRequired(false, 10, 1, 50), 50);
Check("an override replaces the boss count", LootCatalog.KillsRequired(true, 10, 5, 2), 2);
Check("an override of zero hides the enemy", LootCatalog.KillsRequired(true, 10, 1, 0), LootCatalog.NeverSold);
Check("a negative override hides the enemy", LootCatalog.KillsRequired(false, 10, 1, -4), LootCatalog.NeverSold);
Check("own Bestiary count is used without shared kills", LootCatalog.Kills(3, 40, false), 3);
Check("shared kills take the higher count", LootCatalog.Kills(3, 40, true), 40);
Check("shared kills keep a higher own count", LootCatalog.Kills(60, 40, true), 60);

Check("writ credit adds to the own count", LootCatalog.Kills(3, 40, false, 8), 11);
Check("writ credit adds to shared kills", LootCatalog.Kills(3, 40, true, 8), 48);
Check("a negative writ credit is ignored", LootCatalog.Kills(3, 0, false, -5), 3);
Check("a writ kill counts three times", LootCatalog.WritKill(12), (2, 11));
Check("the last charge is spent", LootCatalog.WritKill(1), (2, 0));
Check("a spent writ credits nothing", LootCatalog.WritKill(0), (0, 0));

var merged = LootCatalog.Merge(new LootEntry[] { new(5, 0.01f), new(3, 0.5f), new(5, 0.2f), new(0, 1f), new(7, 0f), new(9, 3f) });
Check("merge drops invalid items and rates", merged.Count, 3);
Check("merge sorts by item id", string.Join(",", merged.Select(e => e.ItemId)), "3,5,9");
Check("merge keeps the best rate", merged[1].DropRate, 0.2f);
Check("merge caps rates at certain", merged[2].DropRate, 1f);
var bossMerged = LootCatalog.Merge(new LootEntry[] { new(1, 0.5f, true), new(2, 0.5f, true), new(2, 0.1f, false), new(3, 0.1f, true), new(3, 0.4f, true) });
Check("boss-only items stay boss-only", bossMerged[0].BossOnly, true);
Check("an item a normal enemy also drops is not boss-only", bossMerged[1].BossOnly, false);
Check("boss-only merge keeps the best rate", bossMerged[2].DropRate, 0.4f);

Check("common drops have no rarity markup", LootCatalog.RarityFactor(0.5f), 1d);
Check("1 in 100 costs 2.5x", Math.Round(LootCatalog.RarityFactor(0.01f), 6), 2.5);
Check("rarity markup is capped", LootCatalog.RarityFactor(1e-9f), 6d);
var plain = new PriceRules(2f, 1f, LootCatalog.MinBasePrice, true);
int PriceOf(int value, float rate, PriceRules rules, bool boss = false) => LootCatalog.Price(value, new LootEntry(1, rate, boss), rules);
Check("price uses item value and multiplier", PriceOf(10_000, 1f, plain), 20_000);
Check("worthless drops cost the minimum", PriceOf(0, 1f, plain with { Multiplier = 1f }), LootCatalog.MinBasePrice);
Check("rare drops cost more", PriceOf(10_000, 0.01f, plain with { Multiplier = 1f }), 25_000);
Check("price never overflows", PriceOf(int.MaxValue, 1e-6f, plain with { Multiplier = 10f }), int.MaxValue);
Check("price is at least one copper", PriceOf(0, 1f, plain with { Multiplier = 0f }), 1);
Check("custom minimum price raises the floor", PriceOf(0, 1f, plain with { Multiplier = 1f, MinBasePrice = 1_000 }), 1_000);
Check("zero minimum price still costs one copper", PriceOf(0, 1f, plain with { Multiplier = 1f, MinBasePrice = 0 }), 1);
Check("rarity markup can be turned off", PriceOf(10_000, 0.01f, plain with { Multiplier = 1f, RarityMarkup = false }), 10_000);
Check("boss multiplier applies to boss-only items", PriceOf(10_000, 1f, plain with { BossMultiplier = 3f }, boss: true), 60_000);
Check("boss multiplier leaves other items alone", PriceOf(10_000, 1f, plain with { BossMultiplier = 3f }), 20_000);

var unsorted = new LootEntry[] { new(30, 0.01f), new(10, 0.5f), new(20, 0.05f), new(40, 0.5f) };
int Value(int id) => id switch { 10 => 100, 20 => 2_000, 30 => 500, 40 => 100, _ => 0 };
var flat = new PriceRules(1f, 1f, 0, false);
int Price(LootEntry e) => LootCatalog.Price(Value(e.ItemId), e, flat);
string Ids(IEnumerable<LootEntry> entries) => string.Join(",", entries.Select(e => e.ItemId));
Check("sort by item id is ascending", Ids(LootCatalog.Sort(unsorted, StockSort.ItemId, Price)), "10,20,30,40");
Check("cheapest first orders by price then id", Ids(LootCatalog.Sort(unsorted, StockSort.CheapestFirst, Price)), "10,40,30,20");
Check("most expensive first orders by price then id", Ids(LootCatalog.Sort(unsorted, StockSort.MostExpensiveFirst, Price)), "20,30,10,40");
Check("rarest first orders by drop rate then id", Ids(LootCatalog.Sort(unsorted, StockSort.RarestFirst, Price)), "30,20,10,40");
var bossPriced = new LootEntry[] { new(10, 0.5f, true), new(20, 0.5f) };
var bossRules = new PriceRules(1f, 100f, 0, false);
Check("sort uses the boss price", Ids(LootCatalog.Sort(bossPriced, StockSort.CheapestFirst, e => LootCatalog.Price(Value(e.ItemId), e, bossRules))), "20,10");
Check("sort leaves the input list alone", Ids(unsorted), "30,10,20,40");

Check("closest unlock picks highest progress", LootCatalog.ClosestIndex(new UnlockProgress[] { new(0, 10), new(5, 10), new(2, 3), new(10, 10) }), 2);
Check("closest unlock ignores enemies with no kills or already unlocked", LootCatalog.ClosestIndex(new UnlockProgress[] { new(0, 10), new(10, 10), new(12, 10) }), -1);
Check("closest unlock breaks ties by fewer kills left", LootCatalog.ClosestIndex(new UnlockProgress[] { new(1, 4), new(2, 8) }), 0);

KillTally.Clear();
Check("an unseen enemy has no kills", KillTally.Get("Slime"), 0);
Check("adding a kill returns the new count", KillTally.Add("Slime"), 1);
KillTally.Add("Slime");
Check("kills add up per enemy", KillTally.Get("Slime"), 2);
KillTally.Set("Slime", 9);
Check("a set count replaces the old one", KillTally.Get("Slime"), 9);
KillTally.Set("Slime", 0);
Check("a zero count removes the enemy", KillTally.All.Count, 0);
KillTally.Clear();

Check("empty stock has one page", LootCatalog.PageCount(0), 1);
Check("a full page fits one page", LootCatalog.PageCount(LootCatalog.SlotsPerPage), 1);
Check("one more entry needs two pages", LootCatalog.PageCount(LootCatalog.SlotsPerPage + 1), 2);
Check("next page advances", LootCatalog.NextPage(0, 100), 1);
Check("next page wraps", LootCatalog.NextPage(2, 100), 0);
Check("stale page is clamped", LootCatalog.ClampPage(5, 50), 1);
var items = Enumerable.Range(0, 100).ToList();
Check("page slices a full page", LootCatalog.Page(items, 1).First(), LootCatalog.SlotsPerPage);
Check("last page holds the rest", LootCatalog.Page(items, 2).Count(), 100 - 2 * LootCatalog.SlotsPerPage);
Check("a page leaves the shop's last slot free", LootCatalog.SlotsPerPage, 39);

// tModLoader draws a config tooltip as written, so an unbroken sentence runs off a 1280 px screen.
var longTooltipLines = File.ReadLines("GravekeeperNPC/Localization/en-US_Mods.GravekeeperNPC.hjson")
    .SkipWhile(line => line != "Configs: {")
    .Count(line => line.Trim().Length > 90);
Check("config tooltip lines fit on screen", longTooltipLines, 0);

Console.WriteLine(failures == 0 ? "all tests passed" : $"{failures} test(s) failed");
return failures == 0 ? 0 : 1;
