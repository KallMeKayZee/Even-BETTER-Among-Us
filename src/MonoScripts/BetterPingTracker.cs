using BetterAmongUs.Attributes;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Generated;
using BetterAmongUs.Modules;
using BetterAmongUs.Patches.Gameplay.UI.Chat;
using BetterAmongUs.Utilities;
using System.Text;
using TMPro;
using UnityEngine;
using static BetterAmongUs.Patches.Gameplay.LobbyPatch;

namespace BetterAmongUs.MonoScripts;

/// <summary>
/// Provides enhanced ping tracking and display functionality with additional information.
/// Extends the default Among Us ping tracker with custom features.
/// </summary>
[RegisterInIl2Cpp]
internal sealed class BetterPingTracker : MonoBehaviour
{
    /// <summary>
    /// Gets the singleton instance of the BetterPingTracker.
    /// </summary>
    /// <value>The current instance, or null if not initialized.</value>
    internal static BetterPingTracker? Instance { get; private set; }

    private AspectPosition? aspectPosition;
    private TextMeshPro? text;

    /// <summary>
    /// Initializes the BetterPingTracker with the required UI components.
    /// </summary>
    /// <param name="pingText">The TextMeshPro component for displaying ping information.</param>
    /// <param name="pingAspectPosition">The AspectPosition component for positioning the display.</param>
    internal void SetUp(TextMeshPro pingText, AspectPosition pingAspectPosition)
    {
        if (Instance != null)
            return;

        if (pingText == null || pingAspectPosition == null)
        {
            BAUPlugin.Logger.Error("BetterPingTracker.SetUp() called with null parameters!");
            return;
        }

        Instance = this;
        text = pingText;
        aspectPosition = pingAspectPosition;
    }

    /// <summary>
    /// Updates the ping tracker display every frame.
    /// </summary>
    private void Update()
    {
        if (aspectPosition == null || text == null)
            return;

        aspectPosition.Alignment = AspectPosition.EdgeAlignments.RightTop;
        text.outlineWidth = 0.3f;

        StringBuilder sb = new();

        // Check AmongUsClient.Instance
        if (AmongUsClient.Instance != null && !GameState.IsFreePlay)
        {
            string pingColor = Utils.Color32ToHex(Utils.LerpColor([Color.green, Color.yellow, new Color(1f, 0.5f, 0f), Color.red], (25, 250), AmongUsClient.Instance.Ping));
            sb.AppendFormat("{0}: <b>{1}</b>\n", TranslationStrings.Ping.LocalizedString.ToUpper(), $"<{pingColor}>{AmongUsClient.Instance.Ping}</color>");
        }

        if (GameState.IsLobby && GameState.IsHost && GameState.IsVanillaServer && !GameState.IsLocalGame)
        {
            string timeColor = Utils.Color32ToHex(Utils.LerpColor([Color.green, Color.yellow, new Color(1f, 0.5f, 0f), Color.red], (0, 300), lobbyTimer, true));
            sb.AppendFormat("{0}: <b>{1}</b>\n", TranslationStrings.Timer.LocalizedString.ToUpper(), $"<{timeColor}>{lobbyTimerDisplay}</color>");
        }

        // Watermark (mod name/version + GitHub link) removed

        if (BAUConfigs.ShowFPS.Value)
        {
            float FPSNum = 1.0f / Time.deltaTime;
            sb.AppendFormat("<color=#0dff00><size=75%>FPS: <b>{0}</b></size></color>\n", (int)FPSNum);
        }

        // Add Host Info if not in lobby
        if (GameState.IsInGamePlay && !GameState.IsFreePlay && AmongUsClient.Instance != null && !GameState.IsMeeting)
        {
            var hostInfo = AmongUsClient.Instance.GetHost();
            if (hostInfo != null && hostInfo.Character != null)
            {
                sb.AppendFormat("<size=75%>{0}: {1}</size>\n", TranslationStrings.Host.LocalizedString, hostInfo.Character.GetPlayerNameAndColor());
            }
        }

        text?.SetText(sb.ToString());

        // Place the ping right next to the top-right HUD buttons
        PositionNextToHudButtons();
    }

