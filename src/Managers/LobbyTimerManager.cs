using BetterAmongUs.Data.Config;
using BetterAmongUs.Enums;
using BetterAmongUs.Modules;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Network;
using BetterAmongUs.Utilities;
using HarmonyLib;
using Hazel;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// How sure the lobby timer is about the time it shows.
/// </summary>
internal enum LobbyTimerSource
{
    /// <summary>Not in a lobby, so there is nothing to show.</summary>
    None = 0,
    /// <summary>
    /// Joined by code and nobody told us how old the lobby is. A lobby lasts 10 minutes at most, so
    /// "10 minutes minus the time since we joined" is the most it can have left. The real time can only be lower.
    /// </summary>
    UpperBound = 1,
    /// <summary>Worked out from the age of the lobby in the public lobby list.</summary>
    Estimated = 2,
    /// <summary>Shared by the host, who runs Even BETTER Among Us.</summary>
    Synced = 3,
    /// <summary>The local player created the lobby, so the start time is known.</summary>
    Host = 4,
    /// <summary>The game itself told us how long the lobby has left.</summary>
    Server = 5,
}

/// <summary>
/// Counts down how long the lobby has left and shows it next to the Match Info button.
/// It works for the host and for players who join a lobby. As the host, every lobby extension the game offers is
/// accepted right away (no button, no command), and each time the lobby gets more time a green "+5:00" pops up under
/// the timer for a moment.
/// </summary>
[HarmonyPatch]
internal static class LobbyTimerManager
{
    /// <summary>How long a new lobby stays open.</summary>
    internal const float DefaultLobbySeconds = 600f;

    private const float SyncInterval = 10f;
    private const string Tag = "LobbyTimer";

    /// <summary>Seconds the lobby has left.</summary>
    internal static float Remaining { get; private set; }

    /// <summary>Where <see cref="Remaining"/> comes from.</summary>
    internal static LobbyTimerSource Source { get; private set; } = LobbyTimerSource.None;

    /// <summary>The time as <c>MM:SS</c>, or <c>--:--</c> when there is no usable time.</summary>
    internal static string Display => HasTime ? FormatTime(Remaining) : "--:--";

    /// <summary>
    /// Whether there is a time worth showing. An upper bound that ran out says nothing anymore
    /// (the lobby was extended, or the time differs from what we assumed).
    /// </summary>
    private static bool HasTime => Source switch
    {
        LobbyTimerSource.None => false,
        LobbyTimerSource.UpperBound => Remaining > 0f,
        _ => true,
    };

    private static float _nextSync;
    private static float _lastServerAt = -1f;
    private static int _extensionSeconds;

    // The lobby that was last clicked in the public lobby list, with how old it was at that moment
    private static int _pendingGameId = int.MinValue;
    private static float _pendingAge = -1f;
    private static float _pendingAt = -1f;

    private static TextMeshPro? _text;

    // The green "+time" under the timer after the lobby was extended
    private const float PlusSeconds = 3.2f;
    private const float PlusFade = 0.8f;
    private static TextMeshPro? _plus;
    private static string _plusLabel = "";
    private static float _plusAt = -100f;

    // The last extension offer that was accepted, so each offer is only answered once
    private static int _acceptedExtensionId = int.MinValue;

    private static void Log(string message) => BAUPlugin.Logger.Log(message, Tag, logConsole: false);

    private static void Set(float seconds, LobbyTimerSource source)
    {
        Remaining = Mathf.Clamp(seconds, 0f, 36000f);
        Source = source;
    }

    private static void SetFromGame(int seconds)
    {
        if (seconds < 0)
            return;

        Set(seconds, LobbyTimerSource.Server);
        _lastServerAt = Time.unscaledTime;
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return $"{total / 60:00}:{total % 60:00}";
    }

    /// <summary>
    /// Called every time the lobby screen starts (new lobby, joined lobby or back from a round).
    /// </summary>
    internal static void OnLobbyEntered()
    {
        _nextSync = 0f;
        _lastServerAt = -1f;

        if (!GameState.IsOnlineGame)
        {
            Set(0f, LobbyTimerSource.None);
            return;
        }

        if (GameState.IsHost)
        {
            Set(DefaultLobbySeconds, LobbyTimerSource.Host);
        }
        else if (TryGetListedRemaining(out float listed))
        {
            Set(listed, LobbyTimerSource.Estimated);
        }
        else
        {
            // Joined by code: nobody can tell us how old the lobby is, so count down from the 10 minute
            // maximum. This is replaced by the exact time as soon as the host (Even BETTER Among Us)
            // or the game itself tells us.
            Set(DefaultLobbySeconds, LobbyTimerSource.UpperBound);
        }

        Log($"Lobby entered: host={GameState.IsHost} remaining={Remaining:0}s source={Source}");
    }

