using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace CoopValley;

internal sealed class ClockOnlyPause
{
    private const string MessageType = "clock-state";
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly IManifest manifest;
    private readonly PerScreen<int> lastRequest = new(() => -1);
    private readonly Dictionary<long, int> requests = new();
    private readonly Dictionary<long, long> lastSeen = new();
    private bool stopForAction;
    private bool saving;
    private long ticks;

    public ClockOnlyPause(IModHelper helper, IMonitor monitor, IManifest manifest, Harmony harmony)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.manifest = manifest;
        harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.UpdateGameClock)),
            prefix: new HarmonyMethod(typeof(ClockOnlyPause), nameof(BeforeUpdateGameClock)));
        Active = this;
        helper.Events.GameLoop.SaveLoaded += (_, _) => Reset();
        helper.Events.GameLoop.DayStarted += (_, _) => Reset();
        helper.Events.GameLoop.Saving += (_, _) => { saving = true; stopForAction = false; };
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

    private static ClockOnlyPause? Active;

    private static bool BeforeUpdateGameClock()
    {
        return Active?.stopForAction != true || !Game1.IsMasterGame;
    }

    private void OnUpdateTicking(object? sender, UpdateTickingEventArgs e)
    {
        if (!Context.IsWorldReady || !Game1.IsMultiplayer || saving)
        {
            stopForAction = false;
            return;
        }
        try
        {
            ticks++;
            // The game handles the usual pause when everyone opens a menu.
            // Shops and inventory keep the normal clock until that happens.
            bool action = Game1.eventUp || Game1.player.isEating || Game1.fadeToBlack ||
                Game1.locationRequest != null;
            int state = action ? 1 : 0;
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
            stopForAction = requests.Values.Any(value => value == 1);
        }
        catch (Exception ex)
        {
            stopForAction = false;
            monitor.LogOnce("Falha ao pausar o relógio: " + ex, LogLevel.Error);
        }
    }

    private void OnMessage(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!Context.IsWorldReady || !Game1.IsMasterGame || e.FromModID != manifest.UniqueID ||
            e.Type != MessageType) return;
        requests[e.FromPlayerID] = e.ReadAs<int>();
        lastSeen[e.FromPlayerID] = ticks;
    }

    private void Reset()
    {
        stopForAction = false;
        requests.Clear();
        lastSeen.Clear();
        lastRequest.Value = -1;
        saving = false;
    }
}
