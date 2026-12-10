using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// The Auto Farm window (Level Farm, Settings and Platform tabs) and the Stop button. The window opens when you press
/// Auto Farm on the Create Game screen and closes with its X button; you move it by dragging its top bar
/// (it comes back where you left it). Starting the farm hides it, and only while the farm runs Del shows
/// and hides it. The Stop button in the bottom left ends the farm and goes back to the main menu.
/// </summary>
internal static class AutoFarmMenu
{
    private const float W = 8.4f;
    private const float H = 5.65f;
    private const float TitleHeight = 0.6f;
    private const float Row = 0.37f;

    private static readonly string[] Regions = { "North America", "Europe", "Asia" };

    private static bool _shown;
    private static bool _built;
    private static GameObject? _window;
    private static GameObject? _farmTab;
    private static GameObject? _settingsTab;
    private static GameObject? _platformTab;
    private static GameObject? _stopGroup;
    private static readonly List<FarmWidget> _farmWidgets = [];
    private static readonly List<FarmWidget> _settingsWidgets = [];
    private static readonly List<FarmWidget> _platformWidgets = [];
    private static readonly List<FarmWidget> _chrome = [];
    private static FarmButton? _stopButton;
    private static FarmLabel? _stopCaption;
    private const int FarmTabIndex = 0, SettingsTabIndex = 1, PlatformTabIndex = 2;
    private static int _tab;
    private static bool _dragging;
    private static Vector2 _dragOffset;
    private static Vector2 _position;
    private static bool _blockingGameInput;

    internal static bool Visible => _shown && AutoFarm.Armed;

    internal static void Show()
    {
        _shown = true;
    }

    internal static void Hide()
    {
        _shown = false;
        _dragging = false;
        FarmTextField.Unfocus();
        FarmStepper.StopEditing();
    }

    /// <summary>True while a text field or a number is being typed in (keys belong to it then).</summary>
    private static bool Typing => FarmTextField.Focused != null || FarmStepper.Editing != null;

    /// <summary>Called every frame by the runner.</summary>
    internal static void Update()
    {
        if (!AutoFarm.Armed && !AutoFarm.Running)
        {
            if (_window != null && _window.activeSelf)
                _window.SetActive(false);
            if (_stopGroup != null && _stopGroup.activeSelf)
                _stopGroup.SetActive(false);
            ReleaseGameInput();
            return;
        }

        if (!FarmUi.Ensure() || FarmUi.Root == null)
            return;

        if (!_built)
            Build();

        // Del works only while the farm runs; at any other time it does nothing
        if (AutoFarm.Running && !Typing && Input.GetKeyDown(KeyCode.Delete))
        {
            if (_shown)
                Hide();
            else
                Show();
            FarmUi.PlayClick();
        }

        bool windowOn = Visible;
        if (_window!.activeSelf != windowOn)
            _window.SetActive(windowOn);

        bool stopOn = AutoFarm.Running;
        if (_stopGroup!.activeSelf != stopOn)
            _stopGroup.SetActive(stopOn);

        var mouse = FarmUi.Mouse;
        bool overUi = false;
        var input = new FarmInput { Mouse = mouse, Down = Input.GetMouseButtonDown(0), Held = Input.GetMouseButton(0), Up = Input.GetMouseButtonUp(0) };

        if (windowOn)
        {
            ClampPosition();
            _window.transform.localPosition = new Vector3(_position.x, _position.y, 0f);
            overUi |= Mathf.Abs(mouse.x - _position.x) <= W / 2f && Mathf.Abs(mouse.y - _position.y) <= H / 2f;
            UpdateWindow(input);
        }

        if (stopOn)
        {
            var stopPos = StopPosition();
            _stopGroup.transform.localPosition = new Vector3(stopPos.x, stopPos.y, 0f);
            var local = new FarmInput { Mouse = mouse - stopPos, Down = input.Down && !input.Used, Held = input.Held, Up = input.Up };
            _stopButton!.Update(local);
            _stopCaption!.Update(local);
            overUi |= _stopButton.Contains(mouse - stopPos);
        }

        if (overUi || _dragging || Typing)
            BlockGameInput();
        else
            ReleaseGameInput();
    }

