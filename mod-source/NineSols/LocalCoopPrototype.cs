using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using InControl;
using RCGMaker.Core;
using UnityEngine;

[BepInPlugin("cooplauncher.ninesols.localcoop.prototype", "Nine Sols Local Coop Prototype", "0.1.4")]
public sealed class LocalCoopPrototype : BaseUnityPlugin
{
    private static LocalCoopPrototype instance;
    private static bool creatingRuntimeHost;
    private static bool runtimeWatchRegistered;
    private static bool applicationQuitting;
    private static float readySince = -1f;
    private static float retryAfter;
    private static int runtimeAttempts;
    private bool ownsRuntime;
    private static Player secondPlayer;
    private static PlayerInputBinder secondInput;
    private static bool ownsSecondInput;
    private static PlayerStatScriptableObject secondStats;
    private static ScriptableDataFloat secondChiValue;
    private static ScriptableDataFloat secondAmmoValue;
    private static bool spawningSecond;
    private static PlayerMainAbilityCollection secondAbilities;
    private static Player actingSecond;
    private static readonly Dictionary<JadeData, JadeData> secondJades = new Dictionary<JadeData, JadeData>();
    private static readonly Dictionary<StatData, StatData> secondJadeStats = new Dictionary<StatData, StatData>();
    private static readonly Dictionary<StatData, int> secondJadeStatReferences = new Dictionary<StatData, int>();
    private static readonly Dictionary<StatData, List<StatModifier>> sharedProgressModifiers = new Dictionary<StatData, List<StatModifier>>();
    private static readonly List<JadeData> secondJadeOrder = new List<JadeData>();
    private Harmony harmony;
    private bool firstDown;
    private bool secondDown;
    private bool gameOverTriggered;
    private float reviveProgress;
    private float survivorHealthAtLastTick;
    private float initialFocusSyncAt = -1f;
    private float menuHintUntil;
    private LockedDoor[] sceneDoors;
    private float nextDoorScan;
    private bool secondStoryInputLocked;
    private GUIStyle hudText;
    private GUIStyle hudSmall;
    private GUIStyle menuButton;
    private Texture2D menuButtonBackground;
    private Texture2D menuButtonHover;
#if DEBUG
    private bool hudInspected;
#endif
    private int secondMotionFrame = -1;
    private int secondMoveCalls;
    private int secondVerticalCalls;
    private int secondPositionSets;
    private GameObject nativeHealth;
    private GameObject nativeFocus;
    private GameObject secondHudRoot;
    private UIHealthBar secondHealthBar;
    private ParryChargeUI secondParryCharge;
    private bool hudSetupLogged;
    private UnityEngine.Object attachedCameraRig;
    private readonly Dictionary<Texture2D, Texture2D> redClothingAtlases = new Dictionary<Texture2D, Texture2D>();
    private readonly List<Texture2D> redClothingOrder = new List<Texture2D>();
    private MaterialPropertyBlock clothingProperties;
    private int primaryDeviceIndex;
    private bool controllerMenuOpen;
    private bool jadeMenuOpen;
    private int jadeMenuSelection;
    private string jadeMenuStatus;
    private ConfigEntry<string> secondJadeSave;
    private bool controllerMenuInitialized;
    private bool controllerInputLocked;
    private bool mainActionsPreviouslyEnabled;
    private bool secondActionsPreviouslyEnabled;
    private float controllerInputReleaseAt;
    private int controllerMenuInputFrame = -1;
    private int lastDeviceCount = -1;

