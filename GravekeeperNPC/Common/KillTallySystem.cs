using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace GravekeeperNPC.Common;

/// <summary>Counts every enemy kill in the world and keeps the tally in the world file and in sync with clients.</summary>
public class KillTallySystem : ModSystem
{
    const string KeysTag = "keys";
    const string KillsTag = "kills";

    public override void ClearWorld() => KillTally.Clear();

    public override void SaveWorldData(TagCompound tag)
    {
        var keys = new List<string>();
        var kills = new List<int>();
        foreach (var (key, count) in KillTally.All)
        {
            keys.Add(key);
            kills.Add(count);
        }
        tag[KeysTag] = keys;
        tag[KillsTag] = kills;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        var keys = tag.GetList<string>(KeysTag);
        var kills = tag.GetList<int>(KillsTag);
        for (int i = 0; i < keys.Count && i < kills.Count; i++) KillTally.Set(keys[i], kills[i]);
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(KillTally.All.Count);
        foreach (var (key, count) in KillTally.All)
        {
            writer.Write(key);
            writer.Write(count);
        }
    }

    public override void NetReceive(BinaryReader reader)
    {
        KillTally.Clear();
        int entries = reader.ReadInt32();
        for (int i = 0; i < entries; i++) KillTally.Set(reader.ReadString(), reader.ReadInt32());
    }

    /// <summary>Tells every client the new count for one enemy.</summary>
    public static void Broadcast(Mod mod, string key, int kills)
    {
        ModPacket packet = mod.GetPacket();
        packet.Write((byte)GravekeeperMod.Packet.Tally);
        packet.Write(key);
        packet.Write(kills);
        packet.Send();
    }
}

/// <summary>Adds each enemy death to the tally and credits the killer's writ, on the server or in single player.</summary>
public class KillTallyNpc : GlobalNPC
{
    public override void OnKill(NPC npc)
    {
        // Town NPCs, statue spawns and worm body segments are not kills the Bestiary counts either.
        if (npc.friendly || npc.townNPC || npc.SpawnedFromStatue) return;
        if (npc.realLife >= 0 && npc.realLife != npc.whoAmI) return;
        string key = GravekeeperStock.KillKey(npc.netID);
        if (key == null) return;
        int kills = KillTally.Add(key);
        if (Main.netMode == NetmodeID.Server) KillTallySystem.Broadcast(Mod, key, kills);

        // The player who got the kill earns writ credit; their own client holds the writ.
        int killer = npc.lastInteraction;
        if (killer < 0 || killer >= Main.maxPlayers || !Main.player[killer].active) return;
        if (Main.netMode == NetmodeID.Server)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)GravekeeperMod.Packet.Kill);
            packet.Write(key);
            packet.Send(killer);
        }
        else
        {
            Main.player[killer].GetModPlayer<WritPlayer>().RecordKill(key);
        }
    }
}
