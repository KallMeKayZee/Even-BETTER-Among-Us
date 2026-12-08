using BetterAmongUs.Modules;
using BetterAmongUs.Utilities;
using InnerNet;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers;

internal static partial class GlitchedLobbyFinder
{
    #region Logging and messages

    private static void Log(string message) => BAUPlugin.Logger.Log(message, Tag, logConsole: false);

    private static void SetStatus(string text, bool log = true)
    {
        if (Status == text)
            return;

        Status = text;
        if (log)
            Log($"Attempt {_attempt}: {text}");
    }

    private static void ShowMessage(string text)
    {
        EnsureRunner();
        Head = "";
        Status = text;
        StatusVerdict = null;
        _hideAt = Time.realtimeSinceStartup + 6f;
        Log(text);
    }

    /// <summary>
    /// Tells you about the glitched lobby the same way the game tells you about anything else in a lobby:
    /// a notification on the left and a system message in the chat.
    /// </summary>
    private static void SendFoundMessage(bool inLobby, string summary)
    {
        try
        {
            BetterNotificationManager.Notify($"<b><color=#3EE07A>Glitched lobby found: {FoundCode}</color></b>", 10f);
        }
        catch (Exception ex)
        {
            Log($"Could not show the notification: {ex.Message}");
        }

        if (!inLobby)
            return;

        try
        {
            Utils.AddChatPrivate(
                $"<b><color=#3EE07A>Glitched lobby found</color></b>\n" +
                $"Code <b>{FoundCode}</b>\n" +
                $"<color=#BDBDBD>{summary}. The lobby stays open.</color>");
            Log("Sent the glitched lobby message to the chat.");
        }
        catch (Exception ex)
        {
            Log($"Could not send the chat message: {ex.Message}");
        }
    }

    #endregion

    #region Regions and state checks

    private static string RegionName(IRegionInfo? region)
    {
        if (region == null)
            return "?";

        try
        {
            return Utils.RemoveHtmlText(region.Name);
        }
        catch
        {
            return "?";
        }
    }

    /// <summary>
    /// The official region the lobbies are made on (North America unless the config says otherwise).
    /// </summary>
    private static IRegionInfo? FindTargetRegion()
    {
        string wanted = GlitchedLobbyFinderConfig.Region.Trim();
        var defaults = ServerManager.DefaultRegions;

        foreach (var region in defaults)
        {
            if (region != null && RegionName(region).Equals(wanted, StringComparison.OrdinalIgnoreCase))
                return region;
        }

        return defaults.Length > 0 ? defaults[0] : null;
    }

    private static void SetRegion(IRegionInfo region)
    {
        if (RegionName(ServerManager.Instance.CurrentRegion) == RegionName(region))
            return;

        Log($"Switching region to {RegionName(region)}.");
        ServerManager.Instance.SetRegion(region);
    }

    private static void RestoreRegion()
    {
        try
        {
            if (_startRegion == null)
                return;

            if (RegionName(ServerManager.Instance.CurrentRegion) != RegionName(_startRegion))
            {
                Log($"Restoring region {RegionName(_startRegion)}.");
                ServerManager.Instance.SetRegion(_startRegion);
            }
        }
        catch (Exception ex)
        {
            Log($"Could not restore the region: {ex.Message}");
        }
    }

    private static bool MainMenuReady()
    {
        return AmongUsClient.Instance != null
            && GameState.IsNotJoined
            && UnityEngine.Object.FindObjectOfType<MainMenuManager>() != null;
    }

    private static bool LobbyReady()
    {
        try
        {
            return AmongUsClient.Instance != null
                && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined
                && GameState.IsOnlineGame
                && GameStartManager.InstanceExists
                && PlayerControl.LocalPlayer != null
                && GetCode() != null;
        }
        catch
        {
            return false;
        }
    }

