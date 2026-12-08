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
            Log(text);
    }

    private static void ShowMessage(string text)
    {
        EnsureRunner();
        Status = text;
        Detail = "";
        _hideAt = Time.realtimeSinceStartup + 8f;
        Log(text);
    }

    private static void TryNotify(string text)
    {
        try
        {
            BetterNotificationManager.Notify(text, 8f);
        }
        catch
        {
            // The toast needs the HUD camera, the overlay shows the message anyway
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

    private static IRegionInfo? FindAuglRegion()
    {
        foreach (var region in ServerManager.Instance.AvailableRegions)
        {
            if (region == null)
                continue;

            if (RegionName(region).IndexOf("AUGL", StringComparison.OrdinalIgnoreCase) >= 0)
                return region;
        }

        return null;
    }

    private static IRegionInfo? FindOfficialRegion()
    {
        string wanted = GlitchedLobbyFinderConfig.OfficialRegion.Trim();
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

    private static bool NeedSignIn()
    {
        return _lastSignIn <= 0f || Time.realtimeSinceStartup - _lastSignIn > GlitchedLobbyFinderConfig.SignInRefreshSeconds;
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

    private static bool EndingMatches(string code)
    {
        if (code.Length != 6)
            return false;

        var custom = GlitchedLobbyFinderConfig.GetCustomEndings();
        if (custom != null)
            return custom.Contains(code.Substring(2).ToUpperInvariant());

        return GlitchedLobbyCodes.IsGlitched(code) == true;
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

    private static void LogToken(string when)
    {
        try
        {
            var manager = HttpMatchmakerManager.Instance;
            if (manager == null)
                return;

            var token = manager.token;
            if (token == null)
            {
                Log($"Matchmaker token ({when}): none");
                return;
            }

            string expires = token.Content != null ? token.Content.ExpiresAt.ToString() : "?";
            Log($"Matchmaker token ({when}): valid={token.IsValid}, expires={expires}");
        }
        catch (Exception ex)
        {
            Log($"Could not read the matchmaker token: {ex.Message}");
        }
    }

    private static void LogLobbyLevel()
    {
        try
        {
            var me = PlayerControl.LocalPlayer;
            uint shown = me != null && me.Data != null ? me.Data.PlayerLevel : 0;
            Log($"Level shown for you in this lobby: {shown} (stored account level {ReadAccountLevel()}, first level {ProgressionManager.FirstLevel}).");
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
            return level.ToString();
        }
    }

    /// <summary>
    /// Reads the XP result of the finished game, the same numbers the post game XP screen shows.
    /// Level 1 on that screen while your stored level is higher means the lobby is glitched.
    /// </summary>
    private static FinderVerdict Evaluate(out string detail)
    {
        var xp = _xp;
        if (xp == null)
            xp = EndGameResult.CachedXpGrantResult;

        if (xp == null)
        {
            detail = "the game sent no XP result";
            return FinderVerdict.Inconclusive;
        }

        uint oldLevel = xp.OldLevel;
        uint newLevel = xp.NewLevel;
        uint real = _levelBefore;
        int first = ProgressionManager.FirstLevel;

        detail = $"XP screen: level {VisualLevel(oldLevel)} -> {VisualLevel(newLevel)} (raw {oldLevel} -> {newLevel}, +{xp.GrantedXp} XP), " +
                 $"stored account level {real}, first level {first}";

        if (real <= (uint)(first + 1))
        {
            detail += ". Your level is too low to tell a reset from normal";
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

    /// <summary>
    /// Called when the game's own XP screen starts animating (diagnostics only).
    /// </summary>
    internal static void LogXpScreen(ProgressionManager.XpGrantResult xp)
    {
        if (!Running || xp == null)
            return;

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

    /// <summary>True while the status box should be on screen.</summary>
    internal static bool OverlayVisible => Running || ShowFoundBanner || Time.realtimeSinceStartup < _hideAt;

    #endregion
}
