using System.IO;
using GravekeeperNPC.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace GravekeeperNPC;

public class GravekeeperMod : Mod
{
    /// <summary>The only packet: the server's new kill count for one enemy.</summary>
    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        string key = reader.ReadString();
        int kills = reader.ReadInt32();
        if (Main.netMode == NetmodeID.MultiplayerClient) KillTally.Set(key, kills);
    }
}
