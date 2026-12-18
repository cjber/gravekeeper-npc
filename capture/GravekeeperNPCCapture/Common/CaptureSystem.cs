using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace GravekeeperNPCCapture.Common;

/// <summary>
/// Test-only client screenshot helper for scripts/capture.sh. It stages the Gravekeeper's graveyard and
/// cottage in a freshly generated world, seeds Bestiary kills, opens the real chat, shop and config UI,
/// and saves the game backbuffer as PNGs. It only runs when GRAVEKEEPER_NPC_CAPTURE=1 and is never part
/// of the mod package.
/// </summary>
public class CaptureSystem : ModSystem
{
    private const string Prefix = "GRAVEKEEPER_NPC_CAPTURE";
    private const string CapturePlayerName = "Capture";

    private static readonly string[] ShotFiles =
    {
        "shop.png",
        "chat.png",
        "progress.png",
        "boss.png",
        "config.png",
        "lead-dusk-close.png",
        "lead-dusk-wide.png",
    };

    // The committed gallery shots; the lead candidates run only when CAPTURE_ONLY names them.
    private const int GalleryShots = 5;
    private const int LeadShot = 5;

    private static bool active;
    private bool playerOnly;
    private bool playerDone;
    private int playerFrames;
    private bool done;
    private string captureDir = "";

    private readonly List<int> plan = new();
    private bool leadMode;
    private double ambientTime = 32400.0;
    private float leadZoom = 2f;
    private int shotIndex = -1;
    private int savedCount;
    private int phase;
    private int timer;
    private bool waitingForSave;
    private string pendingFile = "";

    private int baseX;
    private int groundY;
    private int gravekeeperIndex = -1;
    private int guideIndex = -1;
    private Vector2 playerSpot;
    private Vector2 gravekeeperSpot;
    private Vector2 guideSpot;
    private Vector2 cameraFocus;
    private bool hasCameraFocus;
    private bool sceneStaged;
    private bool configOpen;
    private int configFrames;

    public override void Load()
    {
        active = Environment.GetEnvironmentVariable("GRAVEKEEPER_NPC_CAPTURE") == "1" && !Main.dedServ;
        if (!active)
            return;
        playerOnly = Environment.GetEnvironmentVariable("GRAVEKEEPER_NPC_CAPTURE_PLAYER_ONLY") == "1";
        captureDir = Environment.GetEnvironmentVariable("GRAVEKEEPER_NPC_CAPTURE_DIR") ?? "";
        if (string.IsNullOrEmpty(captureDir))
            captureDir = Path.Combine(Directory.GetCurrentDirectory(), ".cache", "capture-out");
        Directory.CreateDirectory(captureDir);
        string only = Environment.GetEnvironmentVariable("CAPTURE_ONLY");
        for (int i = 0; i < ShotFiles.Length; i++)
        {
            bool wanted = string.IsNullOrEmpty(only)
                ? i < GalleryShots
                : Array.IndexOf(only.Split(','), Path.GetFileNameWithoutExtension(ShotFiles[i])) >= 0;
            if (wanted)
                plan.Add(i);
        }
        leadMode = plan.Exists(i => i >= LeadShot);
        Main.OnPostDraw += OnPostDraw;
        Mod.Logger.Info($"{Prefix} START dir={captureDir}");
    }

    public override void Unload()
    {
        if (active)
            Main.OnPostDraw -= OnPostDraw;
        active = false;
    }

    public override void PostSetupContent()
    {
        if (!active || Main.dedServ)
            return;
        string players = Main.PlayerPath;
        if (string.IsNullOrEmpty(players))
            players = Path.Combine(Main.SavePath, "Players");
        if (File.Exists(Path.Combine(players, CapturePlayerName + ".plr")))
            return;
        Directory.CreateDirectory(players);
        Player player = new();
        player.name = CapturePlayerName;
        player.difficulty = 0;
        player.statLifeMax = 400;
        player.statLife = 400;
        player.statManaMax = 200;
        player.statMana = 200;
        PlayerFileData.CreateAndSave(player);
        Mod.Logger.Info($"{Prefix} created capture player");
    }