    private static bool TryGetListedRemaining(out float remaining)
    {
        remaining = 0f;
        if (_pendingAt < 0f || _pendingAge < 0f || AmongUsClient.Instance == null)
            return false;
        if (Time.unscaledTime - _pendingAt > 180f || AmongUsClient.Instance.GameId != _pendingGameId)
            return false;
        // Not seconds, or not the kind of lobby this applies to
        if (_pendingAge > DefaultLobbySeconds * 3f)
            return false;

        float age = _pendingAge + (Time.unscaledTime - _pendingAt);
        remaining = Mathf.Max(0f, DefaultLobbySeconds - age);
        return true;
    }

    /// <summary>
    /// Called every frame while the lobby is open.
    /// </summary>
    internal static void Tick(float deltaTime)
    {
        if (Source == LobbyTimerSource.None)
            return;

        Remaining = Mathf.Max(0f, Remaining - deltaTime);
        SendSyncIfNeeded();
    }

    // The host shares its timer with the other Even BETTER Among Us players, because the game itself
    // only tells everyone how long is left shortly before the lobby closes.
    private static void SendSyncIfNeeded()
    {
        if (!GameState.IsHost || Source < LobbyTimerSource.Host || !BAUConfigs.SendBetterRpc.Value)
            return;
        if (Time.unscaledTime < _nextSync)
            return;

        _nextSync = Time.unscaledTime + SyncInterval;

        foreach (var player in BAUPlugin.AllPlayerControls.ToArray())
        {
            if (player == null || player.IsLocalPlayer())
                continue;

            var data = player.ExtendedData();
            if (data == null || !data.IsEvenBetterUser)
                continue;

            int clientId = player.GetClientId();
            if (clientId < 0)
                continue;

            RPC.SendCustomRpcPacked(CustomRPC.LobbyTimerSync, writer =>
            {
                writer.Write(Remaining);
                writer.Write((byte)Source);
            }, clientId);
        }
    }

    /// <summary>
    /// Handles the timer sent by the host.
    /// </summary>
    internal static void HandleSync(PlayerControl sender, MessageReader reader)
    {
        float remaining = reader.ReadSingle();
        reader.ReadByte(); // How sure the host is, not needed for now

        if (sender == null || !sender.IsHost() || GameState.IsHost || !GameState.IsLobby)
            return;
        // What the game told us itself is always better than what we are told
        if (Source == LobbyTimerSource.Server)
            return;
        if (float.IsNaN(remaining) || remaining < 0f || remaining > 36000f)
            return;

        Set(remaining, LobbyTimerSource.Synced);
    }