    private void Awake()
    {
        if (!creatingRuntimeHost)
        {
            if (!runtimeWatchRegistered)
            {
                runtimeWatchRegistered = true;
                Application.onBeforeRender += StartRuntimeAfterGameCore;
            }
            return;
        }
        ownsRuntime = true;
        instance = this;
        Logger.LogInfo("Instância coop criada: id=" + GetInstanceID() + " objeto=" + gameObject.name
            + " cena=" + gameObject.scene.name);
        harmony = new Harmony("cooplauncher.ninesols.localcoop.prototype");
        harmony.Patch(AccessTools.PropertyGetter(typeof(Player), "playerInput"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RouteInput)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(Player), "mainAbilities"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RouteSecondAbilities)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(Player), "i"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RouteActingPlayer)));
        harmony.Patch(AccessTools.Method(typeof(BuffPlayer), "InstantiateToApplyOrExtendBuff"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RoutePotionBuffStats)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(CopyValueFromDamageDealer), "Value"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RouteProjectileReflect)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(LootSpawner), "SpawnRatio"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(TeamGoldBonus)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(DropTable), "ExpDrop"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(TeamExperienceBonus)));
        PatchSecondPlayerContext(typeof(PlayerCounterPrepareState), "AnimationEvent", new[] { typeof(PlayerAnimationEventTag) });
        PatchSecondPlayerContext(typeof(PlayerCounterAttackState), "OnStateUpdate", Type.EmptyTypes);
        PatchSecondPlayerContext(typeof(PlayerParryState), "AccurateParry", new[] { typeof(ParryResultData), typeof(ParryParam), typeof(DamageDealer) });
        PatchSecondPlayerContext(typeof(PotionContainer), "ConsumeAndGetHealAmount", Type.EmptyTypes);
        harmony.Patch(AccessTools.PropertyGetter(typeof(PlayerHealth), "player"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RouteHealthOwner)));
        harmony.Patch(AccessTools.Method(typeof(Player), "Awake"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(IsolateSecondStats)));
        harmony.Patch(AccessTools.Method(typeof(Player), "Update"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(BeforePlayerUpdate)));
        harmony.Patch(AccessTools.Method(typeof(Player), "GlobalInputCheck"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RouteSecondMenu)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(UIHealthBar), "_player"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RouteSecondHudPlayer)));
        harmony.Patch(AccessTools.Method(typeof(ParryChargeUI), "Start"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(BindSecondParryCharge)));
        harmony.Patch(AccessTools.Method(typeof(ParryChargeUI), "OnEnable"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RefreshSecondParryCharge)));
        harmony.Patch(AccessTools.Method(typeof(PlayerHealthTextViewer), "OnEnable"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RefreshSecondHealthText)));
        harmony.Patch(AccessTools.Method(typeof(ParryChargeTextView), "OnEnable"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RefreshSecondFocusText)));
        harmony.Patch(AccessTools.Method(typeof(MonsterBase), "SetTargetToPlayer"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(SelectEnemyTarget)));
        harmony.Patch(AccessTools.Method(typeof(MonsterBase), "Update"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(SelectEnemyTarget)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(MonsterBase), "player"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(RouteEnemyTarget)));
        harmony.Patch(AccessTools.Method(typeof(MonsterBase), "FacePlayer"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(FaceSelectedTarget)));
        harmony.Patch(AccessTools.Method(typeof(PlayerInputBinder), "SetDevice"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(KeepControllerAssignment)));
        harmony.Patch(AccessTools.Method(typeof(Player), "DeadCheck"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(InterceptPlayerDeath)));
        harmony.Patch(AccessTools.Method(typeof(Health), "Die"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(InterceptHealthDeath)));
        harmony.Patch(AccessTools.Method(typeof(Player), "RestoreEverything"),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(OnPlayerRestored)));
        harmony.Patch(AccessTools.Method(typeof(Player), "OnRebindAnimatorMove"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(TrackSecondMotion)));
        harmony.Patch(AccessTools.Method(typeof(Actor), "Move"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(TrackSecondMove)));
        harmony.Patch(AccessTools.Method(typeof(Actor), "MoveVExact"),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(TrackSecondVertical)));
        harmony.Patch(AccessTools.Method(typeof(PhysicsMover), "SetPhysicPosition", new[] { typeof(Vector2) }),
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(TrackSecondPosition)));
        Logger.LogInfo("Cooperativo local iniciado.");
    }

    private static void StartRuntimeAfterGameCore()
    {
        if (applicationQuitting || instance != null || runtimeAttempts >= 3
            || Time.realtimeSinceStartup < retryAfter) return;
        var player = Player.i;
        if (player == null || player.playerInput == null
            || player.playerInput.currentStateType != PlayerInputStateType.Action
            || !player.playerInput.IsGamePlayActionEnable)
        {
            readySince = -1f;
            return;
        }
        if (readySince < 0f) readySince = Time.realtimeSinceStartup;
        if (Time.realtimeSinceStartup - readySince < 2f) return;
        runtimeAttempts++;
        readySince = -1f;
        var root = new GameObject("NineSolsCoopRuntime");
        DontDestroyOnLoad(root);
        root.AddComponent<CoopLateStarter>();
    }

    internal static void AttachToReadyHost(GameObject root)
    {
        creatingRuntimeHost = true;
        try { root.AddComponent<LocalCoopPrototype>(); }
        finally { creatingRuntimeHost = false; }
    }

    private void Update()
    {
#if DEBUG
        if (Input.GetKeyDown(KeyCode.F11) && secondPlayer == null && Player.i != null)
            SpawnSecond(true);
#endif
        ProcessControllerMenuInput();
        if (InputManager.Devices.Count != lastDeviceCount)
        {
            lastDeviceCount = InputManager.Devices.Count;
            var names = new List<string>();
            foreach (var device in InputManager.Devices) names.Add(device.Name);
            Logger.LogInfo("Controles detectados=" + lastDeviceCount + " [" + String.Join(", ", names.ToArray()) + "]");
        }
        if (!controllerInputLocked && !controllerMenuOpen && !jadeMenuOpen && secondPlayer == null && Player.i != null
            && Player.i.playerInput.currentStateType == PlayerInputStateType.Action
            && InputManager.Devices.Count >= 2 && InputManager.Devices[SecondaryDeviceIndex].Action1.WasPressed)
            SpawnSecond(false);
        if (secondPlayer != null && initialFocusSyncAt > 0f && Time.unscaledTime >= initialFocusSyncAt)
        {
            initialFocusSyncAt = -1f;
            if (secondChiValue != null && Player.i != null)
                secondChiValue.CurrentValue = Player.i.chiContainer.Value;
        }
#if DEBUG
        if (secondPlayer != null && !hudInspected) InspectHud();
#endif
        if (secondPlayer != null) EnsureSecondHud();
        if (secondPlayer != null) EnsureSecondCameraFollow();
        if (secondPlayer != null) SyncSecondStoryInput();
        if (secondPlayer != null) SyncSharedProgression();
        if (secondPlayer != null) KeepSecondWithinSceneLocks();
        UpdateRevive();
    }

    private static void BeforePlayerUpdate(Player __instance)
    {
        if (instance != null && (__instance == Player.i || __instance == secondPlayer))
            instance.ProcessControllerMenuInput();
    }

    private static bool RouteSecondMenu(Player __instance)
    {
        return __instance != secondPlayer || secondInput == null
            || !secondInput.gameplayActions.Map.WasPressed;
    }

    private void ProcessControllerMenuInput()
    {
        if (controllerMenuInputFrame == Time.frameCount) return;
        controllerMenuInputFrame = Time.frameCount;
        if (Player.i != null && Player.i.playerInput.currentStateType == PlayerInputStateType.Action
            && Player.i.playerInput.IsGamePlayActionEnable
            && InputManager.Devices.Count >= 2 && !controllerMenuInitialized)
        {
            controllerMenuInitialized = true;
            SetControllerMenuOpen(true);
        }
        if (Input.GetKeyDown(KeyCode.F9) && Player.i != null)
            SetControllerMenuOpen(!controllerMenuOpen);
        if (InputManager.Devices.Count >= 2)
        {
            for (int i = 0; i < 2; i++)
            {
                var device = InputManager.Devices[i];
                if (device.LeftBumper.IsPressed && device.RightBumper.IsPressed && device.Action4.WasPressed)
                    SetControllerMenuOpen(!controllerMenuOpen);
                if (controllerMenuOpen && device.Action1.WasPressed)
                {
                    AssignPrimaryController(i);
                    SetControllerMenuOpen(false);
                    break;
                }
            }
            if (secondPlayer != null)
            {
                var partner = InputManager.Devices[SecondaryDeviceIndex];
                if (secondInput != null && secondInput.gameplayActions.Map.WasPressed)
                    SetJadeMenuOpen(!jadeMenuOpen);
                else if (jadeMenuOpen)
                {
                    if (partner.DPadUp.WasPressed) jadeMenuSelection--;
                    if (partner.DPadDown.WasPressed) jadeMenuSelection++;
                    if (partner.Action1.WasPressed) ToggleSelectedSecondJade();
                    if (partner.Action2.WasPressed) SetJadeMenuOpen(false);
                }
            }
        }
        ApplyControllerInputLock();
    }

    private void SetControllerMenuOpen(bool open)
    {
        if (controllerMenuOpen == open) return;
        if (open) jadeMenuOpen = false;
        controllerMenuOpen = open;
        if (!open) controllerInputReleaseAt = Time.unscaledTime + 0.2f;
        ApplyControllerInputLock();
    }

    private void SetJadeMenuOpen(bool open)
    {
        if (jadeMenuOpen == open) return;
        if (open) controllerMenuOpen = false;
        jadeMenuOpen = open;
        if (!open) controllerInputReleaseAt = Time.unscaledTime + 0.2f;
        ApplyControllerInputLock();
    }

    private void ApplyControllerInputLock()
    {
        if (Player.i == null || Player.i.playerInput == null) return;
        var mainActions = Player.i.playerInput.gameplayActions;
        var partnerActions = secondInput != null ? secondInput.gameplayActions : null;
        if (controllerMenuOpen || jadeMenuOpen)
        {
            if (!controllerInputLocked)
            {
                mainActionsPreviouslyEnabled = mainActions.Enabled;
                secondActionsPreviouslyEnabled = partnerActions != null && partnerActions.Enabled;
                controllerInputLocked = true;
            }
            mainActions.Enabled = false;
            if (partnerActions != null) partnerActions.Enabled = false;
            return;
        }
        if (!controllerInputLocked || Time.unscaledTime < controllerInputReleaseAt || !MenuButtonsReleased()) return;
        if (Player.i.playerInput.currentStateType == PlayerInputStateType.Action)
            mainActions.Enabled = mainActionsPreviouslyEnabled;
        if (partnerActions != null && secondInput.currentStateType == PlayerInputStateType.Action)
            partnerActions.Enabled = secondActionsPreviouslyEnabled;
        controllerInputLocked = false;
    }

    private static bool MenuButtonsReleased()
    {
        for (int i = 0; i < Mathf.Min(2, InputManager.Devices.Count); i++)
        {
            var device = InputManager.Devices[i];
            if (device.Action1.IsPressed || device.Action2.IsPressed || device.Action3.IsPressed
                || device.Action4.IsPressed || device.LeftBumper.IsPressed || device.RightBumper.IsPressed
                || device.LeftStick.Vector.sqrMagnitude > 0.04f) return false;
        }
        return true;
    }

    private void UpdateNativeHudVisibility()
    {
        var ui = SingletonBehaviour<UIManager>.Instance;
        bool show = secondPlayer != null && Player.i != null && ui != null
            && ui.PlayerUI != null && ui.PlayerUI.activeInHierarchy
            && nativeHealth != null && nativeHealth.activeInHierarchy
            && Player.i.playerInput.currentStateType == PlayerInputStateType.Action
            && Player.i.playerInput.IsGamePlayActionEnable;
        if (secondHudRoot != null) secondHudRoot.SetActive(show);
        if (!show) return;
        var originalBar = nativeHealth.GetComponentInChildren<UIHealthBar>(true);
        if (originalBar != null && secondHealthBar != null)
            secondHealthBar.gameObject.SetActive(originalBar.gameObject.activeSelf);
        if (nativeFocus != null && secondParryCharge != null)
            secondParryCharge.gameObject.SetActive(nativeFocus.activeSelf);
    }
    private void EnsureSecondHud()
    {
        if (secondHudRoot != null) return;
        var ui = SingletonBehaviour<UIManager>.Instance;
        if (ui == null || ui.PlayerUI == null) return;
        var leftTop = ui.PlayerUI.transform.Find("LeftTop");
        if (leftTop == null || leftTop.parent == null)
        {
            if (!hudSetupLogged)
            {
                hudSetupLogged = true;
                Logger.LogWarning("HUD: LeftTop não encontrado");
            }
            return;
        }
        var originalHealth = leftTop.Find("HealthBarBase");
        var originalFocus = leftTop.Find("ParryCharge");
        if (originalHealth == null || originalFocus == null)
        {
            if (!hudSetupLogged)
            {
                hudSetupLogged = true;
                Logger.LogWarning("HUD: health=" + (originalHealth != null) + " focus=" + (originalFocus != null));
            }
            return;
        }
        nativeHealth = originalHealth.gameObject;
        nativeFocus = originalFocus.gameObject;

        var root = new GameObject("Coop_Hud_2");
        var rootTransform = root.transform;
        rootTransform.SetParent(leftTop.parent, false);
        rootTransform.localPosition = new Vector3(-leftTop.localPosition.x, leftTop.localPosition.y,
            leftTop.localPosition.z);
        rootTransform.localRotation = leftTop.localRotation;
        rootTransform.localScale = new Vector3(-leftTop.localScale.x, leftTop.localScale.y, leftTop.localScale.z);
        secondHudRoot = root;

        var healthClone = Instantiate(originalHealth.gameObject, rootTransform);
        healthClone.name = "Coop_HealthBarBase_2";
        healthClone.transform.localPosition = originalHealth.localPosition;
        var healthScale = originalHealth.localScale;
        healthClone.transform.localScale = new Vector3(-healthScale.x, healthScale.y, healthScale.z);
        healthClone.SetActive(true);
        TintSecondHud(healthClone);
        secondHealthBar = healthClone.GetComponentInChildren<UIHealthBar>(true);
        var focusClone = Instantiate(originalFocus.gameObject, rootTransform);
        focusClone.name = "Coop_ParryCharge_2";
        focusClone.transform.localPosition = originalFocus.localPosition;
        var focusScale = originalFocus.localScale;
        focusClone.transform.localScale = new Vector3(-focusScale.x, focusScale.y, focusScale.z);
        focusClone.SetActive(true);
        TintSecondHud(focusClone);
        secondParryCharge = focusClone.GetComponentInChildren<ParryChargeUI>(true);
        Logger.LogInfo("HUD nativo duplicado: vida=" + (secondHealthBar != null)
            + " foco=" + (secondParryCharge != null));
    }

    private static void TintSecondHud(GameObject root)
    {
        foreach (var sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            var color = sprite.color;
            sprite.color = new Color(color.r, color.g * 0.86f, color.b * 0.86f, color.a);
        }
        foreach (var graphic in root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
        {
            var color = graphic.color;
            graphic.color = new Color(color.r, color.g * 0.86f, color.b * 0.86f, color.a);
        }
    }

    private static bool IsSecondHud(Transform transform)
    {
        for (int i = 0; i < 12 && transform != null; i++, transform = transform.parent)
            if (transform.name == "Coop_Hud_2") return true;
        return false;
    }

    private static void RouteSecondHudPlayer(UIHealthBar __instance, ref Player __result)
    {
        if (secondPlayer != null && IsSecondHud(__instance.transform)) __result = secondPlayer;
    }

    private static bool BindSecondParryCharge(ParryChargeUI __instance)
    {
        if (!IsSecondHud(__instance.transform)) return true;
        if (secondPlayer == null) return false;
        var setMax = AccessTools.Method(typeof(ParryChargeUI), "SetMax");
        var setCharge = AccessTools.Method(typeof(ParryChargeUI), "SetParryCharge");
        setMax.Invoke(__instance, null);
        setCharge.Invoke(__instance, new object[] { (int)secondPlayer.chiContainer.Value });
        secondPlayer.chiContainer.OnValueChanged.AddListener(value =>
        {
            if (__instance != null) setCharge.Invoke(__instance, new object[] { (int)value });
        });
        return false;
    }

    private static void RefreshSecondParryCharge(ParryChargeUI __instance)
    {
        if (secondPlayer == null || !IsSecondHud(__instance.transform)) return;
        AccessTools.Method(typeof(ParryChargeUI), "SetParryCharge")
            .Invoke(__instance, new object[] { (int)secondPlayer.chiContainer.Value });
    }

    private static void RefreshSecondHealthText(PlayerHealthTextViewer __instance)
    {
        if (secondPlayer == null || !IsSecondHud(__instance.transform)) return;
        SetNativeText(__instance, "resultText", (int)secondPlayer.health.currentValue + "/"
            + secondPlayer.health.maxHealth.Value);
    }

    private static void RefreshSecondFocusText(ParryChargeTextView __instance)
    {
        if (secondPlayer == null || !IsSecondHud(__instance.transform)) return;
        SetNativeText(__instance, "resultText", secondPlayer.chiContainer.Value + "/"
            + secondPlayer.chiContainer.MaxValue);
    }

    private static void SetNativeText(object component, string fieldName, string value)
    {
        var field = AccessTools.Field(component.GetType(), fieldName);
        var label = field != null ? field.GetValue(component) : null;
        if (label != null) AccessTools.Property(label.GetType(), "text")?.SetValue(label, value, null);
    }

    private void LateUpdate()
    {
        UpdateNativeHudVisibility();
        UpdateSecondClothing();
        if (secondPlayer != null && secondPlayer.gameObject.activeInHierarchy && secondMotionFrame != Time.frameCount
            && secondPlayer.CurrentStateType != PlayerStateType.Respawn && !secondPlayer.freeze)
            secondPlayer.OnRebindAnimatorMove(Vector3.zero);
    }

    private void UpdateSecondClothing()
    {
        if (secondPlayer == null || secondPlayer.PlayerSprite == null || secondPlayer.PlayerSprite.sprite == null)
            return;
        var renderer = secondPlayer.PlayerSprite;
        var source = renderer.sprite.texture;
        if (source == null) return;
        if (!redClothingAtlases.TryGetValue(source, out var recolored))
        {
            try
            {
                recolored = MakeRedClothingAtlas(source);
                redClothingAtlases.Add(source, recolored);
                redClothingOrder.Add(source);
                while (redClothingOrder.Count > 12)
                {
                    var oldSource = redClothingOrder[0];
                    redClothingOrder.RemoveAt(0);
                    if (redClothingAtlases.TryGetValue(oldSource, out var oldTexture) && oldTexture != null)
                        Destroy(oldTexture);
                    redClothingAtlases.Remove(oldSource);
                }
                Logger.LogInfo("Roupa vermelha criada para atlas " + source.name + " "
                    + source.width + "x" + source.height);
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Falha na troca de cor da roupa: " + ex.Message);
                redClothingAtlases.Add(source, null);
            }
        }
        if (recolored == null)
        {
            renderer.color = new Color(1f, 0.18f, 0.16f, 1f);
            return;
        }
        renderer.color = Color.white;
        if (clothingProperties == null) clothingProperties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(clothingProperties);
        clothingProperties.SetTexture("_MainTex", recolored);
        renderer.SetPropertyBlock(clothingProperties);
    }

    private static Texture2D MakeRedClothingAtlas(Texture2D source)
    {
        Color[] pixels;
        if (source.isReadable)
            pixels = source.GetPixels();
        else
        {
            var previous = RenderTexture.active;
            var temporary = RenderTexture.GetTemporary(source.width, source.height, 0,
                RenderTextureFormat.ARGB32);
            try
            {
                Graphics.Blit(source, temporary);
                RenderTexture.active = temporary;
                var readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                readable.Apply();
                pixels = readable.GetPixels();
                Destroy(readable);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temporary);
            }
        }
        for (int i = 0; i < pixels.Length; i++)
        {
            var color = pixels[i];
            if (color.a < 0.05f || color.r < 0.42f || color.g < 0.30f || color.b > 0.43f
                || color.r < color.b * 1.45f || color.g < color.b * 1.25f) continue;
            var light = Mathf.Max(color.r, color.g);
            pixels[i] = new Color(light, light * 0.10f, light * 0.16f, color.a);
        }
        var result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        result.name = "Coop_RedClothing_" + source.name;
        result.filterMode = source.filterMode;
        result.wrapMode = source.wrapMode;
        result.SetPixels(pixels);
        result.Apply();
        return result;
    }

    private static void TrackSecondMotion(Player __instance)
    {
        if (instance != null && __instance == secondPlayer)
            instance.secondMotionFrame = Time.frameCount;
    }

    private static void TrackSecondMove(Actor __instance)
    {
        if (instance != null && __instance == secondPlayer) instance.secondMoveCalls++;
    }

    private static void TrackSecondVertical(Actor __instance)
    {
        if (instance != null && __instance == secondPlayer) instance.secondVerticalCalls++;
    }

    private static void TrackSecondPosition(PhysicsMover __instance)
    {
        if (instance != null && __instance == secondPlayer) instance.secondPositionSets++;
    }

    private static string SafeFinalVelocity(Player player)
    {
        if (player == null || player.velocityModifierManager == null) return "none";
        try { return player.velocityModifierManager.CalVelocity(player.Velocity).ToString(); }
        catch (Exception ex) { return "error:" + ex.GetType().Name + ":" + ex.Message; }
    }