    private const float ButtonGap = 0.15f;

    /// <summary>
    /// Moves the ping display so its right edge sits just left of the leftmost
    /// visible top-right HUD button (match info, settings, map). Falls back to the
    /// original fixed offsets when no button is found.
    /// </summary>
    private void PositionNextToHudButtons()
    {
        if (aspectPosition == null || text == null)
            return;

        float? leftEdge = GetTopRightButtonsLeftEdge();
        if (leftEdge == null)
        {
            aspectPosition.DistanceFromEdge = ChatPatch.IsChatVisible
                ? new Vector3(4.6f, 0.1f, -5)
                : new Vector3(4f, 0.1f, -5);
            return;
        }

        text.ForceMeshUpdate();
        var bounds = text.textBounds;
        if (bounds.size.x <= 0f)
            return;

        float textRight = text.transform.TransformPoint(bounds.max).x;
        float delta = (leftEdge.Value - ButtonGap) - textRight;
        if (Mathf.Abs(delta) < 0.005f)
            return;

        // RightTop alignment: a smaller distance from the edge moves the text right
        var dist = aspectPosition.DistanceFromEdge;
        aspectPosition.DistanceFromEdge = new Vector3(Mathf.Max(0.2f, dist.x - delta), 0.1f, dist.z);
        aspectPosition.AdjustPosition();
    }

    // Cached relative to the HUD camera, so it stays correct while the camera follows the player
    private static float? _cachedLeftEdgeFromCamera;
    private static float _nextScanTime;
    private static Camera? _hudCamera;

    private static Camera? GetHudCamera()
    {
        if (_hudCamera == null && HudManager.InstanceExists)
        {
            _hudCamera = HudManager.Instance.GetComponentInChildren<Camera>();
            if (_hudCamera == null)
                _hudCamera = Camera.main;
        }
        return _hudCamera;
    }

    private static float? GetTopRightButtonsLeftEdge()
    {
        var cam = GetHudCamera();
        if (cam == null)
            return null;

        float camX = cam.transform.position.x;
        if (Time.unscaledTime >= _nextScanTime)
        {
            _nextScanTime = Time.unscaledTime + 0.25f;
            float? scanned = ScanTopRightButtons();
            _cachedLeftEdgeFromCamera = scanned == null ? null : scanned.Value - camX;
        }

        return _cachedLeftEdgeFromCamera == null ? null : _cachedLeftEdgeFromCamera.Value + camX;
    }

    private static float? ScanTopRightButtons()
    {
        if (!HudManager.InstanceExists)
            return null;

        var hud = HudManager.Instance;
        var cam = GetHudCamera();
        if (cam == null)
            return null;

        float topY = cam.transform.position.y + cam.orthographicSize;
        float centerX = cam.transform.position.x;
        float? minX = null;

        void Consider(Collider2D? collider)
        {
            if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
                return;

            var b = collider.bounds;
            if (b.size.x <= 0f || b.size.x > 2.5f || b.size.y > 2.5f)
                return; // skip empty or large panel hitboxes
            if (b.center.y < topY - 0.9f || b.center.x < centerX)
                return; // only the button row in the top-right

            if (minX == null || b.min.x < minX)
                minX = b.min.x;
        }

        // Every clickable thing in the HUD's top-right row (chat, settings, map, match info, ...)
        foreach (var collider in hud.GetComponentsInChildren<Collider2D>(false))
            Consider(collider);

        // Make sure the known buttons are included even if they live outside the HUD hierarchy
        if (hud.Chat != null && hud.Chat.chatButton != null)
            Consider(hud.Chat.chatButton.GetComponentInChildren<Collider2D>());
        if (hud.MatchInfoButton != null)
            Consider(hud.MatchInfoButton.GetComponentInChildren<Collider2D>());
        if (hud.SettingsButton != null)
            Consider(hud.SettingsButton.GetComponentInChildren<Collider2D>());
        if (hud.MapButton != null)
            Consider(hud.MapButton.GetComponentInChildren<Collider2D>());

        return minX;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}