    // ---------------------------------------------------------------------
    //  What the game tells us about the lobby timer
    // ---------------------------------------------------------------------

    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.HandleLobbyTimerExtensionRequest))]
    [HarmonyPrefix]
    private static void LobbyBehaviour_HandleLobbyTimerExtensionRequest_Prefix(int timeRemainingSeconds, bool isExtensionAvailable, int hostId, int extensionId, int extendedTimeSeconds)
    {
        Log($"Game: HandleLobbyTimerExtensionRequest remaining={timeRemainingSeconds}s available={isExtensionAvailable} host={hostId} extensionId={extensionId} extendedTime={extendedTimeSeconds}s (was {Remaining:0}s, {Source})");
        if (extendedTimeSeconds > 0)
            _extensionSeconds = extendedTimeSeconds;
        SetFromGame(timeRemainingSeconds);
    }

    // The host accepts every extension the game offers, the same as pressing the Extend button on the game's own popup,
    // and that popup is closed again. Only an offer the game itself made is answered.
    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.HandleLobbyTimerExtensionRequest))]
    [HarmonyPostfix]
    private static void LobbyBehaviour_HandleLobbyTimerExtensionRequest_Postfix(LobbyBehaviour __instance, bool isExtensionAvailable, int extensionId, int extendedTimeSeconds)
    {
        try
        {
            if (!isExtensionAvailable || __instance == null || AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost)
                return;
            if (extensionId == _acceptedExtensionId)
                return;

            _acceptedExtensionId = extensionId;
            __instance.currentExtensionId = extensionId;
            __instance.RpcExtendLobbyTimer();
            BAUPlugin.Logger.Log($"Accepted lobby extension {extensionId} (+{extendedTimeSeconds}s) by itself", Tag);

            var ui = HudManager.InstanceExists ? HudManager.Instance.LobbyTimerExtensionUI : null;
            if (ui != null)
                ui.HideAll();
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.ShowLobbyTimer))]
    [HarmonyPrefix]
    private static void HudManager_ShowLobbyTimer_Prefix(int timeRemainingSeconds)
    {
        Log($"Game: ShowLobbyTimer remaining={timeRemainingSeconds}s (was {Remaining:0}s, {Source})");
        SetFromGame(timeRemainingSeconds);
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.ShowLobbyTimerPopup))]
    [HarmonyPrefix]
    private static void HudManager_ShowLobbyTimerPopup_Prefix(int timeRemainingSeconds, int timeGrantedSeconds)
    {
        Log($"Game: ShowLobbyTimerPopup remaining={timeRemainingSeconds}s granted={timeGrantedSeconds}s (was {Remaining:0}s, {Source})");
        if (timeGrantedSeconds > 0)
            _extensionSeconds = timeGrantedSeconds;
        SetFromGame(timeRemainingSeconds);
    }

    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.LobbyTimerExtended))]
    [HarmonyPostfix]
    private static void LobbyBehaviour_LobbyTimerExtended_Postfix()
    {
        // The lobby was given more time. Use the amount the game told us about, 30 seconds if it never did.
        float added = _extensionSeconds > 0 ? _extensionSeconds : 30f;
        if (Source != LobbyTimerSource.None)
            Set(Remaining + added, Source);

        // Show it: a green "+5:00" under the timer
        _plusLabel = "+" + FormatAdded(added);
        _plusAt = Time.unscaledTime;
        Log($"Game: LobbyTimerExtended +{added:0}s -> {Remaining:0}s ({Source})");
    }

    // ---------------------------------------------------------------------
    //  Age of a lobby chosen from the public lobby list
    // ---------------------------------------------------------------------

    [HarmonyPatch(typeof(GameContainer), nameof(GameContainer.OnClick))]
    [HarmonyPrefix]
    private static void GameContainer_OnClick_Prefix(GameContainer __instance) => CaptureListing(__instance);

    [HarmonyPatch(typeof(GameContainer), nameof(GameContainer.ClickMore))]
    [HarmonyPrefix]
    private static void GameContainer_ClickMore_Prefix(GameContainer __instance) => CaptureListing(__instance);

    private static void CaptureListing(GameContainer container)
    {
        try
        {
            var listing = container.gameListing;
            _pendingGameId = listing.GameId;
            _pendingAge = listing.Age;
            _pendingAt = Time.unscaledTime;
            Log($"Lobby chosen from the list: id={_pendingGameId} age={_pendingAge:0}s");
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
        }
    }

    // ---------------------------------------------------------------------
    //  Text next to the Match Info button
    // ---------------------------------------------------------------------

    /// <summary>
    /// Shows, hides and updates the timer text. Called every frame by the HUD.
    /// </summary>
    internal static void UpdateUi(HudManager hud)
    {
        var button = hud.MatchInfoButton;
        // The timer goes away together with the button (for example while the wardrobe is open),
        // and while a settings menu is open it is out of the way, so it can't be drawn over the menu's tabs
        bool show = button != null && GameState.IsLobby && GameState.IsOnlineGame && button.gameObject.activeInHierarchy && !IsSettingsMenuOpen();
        if (!show)
        {
            if (_text != null && _text.gameObject.activeSelf)
                _text.gameObject.SetActive(false);
            if (_plus != null && _plus.gameObject.activeSelf)
                _plus.gameObject.SetActive(false);
            return;
        }

        if (_text == null)
            _text = CreateText(hud, button!);
        if (_text == null)
            return;

        if (!_text.gameObject.activeSelf)
            _text.gameObject.SetActive(true);

        PlaceText(button!);
        _text.text = BuildText();
        UpdatePlus(hud);
    }

    private static string FormatAdded(float seconds)
    {
        int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return total >= 60 ? $"{total / 60}:{total % 60:00}" : $"{total}s";
    }

    // The green "+time": pops in under the timer's digits, stays a moment, then drifts up a little and fades away
    private static void UpdatePlus(HudManager hud)
    {
        float age = Time.unscaledTime - _plusAt;
        if (_text == null || age < 0f || age > PlusSeconds)
        {
            if (_plus != null && _plus.gameObject.activeSelf)
                _plus.gameObject.SetActive(false);
            return;
        }

        if (_plus == null)
            _plus = CreatePlus(hud);
        if (_plus == null)
            return;
        if (!_plus.gameObject.activeSelf)
            _plus.gameObject.SetActive(true);

        float pop = age < 0.2f ? Mathf.Lerp(1.4f, 1f, age / 0.2f) : 1f;
        float fade = Mathf.Clamp01((PlusSeconds - age) / PlusFade);
        float rise = age > PlusSeconds - PlusFade ? (age - (PlusSeconds - PlusFade)) * 0.15f : 0f;

        var anchor = _text.transform.position;
        _plus.transform.position = new Vector3(anchor.x, anchor.y - 0.27f + rise, anchor.z);
        _plus.transform.localScale = Vector3.one * pop;
        _plus.text = _plusLabel;
        _plus.alpha = fade;
    }

    private static TextMeshPro? CreatePlus(HudManager hud)
    {
        try
        {
            var go = new GameObject("BAU_LobbyTimerPlus");
            go.layer = _text != null ? _text.gameObject.layer : hud.gameObject.layer;
            go.transform.SetParent(hud.transform, false);

            var text = go.AddComponent<TextMeshPro>();
            if (_text != null)
            {
                text.font = _text.font;
                text.fontSharedMaterial = _text.fontSharedMaterial;
            }
            text.fontSize = 2.2f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.MidlineRight;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.color = new Color(0.24f, 1f, 0.42f, 1f);
            text.outlineWidth = 0.2f;
            text.outlineColor = Color.black;
            text.sortingOrder = 501;
            text.rectTransform.pivot = new Vector2(1f, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(2f, 0.5f);
            return text;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
            return null;
        }
    }

    private static float _nextMenuCheck;
    private static bool _settingsMenuOpen;

    /// <summary>
    /// Whether the settings menu (or the game settings menu) is open. It is only checked a few times per second.
    /// </summary>
    private static bool IsSettingsMenuOpen()
    {
        if (Time.unscaledTime >= _nextMenuCheck)
        {
            _nextMenuCheck = Time.unscaledTime + 0.1f;

            var options = UnityEngine.Object.FindObjectOfType<OptionsMenuBehaviour>();
            var gameSettings = UnityEngine.Object.FindObjectOfType<GameSettingMenu>();
            _settingsMenuOpen = (options != null && options.gameObject.activeInHierarchy)
                || (gameSettings != null && gameSettings.gameObject.activeInHierarchy);
        }

        return _settingsMenuOpen;
    }

    private static TextMeshPro? CreateText(HudManager hud, PassiveButton button)
    {
        try
        {
            var go = new GameObject("BAU_LobbyTimer");
            go.layer = button.gameObject.layer;
            go.transform.SetParent(hud.transform, false);

            var text = go.AddComponent<TextMeshPro>();
            var reference = hud.GetComponentsInChildren<TextMeshPro>(true).FirstOrDefault(t => t != null && t.font != null && t != text);
            if (reference != null)
            {
                text.font = reference.font;
                text.fontSharedMaterial = reference.fontSharedMaterial;
            }

            text.fontSize = 2.4f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.MidlineRight;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = true;
            text.outlineWidth = 0.2f;
            text.outlineColor = Color.black;
            text.sortingOrder = 500;
            text.rectTransform.pivot = new Vector2(1f, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(4f, 0.6f);
            return text;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, Tag);
            return null;
        }
    }

    // Sits just to the left of the button, centred on it, wherever the button is
    private static void PlaceText(PassiveButton button)
    {
        if (_text == null)
            return;

        Bounds bounds = default;
        bool hasBounds = false;
        foreach (var renderer in button.GetComponentsInChildren<SpriteRenderer>())
        {
            if (renderer == null || !renderer.enabled || renderer.sprite == null)
                continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        var buttonPos = button.transform.position;
        var anchor = hasBounds
            ? new Vector3(bounds.min.x - 0.12f, bounds.center.y, buttonPos.z)
            : new Vector3(buttonPos.x - 0.5f, buttonPos.y, buttonPos.z);

        if (_text.transform.position != anchor)
            _text.transform.position = anchor;
    }

    private static string BuildText()
    {
        bool upperBound = Source == LobbyTimerSource.UpperBound && HasTime;

        // The warning colours only mean something when the time is real, an upper bound stays calm
        string color = !HasTime ? "#9AA4AD"
            : upperBound ? "#CFD8DC"
            : Remaining < 60f ? "#FF5555"
            : Remaining < 120f ? "#FF9933"
            : Remaining < 300f ? "#FFD54A"
            : "#FFFFFF";
        string estimate = Source == LobbyTimerSource.Estimated ? "~" : "";
        string prefix = upperBound ? "<size=55%><color=#B8C4CE>UP TO</color></size> " : "";

        return $"<size=55%><color=#B8C4CE>LOBBY CLOSES IN</color></size> {prefix}<color={color}>{estimate}{Display}</color>";
    }
}