#if DEBUG
    private void InspectHud()
    {
        var ui = SingletonBehaviour<UIManager>.Instance;
        if (ui == null || ui.PlayerUI == null) return;
        hudInspected = true;
        Logger.LogInfo("HUD root=" + ui.PlayerUI.name + " active=" + ui.PlayerUI.activeInHierarchy
            + " p1chi=" + Player.i.chiContainer.Value + " p2chi=" + secondPlayer.chiContainer.Value
            + " sharedChiSO=" + (Player.i.chiContainer.CurrentValueSO == secondPlayer.chiContainer.CurrentValueSO));
        foreach (var component in ui.PlayerUI.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component is UIHealthBar || component is PlayerRollQuotaUI || component is AmmoUI
                || component is PlayerHealthTextViewer || component.GetType().Name.Contains("Chi"))
            {
                Logger.LogInfo("HUD component=" + component.GetType().Name + " path=" + HudPath(component.transform)
                    + " local=" + component.transform.localPosition);
            }
        }
        var leftTop = ui.PlayerUI.transform.Find("LeftTop");
        if (leftTop != null)
        {
            Logger.LogInfo("HUD LeftTop local=" + leftTop.localPosition + " scale=" + leftTop.localScale);
            foreach (var component in leftTop.GetComponentsInChildren<MonoBehaviour>(true))
                Logger.LogInfo("HUD left component=" + component.GetType().Name + " path=" + HudPath(component.transform));
        }
    }

    private static string HudPath(Transform transform)
    {
        string result = transform.name;
        for (int i = 0; i < 5 && transform.parent != null; i++)
        {
            transform = transform.parent;
            result = transform.name + "/" + result;
        }
        return result;
    }
