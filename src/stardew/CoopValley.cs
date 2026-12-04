using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Runtime.CompilerServices;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Characters;
using StardewValley.Menus;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace CoopValley;

public sealed class CoopValleyMod : Mod
{
    private const string BoardMessage = "board";
    private const string BoardAcceptedMessage = "board-accepted";
    private const string LeaveMessage = "leave";
    private static CoopValleyMod? instance;
    private static readonly ConditionalWeakTable<ExitPage, ClickableComponent> restartButtons = new();
    private readonly PerScreen<RideState> ride = new(() => new RideState());
    private readonly Dictionary<long, long> passengers = new();
    private ModConfig config = null!;
    private ClockOnlyPause clockPause = null!;

    public override void Entry(IModHelper helper)
    {
        instance = this;
        config = helper.ReadConfig<ModConfig>();
        var harmony = new Harmony(ModManifest.UniqueID);
        clockPause = new ClockOnlyPause(helper, Monitor, ModManifest, harmony);
        CompactInfoMenu.Register(helper, Monitor, harmony);
        harmony.Patch(AccessTools.Method(typeof(CarpenterMenu), "resetBounds"),
            postfix: new HarmonyMethod(typeof(CoopValleyMod), nameof(AfterCarpenterBounds)));
        harmony.Patch(AccessTools.Method(typeof(CarpenterMenu), "hasPermissionsToDemolish"),
            postfix: new HarmonyMethod(typeof(CoopValleyMod), nameof(AfterDemolishPermission)));
        harmony.Patch(AccessTools.Method(typeof(CarpenterMenu), "HasPermissionsToPaint"),
            postfix: new HarmonyMethod(typeof(CoopValleyMod), nameof(AfterPaintPermission)));
        harmony.Patch(AccessTools.Constructor(typeof(ExitPage), new[] { typeof(int), typeof(int), typeof(int), typeof(int) }),
            postfix: new HarmonyMethod(typeof(CoopValleyMod), nameof(AfterExitPageCreated)));
        harmony.Patch(AccessTools.Method(typeof(ExitPage), nameof(ExitPage.draw), new[] { typeof(SpriteBatch) }),
            postfix: new HarmonyMethod(typeof(CoopValleyMod), nameof(AfterExitPageDraw)));
        harmony.Patch(AccessTools.Method(typeof(ExitPage), nameof(ExitPage.receiveLeftClick), new[] { typeof(int), typeof(int), typeof(bool) }),
            prefix: new HarmonyMethod(typeof(CoopValleyMod), nameof(BeforeExitPageClick)));

        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        helper.Events.GameLoop.DayStarted += OnDayStarted;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.Player.Warped += OnWarped;
        helper.Events.Multiplayer.ModMessageReceived += OnModMessageReceived;
        helper.Events.Multiplayer.PeerDisconnected += OnPeerDisconnected;
    }

    private static void AfterCarpenterBounds(CarpenterMenu __instance)
    {
        if (instance?.config.BuildingAccessForEveryone != true || !Context.IsWorldReady ||
            __instance.readOnly || __instance.Builder != Game1.builder_robin) return;
        if (__instance.demolishButton != null)
        {
            __instance.demolishButton.visible = true;
            __instance.cancelButton.leftNeighborID = __instance.demolishButton.myID;
            __instance.okButton.rightNeighborID = __instance.demolishButton.myID;
        }
        if (__instance.moveButton != null) __instance.moveButton.visible = true;
        if (__instance.paintButton != null)
            __instance.paintButton.visible = __instance.TargetLocation.buildings.Any(b =>
                (b.CanBePainted() || b.CanBeReskinned(ignoreSeparateConstructionEntries: true)) &&
                __instance.HasPermissionsToPaint(b));
    }

    private static void AfterDemolishPermission(CarpenterMenu __instance, Building b, ref bool __result)
    {
        if (instance?.config.BuildingAccessForEveryone == true && Context.IsWorldReady &&
            b != null && !b.isCabin && __instance.CanDemolishThis(b)) __result = true;
    }

    private static void AfterPaintPermission(Building b, ref bool __result)
    {
        if (instance?.config.BuildingAccessForEveryone == true && Context.IsWorldReady && b != null)
            __result = true;
    }

    private static void AfterExitPageCreated(ExitPage __instance)
    {
        if (!Context.IsWorldReady || !Game1.IsMasterGame || instance == null) return;
        const string label = "Reiniciar dia";
        int width = (int)Game1.dialogueFont.MeasureString(label).X + 64;
        var button = new ClickableComponent(
            new Rectangle(__instance.xPositionOnScreen + (__instance.width - width) / 2,
                __instance.yPositionOnScreen + 100, width, 88), "", label)
        {
            myID = 537,
            upNeighborID = 12349,
            downNeighborID = 535
        };
        __instance.exitToTitle.upNeighborID = 537;
        __instance.allClickableComponents ??= new List<ClickableComponent>();
        __instance.allClickableComponents.Add(button);
        restartButtons.Add(__instance, button);
    }

