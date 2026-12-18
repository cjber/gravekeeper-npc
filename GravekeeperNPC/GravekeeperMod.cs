using System.IO;
using GravekeeperNPC.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace GravekeeperNPC;

public class GravekeeperMod : Mod
{
    public enum Packet : byte
    {
        /// <summary>The server's new kill count for one enemy, for every client.</summary>
        Tally,
        /// <summary>The server tells the player who got a kill which enemy it was, for their writ.</summary>
        Kill,
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient) return;
        switch ((Packet)reader.ReadByte())
        {
            case Packet.Tally:
                string key = reader.ReadString();
                KillTally.Set(key, reader.ReadInt32());
                break;
            case Packet.Kill:
                Main.LocalPlayer.GetModPlayer<WritPlayer>().RecordKill(reader.ReadString());
                break;
        }
    }
}
