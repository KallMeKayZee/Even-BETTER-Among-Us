using BepInEx.Unity.IL2CPP.Utils;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.Logic;
using HarmonyLib;
using System.Collections;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// AFK mode, switched with /afk. In meetings it votes for a random living player, after a round it presses
/// Continue and Play Again by itself, and as the host it presses Start once the lobby is full (or has 10 players
/// in an 11 player lobby).
/// </summary>
[HarmonyPatch]
internal static class AfkManager
{
    /// <summary>Whether AFK mode is on. It stays on until /afk is typed again or the game is closed.</summary>
    internal static bool Enabled { get; private set; }

    private const float FullFor = 3f;
    private const float StartCooldown = 10f;

    private static float _fullTime;
    private static float _lastStart = -100f;
    private static EndGameManager? _handled;

    internal static void Toggle()
    {
        Enabled = !Enabled;
        _fullTime = 0f;
        BAUPlugin.Logger.Log($"AFK mode {(Enabled ? "on" : "off")}", "AFK");

        // Turned on while the end screen is already showing: click through it now
        if (Enabled)
        {
            try
            {
                var manager = UnityEngine.Object.FindObjectOfType<EndGameManager>();
                if (manager != null)
                    Begin(manager);
            }
            catch
            {
                // No end screen
            }
        }
    }

    /// <summary>Whether a lobby of this size should be started: full, or 10 players in an 11 player lobby.</summary>
    internal static bool ShouldStart(int players, int max)
    {
        if (players <= 0 || max <= 0)
            return false;

        return players >= max || (players == 10 && max == 11);
    }