#endif

    private void OnGUI()
    {
        if (Player.i == null || (Player.i.playerInput.currentStateType != PlayerInputStateType.Action
            && !controllerMenuOpen))
            return;
        if (hudText == null)
        {
            hudText = new GUIStyle(GUI.skin.label);
            hudText.fontSize = 16;
            hudText.fontStyle = FontStyle.Bold;
            hudText.normal.textColor = new Color(0.97f, 0.96f, 0.86f);
            hudSmall = new GUIStyle(hudText);
            hudSmall.fontSize = 12;
            hudSmall.fontStyle = FontStyle.Normal;
            menuButtonBackground = MakeSolidTexture(new Color(0.12f, 0.18f, 0.23f));
            menuButtonHover = MakeSolidTexture(new Color(0.34f, 0.28f, 0.16f));
            menuButton = new GUIStyle(GUI.skin.button);
            menuButton.fontSize = 14;
            menuButton.fontStyle = FontStyle.Bold;
            menuButton.normal.background = menuButtonBackground;
            menuButton.active.background = menuButtonHover;
            menuButton.normal.textColor = new Color(0.97f, 0.92f, 0.75f);
        }
        float scale = Mathf.Clamp(Screen.height / 1080f, 0.7f, 1.8f);
        var oldMatrix = GUI.matrix;
        var oldColor = GUI.color;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;
        if (controllerMenuOpen)
        {
            var menu = new Rect(width / 2f - 230f, 145f, 460f, 175f);
            DrawPanel(menu);
            GUI.Label(new Rect(menu.x + 22f, menu.y + 16f, 416f, 27f), "QUEM VAI SER O JOGADOR PRINCIPAL?", hudText);
            GUI.Label(new Rect(menu.x + 22f, menu.y + 51f, 416f, 40f),
                InputManager.Devices.Count < 2
                    ? "Conecte 2 controles e reinicie o jogo se não aparecerem. Detectados: " + InputManager.Devices.Count + "/2"
                    : "Aperte A no controle escolhido. O outro será o jogador 2.", hudSmall);
            for (int i = 0; i < Mathf.Min(2, InputManager.Devices.Count); i++)
            {
                var button = new Rect(menu.x + 22f + i * 209f, menu.y + 103f, 196f, 47f);
                if (GUI.Button(button, "CONTROLE " + (i + 1) + (i == primaryDeviceIndex ? "  •  PRINCIPAL" : ""), menuButton))
                {
                    if (InputManager.Devices.Count < 2) continue;
                    AssignPrimaryController(i);
                    SetControllerMenuOpen(false);
                }
            }
        }
        else if (secondPlayer != null && Time.unscaledTime < menuHintUntil)
            GUI.Label(new Rect(width / 2f - 235f, 65f, 470f, 25f),
                "Menu: LB + RB + Y ou F9  |  Jades P2: botão do mapa", hudSmall);
        if (secondPlayer == null)
        {
            if (InputManager.Devices.Count >= 2 && !controllerMenuOpen)
            {
                var join = new Rect(width / 2f - 175f, 23f, 350f, 36f);
                DrawPanel(join);
                GUI.Label(new Rect(join.x + 24f, join.y + 7f, 326f, 24f), "JOGADOR 2  •  APERTE A PARA ENTRAR", hudSmall);
            }
            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
            return;
        }
        if (secondHudRoot != null && secondHudRoot.activeInHierarchy)
        {
            GUI.Label(new Rect(22f, 10f, 145f, 22f), "JOGADOR 1", hudSmall);
            GUI.Label(new Rect(width - 166f, 10f, 145f, 22f), "JOGADOR 2", hudSmall);
        }
        if (firstDown || secondDown)
        {
            var panel = new Rect(width / 2f - 218f, Screen.height / scale - 155f, 436f, 82f);
            DrawPanel(panel);
            string playerLabel = firstDown ? "JOGADOR 1 CAÍDO" : "JOGADOR 2 CAÍDO";
            string rescueLabel = (firstDown ? secondPlayer : Player.i).potion.DrinkTimesLeft > 0
                ? "SEGURE HACK PERTO DELE  •  CUSTA 1 CACHIMBO"
                : "SEM CACHIMBO PARA REVIVER";
            GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, 300f, 27f), playerLabel, hudText);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 35f, 360f, 25f), rescueLabel, hudText);
            DrawBar(new Rect(panel.x + 14f, panel.y + 67f, 408f, 6f), reviveProgress / 2.5f,
                new Color(0.96f, 0.72f, 0.29f));
            var fallen = firstDown ? Player.i : secondPlayer;
            var camera = Camera.main;
            if (fallen != null && camera != null)
            {
                var screen = camera.WorldToScreenPoint(fallen.transform.position + new Vector3(0f, 48f, 0f));
                if (screen.z > 0f)
                {
                    float markerX = screen.x / scale - 35f;
                    float markerY = (Screen.height - screen.y) / scale;
                    GUI.Label(new Rect(markerX, markerY, 90f, 22f), "CAÍDO", hudSmall);
                }
            }
        }
        if (jadeMenuOpen) DrawSecondJadeMenu(width, Screen.height / scale);
        GUI.color = oldColor;
        GUI.matrix = oldMatrix;
    }

    private List<JadeData> AvailableSecondJades()
    {
        var available = new List<JadeData>();
        foreach (var jade in secondJadeOrder)
            if (jade != null && jade.IsAcquired) available.Add(jade);
        return available;
    }

    private void ToggleSelectedSecondJade()
    {
        var available = AvailableSecondJades();
        if (available.Count == 0) return;
        jadeMenuSelection = Mathf.Clamp(jadeMenuSelection, 0, available.Count - 1);
        var original = available[jadeMenuSelection];
        if (!secondJades.TryGetValue(original, out var jade)) return;
        if (jade.IsEquipped)
        {
            jade.equipped.CurrentValue = false;
            jade.ActivateCheck();
            jadeMenuStatus = "Removido: " + original.Title;
            SaveSecondJadeBuild();
            return;
        }
        int used = 0;
        foreach (var entry in secondJades.Values)
            if (entry != null && entry.IsEquipped) used += entry.Cost;
        var collection = Player.i.mainAbilities.jadeDataColleciton;
        float capacity = collection.PlayerMaxJadePowerStat.Value
            + collection.PlayerOverChargeJadePowerStat.Value;
        if (used + jade.Cost > capacity)
        {
            jadeMenuStatus = "Capacidade insuficiente para este jade";
            return;
        }
        jade.equipped.CurrentValue = true;
        jade.ActivateCheck();
        jadeMenuStatus = "Equipado: " + original.Title;
        SaveSecondJadeBuild();
    }

    private void DrawSecondJadeMenu(float width, float height)
    {
        var menu = new Rect(width / 2f - 340f, Mathf.Max(135f, height / 2f - 250f), 680f, 510f);
        DrawPanel(menu);
        GUI.Label(new Rect(menu.x + 24f, menu.y + 17f, 440f, 28f), "JADES DO JOGADOR 2", hudText);
        var available = AvailableSecondJades();
        var collection = Player.i.mainAbilities.jadeDataColleciton;
        float capacity = collection.PlayerMaxJadePowerStat.Value
            + collection.PlayerOverChargeJadePowerStat.Value;
        int used = 0;
        foreach (var jade in secondJades.Values)
            if (jade != null && jade.IsEquipped) used += jade.Cost;
        GUI.Label(new Rect(menu.x + 480f, menu.y + 20f, 175f, 22f),
            "CAPACIDADE  " + used + "/" + capacity, hudSmall);
        if (available.Count == 0)
            GUI.Label(new Rect(menu.x + 24f, menu.y + 90f, 620f, 28f),
                "Nenhum jade desbloqueado na campanha.", hudText);
        else
        {
            jadeMenuSelection = Mathf.Clamp(jadeMenuSelection, 0, available.Count - 1);
            int page = jadeMenuSelection / 8;
            int first = page * 8;
            for (int row = 0; row < 8 && first + row < available.Count; row++)
            {
                int index = first + row;
                var source = available[index];
                var jade = secondJades[source];
                var button = new Rect(menu.x + 22f, menu.y + 62f + row * 47f, 636f, 42f);
                if (index == jadeMenuSelection)
                {
                    GUI.color = new Color(0.76f, 0.60f, 0.28f, 0.55f);
                    GUI.DrawTexture(new Rect(button.x - 3f, button.y - 3f,
                        button.width + 6f, button.height + 6f), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                string label = source.Title + "    •    " + source.Cost + " PONTOS"
                    + (jade.IsEquipped ? "    •    EQUIPADO" : "");
                if (GUI.Button(button, label, menuButton))
                {
                    jadeMenuSelection = index;
                    ToggleSelectedSecondJade();
                }
            }
            GUI.Label(new Rect(menu.x + 24f, menu.y + 446f, 355f, 21f),
                "Página " + (page + 1) + "/" + Mathf.CeilToInt(available.Count / 8f), hudSmall);
        }
        GUI.Label(new Rect(menu.x + 24f, menu.y + 472f, 610f, 23f),
            string.IsNullOrEmpty(jadeMenuStatus)
                ? "Direcional: escolher   •   A: equipar   •   B: voltar"
                : jadeMenuStatus, hudSmall);
    }

    private static void DrawPanel(Rect rect)
    {
        GUI.color = new Color(0.02f, 0.08f, 0.15f, 0.86f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = new Color(0.75f, 0.67f, 0.43f, 0.85f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - 2f, rect.width, 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private static Texture2D MakeSolidTexture(Color color)
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private static void DrawBar(Rect rect, float percentage, Color fill)
    {
        GUI.color = new Color(0.24f, 0.29f, 0.34f, 0.95f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = fill;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(percentage), rect.height),
            Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void SpawnSecond(bool cloneOnly)
    {
        if (secondPlayer != null || Player.i == null) return;
        if (!cloneOnly && InputManager.Devices.Count < 2)
        {
            Logger.LogWarning("Entrada do jogador 2 ignorada: conecte dois controles.");
            return;
        }

        GameObject inputClone = null;
        GameObject playerClone = null;
        try
        {
            var main = Player.i;
            var mainInput = main.playerInput;
            inputClone = Instantiate(mainInput.gameObject, mainInput.transform.parent);
            inputClone.name = "Coop_Input_2";
            secondInput = inputClone.GetComponent<PlayerInputBinder>();
            if (secondInput == null) throw new Exception("Clone do PlayerInputBinder sem componente");
            ownsSecondInput = true;
            // Unity's component clone copies the action-set wrapper but can retain
            // references to the original PlayerAction objects and their device.
            var clonedGameplay = secondInput.gameplayActions;
            var independentGameplay = new PlayerGamePlayActionSet();
            independentGameplay.Initialize();
            independentGameplay.Load(mainInput.gameplayActions.Save());
            foreach (var action in independentGameplay.Actions)
            {
                action.ClearBindings(BindingSourceType.KeyBindingSource);
                action.ClearBindings(BindingSourceType.MouseBindingSource);
            }
            secondInput.gameplayActions = independentGameplay;
            if (clonedGameplay != null && !ReferenceEquals(clonedGameplay, mainInput.gameplayActions))
                clonedGameplay.Destroy();
            if (!cloneOnly)
                secondInput.SetDevice(InputManager.Devices[SecondaryDeviceIndex]);
            Logger.LogInfo("Entrada clonada: active=" + inputClone.activeSelf
                + " enabled=" + secondInput.enabled + " same=" + (mainInput == secondInput)
                + " gameplay=" + (secondInput.gameplayActions != null)
                + " moveOwnerIsSecond=" + ReferenceEquals(secondInput.gameplayActions.MoveRight.Owner,
                    secondInput.gameplayActions));

            var spawn = main.transform.position + new Vector3(18f, 35f, 0f);
            spawningSecond = true;
            try { playerClone = Instantiate(main.gameObject, spawn, main.transform.rotation, main.transform.parent); }
            finally { spawningSecond = false; }
            playerClone.name = "Coop_Player_2";
            secondPlayer = playerClone.GetComponent<Player>();
            if (secondPlayer == null) throw new Exception("Clone do Player sem componente");
            if (secondPlayer.velocityModifierManager != null)
            {
                var modifiers = secondPlayer.velocityModifierManager.GetComponentsInChildren<ActorVelocityModifier>(true);
                AccessTools.Field(typeof(VelocityModifierManager), "VelocityModifiers")
                    .SetValue(secondPlayer.velocityModifierManager, modifiers);
                Logger.LogInfo("Modificadores de velocidade P2=" + modifiers.Length);
            }
            secondPlayer.CanMove = main.CanMove;
            if (secondPlayer.canMoveNode != null && main.canMoveNode != null)
                secondPlayer.canMoveNode.gameObject.SetActive(main.canMoveNode.gameObject.activeSelf);
            if (main.chiContainer != null && secondPlayer.chiContainer != null
                && main.chiContainer.CurrentValueSO != null)
            {
                secondPlayer.chiContainer.MaxValueStatData = main.chiContainer.MaxValueStatData;
                secondChiValue = Instantiate(main.chiContainer.CurrentValueSO);
                secondChiValue.name = "Coop_Player_2_Chi";
                secondChiValue.CurrentValue = main.chiContainer.Value;
                secondPlayer.chiContainer.CurrentValueSO = secondChiValue;
                initialFocusSyncAt = Time.unscaledTime + 1f;
            }
            if (main.ammo != null && secondPlayer.ammo != null && main.ammo.CurrentValueSO != null)
            {
                secondAmmoValue = Instantiate(main.ammo.CurrentValueSO);
                secondAmmoValue.name = "Coop_Player_2_Ammo";
                secondAmmoValue.CurrentValue = main.ammo.Value;
                secondPlayer.ammo.CurrentValueSO = secondAmmoValue;
            }
            if (!cloneOnly)
            {
                mainInput.SetDevice(InputManager.Devices[primaryDeviceIndex]);
                secondInput.SetDevice(InputManager.Devices[SecondaryDeviceIndex]);
            }
            CreateSecondJadeBuild(main);
            if (secondInput.inputModule != null && secondInput.inputModule != mainInput.inputModule)
                secondInput.inputModule.enabled = false;
            Logger.LogInfo("Atributos independentes=" + (secondPlayer.statData != main.statData));
            Logger.LogInfo("Desbloqueios compartilhados: vida="
                + ReferenceEquals(main.health.healthStatData, secondPlayer.health.healthStatData)
                + " foco=" + ReferenceEquals(main.chiContainer.MaxValueStatData, secondPlayer.chiContainer.MaxValueStatData)
                + " dodge=" + ReferenceEquals(main.mainAbilities.RollDodgeAbility,
                    secondPlayer.mainAbilities.RollDodgeAbility)
                + " dodgeAtivo=" + main.mainAbilities.RollDodgeAbility.IsActivated);
            Logger.LogInfo("Jogador 2 criado em " + spawn + " modo=" + (cloneOnly ? "clone-test" : InputManager.Devices[SecondaryDeviceIndex].Name));
            menuHintUntil = Time.unscaledTime + 8f;
        }
        catch (Exception ex)
        {
            Logger.LogError("Falha ao criar jogador 2: " + ex);
            secondPlayer = null;
            secondInput = null;
            ownsSecondInput = false;
            if (playerClone != null) Destroy(playerClone);
            if (inputClone != null) Destroy(inputClone);
            if (secondStats != null) Destroy(secondStats);
            if (secondChiValue != null) Destroy(secondChiValue);
            if (secondAmmoValue != null) Destroy(secondAmmoValue);
            secondStats = null;
            secondChiValue = secondAmmoValue = null;
        }
    }

    private void RemoveSecond()
    {
        DetachSecondCameraFollow();
        DestroySecondJadeBuild();
        if (secondHudRoot != null) Destroy(secondHudRoot);
        secondHudRoot = null;
        secondHealthBar = null;
        secondParryCharge = null;
        if (secondPlayer != null) Destroy(secondPlayer.gameObject);
        if (ownsSecondInput && secondInput != null) Destroy(secondInput.gameObject);
        if (secondStats != null) Destroy(secondStats);
        if (secondChiValue != null) Destroy(secondChiValue);
        if (secondAmmoValue != null) Destroy(secondAmmoValue);
        secondPlayer = null;
        secondInput = null;
        ownsSecondInput = false;
        secondStats = null;
        secondChiValue = secondAmmoValue = null;
#if DEBUG
        hudInspected = false;
#endif
        nativeHealth = nativeFocus = null;
        firstDown = secondDown = gameOverTriggered = false;
        reviveProgress = 0f;
        Logger.LogInfo("Jogador 2 removido");
    }

    private void EnsureSecondCameraFollow()
    {
        if (secondPlayer == null || secondPlayer.CenterAnchor == null ||
            !SingletonBehaviour<CameraManager>.IsAvailable()) return;
        var manager = SingletonBehaviour<CameraManager>.Instance;
        if (manager.camera2D == null || ReferenceEquals(attachedCameraRig, manager.camera2D)) return;
        manager.AddFollow(secondPlayer.CenterAnchor, 1f, 0.8f, 0.6f);
        attachedCameraRig = manager.camera2D;
        Logger.LogInfo("Câmera cooperativa ligada ao jogador 2");
    }

    private void DetachSecondCameraFollow()
    {
        if (attachedCameraRig != null && secondPlayer != null && secondPlayer.CenterAnchor != null &&
            SingletonBehaviour<CameraManager>.IsAvailable())
            SingletonBehaviour<CameraManager>.Instance.RemoveFollow(secondPlayer.CenterAnchor, 0.2f);
        attachedCameraRig = null;
    }

    private void CreateSecondJadeBuild(Player main)
    {
        DestroySecondJadeBuild();
        if (main == null || main.mainAbilities == null || secondPlayer == null) return;
        var originalAbilities = main.mainAbilities;
        secondAbilities = Instantiate(originalAbilities);
        secondAbilities.name = "Coop_Player_2_Abilities";
        var listField = AccessTools.Field(typeof(JadeDataCollection), "gameFlagDataList");
        var originalList = listField != null
            ? listField.GetValue(originalAbilities.jadeDataColleciton) as IEnumerable : null;
        if (originalList == null) throw new Exception("Lista de jades não encontrada");

        var runtimeModifiers = AccessTools.Field(typeof(PlayerAbilityData), "RunTimeEffectModifierEntries");
        foreach (var entry in originalList)
        {
            var original = entry as JadeData;
            if (original == null) continue;
            var jade = Instantiate(original);
            jade.name = "Coop_Player_2_" + original.name;
            jade.acquired = original.acquired;
            jade.unlocked = original.unlocked;
            jade.viewed = original.viewed;
            jade.equipped = new FlagFieldBool(false);
            jade.equipped.CurrentValue = original.IsEquipped;
            foreach (var modifier in jade.effectModifiers)
            {
                var target = modifier.statData;
                if (target == null) continue;
                if (!secondJadeStats.TryGetValue(target, out var isolated))
                {
                    isolated = Instantiate(target);
                    isolated.name = "Coop_Player_2_" + target.name;
                    secondJadeStats.Add(target, isolated);
                    secondJadeStatReferences.Add(target, 0);
                }
                modifier.statData = isolated;
            }
            var runtime = runtimeModifiers != null
                ? runtimeModifiers.GetValue(jade) as List<StatModifierEntry> : null;
            if (runtime != null)
            {
                runtime.Clear();
                runtime.AddRange(jade.effectModifiers);
            }
            secondJades.Add(original, jade);
            secondJadeOrder.Add(original);
        }

        foreach (var field in typeof(PlayerMainAbilityCollection).GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            var direct = field.GetValue(secondAbilities) as JadeData;
            if (direct != null && secondJades.TryGetValue(direct, out var alternate))
                field.SetValue(secondAbilities, alternate);
            else if (field.FieldType == typeof(AbilityWrapper))
            {
                var wrapper = (AbilityWrapper)field.GetValue(secondAbilities);
                if (wrapper.AbilityData is JadeData original
                    && secondJades.TryGetValue(original, out alternate))
                {
                    wrapper.AbilityData = alternate;
                    field.SetValue(secondAbilities, wrapper);
                }
            }
        }
        int routed = RemapJadeStatFields(secondAbilities) + RemapJadeStatFields(secondStats);
        foreach (var component in secondPlayer.GetComponentsInChildren<MonoBehaviour>(true))
            if (component != null) routed += RemapJadeStatFields(component);
        Logger.LogInfo("Build P2 preparada: jades=" + secondJades.Count
            + " atributos=" + secondJadeStats.Count + " referências=" + routed);
        foreach (var pair in secondJadeStatReferences)
            if (pair.Value == 0) Logger.LogWarning("Atributo do jade sem rota P2: " + pair.Key.name);
        SyncSharedProgression();
        LoadSecondJadeBuild();
    }

    private void LoadSecondJadeBuild()
    {
        var save = FindObjectOfType<SaveManager>();
        int slot = -1;
        var slotField = AccessTools.Field(typeof(SaveManager), "currentSlotIndex");
        if (save != null && slotField != null) slot = (int)slotField.GetValue(save);
        secondJadeSave = Config.Bind("Nine Sols - jades do jogador 2", "Slot_" + slot,
            "", "Jades equipados pelo jogador 2 neste save.");
        if (!string.IsNullOrEmpty(secondJadeSave.Value))
        {
            foreach (var jade in secondJades.Values) jade.equipped.CurrentValue = false;
            if (secondJadeSave.Value != "-")
            {
                var wanted = new List<string>(secondJadeSave.Value.Split('|'));
                foreach (var original in secondJadeOrder)
                    if (wanted.Contains(original.name) && original.IsAcquired)
                        secondJades[original].equipped.CurrentValue = true;
            }
        }
        foreach (var jade in secondJades.Values)
            if (jade.IsEquipped) jade.ActivateCheck();
        SaveSecondJadeBuild();
    }

    private void SaveSecondJadeBuild()
    {
        if (secondJadeSave == null) return;
        var names = new List<string>();
        foreach (var original in secondJadeOrder)
            if (secondJades.TryGetValue(original, out var jade) && jade.IsEquipped)
                names.Add(original.name);
        secondJadeSave.Value = names.Count == 0 ? "-" : string.Join("|", names.ToArray());
        Config.Save();
    }

    private static int RemapJadeStatFields(object owner)
    {
        if (owner == null) return 0;
        int count = 0;
        for (var type = owner.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (field.IsInitOnly || field.FieldType != typeof(StatData)) continue;
                var source = field.GetValue(owner) as StatData;
                if (source != null && secondJadeStats.TryGetValue(source, out var isolated))
                {
                    field.SetValue(owner, isolated);
                    secondJadeStatReferences[source]++;
                    count++;
                }
            }
        }
        return count;
    }

    private static void DestroySecondJadeBuild()
    {
        sharedProgressModifiers.Clear();
        foreach (var jade in secondJades.Values)
        {
            if (jade == null) continue;
            jade.equipped.CurrentValue = false;
            jade.ActivateCheck();
            Destroy(jade);
        }
        secondJades.Clear();
        secondJadeOrder.Clear();
        foreach (var stat in secondJadeStats.Values)
            if (stat != null) Destroy(stat);
        secondJadeStats.Clear();
        secondJadeStatReferences.Clear();
        if (secondAbilities != null) Destroy(secondAbilities);
        secondAbilities = null;
        if (instance != null) instance.secondJadeSave = null;
    }

    private static void SyncSharedProgression()
    {
        foreach (var pair in secondJadeStats)
        {
            var original = pair.Key;
            var partner = pair.Value;
            if (original == null || partner == null || original.Stat == null || partner.Stat == null) continue;
            partner.Stat.BaseValue = original.Stat.BaseValue;
            if (!sharedProgressModifiers.TryGetValue(original, out var synced))
            {
                synced = new List<StatModifier>();
                sharedProgressModifiers.Add(original, synced);
            }
            var present = new List<StatModifier>();
            foreach (var mod in original.Stat.StatModifiers)
            {
                if (mod == null || mod.Source is JadeData) continue;
                present.Add(mod);
                if (!synced.Contains(mod) && !partner.Stat.StatModifiers.Contains(mod))
                    partner.Stat.AddModifier(mod);
            }
            foreach (var old in new List<StatModifier>(synced))
                if (!present.Contains(old)) partner.Stat.RemoveModifier(old);
            synced.Clear();
            synced.AddRange(present);
        }
    }

    private void KeepSecondWithinSceneLocks()
    {
        if (Player.i == null || secondPlayer == null || secondDown) return;
        if (Time.unscaledTime >= nextDoorScan)
        {
            sceneDoors = FindObjectsOfType<LockedDoor>();
            nextDoorScan = Time.unscaledTime + 1f;
        }
        if (sceneDoors == null) return;
        var mainPosition = Player.i.transform.position;
        var partnerPosition = secondPlayer.transform.position;
        foreach (var door in sceneDoors)
        {
            if (door == null || door.doorSwitch == null || door.IsOpened
                || !door.gameObject.activeInHierarchy) continue;
            float doorX = door.transform.position.x;
            float mainSide = mainPosition.x - doorX;
            float partnerSide = partnerPosition.x - doorX;
            if (mainSide * partnerSide >= 0f || Mathf.Abs(mainSide) > 75f
                || Mathf.Abs(partnerSide) > 75f) continue;
            secondPlayer.SetPhysicPosition(new Vector2(doorX + Mathf.Sign(mainSide) * 24f,
                mainPosition.y));
            secondPlayer.Velocity = Vector2.zero;
            Logger.LogInfo("Jogador 2 reunido à equipe após fechar porta: " + door.name);
            break;
        }
    }

    private void SyncSecondStoryInput()
    {
        if (secondInput == null || Player.i == null || Player.i.playerInput == null) return;
        bool storyBlocking = Player.i.playerInput.currentStateType != PlayerInputStateType.Action
            || !Player.i.playerInput.IsGamePlayActionEnable || !Player.i.CanMove;
        if (storyBlocking && !secondStoryInputLocked)
        {
            secondStoryInputLocked = true;
            secondInput.gameplayActions.Enabled = false;
        }
        else if (!storyBlocking && secondStoryInputLocked)
        {
            secondStoryInputLocked = false;
            if (!controllerInputLocked && !controllerMenuOpen && !jadeMenuOpen)
                secondInput.gameplayActions.Enabled = true;
        }
    }

    private static void RouteInput(Player __instance, ref PlayerInputBinder __result)
    {
        if (__instance == secondPlayer && secondInput != null) __result = secondInput;
    }

    private void PatchSecondPlayerContext(Type owner, string name, Type[] arguments)
    {
        var method = AccessTools.Method(owner, name, arguments);
        if (method == null) throw new MissingMethodException(owner.Name, name);
        harmony.Patch(method,
            prefix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(BeginSecondPlayerContext)),
            postfix: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(EndSecondPlayerContext)),
            finalizer: new HarmonyMethod(typeof(LocalCoopPrototype), nameof(FinishSecondPlayerContext)));
    }

    private static void BeginSecondPlayerContext(object __instance, out Player __state)
    {
        __state = actingSecond;
        if (secondPlayer == null) return;
        var state = __instance as PlayerBaseState;
        if (state != null)
        {
            if (ReferenceEquals(AccessTools.Field(typeof(PlayerBaseState), "player")?.GetValue(state), secondPlayer))
                actingSecond = secondPlayer;
        }
        else if (__instance is PotionContainer potion && secondPlayer.potion == potion)
            actingSecond = secondPlayer;
    }

    private static void EndSecondPlayerContext(Player __state) => actingSecond = __state;

    private static Exception FinishSecondPlayerContext(Exception __exception, Player __state)
    {
        actingSecond = __state;
        return __exception;
    }

    private static void RouteActingPlayer(ref Player __result)
    {
        if (actingSecond != null) __result = actingSecond;
    }

    private static void RoutePotionBuffStats(BuffPlayer __instance, BuffModule __result)
    {
        if (__result == null || secondPlayer == null) return;
        var runner = __result.GetComponent<RealtimeUpdateRunner>();
        if (runner == null) return;
        bool partner = __instance.transform.IsChildOf(secondPlayer.transform);
        runner.UpdateIntervalStatData = StatForOwner(runner.UpdateIntervalStatData, partner);
        runner.LastForSecondsStatData = StatForOwner(runner.LastForSecondsStatData, partner);
        runner.ResetCounter();
    }

    private static StatData StatForOwner(StatData current, bool partner)
    {
        if (current == null) return null;
        if (secondJadeStats.TryGetValue(current, out var alternate)) return partner ? alternate : current;
        foreach (var pair in secondJadeStats)
            if (ReferenceEquals(pair.Value, current)) return partner ? current : pair.Key;
        return current;
    }

    private static void RouteProjectileReflect(CopyValueFromDamageDealer __instance, ref float __result)
    {
        if (secondPlayer == null || __instance.copyTarget == null || __instance.reflectRatioStat == null) return;
        if (!__instance.copyTarget.transform.IsChildOf(secondPlayer.transform)) return;
        var stat = StatForOwner(__instance.reflectRatioStat, true);
        if (stat != __instance.reflectRatioStat)
            __result = __instance.copyTarget.DamageAmount * stat.Value;
    }

    private static void TeamGoldBonus(LootSpawner __instance, ref float __result)
    {
        if (secondPlayer == null || __instance.SpawnRatioStat == null) return;
        if (secondJadeStats.TryGetValue(__instance.SpawnRatioStat, out var partner))
            __result = Mathf.Max(__result, partner.Value);
    }

    private static void TeamExperienceBonus(DropTable __instance, ref int __result)
    {
        if (secondPlayer == null || secondStats == null || secondStats.expRate == null) return;
        __result = (int)(__instance.BaseExpDrop * Mathf.Max(Player.i.statData.expRate.Value, secondStats.expRate.Value));
    }

    private static void RouteSecondAbilities(Player __instance, ref PlayerMainAbilityCollection __result)
    {
        if (__instance == secondPlayer && secondAbilities != null) __result = secondAbilities;
    }

    private static void RouteHealthOwner(PlayerHealth __instance, ref Player __result)
    {
        if (secondPlayer != null && __instance == secondPlayer.health) __result = secondPlayer;
    }

    private static void IsolateSecondStats(Player __instance)
    {
        if (!spawningSecond || __instance == Player.i || __instance.statData == null) return;
        secondStats = UnityEngine.Object.Instantiate(__instance.statData);
        secondStats.name = "Coop_Player_2_Stats";
        __instance.statData = secondStats;
    }

    private static void KeepControllerAssignment(PlayerInputBinder __instance, ref InputDevice device)
    {
        if (InputManager.Devices.Count < 2 || Player.i == null) return;
        if (__instance == secondInput) device = InputManager.Devices[instance.SecondaryDeviceIndex];
        else if (__instance == Player.i.playerInput) device = InputManager.Devices[instance.primaryDeviceIndex];
    }

    private int SecondaryDeviceIndex => primaryDeviceIndex == 0 ? 1 : 0;

    private void AssignPrimaryController(int index)
    {
        if (InputManager.Devices.Count < 2 || Player.i == null) return;
        primaryDeviceIndex = index;
        Player.i.playerInput.SetDevice(InputManager.Devices[primaryDeviceIndex]);
        if (secondInput != null)
            secondInput.SetDevice(InputManager.Devices[SecondaryDeviceIndex]);
        Logger.LogInfo("Controles: principal=" + InputManager.Devices[primaryDeviceIndex].Name
            + " segundo=" + InputManager.Devices[SecondaryDeviceIndex].Name);
    }

    private static void SelectEnemyTarget(MonsterBase __instance)
    {
        if (secondPlayer == null || Player.i == null || __instance.pathFindAgent == null
            || secondPlayer.pathFindAgent == null || Player.i.pathFindAgent == null) return;
        if (instance != null && instance.firstDown)
        {
            __instance.pathFindAgent.target = secondPlayer.pathFindAgent;
            return;
        }
        if (instance != null && instance.secondDown)
        {
            __instance.pathFindAgent.target = Player.i.pathFindAgent;
            return;
        }
        var monsterPosition = __instance.transform.position;
        var p1Distance = (Player.i.transform.position - monsterPosition).sqrMagnitude;
        var p2Distance = (secondPlayer.transform.position - monsterPosition).sqrMagnitude;
        bool targetingSecond = __instance.pathFindAgent.target == secondPlayer.pathFindAgent;
        if (targetingSecond ? p1Distance < p2Distance * 0.64f : p2Distance < p1Distance * 0.64f)
            __instance.pathFindAgent.target = targetingSecond ? Player.i.pathFindAgent : secondPlayer.pathFindAgent;
    }

    private static void RouteEnemyTarget(MonsterBase __instance, ref Player __result)
    {
        if (secondPlayer != null && __instance.pathFindAgent != null
            && __instance.pathFindAgent.target == secondPlayer.pathFindAgent)
            __result = secondPlayer;
    }

    private static bool FaceSelectedTarget(MonsterBase __instance)
    {
        if (secondPlayer == null || __instance.pathFindAgent == null
            || __instance.pathFindAgent.target != secondPlayer.pathFindAgent) return true;
        __instance.FaceTarget(secondPlayer.transform);
        return false;
    }

    private static bool InterceptPlayerDeath(Player __instance, ref bool __result)
    {
        if (instance == null || secondPlayer == null || instance.gameOverTriggered || !__instance.health.IsDead)
            return true;
        if (__instance != Player.i && __instance != secondPlayer) return true;
        if (__instance == Player.i && secondPlayer.health.IsDead) return true;
        if (__instance == Player.i && instance.secondDown) return true;
        instance.DownPlayer(__instance);
        __result = false;
        return false;
    }

    private static bool InterceptHealthDeath(Health __instance)
    {
        if (instance == null || secondPlayer == null || instance.gameOverTriggered) return true;
        var target = __instance == Player.i.health ? Player.i
            : (__instance == secondPlayer.health ? secondPlayer : null);
        if (target == null) return true;
        if (target == Player.i && instance.secondDown) return true;
        instance.DownPlayer(target);
        return false;
    }

    private void DownPlayer(Player target)
    {
        if (target == null || secondPlayer == null || gameOverTriggered) return;
        if (target == Player.i && firstDown || target == secondPlayer && secondDown) return;
        if (target == secondPlayer && firstDown)
        {
            target.health.CurrentHealthValue = 1f;
            TriggerGameOver();
            return;
        }
        if (target == Player.i) firstDown = true;
        else secondDown = true;
        target.health.CurrentHealthValue = 1f;
        target.health.BecomeInvincible(this);
        target.FreezeWithVote(true, this);
        target.Velocity = Vector2.zero;
        reviveProgress = 0f;
        survivorHealthAtLastTick = (target == Player.i ? secondPlayer : Player.i).health.CurrentHealthValue;
        Logger.LogInfo("Jogador caído=" + target.name);
    }

    private void UpdateRevive()
    {
        if ((!firstDown && !secondDown) || secondPlayer == null || gameOverTriggered) return;
        var fallen = firstDown ? Player.i : secondPlayer;
        var survivor = firstDown ? secondPlayer : Player.i;
        if (fallen == null || survivor == null) return;
        if (survivor.health.IsDead)
        {
            TriggerGameOver();
            return;
        }
        var currentHealth = survivor.health.CurrentHealthValue;
        bool close = Vector2.Distance(fallen.transform.position, survivor.transform.position) <= 45f;
        bool holding = survivor.playerInput.gameplayActions.Hack.IsPressed;
        if (survivor.potion != null && survivor.potion.DrinkTimesLeft > 0
            && close && holding && currentHealth >= survivorHealthAtLastTick)
            reviveProgress += Time.deltaTime;
        else
            reviveProgress = 0f;
        survivorHealthAtLastTick = currentHealth;
        if (reviveProgress >= 2.5f) ReviveDowned();
    }

    private void ReviveDowned()
    {
        if (!firstDown && !secondDown) return;
        var fallen = firstDown ? Player.i : secondPlayer;
        var survivor = firstDown ? secondPlayer : Player.i;
        if (fallen == null || survivor == null || survivor.potion == null
            || survivor.potion.DrinkTimesLeft <= 0) return;
        survivor.potion.FillWithAmount(-1f);
        firstDown = secondDown = false;
        reviveProgress = 0f;
        fallen.health.CurrentHealthValue = Mathf.Max(1f, fallen.health.maxHealth.Value * 0.4f);
        fallen.health.RemoveInvincible(this);
        fallen.health.InvincibleForDuration(this, 0.8f);
        fallen.FreezeWithVote(false, this);
        fallen.ChangeState(PlayerStateType.Normal);
        Logger.LogInfo("Ressuscitado=" + fallen.name + " cachimbos restantes=" + survivor.potion.DrinkTimesLeft);
    }

    private void TriggerGameOver()
    {
        if (gameOverTriggered || Player.i == null) return;
        gameOverTriggered = true;
        Player.i.FreezeWithVote(false, this);
        Player.i.health.RemoveInvincible(this);
        Player.i.health.CurrentHealthValue = 0f;
        Player.i.DeadCheck();
        Logger.LogInfo("Equipe derrotada; morte normal do jogo acionada");
    }

    private static void OnPlayerRestored(Player __instance)
    {
        if (instance == null || __instance != Player.i) return;
        instance.firstDown = instance.secondDown = instance.gameOverTriggered = false;
        instance.reviveProgress = 0f;
        if (secondPlayer != null)
        {
            secondPlayer.health.RemoveInvincible(instance);
            secondPlayer.FreezeWithVote(false, instance);
            secondPlayer.health.GainFull();
            if (secondChiValue != null) secondChiValue.CurrentValue = Player.i.chiContainer.Value;
            if (secondAmmoValue != null && Player.i.ammo != null)
                secondAmmoValue.CurrentValue = Player.i.ammo.Value;
            secondPlayer.transform.position = Player.i.transform.position + new Vector3(18f, 35f, 0f);
            instance.Logger.LogInfo("Equipe restaurada no checkpoint; vida e recursos do jogador 2 reiniciados");
        }
    }

    private void OnDestroy()
    {
        if (!ownsRuntime) return;
        Logger.LogWarning("Instância coop destruída: id=" + GetInstanceID() + " objeto=" + gameObject.name);
        controllerMenuOpen = false;
        controllerInputReleaseAt = 0f;
        if (controllerInputLocked && Player.i != null && Player.i.playerInput != null)
        {
            Player.i.playerInput.gameplayActions.Enabled = mainActionsPreviouslyEnabled;
            if (secondInput != null) secondInput.gameplayActions.Enabled = secondActionsPreviouslyEnabled;
        }
        RemoveSecond();
        if (harmony != null) harmony.UnpatchSelf();
        if (menuButtonBackground != null) Destroy(menuButtonBackground);
        if (menuButtonHover != null) Destroy(menuButtonHover);
        foreach (var atlas in redClothingAtlases.Values)
            if (atlas != null) Destroy(atlas);
        redClothingAtlases.Clear();
        redClothingOrder.Clear();
        instance = null;
        retryAfter = Time.realtimeSinceStartup + 2f;
    }

    private void OnApplicationQuit()
    {
        applicationQuitting = true;
        Application.onBeforeRender -= StartRuntimeAfterGameCore;
        runtimeWatchRegistered = false;
    }
}

public sealed class CoopLateStarter : MonoBehaviour
{
    private void Update()
    {
        LocalCoopPrototype.AttachToReadyHost(gameObject);
        Destroy(this);
    }
}