    #region Building

    private static Vector2 StopPosition() => new(-FarmUi.HalfWidth + 1.15f, -FarmUi.HalfHeight + 0.62f);

    private static void Build()
    {
        _built = true;
        var root = FarmUi.Root!.transform;

        _position = new Vector2(AutoFarmConfig.MenuX, AutoFarmConfig.MenuY);

        // Window
        _window = FarmUi.Group(root, "AutoFarmWindow");
        var outline = FarmUi.Box(_window.transform, "Outline", 1000, FarmUi.Outline);
        outline.transform.localPosition = new Vector3(0f, 0f, 0.3f);
        FarmUi.SetSize(outline, new Vector2(W, H));
        var fill = FarmUi.Box(_window.transform, "Fill", 1001, FarmUi.PanelFill);
        fill.transform.localPosition = new Vector3(0f, 0f, 0.25f);
        FarmUi.SetSize(fill, new Vector2(W - 0.06f, H - 0.06f));
        var titleBar = FarmUi.Box(_window.transform, "TitleBar", 1002, new Color(0.2f, 0.2f, 0.22f, 1f));
        titleBar.transform.localPosition = new Vector3(0f, H / 2f - TitleHeight / 2f - 0.03f, 0.2f);
        FarmUi.SetSize(titleBar, new Vector2(W - 0.06f, TitleHeight));

        var wt = _window.transform;
        float top = H / 2f;
        _chrome.Add(new FarmLabel(wt, new Vector2(-W / 2f + 0.3f, top - TitleHeight / 2f - 0.03f), 2.5f, "AUTO FARM", bold: true));
        _chrome.Add(new FarmLabel(wt, new Vector2(-W / 2f + 2.25f, top - TitleHeight / 2f - 0.03f), 1.55f,
            "<color=#A8A8B4>Drag this bar to move · Del shows/hides it while farming</color>"));
        _chrome.Add(new FarmButton(wt, new Vector2(W / 2f - 0.42f, top - TitleHeight / 2f - 0.03f), new Vector2(0.46f, 0.42f), "X", Hide, 2f, false));

        float tabsY = top - TitleHeight - 0.38f;
        _chrome.Add(new FarmButton(wt, new Vector2(-W / 2f + 1.3f, tabsY), new Vector2(2.1f, 0.42f), "LEVEL FARM", () => _tab = FarmTabIndex, 1.85f)
        { Highlighted = () => _tab == FarmTabIndex });
        _chrome.Add(new FarmButton(wt, new Vector2(-W / 2f + 3.5f, tabsY), new Vector2(2.1f, 0.42f), "SETTINGS", () => _tab = SettingsTabIndex, 1.85f)
        { Highlighted = () => _tab == SettingsTabIndex });
        _chrome.Add(new FarmButton(wt, new Vector2(-W / 2f + 5.7f, tabsY), new Vector2(2.1f, 0.42f), "PLATFORM", () => _tab = PlatformTabIndex, 1.85f)
        { Highlighted = () => _tab == PlatformTabIndex });

        _farmTab = FarmUi.Group(wt, "LevelFarmTab");
        _settingsTab = FarmUi.Group(wt, "SettingsTab");
        _platformTab = FarmUi.Group(wt, "PlatformTab");
        float contentTop = tabsY - 0.5f;
        BuildFarmTab(_farmTab.transform, contentTop);
        BuildSettingsTab(_settingsTab.transform, contentTop);
        BuildPlatformTab(_platformTab.transform, contentTop);

        // Stop button, bottom left
        _stopGroup = FarmUi.Group(root, "AutoFarmStop");
        _stopButton = new FarmButton(_stopGroup.transform, Vector2.zero, new Vector2(1.9f, 0.62f), "STOP", AutoFarm.StopByUser, 2.6f, false, FarmUi.Red);
        _stopCaption = new FarmLabel(_stopGroup.transform, new Vector2(-0.95f, 0.55f), 1.5f, "",
            () => $"<b>AUTO FARM</b>  <color=#C8C8D0>{AutoFarm.Status}</color>", align: TextAlignmentOptions.Left);
        _stopGroup.SetActive(false);
        _window.SetActive(false);
    }