    public override void OnWorldLoad()
    {
        if (!active || Main.dedServ)
            return;
        done = false;
        savedCount = 0;
        shotIndex = -1;
        phase = 0;
        timer = 0;
        waitingForSave = false;
        hasCameraFocus = false;
        sceneStaged = false;
        configOpen = false;
        configFrames = 0;
        gravekeeperIndex = -1;
        guideIndex = -1;
        baseX = Math.Clamp(Main.spawnTileX, 100, Main.maxTilesX - 100);
        groundY = FindGroundY(baseX);
        Mod.Logger.Info($"{Prefix} world base=({baseX},{groundY})");
    }

    public override void ModifyScreenPosition()
    {
        if (!active || done || Main.dedServ || Main.gameMenu || !hasCameraFocus)
            return;
        Main.screenPosition = cameraFocus - new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f);
    }

    public override void ModifyTransformMatrix(ref SpriteViewMatrix transform)
    {
        if (active && !done && !Main.dedServ && !Main.gameMenu && hasCameraFocus && shotIndex >= LeadShot)
            transform.Zoom = new Vector2(leadZoom);
    }

    public override void PostUpdateEverything()
    {
        if (!active || done || Main.dedServ || Main.gameMenu)
            return;
        Player player = Main.LocalPlayer;
        if (player == null || !player.active)
            return;

        if (!sceneStaged)
        {
            timer++;
            if (timer < 90)
                return;
            StageScene(player);
            sceneStaged = true;
            timer = 0;
            return;
        }

        ApplyAmbient();
        KeepScene(player);

        if (shotIndex < 0)
        {
            if (savedCount < plan.Count)
                StartShot(plan[savedCount], player);
            return;
        }

        timer++;
        switch (shotIndex)
        {
            case 0:
                UpdateShop(player);
                break;
            case 1:
                UpdateChat(player);
                break;
            case 2:
                UpdateProgress(player);
                break;
            case 3:
                UpdateShop(player);
                break;
            case 4:
                UpdateConfig(player);
                break;
            default:
                UpdateLead();
                break;
        }
    }

    private void StartShot(int index, Player player)
    {
        shotIndex = index;
        phase = 0;
        timer = 0;
        waitingForSave = false;
        configOpen = false;
        configFrames = 0;
        CloseUi(player);
        Main.mouseText = false;
        SetMouse(5, Main.screenHeight - 5);
        player.position = playerSpot;
        player.velocity = Vector2.Zero;
        player.direction = leadMode ? -1 : 1;
        Main.hideUI = index >= LeadShot;
        ambientTime = index >= LeadShot ? 46000.0 : 32400.0;

        float midX = (playerSpot.X + gravekeeperSpot.X) / 2f;
        if (index == 0)
        {
            SeedFullBestiary();
            SetConfig("SortOrder", "RarestFirst");
            SetConfig("IncludeBossLoot", false);
            cameraFocus = new Vector2(midX - 240f, groundY * 16f - 84f);
        }
        else if (index == 1)
        {
            SeedFullBestiary();
            cameraFocus = new Vector2(midX, groundY * 16f - 84f);
        }
        else if (index == 2)
        {
            SeedProgressBestiary();
            cameraFocus = new Vector2(midX, groundY * 16f - 84f);
        }
        else if (index == 3)
        {
            SeedBossBestiary();
            SetConfig("SortOrder", "MostExpensiveFirst");
            SetConfig("IncludeBossLoot", true);
            cameraFocus = new Vector2(midX - 240f, groundY * 16f - 84f);
        }
        else if (index == 4)
        {
            SetConfig("SortOrder", "RarestFirst");
            SetConfig("IncludeBossLoot", false);
            cameraFocus = new Vector2(midX - 380f, groundY * 16f - 84f);
        }
        else
        {
            StageLeadFraming(index);
        }
        hasCameraFocus = true;
        Mod.Logger.Info($"{Prefix} STAGED {ShotFiles[index]}");
    }

    /// <summary>Lead candidate framings: the same dusk graveyard, close on the Gravekeeper or wide on the whole yard.</summary>
    private void StageLeadFraming(int index)
    {
        bool close = index == LeadShot;
        leadZoom = close ? 3.3f : 2.6f;
        float focusX = (baseX + (close ? -4f : 2f)) * 16f;
        float groundLine = close ? 0.84f : 0.86f;
        cameraFocus = new Vector2(focusX, groundY * 16f - (groundLine - 0.5f) * Main.screenHeight / leadZoom);
    }

    private void UpdateLead()
    {
        // Let the lighting and render targets settle after the zoom change before the frame is taken.
        if (timer >= 300)
            RequestSave();
    }

    private void UpdateShop(Player player)
    {
        if (phase == 0)
        {
            OpenChat(gravekeeperIndex);
            string button = "";
            string button2 = "";
            SetChatButtons(ref button, ref button2);
            Mod.Logger.Info($"{Prefix} shop chat buttons [{button}] [{button2}]");
            NPCLoader.OnChatButtonClicked(true);
            int count = 0;
            Item[] items = Main.instance.shop[Main.npcShop].item;
            foreach (Item item in items)
            {
                if (item != null && item.type > ItemID.None)
                    count++;
            }
            Mod.Logger.Info($"{Prefix} shop items={count} npcShop={Main.npcShop}");
            phase = 1;
            timer = 0;
            return;
        }

        if (phase == 1)
        {
            // Shop slots are drawn under the inventory at a 0.755 scale: ten columns, four visible rows.
            int slot = 0;
            int col = slot % 10;
            int row = slot / 10;
            int x = (int)(73f + col * 56f * 0.755f + 20f);
            int y = (int)(Main.instance.invBottom + row * 56f * 0.755f + 20f);
            SetMouse(x, y);
            Item[] items = Main.instance.shop[Main.npcShop].item;
            int firstType = items[0] != null ? items[0].type : ItemID.None;
            if (timer > 15 && Main.HoverItem.type > ItemID.None && Main.HoverItem.shopCustomPrice > 0)
            {
                Mod.Logger.Info($"{Prefix} shop hover type={Main.HoverItem.type} price={Main.HoverItem.shopCustomPrice}");
                phase = 2;
                RequestSave();
                return;
            }
            if (timer == 45)
                Mod.Logger.Info($"{Prefix} shop hover pending first={firstType} hover={Main.HoverItem.type} mouse=({x},{y})");
            if (timer > 90)
            {
                Mod.Logger.Info($"{Prefix} shop hover timeout first={firstType} hover={Main.HoverItem.type}");
                phase = 2;
                RequestSave();
            }
        }
    }

    private void UpdateChat(Player player)
    {
        if (phase == 0)
        {
            OpenChat(gravekeeperIndex);
            string button = "";
            string button2 = "";
            SetChatButtons(ref button, ref button2);
            Mod.Logger.Info($"{Prefix} chat text=[{Main.npcChatText}] buttons [{button}] [{button2}]");
            phase = 1;
            timer = 0;
            return;
        }

        if (phase == 1 && timer >= 25)
        {
            phase = 2;
            RequestSave();
        }
    }

    private void UpdateProgress(Player player)
    {
        if (phase == 0)
        {
            OpenChat(gravekeeperIndex);
            string button = "";
            string button2 = "";
            SetChatButtons(ref button, ref button2);
            Mod.Logger.Info($"{Prefix} progress text=[{Main.npcChatText}] buttons [{button}] [{button2}]");
            phase = 1;
            timer = 0;
            return;
        }

        if (phase == 1 && timer >= 25)
        {
            phase = 2;
            RequestSave();
        }
    }

    private void UpdateConfig(Player player)
    {
        if (phase == 0)
        {
            CloseUi(player);
            ModConfig config = ModLoader.GetMod("GravekeeperNPC").GetConfig("GravekeeperConfig");
            Main.UIScale = 1.25f;
            config.Open(null, null, false, false);
            configOpen = true;
            configFrames = 0;
            SetMouse(30, Main.screenHeight - 20);
            phase = 1;
            timer = 0;
            Mod.Logger.Info($"{Prefix} opened config");
            return;
        }

    }

    private void SetChatButtons(ref string button, ref string button2)
    {
        NPC npc = Main.npc[gravekeeperIndex];
        if (npc.ModNPC != null)
            npc.ModNPC.SetChatButtons(ref button, ref button2);
    }

    private void OpenChat(int npcIndex)
    {
        Player player = Main.LocalPlayer;
        NPC npc = Main.npc[npcIndex];
        player.SetTalkNPC(npcIndex);
        Main.npcChatText = npc.GetChat();
        Main.npcChatCornerItem = 0;
        Main.playerInventory = false;
    }

    private void CloseUi(Player player)
    {
        player.SetTalkNPC(-1);
        Main.npcChatText = "";
        Main.SetNPCShopIndex(0);
        Main.playerInventory = false;
        Main.InReforgeMenu = false;
        Main.InGuideCraftMenu = false;
        Main.HoverItem = new Item();
        Main.hoverItemName = "";
        if (Main.InGameUI != null && Main.InGameUI.CurrentState != null)
            Main.InGameUI.SetState(null);
        if (configOpen)
        {
            configOpen = false;
            Main.menuMode = 0;
        }
    }

    private void RequestSave()
    {
        waitingForSave = true;
        pendingFile = ShotFiles[shotIndex];
    }

    private void OnPostDraw(GameTime gameTime)
    {
        if (!active || Main.dedServ)
            return;
        if (playerOnly)
        {
            playerFrames++;
            if (playerFrames >= 10 && !playerDone)
            {
                playerDone = true;
                Mod.Logger.Info($"{Prefix} DONE");
                Main.instance.Exit();
            }
            return;
        }
        if (done)
            return;
        if (configOpen && !waitingForSave)
        {
            configFrames++;
            if (configFrames >= 60)
            {
                waitingForSave = true;
                pendingFile = ShotFiles[shotIndex];
            }
        }
        if (!waitingForSave)
            return;
        waitingForSave = false;
        configOpen = false;
        try
        {
            SaveScreenshot(Path.Combine(captureDir, pendingFile));
        }
        catch (Exception exception)
        {
            Fail($"could not save {pendingFile}: {exception}");
            return;
        }
        Mod.Logger.Info($"{Prefix} SAVED {pendingFile}");
        savedCount++;
        shotIndex = -1;
        if (savedCount >= ShotFiles.Length)
        {
            done = true;
            Mod.Logger.Info($"{Prefix} DONE");
            Main.instance.Exit();
        }
    }

    private void StageScene(Player player)
    {
        BuildTerrain();
        BuildCottage();
        PlaceGraves();
        PlacePlants();
        if (leadMode)
            DressGraveyard();
        SpawnNpcs();
        DressPlayer(player);
        Mod.Logger.Info($"{Prefix} scene staged");
    }

    private void ApplyAmbient()
    {
        Main.dayTime = true;
        Main.time = ambientTime;
        Main.dayRate = 0.0;
        Main.raining = false;
        Main.maxRaining = 0f;
        Main.bloodMoon = false;
        Main.eclipse = false;
        Main.UIScale = 1f;
        Main.GameZoomTarget = 2f;
    }

    private void KeepScene(Player player)
    {
        Main.time = ambientTime;
        Main.raining = false;
        if (leadMode && shotIndex >= LeadShot)
        {
            DriftFog();
            WarmLights();
        }
        player.velocity = new Vector2(0f, player.velocity.Y);
        if (player.position.Y + player.height > groundY * 16f)
        {
            player.position = new Vector2(player.position.X, groundY * 16f - player.height);
            player.velocity = Vector2.Zero;
        }
        if (player.position.X < playerSpot.X - 4f || player.position.X > playerSpot.X + 4f)
            player.position.X = playerSpot.X;
        PinNpc(gravekeeperIndex, gravekeeperSpot, leadMode ? 1 : -1);
        PinNpc(guideIndex, guideSpot, -1);
    }

    private static void PinNpc(int index, Vector2 spot, int direction)
    {
        if (index < 0 || index >= Main.npc.Length)
            return;
        NPC npc = Main.npc[index];
        if (!npc.active)
            return;
        npc.position = spot;
        npc.velocity = Vector2.Zero;
        npc.direction = direction;
        npc.life = npc.lifeMax;
        if (npc.ai[0] != 0f && npc.ai[0] != 23f)
            npc.ai[0] = 0f;
    }

    private void BuildTerrain()
    {
        int left = baseX - (leadMode ? 44 : 18);
        int right = baseX + (leadMode ? 44 : 20);
        int top = Math.Max(5, groundY - 30);
        int bottom = Math.Min(Main.maxTilesY - 10, groundY + 18);
        for (int x = left; x <= right; x++)
        {
            for (int y = top; y <= bottom; y++)
            {
                Tile tile = Main.tile[x, y];
                tile.HasTile = false;
                tile.WallType = WallID.None;
                tile.LiquidAmount = 0;
                tile.TileFrameX = 0;
                tile.TileFrameY = 0;
                tile.WallFrameX = 0;
                tile.WallFrameY = 0;
                tile.Slope = 0;
                tile.IsHalfBlock = false;
            }
        }
        for (int x = left; x <= right; x++)
        {
            SetTile(x, groundY, TileID.Grass);
            for (int y = groundY + 1; y <= groundY + 5; y++)
                SetTile(x, y, TileID.Dirt);
            for (int y = groundY + 6; y <= groundY + 15; y++)
                SetTile(x, y, TileID.Stone);
        }
        FrameArea(left, groundY, right, groundY + 15);
    }

    private void BuildCottage()
    {
        int left = baseX - 15;
        int right = baseX - 4;
        int roof = groundY - 6;
        for (int x = left + 1; x < right; x++)
        {
            for (int y = roof; y < groundY; y++)
                SetWall(x, y, WallID.Wood);
            SetTile(x, groundY, TileID.WoodBlock);
        }
        for (int x = left; x <= right; x++)
        {
            SetTile(x, roof, TileID.WoodBlock);
            SetTile(x, roof - 1, TileID.GrayBrick);
        }
        for (int y = roof; y < groundY; y++)
        {
            SetTile(left, y, TileID.WoodBlock);
            SetTile(right, y, TileID.WoodBlock);
        }
        for (int x = left - 1; x <= right + 1; x++)
            SetTile(x, roof - 2, TileID.GrayBrick);
        for (int x = left + 2; x <= right - 2; x++)
            SetTile(x, roof - 3, TileID.GrayBrick);

        // A doorway on the graveyard side, with the floor tile left in place.
        for (int y = groundY - 3; y < groundY; y++)
            ClearTile(right, y);
        bool door = Place(right, groundY - 3, TileID.ClosedDoor, 0);
        Mod.Logger.Info($"{Prefix} door={door}");

        PlaceFurniture(left + 2, TileID.WorkBenches, 0);
        PlaceFurniture(left + 4, TileID.Tables, 0);
        PlaceFurniture(left + 5, TileID.Chairs, 0);
        PlaceFurniture(left + 7, TileID.Containers, 0);
        Place(left + 2, groundY - 4, TileID.Torches, 0);
        Place(right - 2, groundY - 4, TileID.Torches, 0);
        Place(left - 1, groundY - 1, TileID.Torches, 0);
        Place(right + 1, groundY - 1, TileID.Torches, 0);
        FrameArea(left - 1, roof - 3, right + 1, groundY);
    }

    private void PlaceGraves()
    {
        int[] xs = { baseX + 11, baseX + 14, baseX + 17 };
        int[] styles = { 0, 3, 5 };
        for (int i = 0; i < xs.Length; i++)
        {
            bool placed = false;
            for (int y = groundY - 6; y <= groundY - 1 && !placed; y++)
                placed = WorldGen.PlaceObject(xs[i], y, TileID.Tombstones, true, styles[i]);
            int top = -1;
            int bottom = -1;
            for (int y = groundY - 10; y <= groundY; y++)
            {
                if (Main.tile[xs[i], y].HasTile && Main.tile[xs[i], y].TileType == TileID.Tombstones)
                {
                    if (top < 0)
                        top = y;
                    bottom = y;
                }
            }
            Mod.Logger.Info($"{Prefix} grave x={xs[i]} style={styles[i]} placed={placed} top={top} bottom={bottom} ground={groundY}");
        }
    }

    /// <summary>Lead candidate dressing: more graves for the vanilla Graveyard mood, lamp posts, a fence and trees.</summary>
    private void DressGraveyard()
    {
        int[] graveX = { 10, 13, 16, 19, 22, 25, -20, -23, -26, -29 };
        for (int i = 0; i < graveX.Length; i++)
        {
            int x = baseX + graveX[i];
            bool placed = false;
            for (int y = groundY - 6; y <= groundY - 1 && !placed; y++)
                placed = WorldGen.PlaceObject(x, y, TileID.Tombstones, true, i % 6);
            if (!placed)
                Mod.Logger.Info($"{Prefix} extra grave failed at {x}");
        }
        foreach (int offset in new[] { -18, 7, 27 })
            Place(baseX + offset, groundY - 1, TileID.Lamps, 0);
        for (int x = baseX + 8; x <= baseX + 30; x++)
        {
            if (x % 4 == 0)
                continue;
            SetWall(x, groundY - 1, WallID.WoodenFence);
            SetWall(x, groundY - 2, WallID.WoodenFence);
        }
        foreach (int offset in new[] { -34, -31, -23, 31, 34, 38 })
        {
            WorldGen.PlaceTile(baseX + offset, groundY - 1, TileID.Saplings, mute: true, forced: true);
            bool grown = WorldGen.GrowTree(baseX + offset, groundY);
            Mod.Logger.Info($"{Prefix} tree at {offset} grown={grown}");
        }
        FrameArea(baseX - 44, groundY - 30, baseX + 44, groundY + 2);
        int tombs = 0;
        for (int x = baseX - 44; x <= baseX + 44; x++)
        {
            for (int y = groundY - 6; y <= groundY; y++)
            {
                if (Main.tile[x, y].HasTile && Main.tile[x, y].TileType == TileID.Tombstones)
                    tombs++;
            }
        }
        Mod.Logger.Info($"{Prefix} tombstone tiles={tombs}");
    }

    /// <summary>Warm light pools around the cottage and the lamp posts so the dusk scene stays readable.</summary>
    private void WarmLights()
    {
        foreach (int offset in new[] { -12, -6, -1, 3, 7, 17, 27 })
            Lighting.AddLight(new Vector2((baseX + offset) * 16f, (groundY - 3) * 16f), 1.0f, 0.78f, 0.45f);
        for (int x = baseX - 40; x <= baseX + 40; x += 3)
            Lighting.AddLight(x, groundY - 8, 0.30f, 0.30f, 0.45f);
    }

    /// <summary>Low pale smoke along the grass, as the fog that settles over a graveyard at dusk.</summary>
    private void DriftFog()
    {
        for (int i = 0; i < 3; i++)
        {
            float x = (baseX + Main.rand.NextFloat(-18f, 30f)) * 16f;
            float y = (groundY - Main.rand.NextFloat(0.2f, 3f)) * 16f;
            Dust fog = Dust.NewDustPerfect(new Vector2(x, y), DustID.Smoke, new Vector2(Main.rand.NextFloat(0.1f, 0.4f), 0f), 190, new Color(215, 220, 235), Main.rand.NextFloat(2f, 3f));
            fog.noGravity = true;
        }
    }

    private void PlacePlants()
    {
        int[] xs = { baseX - 2, baseX - 1, baseX + 1, baseX + 2, baseX + 4, baseX + 20 };
        int[] styles = { 1, 2, 6, 21, 24, 28 };
        for (int i = 0; i < xs.Length; i++)
        {
            Tile ground = Main.tile[xs[i], groundY];
            if (!ground.HasTile || ground.TileType != TileID.Grass)
                continue;
            WorldGen.PlaceTile(xs[i], groundY - 1, TileID.Plants, mute: true, forced: true, style: styles[i]);
        }
    }

    private void SpawnNpcs()
    {
        for (int i = 0; i < Main.npc.Length; i++)
            Main.npc[i].active = false;
        int gravekeeperType = ModLoader.GetMod("GravekeeperNPC").Find<ModNPC>("Gravekeeper").Type;
        int gx = baseX + (leadMode ? -1 : 8);
        NPC gravekeeper = NPC.NewNPCDirect(
            new EntitySource_Misc("GravekeeperNPCCapture"),
            new Vector2(gx * 16f, (groundY - 3) * 16f),
            gravekeeperType);
        gravekeeperIndex = gravekeeper.whoAmI;
        gravekeeper.townNPC = true;
        gravekeeper.homeless = true;
        gravekeeper.velocity = Vector2.Zero;
        gravekeeper.position = new Vector2(gx * 16f + 8f - gravekeeper.width / 2f, groundY * 16f - gravekeeper.height);
        gravekeeper.direction = -1;
        gravekeeperSpot = gravekeeper.position;
        gravekeeper.netUpdate = true;

        int guideX = baseX - 7;
        NPC guide = NPC.NewNPCDirect(
            new EntitySource_Misc("GravekeeperNPCCapture"),
            new Vector2(guideX * 16f, (groundY - 3) * 16f),
            NPCID.Guide);
        guideIndex = guide.whoAmI;
        guide.townNPC = true;
        guide.homeless = true;
        guide.velocity = Vector2.Zero;
        guide.position = new Vector2(guideX * 16f + 8f - guide.width / 2f, groundY * 16f - guide.height);
        guide.direction = 1;
        guideSpot = guide.position;
        guide.netUpdate = true;
    }

    private void DressPlayer(Player player)
    {
        foreach (Item item in player.inventory)
            item.SetDefaults(ItemID.None);
        foreach (Item item in player.armor)
            item.SetDefaults(ItemID.None);
        for (int i = 0; i < player.buffType.Length; i++)
        {
            player.buffType[i] = 0;
            player.buffTime[i] = 0;
        }
        player.statLifeMax = 400;
        player.statLife = 400;
        player.statManaMax = 200;
        player.statMana = 200;
        player.armor[0].SetDefaults(ItemID.GoldHelmet);
        player.armor[1].SetDefaults(ItemID.GoldChainmail);
        player.armor[2].SetDefaults(ItemID.GoldGreaves);
        player.inventory[0].SetDefaults(ItemID.GoldBroadsword);
        player.inventory[1].SetDefaults(ItemID.GoldPickaxe);
        player.inventory[2].SetDefaults(ItemID.GoldAxe);
        player.inventory[3].SetDefaults(ItemID.WoodenBow);
        player.inventory[4].SetDefaults(ItemID.Torch);
        player.inventory[4].stack = 99;
        player.inventory[5].SetDefaults(ItemID.HealingPotion);
        player.inventory[5].stack = 15;
        player.inventory[6].SetDefaults(ItemID.Rope);
        player.inventory[6].stack = 99;
        player.inventory[50].SetDefaults(ItemID.GoldCoin);
        player.inventory[50].stack = 12;
        player.inventory[51].SetDefaults(ItemID.SilverCoin);
        player.inventory[51].stack = 99;
        player.inventory[52].SetDefaults(ItemID.CopperCoin);
        player.inventory[52].stack = 99;
        player.inventory[54].SetDefaults(ItemID.WoodenArrow);
        player.inventory[54].stack = 180;
        player.selectedItem = 0;
        player.position = new Vector2((baseX + (leadMode ? 3 : 5)) * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
        playerSpot = player.position;
        player.velocity = Vector2.Zero;
        player.fallStart = (int)(player.position.Y / 16f);
        player.fallStart2 = player.fallStart;
        player.direction = 1;
        player.itemAnimation = 0;
        player.itemTime = 0;
        player.SetTalkNPC(-1);
        Main.playerInventory = false;
    }

    private void SeedFullBestiary()
    {
        for (int type = 1; type < NPCLoader.NPCCount; type++)
        {
            if (!ContentSamples.NpcsByNetId.ContainsKey(type))
                continue;
            SetKills(type, 0);
        }
        short[] enemies =
        {
            NPCID.BlueSlime, NPCID.DemonEye, NPCID.Zombie, NPCID.EaterofSouls, NPCID.Skeleton,
            NPCID.Hornet, NPCID.ManEater, NPCID.UndeadMiner, NPCID.Harpy, NPCID.CaveBat,
            NPCID.Vulture, NPCID.JungleBat, NPCID.Snatcher, NPCID.BlueJellyfish, NPCID.Shark,
            NPCID.Crab, NPCID.Antlion, NPCID.GoblinScout, NPCID.GoblinPeon, NPCID.GoblinThief,
            NPCID.GoblinWarrior, NPCID.GoblinSorcerer, NPCID.GoblinArcher, NPCID.Slimer,
            NPCID.IceSlime, NPCID.Crimera, NPCID.FaceMonster, NPCID.SpikedIceSlime, NPCID.Nymph,
            NPCID.MotherSlime, NPCID.GiantWormHead,
        };
        for (int i = 0; i < enemies.Length; i++)
        {
            int kills = 15 + i * 3;
            if (enemies[i] == NPCID.BlueSlime)
                kills = 140;
            else if (enemies[i] == NPCID.Zombie)
                kills = 85;
            else if (enemies[i] == NPCID.DemonEye)
                kills = 70;
            else if (enemies[i] == NPCID.CaveBat)
                kills = 55;
            SetKills(enemies[i], kills);
        }
    }

    // Only bosses have kills, so with boss loot on the shop holds nothing but boss drops.
    private void SeedBossBestiary()
    {
        for (int type = 1; type < NPCLoader.NPCCount; type++)
        {
            if (ContentSamples.NpcsByNetId.ContainsKey(type))
                SetKills(type, 0);
        }
        short[] bosses = { NPCID.KingSlime, NPCID.EyeofCthulhu, NPCID.EaterofWorldsHead, NPCID.BrainofCthulhu, NPCID.QueenBee, NPCID.SkeletronHead, NPCID.WallofFlesh };
        foreach (short boss in bosses)
            SetKills(boss, 1);
    }

    private void SeedProgressBestiary()
    {
        for (int type = 1; type < NPCLoader.NPCCount; type++)
        {
            if (!ContentSamples.NpcsByNetId.TryGetValue(type, out NPC _))
                continue;
            SetKills(type, 0);
        }
        SetKills(NPCID.DemonEye, 7);
    }

    private static void SetKills(int npcType, int kills)
    {
        if (!ContentSamples.NpcsByNetId.TryGetValue(npcType, out NPC sample))
            return;
        string credit = sample.GetBestiaryCreditId();
        if (!string.IsNullOrEmpty(credit))
            Main.BestiaryTracker.Kills.SetKillCountDirectly(credit, kills);
    }

    private static void SetConfig(string option, object value)
    {
        ModConfig config = ModLoader.GetMod("GravekeeperNPC").GetConfig("GravekeeperConfig");
        PropertyInfo property = config.GetType().GetProperty(option);
        if (property == null)
            return;
        property.SetValue(config, value is string name ? Enum.Parse(property.PropertyType, name) : value);
    }

    private int FindGroundY(int x)
    {
        int start = Math.Clamp(Main.spawnTileY - 10, 40, Main.maxTilesY - 80);
        for (int y = start; y < Main.maxTilesY - 40; y++)
        {
            Tile tile = Main.tile[x, y];
            if (!tile.HasTile)
                continue;
            if (tile.TileType == TileID.Grass || tile.TileType == TileID.Dirt || tile.TileType == TileID.Stone
                || tile.TileType == TileID.Sand || tile.TileType == TileID.SnowBlock)
                return y;
        }
        return Math.Clamp(Main.spawnTileY, 80, Main.maxTilesY - 80);
    }

    private static void SetTile(int x, int y, ushort type)
    {
        Tile tile = Main.tile[x, y];
        tile.HasTile = true;
        tile.TileType = type;
        tile.TileFrameX = 0;
        tile.TileFrameY = 0;
        tile.Slope = 0;
        tile.IsHalfBlock = false;
        tile.LiquidAmount = 0;
    }

    private static void ClearTile(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        tile.HasTile = false;
        tile.TileType = TileID.Dirt;
        tile.TileFrameX = 0;
        tile.TileFrameY = 0;
    }

    private static void SetWall(int x, int y, ushort wall)
    {
        Tile tile = Main.tile[x, y];
        tile.WallType = wall;
        tile.WallFrameX = 0;
        tile.WallFrameY = 0;
    }

    private static void FrameArea(int left, int top, int right, int bottom)
    {
        for (int x = left; x <= right; x++)
        {
            for (int y = top; y <= bottom; y++)
            {
                WorldGen.SquareTileFrame(x, y, resetFrame: true);
                WorldGen.SquareWallFrame(x, y, resetFrame: true);
            }
        }
    }

    private bool Place(int x, int y, int type, int style)
    {
        bool ok = WorldGen.PlaceObject(x, y, type, true, style);
        if (!ok)
            Mod.Logger.Info($"{Prefix} place failed type={type} at {x},{y} style={style}");
        return ok;
    }

    private bool PlaceFurniture(int x, int type, int style)
    {
        for (int y = groundY - 1; y >= groundY - 5; y--)
        {
            if (WorldGen.PlaceObject(x, y, type, true, style))
                return true;
        }
        Mod.Logger.Info($"{Prefix} furniture failed type={type} at x={x}");
        return false;
    }

    private static void SetMouse(int x, int y)
    {
        Main.mouseX = x;
        Main.mouseY = y;
        PlayerInput.MouseX = x;
        PlayerInput.MouseY = y;
    }

    private static void SaveScreenshot(string path)
    {
        GraphicsDevice graphics = Main.instance.GraphicsDevice;
        int width = graphics.PresentationParameters.BackBufferWidth;
        int height = graphics.PresentationParameters.BackBufferHeight;
        Color[] data = new Color[width * height];
        graphics.GetBackBufferData(data);
        using Texture2D texture = new(graphics, width, height);
        texture.SetData(data);
        using FileStream stream = File.Create(path);
        texture.SaveAsPng(stream, width, height);
    }

    private void Fail(string message)
    {
        Mod.Logger.Error($"{Prefix} FAIL {message}");
        done = true;
        Main.instance.Exit();
    }
}
