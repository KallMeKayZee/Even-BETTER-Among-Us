using BetterAmongUs.Farm.Client;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// The farm bar in the bottom left while the farm works (and the window is hidden): the routine and what it is doing
/// in its phase colour, the cracks, turn or drain, and level bars as on LIVE, beans, and Menu and Stop.
/// </summary>
internal static class FarmHud
{
    private const float W = 4.3f;
    private const float H = 1.86f;

    private static GameObject? _root;
    private static readonly List<FarmWidget> _widgets = new();

    internal static void Restyle()
    {
        if (_root != null)
            UnityEngine.Object.Destroy(_root);
        _root = null;
        _widgets.Clear();
    }

    internal static void Update()
    {
        bool on = FarmClient.Ready && FarmClient.S.ShowHud && FarmClient.Has
            && (FarmClient.RoutineRunning || FarmClient.B("armed")) && !FarmMenu.Visible;

        if (!on)
        {
            if (_root != null && _root.activeSelf)
                _root.SetActive(false);
            return;
        }

        if (!FarmUi.Ensure() || FarmUi.Root == null)
            return;
        if (_root == null)
            Build();
        if (!_root!.activeSelf)
            _root.SetActive(true);

        var pos = new Vector2(-FarmUi.HalfWidth + W / 2f + 0.15f, -FarmUi.HalfHeight + H / 2f + 0.15f);
        _root.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        var input = new FarmInput { Mouse = FarmUi.Mouse - pos, Down = Input.GetMouseButtonDown(0), Held = Input.GetMouseButton(0), Up = Input.GetMouseButtonUp(0) };
        DrainClock.Tick();
        foreach (var w in _widgets)
            w.Update(input);

        bool over = Mathf.Abs(input.Mouse.x) <= W / 2f && Mathf.Abs(input.Mouse.y) <= H / 2f;
        if (over)
            FarmMenu.Block();
    }

    private static Routine? Shown() => FarmClient.RoutineRunning ? FarmClient.FindRoutine(FarmClient.T("routineName")) : null;

    private static void Build()
    {
        _root = FarmUi.Group(FarmUi.Root!.transform, "AutoFarmHud");
        var t = _root.transform;
        _widgets.Add(new KRect(t, Vector2.zero, new Vector2(W, H), K.Window, K.WindowEdge, 980));

        float x = -W / 2f + 0.16f;
        float top = H / 2f;
        // What it is doing, in the colour of its phase
        _widgets.Add(new KRect(t, new Vector2(x + 0.05f, top - 0.21f), new Vector2(0.09f, 0.09f), K.Muted, order: 990, pill: true)
        { FillSource = () => K.A(Shown() != null ? Stages.Ink(Shown()) : K.Teal, 0.65f + 0.35f * Mathf.Sin(Time.realtimeSinceStartup * 4f)) });
        _widgets.Add(new KText(t, new Vector2(x + 0.18f, top - 0.21f), 1.3f, "", () =>
        {
            var r = Shown();
            if (r == null)
                return $"<color={K.TealHex}><b>Auto Farm</b></color>  <color={K.GreenHex}>actions active</color>";
            return $"<b>{FarmMenu.Short(r.Name, 22)}</b>  <color={K.Hex(Stages.Ink(r))}>{FarmMenu.Short(Stages.Headline(r), 30)}</color>";
        }, color: K.Bright));

        const float bh = 0.27f;
        float y = top - 0.42f - bh / 2f;
        float bw = W - 0.28f;
        _widgets.Add(new KBar(t, new Vector2(0f, y), new Vector2(bw, bh), "icon_skull", "bar_red",
            () => { float best = FarmClient.F("bestCrackRate"); return best > 0.01f ? FarmClient.F("crackRateLive") / best : 0f; },
            () => "", null, () => Math.Max(0f, FarmClient.F("crackRateLive")), v => v.ToString("0.00", CultureInfo.InvariantCulture), order: 985)
        { Ink = () => FarmClient.F("crackRateLive") > 0.01f ? K.Green : K.Muted });
        y -= bh + 0.05f;
        _widgets.Add(new KBar(t, new Vector2(0f, y), new Vector2(bw, bh), "icon_timer", "bar_gold",
            () => DrainClock.Showing() ? DrainClock.Progress : HudTurn().Fraction, () => DrainClock.Showing() ? DrainClock.Eta : HudTurn().Label,
            altTiles: "bar_orange", alt: DrainClock.Showing, altIcon: "icon_sand", order: 985)
        { Ink = () => DrainClock.Showing() ? K.Rgb("#FFB067") : K.Rgb("#FFE27A") });
        y -= bh + 0.05f;
        _widgets.Add(new KBar(t, new Vector2(0f, y), new Vector2(bw, bh), "icon_level", "bar_green",
            () => { if (FarmClient.LobbyReading()) return DrainClock.LevelProgress(); int need = FarmClient.I("xpForNext"); return need > 0 ? Mathf.Clamp01(FarmClient.I("xp") / (float)need) : 0f; },
            () => { int n = FarmClient.ToDrain(out bool unsure); return FarmClient.LobbyReading() && (n > 0 || unsure) ? $"  <color=#C7F464>+{n}{(unsure ? "+" : "")}</color>" : ""; },
            null, () => Math.Max(0, FarmClient.LevelNow()), v => v <= 0 ? "-" : Math.Round(v).ToString("0", CultureInfo.InvariantCulture),
            altTiles: "bar_lime", alt: FarmClient.LobbyReading, order: 985)
        { Ink = () => FarmClient.LobbyReading() ? K.Rgb("#E8FFB0") : K.Bright });

        float by = -H / 2f + 0.22f;
        _widgets.Add(new KImage(t, new Vector2(x + 0.1f, by), 0.2f, "icon_beans", null, 990));
        _widgets.Add(new KText(t, new Vector2(x + 0.26f, by), 1.2f, "", () =>
            FarmClient.I("beans", -1) < 0 ? "-" : $"<b>{FarmClient.I("beans"):N0}</b>  <color={K.MutedHex}>+{FarmClient.I("sessionBeans"):N0}</color>", color: K.Rgb("#FF8A8A")));
        _widgets.Add(new KButton(t, new Vector2(W / 2f - 0.5f, by), new Vector2(0.78f, 0.28f), "Stop", FarmBridge.StopFarm, KButton.Style.Danger, 1.15f, true));
        _widgets.Add(new KButton(t, new Vector2(W / 2f - 1.36f, by), new Vector2(0.78f, 0.28f), "Menu", FarmMenu.Show, KButton.Style.Normal, 1.15f, true));
    }

    private static (float Fraction, string Label) HudTurn()
    {
        if (!FarmClient.B("armed"))
            return (0f, "actions paused");
        float kill = (FarmClient.B("autoKill") || FarmClient.B("soloFarming")) && FarmClient.F("killLeft", -1f) >= 0f ? FarmClient.F("killLeft") : -1f;
        float round = FarmClient.F("roundLeft", -1f);
        float left = kill, total = FarmClient.F("killSeconds");
        if (round >= 0f && !FarmClient.B("autoStart") && (left < 0f || round < left))
        {
            left = round;
            total = FarmClient.F("roundSeconds");
        }
        if (left < 0f)
            return (1f, "no limit");
        return (total > 0.5f ? Mathf.Clamp01(left / total) : 1f, FarmMenu.MinSec(left));
    }
}