    private static string? GetCode()
    {
        try
        {
            string code = GameCode.IntToGameName(AmongUsClient.Instance.GameId);
            return !string.IsNullOrEmpty(code) && code.Length == 6 ? code : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool PopupShowing()
    {
        try
        {
            var popup = DisconnectPopup.Instance;
            return popup != null && popup.gameObject.activeInHierarchy;
        }
        catch
        {
            return false;
        }
    }

    private static string PopupText()
    {
        try
        {
            var popup = DisconnectPopup.Instance;
            return popup != null && popup._textArea != null ? Utils.RemoveHtmlText(popup._textArea.text) : "";
        }
        catch
        {
            return "";
        }
    }

    private static void DismissPopup()
    {
        try
        {
            var popup = DisconnectPopup.Instance;
            if (popup != null && popup.gameObject.activeInHierarchy)
            {
                string text = popup._textArea != null ? popup._textArea.text : "";
                Log($"Closing popup: {Utils.RemoveHtmlText(text)}");
                popup.gameObject.SetActive(false);
            }
        }
        catch
        {
            // Nothing to close
        }
    }

    #endregion

    #region Numbers we log and judge

    private static uint ReadAccountLevel()
    {
        try
        {
            return global::AmongUs.Data.DataManager.Player.Stats.Level;
        }
        catch
        {
            return 0;
        }
    }

    private static void LogLobbyLevel()
    {
        try
        {
            var me = PlayerControl.LocalPlayer;
            uint shown = me != null && me.Data != null ? me.Data.PlayerLevel : 0;
            Log($"Lobby {_code}: level shown for you {shown} (stored account level {ReadAccountLevel()}, first level {ProgressionManager.FirstLevel}).");
        }
        catch (Exception ex)
        {
            Log($"Could not read the lobby level: {ex.Message}");
        }
    }

    private static string VisualLevel(uint level)
    {
        try
        {
            return ProgressionManager.FormatVisualLevel(level);
        }
        catch
        {
            return (level + 1).ToString();
        }
    }

    /// <summary>
    /// Reads the XP result of the finished game, the same numbers the post game XP screen shows.
    /// Level 1 on that screen while your stored level is higher means the lobby is glitched.
    /// </summary>
    private static FinderVerdict Evaluate(out string detail, out string summary)
    {
        var xp = _xp;
        if (xp == null)
            xp = EndGameResult.CachedXpGrantResult;

        if (xp == null)
        {
            detail = "the game sent no XP result";
            summary = "no XP result from the game";
            return FinderVerdict.Inconclusive;
        }

        uint oldLevel = xp.OldLevel;
        uint newLevel = xp.NewLevel;
        uint real = _levelBefore;
        int first = ProgressionManager.FirstLevel;

        detail = $"XP screen: level {VisualLevel(oldLevel)} -> {VisualLevel(newLevel)} (raw {oldLevel} -> {newLevel}, +{xp.GrantedXp} XP), " +
                 $"stored account level {real} (shown as {VisualLevel(real)}), first level {first}, XP screen shown: {_xpScreenShown}";
        summary = $"XP screen level {VisualLevel(oldLevel)}, yours is {VisualLevel(real)}";

        if (real <= (uint)(first + 1))
        {
            detail += ". Your level is too low to tell a reset from normal";
            summary += " (too low to tell)";
            return FinderVerdict.Inconclusive;
        }

        bool shownAsFirst = oldLevel <= (uint)(first + 1);
        bool lowerThanReal = real > oldLevel + 1;
        return shownAsFirst && lowerThanReal ? FinderVerdict.Glitched : FinderVerdict.Normal;
    }

    /// <summary>
    /// Called by the AmongUsClient.OnGameEnd patch.
    /// </summary>
    internal static void OnGameEnd(EndGameResult result)
    {
        if (!Running)
            return;

        try
        {
            _xp = result.XpGrantResult;
            Log($"Game ended: reason={result.GameOverReason}, xpResult={(_xp != null ? "yes" : "no")}");
        }
        catch (Exception ex)
        {
            Log($"Could not read the end of game result: {ex.Message}");
        }

        _gotEnd = true;
    }

    private static bool ContinueButtonShowing()
    {
        try
        {
            var nav = UnityEngine.Object.FindObjectOfType<EndGameNavigation>();
            return nav != null && nav.ContinueButton != null && nav.ContinueButton.activeInHierarchy;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// True once the game's XP screen (level, XP bar and beans) is on screen.
    /// </summary>
    private static bool XpScreenShowing()
    {
        if (_xpScreenShown)
            return true;

        try
        {
            var nav = UnityEngine.Object.FindObjectOfType<EndGameNavigation>();
            if (nav != null && nav.ProgressionScreen != null && nav.ProgressionScreen.gameObject.activeInHierarchy)
            {
                _xpScreenShown = true;
                Log("XP screen is on screen.");
            }
        }
        catch
        {
            // Not there yet
        }

        return _xpScreenShown;
    }

    /// <summary>
    /// Does what the Continue button on the win/lose screen does: shows the XP screen.
    /// </summary>
    private static void PressContinue()
    {
        try
        {
            var nav = UnityEngine.Object.FindObjectOfType<EndGameNavigation>();
            if (nav == null)
                return;

            Log("Pressing Continue to open the XP screen.");
            nav.ShowProgression();
        }
        catch (Exception ex)
        {
            Log($"Continue failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Called when the game's own XP screen starts animating.
    /// </summary>
    internal static void OnXpScreen(ProgressionManager.XpGrantResult xp)
    {
        if (!Running || xp == null)
            return;

        _xpScreenShown = true;
        if (_xp == null)
            _xp = xp;

        Log($"XP screen opened: old level {VisualLevel(xp.OldLevel)}, new level {VisualLevel(xp.NewLevel)}, +{xp.GrantedXp} XP.");
    }

    #endregion

    #region Create Game screen helpers

    internal static CreateGameOptions? FindCreateScreen()
    {
        return UnityEngine.Object.FindObjectOfType<CreateGameOptions>(true);
    }

    internal static bool IsScreenOpen(CreateGameOptions screen)
    {
        try
        {
            return screen.gameObject.activeInHierarchy && screen.content != null && screen.content.activeInHierarchy;
        }
        catch
        {
            return false;
        }
    }

    private static string ButtonText(PassiveButton button)
    {
        var text = button.GetComponentInChildren<TMP_Text>(true);
        return text != null && text.text != null ? Utils.RemoveHtmlText(text.text).Trim() : "";
    }

    /// <summary>
    /// Finds the game's own Create Game button on the Create Game screen.
    /// </summary>
    internal static PassiveButton? FindCreateButton(CreateGameOptions screen)
    {
        PassiveButton? byName = null;

        foreach (var button in screen.GetComponentsInChildren<PassiveButton>(true))
        {
            if (button == null || button.name == FindButtonName)
                continue;

            string text = ButtonText(button);
            if (text.Equals("Create Game", StringComparison.OrdinalIgnoreCase) || text.Equals("Create", StringComparison.OrdinalIgnoreCase))
                return button;

            if (byName == null && button.name.IndexOf("Create", StringComparison.OrdinalIgnoreCase) >= 0
                && button.name.IndexOf("Map", StringComparison.OrdinalIgnoreCase) < 0)
                byName = button;
        }

        return byName;
    }

    /// <summary>
    /// Logs every button on the Create Game screen once, so the log shows where things are.
    /// </summary>
    internal static void DumpCreateScreen(CreateGameOptions screen)
    {
        if (_dumped)
            return;

        _dumped = true;
        try
        {
            foreach (var button in screen.GetComponentsInChildren<PassiveButton>(true))
            {
                if (button == null)
                    continue;

                var t = button.transform;
                Log($"Create screen button: name='{button.name}' text='{ButtonText(button)}' parent='{t.parent.name}' " +
                    $"localPos={t.localPosition} localScale={t.localScale} active={button.gameObject.activeInHierarchy}");
            }
        }
        catch (Exception ex)
        {
            Log($"Could not dump the Create Game screen: {ex.Message}");
        }
    }

    #endregion

    #region Overlay state (drawn by GlitchedLobbyFinderOverlay)

    /// <summary>True while the status panel should be on screen.</summary>
    internal static bool OverlayVisible => Running || ShowFoundBanner || Time.realtimeSinceStartup < _hideAt;

    #endregion
}
