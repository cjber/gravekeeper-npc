using System.Collections.Generic;

namespace GravekeeperNPC.Common;

/// <summary>
/// Kills of each enemy by every player in this world, keyed by Bestiary credit id (or the mod's own name for an
/// enemy with no Bestiary entry). The server counts and tells clients; with shared kills on, the shop counts it.
/// </summary>
public static class KillTally
{
    static readonly Dictionary<string, int> counts = new();

    public static IReadOnlyDictionary<string, int> All => counts;

    public static int Get(string key) => counts.TryGetValue(key, out int kills) ? kills : 0;

    public static int Add(string key) => counts[key] = Get(key) + 1;

    public static void Set(string key, int kills)
    {
        if (kills > 0) counts[key] = kills;
        else counts.Remove(key);
    }

    public static void Clear() => counts.Clear();
}