    private static void AfterExitPageDraw(ExitPage __instance, SpriteBatch b)
    {
        if (!restartButtons.TryGetValue(__instance, out ClickableComponent? button)) return;
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9),
            button.bounds.X, button.bounds.Y, button.bounds.Width, button.bounds.Height, Color.White, 4f);
        Utility.drawTextWithShadow(b, button.label, Game1.dialogueFont,
            new Vector2(button.bounds.Center.X, button.bounds.Center.Y + 4) -
            Game1.dialogueFont.MeasureString(button.label) / 2f,
            Game1.textColor, 1f, -1f, -1, -1, 0f);
    }

    private static bool BeforeExitPageClick(ExitPage __instance, int x, int y)
    {
        if (!restartButtons.TryGetValue(__instance, out ClickableComponent? button) ||
            !button.containsPoint(x, y)) return true;
        if (!Context.IsWorldReady || !Game1.IsMasterGame) return false;
        Game1.playSound("smallSelect");
        Game1.currentLocation.createQuestionDialogue(
            "Reiniciar este dia? O progresso desde a última noite será perdido. Os outros jogadores precisarão entrar novamente.",
            Game1.currentLocation.createYesNoResponses(),
            (_, answer) =>
            {
                if (answer != "Yes") return;
                string slot = Game1.player.slotName;
                Game1.ExitToTitle(() =>
                {
                    Game1.multiplayerMode = 2;
                    SaveGame.Load(slot);
                    Game1.exitActiveMenu();
                });
            });
        return false;
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        passengers.Clear();
        ride.Value = new RideState();
        EnableBuildingPermission();
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        passengers.Clear();
        ride.Value = new RideState();
        EnableBuildingPermission();
    }

    private void EnableBuildingPermission()
    {
        if (config.BuildingAccessForEveryone && Context.IsWorldReady && Game1.IsMasterGame)
        {
            Game1.player.team.farmhandsCanMoveBuildings.Value = FarmerTeam.RemoteBuildingPermissions.On;
            Monitor.Log("Todos os jogadores podem mover construções na Robin.", LogLevel.Info);
        }
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null) return;
        if (config.AutoSelectTool && e.Button.IsUseToolButton())
        {
            Vector2 target = Game1.player.GetToolLocation() / 64f;
            SelectToolForTarget(new Vector2((int)target.X, (int)target.Y));
        }
        if (!config.HorsePassenger) return;
        RideState state = ride.Value;
        if (!e.Button.IsActionButton()) return;
        if (state.RiderId != 0)
        {
            Helper.Input.Suppress(e.Button);
            LeaveHorse();
            return;
        }
        if (Game1.player.mount != null || Game1.player.currentLocation == null) return;
        Farmer? rider = Game1.getOnlineFarmers()
            .Where(f => f.UniqueMultiplayerID != Game1.player.UniqueMultiplayerID && f.mount is Horse &&
                f.currentLocation?.NameOrUniqueName == Game1.player.currentLocation.NameOrUniqueName)
            .OrderBy(f => Vector2.DistanceSquared(f.Position, Game1.player.Position))
            .FirstOrDefault();
        if (rider == null || Vector2.DistanceSquared(rider.Position, Game1.player.Position) > 110f * 110f)
            return;
        Helper.Input.Suppress(e.Button);
        if (Game1.IsMasterGame)
            TryBoard(Game1.player.UniqueMultiplayerID, rider.UniqueMultiplayerID);
        else
            Helper.Multiplayer.SendMessage(new BoardRequest { RiderId = rider.UniqueMultiplayerID },
                BoardMessage, new[] { ModManifest.UniqueID }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
    }

    private static void SelectToolForTarget(Vector2 tile)
    {
        GameLocation location = Game1.player.currentLocation;
        if (location == null || Vector2.DistanceSquared(Game1.player.Tile, tile) > 9f) return;

        Type? toolType = null;
        if (location.objects.TryGetValue(tile, out StardewValley.Object? obj))
        {
            if (obj.IsBreakableStone()) toolType = typeof(Pickaxe);
            else if (obj.IsTwig()) toolType = typeof(Axe);
        }
        else if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature))
        {
            if (feature is Tree or FruitTree) toolType = typeof(Axe);
        }
        if (toolType == null)
        {
            foreach (ResourceClump clump in location.resourceClumps)
            {
                if (!clump.getBoundingBox().Contains((tile * 64f + new Vector2(32f, 32f)).ToPoint())) continue;
                toolType = clump.parentSheetIndex.Value switch
                {
                    600 or 602 => typeof(Axe),
                    148 or 622 or 672 or 752 or 754 or 756 or 758 => typeof(Pickaxe),
                    _ => null
                };
                break;
            }
        }
        if (toolType == null) return;
        for (int i = 0; i < Math.Min(12, Game1.player.Items.Count); i++)
        {
            if (Game1.player.Items[i]?.GetType() != toolType) continue;
            if (Game1.player.CurrentToolIndex != i) Game1.player.CurrentToolIndex = i;
            break;
        }
    }

    private void TryBoard(long passengerId, long riderId)
    {
        Farmer? passenger = Game1.getOnlineFarmers().FirstOrDefault(f => f.UniqueMultiplayerID == passengerId);
        Farmer? rider = Game1.getOnlineFarmers().FirstOrDefault(f => f.UniqueMultiplayerID == riderId);
        if (passenger == null || rider?.mount is not Horse || passenger.mount != null ||
            passenger.currentLocation?.NameOrUniqueName != rider.currentLocation?.NameOrUniqueName ||
            Vector2.DistanceSquared(passenger.Position, rider.Position) > 110f * 110f ||
            passengers.ContainsKey(passengerId) || passengers.ContainsValue(riderId)) return;

        passengers[passengerId] = riderId;
        if (passengerId == Game1.player.UniqueMultiplayerID)
            StartRide(riderId);
        else
            Helper.Multiplayer.SendMessage(new BoardAccepted { RiderId = riderId },
                BoardAcceptedMessage, new[] { ModManifest.UniqueID }, new[] { passengerId });
    }

    private void StartRide(long riderId)
    {
        ride.Value.RiderId = riderId;
        ride.Value.Warping = false;
        Game1.playSound("dwop");
        Game1.addHUDMessage(new HUDMessage("Carona no cavalo: aperte interagir para descer.", 2));
    }

    private void LeaveHorse()
    {
        RideState state = ride.Value;
        if (state.RiderId == 0) return;
        long id = Game1.player.UniqueMultiplayerID;
        state.RiderId = 0;
        state.Warping = false;
        Game1.player.CanMove = true;
        Game1.player.Position += new Vector2(48f, 0f);
        if (Game1.IsMasterGame) passengers.Remove(id);
        else Helper.Multiplayer.SendMessage(id, LeaveMessage,
            new[] { ModManifest.UniqueID }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !config.HorsePassenger) return;
        RideState state = ride.Value;
        if (state.RiderId == 0 || state.Warping) return;
        Farmer? rider = Game1.getOnlineFarmers().FirstOrDefault(f => f.UniqueMultiplayerID == state.RiderId);
        if (rider?.mount is not Horse || rider.currentLocation == null)
        {
            LeaveHorse();
            return;
        }
        if (Game1.player.currentLocation?.NameOrUniqueName != rider.currentLocation.NameOrUniqueName)
        {
            state.Warping = true;
            Game1.warpFarmer(rider.currentLocation.NameOrUniqueName,
                (int)rider.Tile.X, (int)rider.Tile.Y, rider.FacingDirection);
            return;
        }
        Game1.player.Halt();
        Game1.player.CanMove = false;
        Game1.player.Position = rider.Position + new Vector2(-12f, -18f);
        Game1.player.faceDirection(rider.FacingDirection);
    }

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        if (e.IsLocalPlayer) ride.Value.Warping = false;
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != ModManifest.UniqueID || !Context.IsWorldReady) return;
        switch (e.Type)
        {
            case BoardMessage when Game1.IsMasterGame:
                TryBoard(e.FromPlayerID, e.ReadAs<BoardRequest>().RiderId);
                break;
            case BoardAcceptedMessage:
                StartRide(e.ReadAs<BoardAccepted>().RiderId);
                break;
            case LeaveMessage when Game1.IsMasterGame:
                passengers.Remove(e.FromPlayerID);
                break;
        }
    }

    private void OnPeerDisconnected(object? sender, PeerDisconnectedEventArgs e)
    {
        if (Game1.IsMasterGame)
        {
            passengers.Remove(e.Peer.PlayerID);
            foreach (long passenger in passengers.Where(p => p.Value == e.Peer.PlayerID)
                         .Select(p => p.Key).ToArray()) passengers.Remove(passenger);
        }
        if (ride.Value.RiderId == e.Peer.PlayerID && Context.IsWorldReady) LeaveHorse();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        passengers.Clear();
        ride.Value = new RideState();
    }

    private sealed class RideState
    {
        public long RiderId;
        public bool Warping;
    }

    private sealed class BoardRequest
    {
        public long RiderId { get; set; }
    }

    private sealed class BoardAccepted
    {
        public long RiderId { get; set; }
    }
}