    // The end screen: Continue, then Play Again. Hooked twice (Start and SetEverythingUp) so it always runs;
    // each end screen is only handled once.
    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.Start))]
    [HarmonyPostfix]
    private static void EndGameManager_Start_Postfix(EndGameManager __instance)
    {
        if (Enabled)
            Begin(__instance);
    }

    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.SetEverythingUp))]
    [HarmonyPostfix]
    private static void EndGameManager_SetEverythingUp_Postfix(EndGameManager __instance)
    {
        if (Enabled)
            Begin(__instance);
    }

    private static void Begin(EndGameManager manager)
    {
        if (manager == null || _handled == manager)
            return;

        _handled = manager;
        BAUPlugin.Logger.Log("AFK: end screen, waiting for Continue", "AFK");

        // Run on the client, which lives for the whole session: the end screen's own objects are switched off when
        // Continue opens the progression screen, which would stop a coroutine running on them
        MonoBehaviour host = AmongUsClient.Instance != null ? AmongUsClient.Instance : manager;
        host.StartCoroutine(CoClickThrough(manager));
    }

    private static IEnumerator CoClickThrough(EndGameManager manager)
    {
        bool pressedContinue = false;
        float continueAt = 0f;

        // The buttons only show once the end screen has played, so wait for them (up to 90 seconds)
        for (float waited = 0f; waited < 90f; waited += 0.5f)
        {
            yield return new WaitForSeconds(0.5f);

            if (!Enabled || manager == null)
                yield break;

            var navigation = manager.Navigation;
            if (navigation == null)
                continue;

            bool playAgainShown = false;
            bool continueShown = false;
            try
            {
                playAgainShown = navigation.PlayAgainButton != null && navigation.PlayAgainButton.gameObject.activeInHierarchy;

                // Continue was pressed but Play Again still hasn't shown after 20 seconds: do what Play Again does anyway
                if (!playAgainShown && pressedContinue && Time.realtimeSinceStartup - continueAt > 20f)
                {
                    BAUPlugin.Logger.Warning("AFK: Play Again didn't show after Continue, going back to the lobby anyway", "AFK");
                    playAgainShown = true;
                }
                continueShown = !pressedContinue && navigation.ContinueButton != null && navigation.ContinueButton.activeInHierarchy;
            }
            catch (Exception ex)
            {
                BAUPlugin.Logger.Error(ex, "AFK");
                yield break;
            }

            if (playAgainShown)
            {
                // Give the screen a moment so the button really works, then go back to the lobby
                yield return new WaitForSeconds(1f);
                if (!Enabled || manager == null || manager.Navigation == null)
                    yield break;
                try
                {
                    BAUPlugin.Logger.Log("AFK: pressing Play Again", "AFK");
                    manager.Navigation.NextGame();
                }
                catch (Exception ex)
                {
                    BAUPlugin.Logger.Error(ex, "AFK");
                }
                yield break;
            }

            if (continueShown)
            {
                yield return new WaitForSeconds(1f);
                if (!Enabled || manager == null || manager.Navigation == null)
                    yield break;
                try
                {
                    // What the Continue button itself does: its click event, or the screen it opens
                    BAUPlugin.Logger.Log("AFK: pressing Continue", "AFK");
                    var button = manager.Navigation.ContinueButton.GetComponent<PassiveButton>();
                    if (button != null && button.OnClick != null)
                        button.OnClick.Invoke();
                    else
                        manager.Navigation.ShowProgression();
                    pressedContinue = true;
                    continueAt = Time.realtimeSinceStartup;
                    BAUPlugin.Logger.Log("AFK: waiting for Play Again", "AFK");
                }
                catch (Exception ex)
                {
                    BAUPlugin.Logger.Error(ex, "AFK");
                    try
                    {
                        manager.Navigation.ShowProgression();
                        pressedContinue = true;
                        continueAt = Time.realtimeSinceStartup;
                    }
                    catch
                    {
                        yield break;
                    }
                }
            }
        }
        BAUPlugin.Logger.Warning("AFK: the end screen buttons never showed", "AFK");
    }

    // Meetings: while you're alive, vote for a random living player a moment after voting opens
    private static MeetingHud? _voteMeeting;
    private static float _voteAt = -1f;

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    [HarmonyPostfix]
    private static void MeetingHud_Update_Postfix(MeetingHud __instance)
    {
        if (!Enabled || __instance == null)
            return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || local.Data.IsDead || local.Data.Disconnected)
                return;
            if (__instance.state != MeetingHud.MeetingStates.NotVoted)
                return;

            // Voting just opened in this meeting: vote after a short, random pause
            if (_voteMeeting != __instance)
            {
                _voteMeeting = __instance;
                _voteAt = Time.realtimeSinceStartup + UnityEngine.Random.Range(1.5f, 4f);
                return;
            }
            if (_voteAt < 0f || Time.realtimeSinceStartup < _voteAt)
                return;
            _voteAt = -1f;

            byte self = local.PlayerId;
            var candidates = new List<byte>();
            foreach (var area in __instance.playerStates)
            {
                if (area == null || area.AmDead)
                    continue;
                byte id = area.PlayerId;
                if (id == self)
                    continue;
                var data = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
                if (data == null || data.IsDead || data.Disconnected)
                    continue;
                candidates.Add(id);
            }

            byte target = SmallRules.PickRandom(candidates, PlayerVoteArea.SkippedVote, UnityEngine.Random.Range(0, int.MaxValue));
            string who = target == PlayerVoteArea.SkippedVote ? "skip (nobody else to vote for)" : (GameData.Instance.GetPlayerById(target)?.PlayerName ?? target.ToString());
            BAUPlugin.Logger.Log($"AFK: voting for {who}", "AFK");
            __instance.Confirm(target);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "AFK");
        }
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
    [HarmonyPostfix]
    private static void GameStartManager_Update_Postfix(GameStartManager __instance)
    {
        if (!Enabled)
            return;

        try
        {
            if (!GameState.IsHost || !GameState.IsLobby || __instance.startState != GameStartManager.StartingStates.NotStarting)
            {
                _fullTime = 0f;
                return;
            }

            int players = GameData.Instance != null ? GameData.Instance.PlayerCount : 0;
            int max = GameOptionsManager.Instance.CurrentGameOptions.MaxPlayers;

            if (!ShouldStart(players, max))
            {
                _fullTime = 0f;
                return;
            }

            // Wait a moment so a player who just joined has loaded in
            _fullTime += Time.deltaTime;
            if (_fullTime < FullFor || Time.realtimeSinceStartup - _lastStart < StartCooldown)
                return;

            _fullTime = 0f;
            _lastStart = Time.realtimeSinceStartup;
            BAUPlugin.Logger.Log($"AFK: starting the game ({players}/{max})", "AFK");
            __instance.BeginGame();
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "AFK");
        }
    }

    // While AFK mode is on, a small red dot sits in the top-left corner of the screen (lobby and game alike)
    private const float DotSize = 0.15f;
    private static readonly Vector2 DotOffset = new(0.14f, 0.14f);
    private static GameObject? _dot;
    private static Sprite? _dotSprite;
    private static Camera? _dotCamera;
    private static bool _dotErrorLogged;

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    private static void HudManager_Update_Postfix(HudManager __instance)
    {
        try
        {
            if (!Enabled)
            {
                if (_dot != null && _dot.activeSelf)
                    _dot.SetActive(false);
                return;
            }

            // The dot belongs to the screen's HUD, so it is made again after each scene change
            if (_dot == null)
            {
                _dot = CreateDot(__instance);
                _dotCamera = __instance.GetComponentInChildren<Camera>();
            }
            if (_dot == null)
                return;
            if (!_dot.activeSelf)
                _dot.SetActive(true);

            var camera = _dotCamera != null ? _dotCamera : Camera.main;
            if (camera == null)
                return;
            // In front of everything (meetings included), a little in from the top-left corner
            _dot.transform.position = AspectPosition.ComputeWorldPosition(camera, AspectPosition.EdgeAlignments.LeftTop,
                new Vector3(DotOffset.x, DotOffset.y, camera.nearClipPlane + 0.1f));
        }
        catch (Exception ex)
        {
            if (!_dotErrorLogged)
            {
                _dotErrorLogged = true;
                BAUPlugin.Logger.Error(ex, "AFK");
            }
        }
    }

    private static GameObject CreateDot(HudManager hud)
    {
        var dot = new GameObject("EBAU AFK Dot");
        dot.layer = hud.gameObject.layer;
        dot.transform.SetParent(hud.transform, false);
        var renderer = dot.AddComponent<SpriteRenderer>();
        renderer.sprite = DotSprite();
        renderer.sortingOrder = 32000;
        return dot;
    }

    // A red circle with a darker rim and soft edges, drawn once
    private static Sprite DotSprite()
    {
        if (_dotSprite != null)
            return _dotSprite;

        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        var fill = new Color(1f, 0.16f, 0.16f);
        var rim = new Color(0.45f, 0f, 0f);
        float centre = (size - 1) / 2f;
        float radius = size / 2f - 1.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre));
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                var colour = Color.Lerp(fill, rim, Mathf.Clamp01((distance - (radius - 7f)) / 2f));
                colour.a = alpha;
                texture.SetPixel(x, y, colour);
            }
        }
        texture.Apply();
        texture.hideFlags |= HideFlags.HideAndDontSave;

        _dotSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / DotSize);
        _dotSprite.hideFlags |= HideFlags.HideAndDontSave;
        return _dotSprite;
    }
}
