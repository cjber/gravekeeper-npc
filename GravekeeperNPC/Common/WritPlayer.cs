using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.ModLoader.IO;

namespace GravekeeperNPC.Common;

/// <summary>
/// The player's Writ of Burial and the extra kill credit it has earned. Lives on the client that owns the
/// character; the server only tells that client when its player killed something.
/// </summary>
public class WritPlayer : ModPlayer
{
    internal const int RangeTiles = 35;
    readonly Dictionary<string, int> bonus = new();

    /// <summary>The kill key of the enemy the writ is bound to, or null when no writ is bound.</summary>
    public string BoundKey { get; private set; }
    public int BoundType { get; private set; }
    public int Charges { get; private set; }

    public bool CanBind => Charges <= 0;

    /// <summary>Bestiary counts are saved per world, so the credit is too: a writ's kills never follow the character into another world.</summary>
    static string Slot(string key) => $"{Main.ActiveWorldFileData.UniqueId}/{key}";

    public int BonusFor(string key) => key != null && bonus.TryGetValue(Slot(key), out int kills) ? kills : 0;

    public void Bind(int npcType, string key)
    {
        BoundType = npcType;
        BoundKey = key;
        Charges = LootCatalog.WritCharges;
    }

    /// <summary>Counts one kill; a kill of the bound enemy earns the writ's extra credit.</summary>
    public void RecordKill(string key)
    {
        if (Charges <= 0 || key == null || key != BoundKey) return;
        (int extra, int left) = LootCatalog.WritKill(Charges);
        bonus[Slot(key)] = BonusFor(key) + extra;
        Charges = left;
        if (left == 0) BoundKey = null;
    }

    public override void SaveData(TagCompound tag)
    {
        var keys = new List<string>(bonus.Keys);
        var kills = new List<int>();
        foreach (string key in keys) kills.Add(bonus[key]);
        tag["bonusKeys"] = keys;
        tag["bonusKills"] = kills;
        if (Charges <= 0) return;
        var enemy = new NPCDefinition(BoundType);
        tag["boundKey"] = BoundKey;
        tag["boundMod"] = enemy.Mod;
        tag["boundName"] = enemy.Name;
        tag["charges"] = Charges;
    }

    public override void LoadData(TagCompound tag)
    {
        bonus.Clear();
        BoundKey = null;
        Charges = 0;
        var keys = tag.GetList<string>("bonusKeys");
        var kills = tag.GetList<int>("bonusKills");
        for (int i = 0; i < keys.Count && i < kills.Count; i++)
        {
            if (kills[i] > 0) bonus[keys[i]] = kills[i];
        }
        if (!tag.ContainsKey("charges")) return;
        int type = new NPCDefinition(tag.GetString("boundMod"), tag.GetString("boundName")).Type;
        if (type == 0) return; // netIDs of some variants are negative
        BoundType = type;
        BoundKey = tag.GetString("boundKey");
        Charges = tag.GetInt("charges");
    }

    /// <summary>Bind to the nearest eligible enemy within range. Return null when the writ stays unbound.</summary>
    internal NPC TryBindNearest()
    {
        NPC best = null;
        float bestDistance = RangeTiles * 16f;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC npc = Main.npc[i];
            if (!npc.active || npc.friendly || npc.townNPC || GravekeeperStock.IsBoss(npc) || npc.damage <= 0 || npc.realLife >= 0) continue;
            if (GravekeeperStock.KillKey(npc.netID) == null) continue;
            float distance = Player.Distance(npc.Center);
            if (distance > bestDistance) continue;
            bestDistance = distance;
            best = npc;
        }
        if (best != null) Bind(best.netID, GravekeeperStock.KillKey(best.netID));
        return best;
    }
}

/// <summary>Wisps of shadowflame rise from every enemy of the type the local player's writ is bound to, so the kills that count are easy to pick out.</summary>
public class WritMarkNpc : GlobalNPC
{
    public override void PostAI(NPC npc)
    {
        if (Main.dedServ || !Main.rand.NextBool(5)) return;
        var writ = Main.LocalPlayer.GetModPlayer<WritPlayer>();
        if (writ.Charges <= 0 || npc.friendly || GravekeeperStock.KillKey(npc.netID) != writ.BoundKey) return;
        Dust dust = Dust.NewDustDirect(npc.position, npc.width, npc.height, Terraria.ID.DustID.Shadowflame, 0f, -1.5f);
        dust.noGravity = true;
    }
}
