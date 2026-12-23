using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace GravekeeperNPC.Common;

/// <summary>Credits the killer's writ when they kill an enemy, on the server or in single player.</summary>
public class WritCreditNpc : GlobalNPC
{
    public override void OnKill(NPC npc)
    {
        // Town NPCs, statue spawns and worm body segments are not kills the Bestiary counts.
        if (npc.friendly || npc.townNPC || npc.SpawnedFromStatue) return;
        if (npc.realLife >= 0 && npc.realLife != npc.whoAmI) return;
        string key = GravekeeperStock.KillKey(npc.netID);
        if (key == null) return;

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
