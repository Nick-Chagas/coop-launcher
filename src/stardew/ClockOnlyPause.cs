using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace CoopValley;

internal sealed class ClockOnlyPause
{
    private const string MessageType = "clock-state";
    private const int PausedInterval = -100;
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly IManifest manifest;
    private readonly PerScreen<int> lastRequest = new(() => -1);
    private readonly Dictionary<long, int> requests = new();
    private readonly Dictionary<long, long> lastSeen = new();
    private int savedInterval = -1;
    private bool clockStopped;
    private bool saving;
    private long ticks;

    public ClockOnlyPause(IModHelper helper, IMonitor monitor, IManifest manifest)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.manifest = manifest;
        helper.Events.GameLoop.SaveLoaded += (_, _) => Reset();
        helper.Events.GameLoop.DayStarted += (_, _) => Reset();
        helper.Events.GameLoop.Saving += (_, _) => { saving = true; ReleaseClock(); };
        helper.Events.GameLoop.Saved += (_, _) => saving = false;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => Reset();
        helper.Events.GameLoop.UpdateTicking += OnUpdateTicking;
        helper.Events.Multiplayer.ModMessageReceived += OnMessage;
        helper.Events.Multiplayer.PeerDisconnected += (_, e) =>
        {
            requests.Remove(e.Peer.PlayerID);
            lastSeen.Remove(e.Peer.PlayerID);
        };
    }

    private void OnUpdateTicking(object? sender, UpdateTickingEventArgs e)
    {
        if (!Context.IsWorldReady || !Game1.IsMultiplayer || saving) return;
        try
        {
            ticks++;
            bool menuPause = Game1.activeClickableMenu is GameMenu;
            bool actionPause = !menuPause &&
                (Game1.eventUp || Game1.activeClickableMenu != null || Game1.currentMinigame != null ||
                 ((!Context.IsPlayerFree || !Context.CanPlayerMove) && !Game1.player.UsingTool));
            int state = actionPause ? 2 : menuPause ? 1 : 0;
            long id = Game1.player.UniqueMultiplayerID;
            if (Game1.IsMasterGame)
            {
                requests[id] = state;
                lastSeen[id] = ticks;
            }
            else if (state != lastRequest.Value || ticks % 120 == 0)
            {
                helper.Multiplayer.SendMessage(state, MessageType,
                    new[] { manifest.UniqueID }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
                lastRequest.Value = state;
            }

            if (!Game1.IsMasterGame) return;
            foreach (long peer in lastSeen.Where(pair => ticks - pair.Value > 300)
                         .Select(pair => pair.Key).ToArray())
            {
                lastSeen.Remove(peer);
                requests.Remove(peer);
            }
            bool anyAction = requests.Values.Any(value => value == 2);
            bool allMenus = Game1.getOnlineFarmers().Any() && Game1.getOnlineFarmers().All(farmer =>
                requests.TryGetValue(farmer.UniqueMultiplayerID, out int value) && value == 1);
            if (anyAction || allMenus) StopClock();
            else ReleaseClock();
        }
        catch (Exception ex)
        {
            ReleaseClock();
            monitor.LogOnce("Falha na pausa do relógio; tempo liberado para evitar travamento: " + ex, LogLevel.Error);
        }
    }

    private void OnMessage(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!Context.IsWorldReady || !Game1.IsMasterGame || e.FromModID != manifest.UniqueID ||
            e.Type != MessageType) return;
        requests[e.FromPlayerID] = e.ReadAs<int>();
        lastSeen[e.FromPlayerID] = ticks;
    }

    private void StopClock()
    {
        if (!clockStopped)
        {
            savedInterval = Math.Max(0, Game1.gameTimeInterval);
            clockStopped = true;
        }
        Game1.gameTimeInterval = PausedInterval;
    }

    private void ReleaseClock()
    {
        if (!clockStopped) return;
        if (Game1.gameTimeInterval == PausedInterval)
            Game1.gameTimeInterval = Math.Max(0, savedInterval);
        savedInterval = -1;
        clockStopped = false;
    }

    private void Reset()
    {
        ReleaseClock();
        requests.Clear();
        lastSeen.Clear();
        lastRequest.Value = -1;
        saving = false;
    }
}