    private static void BuildFarmTab(Transform t, float y0)
    {
        float lx = -W / 2f + 0.3f;
        const float lw = 3.85f;
        float rx = 0.25f;
        const float rw = 3.8f;
        float y = y0;
        var w = _farmWidgets;

        var start = new FarmButton(t, new Vector2(lx + lw / 2f, y - 0.05f), new Vector2(lw, 0.52f), "START AUTO FARM", () =>
        {
            if (AutoFarm.Running)
                AutoFarm.StopByUser();
            else
                AutoFarm.Start();
        }, 2.3f, true, FarmUi.Green)
        {
            LabelSource = () => AutoFarm.Running ? "STOP AUTO FARM" : "START AUTO FARM"
        };
        w.Add(start);
        y -= Row + 0.12f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.6f, "", () => $"<color=#C8C8D0>{AutoFarm.Status}</color>"));
        y -= Row;
        w.Add(new FarmProgressBar(t, new Vector2(lx, y), lw, () => AutoFarm.Running ? AutoFarm.Progress : 0f, ProgressText));
        y -= Row;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.65f, "", () => $"Matches <b>{AutoFarm.Matches}</b>   Level-ups <b>{AutoFarm.LevelUps}</b>"));
        y -= Row;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.6f, "", () => AutoFarm.LastResult.Length > 0 ? $"Last: {AutoFarm.LastResult}" : "<color=#A8A8B4>Last: none yet</color>"));
        y -= Row + 0.08f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.75f, "ESTIMATE", bold: true, color: FarmUi.Yellow));
        y -= Row;
        w.Add(new FarmStepper(t, new Vector2(lx, y), lw, "XP to level up", () => AutoFarmConfig.XpNeeded.ToString(),
            d => AutoFarmConfig.XpNeeded += d, v => { if (int.TryParse(v, out int n)) AutoFarmConfig.XpNeeded = n; }));
        y -= Row;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.55f, "", () =>
            $"<color=#A8A8B4>Measured {AutoFarmConfig.XpPerKill:0.00000} XP per kill · next match {AutoFarmConfig.TargetKills():N0} kills</color>"));
        y -= Row;
        w.Add(new FarmStepper(t, new Vector2(lx, y), lw, "Kills per match", () => AutoFarmConfig.KillsPerMatch > 0 ? $"{AutoFarmConfig.KillsPerMatch:N0}" : "auto",
            d => AutoFarmConfig.KillsPerMatch = Math.Clamp(AutoFarmConfig.KillsPerMatch + d * 1000, 0, 1000000),
            v => { if (long.TryParse(v, out long n)) AutoFarmConfig.KillsPerMatch = (int)Math.Clamp(n, 0, 1000000); }));
        y -= Row;
        w.Add(new FarmStepper(t, new Vector2(lx, y), lw, "Kills while unknown", () => $"{AutoFarmConfig.KillsWhileUnknown:N0}",
            d => AutoFarmConfig.KillsWhileUnknown += d * 1000,
            v => { if (long.TryParse(v, out long n)) AutoFarmConfig.KillsWhileUnknown = (int)Math.Clamp(n, 1000, 1000000); }));
        y -= Row + 0.05f;
        w.Add(new FarmButton(t, new Vector2(lx + 1.0f, y), new Vector2(2.0f, 0.4f), "RESET LEARNED", AutoFarmConfig.ResetLearned, 1.7f));

        // Right column
        y = y0;
        w.Add(new FarmLabel(t, new Vector2(rx, y), 1.75f, "LEARNING", bold: true, color: FarmUi.Yellow));
        y -= Row;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Learn from each match's XP", () => AutoFarmConfig.Learn, v => AutoFarmConfig.Learn = v));
        y -= Row;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Try fewer kills after a level-up", () => AutoFarmConfig.TryFewer, v => AutoFarmConfig.TryFewer = v));
        y -= Row;
        w.Add(new FarmSlider(t, new Vector2(rx, y), rw, "Fewer by", 1f, 20f, 1f, () => AutoFarmConfig.TryFewerPercent,
            v => AutoFarmConfig.TryFewerPercent = (int)v, v => $"{v:0}%"));
        y -= Row;
        w.Add(new FarmSlider(t, new Vector2(rx, y), rw, "Safety margin", 0f, 100f, 5f, () => AutoFarmConfig.MarginPercent,
            v => AutoFarmConfig.MarginPercent = (int)v, v => $"{v:0}%"));
        y -= Row + 0.08f;
        w.Add(new FarmLabel(t, new Vector2(rx, y), 1.75f, "LOOP", bold: true, color: FarmUi.Yellow));
        y -= Row;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Play Again in the same lobby", () => AutoFarmConfig.PlayAgain, v => AutoFarmConfig.PlayAgain = v));
        y -= Row;
        w.Add(new FarmSlider(t, new Vector2(rx, y), rw, "Lobby wait", 0f, 10f, 0.5f, () => AutoFarmConfig.LobbyWait,
            v => AutoFarmConfig.LobbyWait = v, v => $"{v:0.#}s"));
        y -= Row;
        w.Add(new FarmSlider(t, new Vector2(rx, y), rw, "Intro wait", 2f, 15f, 0.5f, () => AutoFarmConfig.IntroWait,
            v => AutoFarmConfig.IntroWait = v, v => $"{v:0.#}s"));
        y -= Row;
        w.Add(new FarmSlider(t, new Vector2(rx, y), rw, "XP result wait", 3f, 30f, 1f, () => AutoFarmConfig.XpWait,
            v => AutoFarmConfig.XpWait = v, v => $"{v:0}s"));
        y -= Row;
        w.Add(new FarmStepper(t, new Vector2(rx, y), rw, "Stop after matches", () => AutoFarmConfig.StopAfter == 0 ? "never" : AutoFarmConfig.StopAfter.ToString(),
            d => AutoFarmConfig.StopAfter = Math.Max(0, AutoFarmConfig.StopAfter + d),
            v => { if (int.TryParse(v, out int n)) AutoFarmConfig.StopAfter = n; }));
    }

    private static void BuildSettingsTab(Transform t, float y0)
    {
        float lx = -W / 2f + 0.3f;
        const float lw = 3.85f;
        float rx = 0.25f;
        const float rw = 3.8f;
        float y = y0;
        var w = _settingsWidgets;

        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.75f, "CUSTOM SERVER", bold: true, color: FarmUi.Yellow));
        y -= Row;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.55f, "<color=#A8A8B4>The farm makes its lobbies on this server, so</color>"));
        y -= Row * 0.75f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.55f, "<color=#A8A8B4>every new lobby lands on the same one.</color>"));
        y -= Row;
        w.Add(new FarmToggle(t, new Vector2(lx, y), lw, "Use custom server", () => AutoFarmConfig.UseCustomServer,
            v => AutoFarmConfig.UseCustomServer = v));
        y -= Row + 0.04f;
        w.Add(new FarmTextField(t, new Vector2(lx, y), lw, "Server IP", 2.3f, () => AutoFarmConfig.ServerIp, v => AutoFarmConfig.ServerIp = v,
            c => char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == ':', 64));
        y -= Row + 0.04f;
        w.Add(new FarmTextField(t, new Vector2(lx, y), lw, "Server port", 1.2f, () => AutoFarmConfig.ServerPort.ToString(),
            v => { if (int.TryParse(v, out int p)) AutoFarmConfig.ServerPort = p; }, char.IsDigit, 5));
        y -= Row + 0.04f;
        w.Add(new FarmToggle(t, new Vector2(lx, y), lw, "Force DTLS", () => AutoFarmConfig.ForceDtls, v => AutoFarmConfig.ForceDtls = v));
        y -= Row + 0.04f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.75f, "Region"));
        var region = new FarmButton(t, new Vector2(lx + lw - 1.1f, y), new Vector2(2.2f, 0.38f), "", NextRegion, 1.75f, false)
        {
            LabelSource = () => AutoFarmConfig.Region
        };
        w.Add(region);
        y -= Row + 0.12f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.75f, "MENU", bold: true, color: FarmUi.Yellow));
        y -= Row;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.5f, "<b>Del</b> shows or hides it while the farm runs."));
        y -= Row * 0.75f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.5f, "Click a number to type it. <b>STOP</b> ends the farm."));

        // Right column: running unattended
        y = y0;
        w.Add(new FarmLabel(t, new Vector2(rx, y), 1.75f, "RELIABILITY", bold: true, color: FarmUi.Yellow));
        y -= Row;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Keep the PC awake", () => AutoFarmConfig.KeepAwake,
            v => AutoFarmConfig.KeepAwake = v));
        y -= Row + 0.04f;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Raise kills after a miss", () => AutoFarmConfig.RaiseAfterMiss,
            v => AutoFarmConfig.RaiseAfterMiss = v));
        y -= Row + 0.04f;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Never stop on errors", () => AutoFarmConfig.RetryForever,
            v => AutoFarmConfig.RetryForever = v));
        y -= Row + 0.04f;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Resume after a game restart", () => AutoFarmConfig.ResumeAfterRestart,
            v => AutoFarmConfig.ResumeAfterRestart = v));
        y -= Row + 0.04f;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Restart the game if stuck", () => AutoFarmConfig.RestartGame,
            v => AutoFarmConfig.RestartGame = v));
        y -= Row + 0.04f;
        w.Add(new FarmSlider(t, new Vector2(rx, y), rw, "Hold each match", 32f, 300f, 4f, () => AutoFarmConfig.MinMatchSeconds,
            v => AutoFarmConfig.MinMatchSeconds = Mathf.RoundToInt(v), v => $"{v:0}s"));
        y -= Row + 0.04f;
        w.Add(new FarmStepper(t, new Vector2(rx, y), rw, "Most kills", () => $"{AutoFarmConfig.MaxKills:N0}",
            d => AutoFarmConfig.MaxKills += d * 10000,
            v => { if (long.TryParse(v, out long n)) AutoFarmConfig.MaxKills = (int)Math.Clamp(n, 10000, 1000000); }));
    }

    private static void BuildPlatformTab(Transform t, float y0)
    {
        float lx = -W / 2f + 0.3f;
        const float lw = 3.85f;
        float rx = 0.25f;
        const float rw = 3.8f;
        float y = y0;
        var w = _platformWidgets;

        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.75f, "PLATFORM SPOOF", bold: true, color: FarmUi.Yellow));
        y -= Row;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.55f, "<color=#A8A8B4>SickoMenu's Spoof Platform. The game sends its</color>"));
        y -= Row * 0.75f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.55f, "<color=#A8A8B4>platform when it connects: changes count from</color>"));
        y -= Row * 0.75f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.55f, "<color=#A8A8B4>the next lobby.</color>"));
        y -= Row;
        w.Add(new FarmToggle(t, new Vector2(lx, y), lw, "Spoof platform", () => AutoFarmConfig.SpoofPlatform, v => AutoFarmConfig.SpoofPlatform = v));
        y -= Row + 0.04f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.75f, "Platform"));
        const float arrow = 0.38f;
        const float nameWidth = 1.9f;
        float rightArrow = lx + lw - arrow / 2f;
        float nameCenter = rightArrow - arrow / 2f - 0.06f - nameWidth / 2f;
        float leftArrow = nameCenter - nameWidth / 2f - 0.06f - arrow / 2f;
        w.Add(new FarmButton(t, new Vector2(leftArrow, y), new Vector2(arrow, arrow), "<", () => PlatformSpoof.Cycle(-1), 1.9f, false));
        w.Add(new FarmButton(t, new Vector2(nameCenter, y), new Vector2(nameWidth, arrow), "", () => PlatformSpoof.Cycle(1), 1.75f, false)
        {
            LabelSource = () => PlatformSpoof.NameOf(AutoFarmConfig.SpoofPlatformTo)
        });
        w.Add(new FarmButton(t, new Vector2(rightArrow, y), new Vector2(arrow, arrow), ">", () => PlatformSpoof.Cycle(1), 1.9f, false));
        y -= Row + 0.04f;
        w.Add(new FarmToggle(t, new Vector2(lx, y), lw, "Also in lobbies you make or join", () => AutoFarmConfig.SpoofOutsideFarm,
            v => AutoFarmConfig.SpoofOutsideFarm = v));
        y -= Row + 0.08f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.6f, "", () => AutoFarmConfig.SpoofPlatform
            ? $"Sends <b>{PlatformSpoof.NameOf(AutoFarmConfig.SpoofPlatformTo)}</b>" + (PlatformSpoof.UsesPsnId(AutoFarmConfig.SpoofPlatformTo) || PlatformSpoof.UsesXboxId(AutoFarmConfig.SpoofPlatformTo) ? $", {PlatformSpoof.ConsoleIdText()}" : "")
            : "<color=#A8A8B4>Off: your real platform is sent.</color>"));
        y -= Row * 0.75f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.6f, "", () => !AutoFarmConfig.SpoofPlatform ? ""
            : AutoFarmConfig.SpoofOutsideFarm ? "<color=#C8C8D0>in every lobby you create or join.</color>" : "<color=#C8C8D0>in the Auto Farm's lobbies only.</color>"));
        y -= Row + 0.04f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.5f, "<color=#A8A8B4>Other BetterAmongUs hosts flag a console with</color>"));
        y -= Row * 0.75f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.5f, "<color=#A8A8B4>ID 0 as a spoofer. In your own lobbies you are</color>"));
        y -= Row * 0.75f;
        w.Add(new FarmLabel(t, new Vector2(lx, y), 1.5f, "<color=#A8A8B4>the host, and EBAU never checks you yourself.</color>"));

        // Right column
        y = y0;
        w.Add(new FarmLabel(t, new Vector2(rx, y), 1.75f, "CONSOLE ID", bold: true, color: FarmUi.Yellow));
        y -= Row;
        w.Add(new FarmLabel(t, new Vector2(rx, y), 1.55f, "<color=#A8A8B4>PlayStation sends a PSN ID, Xbox and MS Store</color>"));
        y -= Row * 0.75f;
        w.Add(new FarmLabel(t, new Vector2(rx, y), 1.55f, "<color=#A8A8B4>an Xbox ID. SickoMenu sends 0.</color>"));
        y -= Row;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Random ID instead of 0", () => AutoFarmConfig.RandomConsoleId,
            v => { AutoFarmConfig.RandomConsoleId = v; if (!v) AutoFarmConfig.NewIdEachLobby = false; }));
        y -= Row + 0.04f;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "New ID for every lobby", () => AutoFarmConfig.NewIdEachLobby,
            v => { AutoFarmConfig.NewIdEachLobby = v; if (v) AutoFarmConfig.RandomConsoleId = true; }));
        y -= Row;
        w.Add(new FarmLabel(t, new Vector2(rx, y), 1.65f, "", PlatformSpoof.ConsoleIdText));
        y -= Row + 0.04f;
        w.Add(new FarmButton(t, new Vector2(rx + 1.0f, y), new Vector2(2.0f, 0.4f), "NEW RANDOM ID", PlatformSpoof.NewRandomIds, 1.7f));
        y -= Row + 0.12f;
        w.Add(new FarmLabel(t, new Vector2(rx, y), 1.75f, "PLATFORM NAME", bold: true, color: FarmUi.Yellow));
        y -= Row;
        w.Add(new FarmToggle(t, new Vector2(rx, y), rw, "Spoof platform name", () => AutoFarmConfig.SpoofPlatformName,
            v => AutoFarmConfig.SpoofPlatformName = v));
        y -= Row + 0.04f;
        w.Add(new FarmTextField(t, new Vector2(rx, y), rw, "Name", 2.4f, () => AutoFarmConfig.PlatformName, v => AutoFarmConfig.PlatformName = v,
            c => char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-' || c == '.', 32));
    }

    private static void NextRegion()
    {
        int index = Array.FindIndex(Regions, r => r.Equals(AutoFarmConfig.Region, StringComparison.OrdinalIgnoreCase));
        AutoFarmConfig.Region = Regions[(index + 1) % Regions.Length];
    }

    private static string ProgressText()
    {
        if (!AutoFarm.Running || (!AutoFarm.Farming && AutoFarm.KillsThisMatch == 0))
            return $"Next match: {AutoFarmConfig.TargetKills():N0} kills";

        if (AutoFarmConfig.XpPerKill > 0f)
            return $"~{AutoFarm.EstimatedXp:0} / {AutoFarmConfig.XpNeeded} XP   ({AutoFarm.KillsThisMatch:N0} / {AutoFarm.TargetKills:N0})";

        return $"{AutoFarm.KillsThisMatch:N0} / {AutoFarm.TargetKills:N0} kills";
    }

    #endregion

    #region Input

    private static void UpdateWindow(FarmInput input)
    {
        var local = new FarmInput { Mouse = input.Mouse - _position, Down = input.Down, Held = input.Held, Up = input.Up };

        // Chrome first (close button, tabs), then dragging by the title bar
        foreach (var widget in _chrome)
            widget.Update(local);

        bool inTitle = Mathf.Abs(local.Mouse.x) <= W / 2f && local.Mouse.y >= H / 2f - TitleHeight - 0.03f && local.Mouse.y <= H / 2f;
        if (!local.Used && inTitle && local.Down)
        {
            _dragging = true;
            _dragOffset = _position - input.Mouse;
            local.Used = true;
        }

        if (_dragging)
        {
            if (local.Held)
            {
                _position = input.Mouse + _dragOffset;
                ClampPosition();
            }
            else
            {
                _dragging = false;
                AutoFarmConfig.MenuX = _position.x;
                AutoFarmConfig.MenuY = _position.y;
            }
            local.Used = true;
        }

        if (_farmTab!.activeSelf != (_tab == FarmTabIndex))
            _farmTab.SetActive(_tab == FarmTabIndex);
        if (_settingsTab!.activeSelf != (_tab == SettingsTabIndex))
            _settingsTab.SetActive(_tab == SettingsTabIndex);
        if (_platformTab!.activeSelf != (_tab == PlatformTabIndex))
            _platformTab.SetActive(_tab == PlatformTabIndex);

        var widgets = _tab switch
        {
            SettingsTabIndex => _settingsWidgets,
            PlatformTabIndex => _platformWidgets,
            _ => _farmWidgets,
        };
        foreach (var widget in widgets)
            widget.Update(local);

        // A click inside the window never reaches the game
        if (Mathf.Abs(local.Mouse.x) <= W / 2f && Mathf.Abs(local.Mouse.y) <= H / 2f)
            input.Used = true;
    }

    private static void ClampPosition()
    {
        float maxX = Mathf.Max(0f, FarmUi.HalfWidth - W / 2f);
        float maxY = Mathf.Max(0f, FarmUi.HalfHeight - H / 2f);
        _position = new Vector2(Mathf.Clamp(_position.x, -maxX, maxX), Mathf.Clamp(_position.y, -maxY, maxY));
    }

    // While the mouse is over our UI the game's own buttons under it must not react
    private static void BlockGameInput()
    {
        try
        {
            if (!PassiveButtonManager.InstanceExists)
                return;

            var manager = PassiveButtonManager.Instance;
            if (manager != null && manager.enabled)
            {
                manager.enabled = false;
                _blockingGameInput = true;
            }
        }
        catch
        {
            // No button manager in this scene
        }
    }

    private static void ReleaseGameInput()
    {
        if (!_blockingGameInput)
            return;

        _blockingGameInput = false;
        try
        {
            if (!PassiveButtonManager.InstanceExists)
                return;

            var manager = PassiveButtonManager.Instance;
            if (manager != null)
                manager.enabled = true;
        }
        catch
        {
            // Gone with its scene
        }
    }

    #endregion
}
