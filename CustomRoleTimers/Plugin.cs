using System;
using System.Globalization;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using AmongUs.GameOptions;

namespace CustomRoleTimers;

[BepInPlugin(Guid, "CustomRoleTimers", "1.1.3")]
[BepInProcess("Among Us.exe")]
public class Plugin : BasePlugin
{
    public const string Guid = "com.evenbetteramongus.customroletimers";
    public static ConfigEntry<float> MinSeconds;
    public static ConfigEntry<float> MaxSeconds;
    public static ConfigEntry<float> MinVision;
    public static ConfigEntry<float> MaxVision;
    public static BepInEx.Logging.ManualLogSource L;

    public override void Load()
    {
        L = Log;
        MinSeconds = Config.Bind("Limits", "MinSeconds", 0f, "Lowest value allowed for any setting measured in seconds.");
        MaxSeconds = Config.Bind("Limits", "MaxSeconds", 999f, "Highest value allowed for any setting measured in seconds.");
        MinVision = Config.Bind("Limits", "MinCrewVision", 0f, "Lowest crewmate vision multiplier (Crewmate Vision and Crewmate Flashlight Size).");
        MaxVision = Config.Bind("Limits", "MaxCrewVision", 20f, "Highest crewmate vision multiplier (Crewmate Vision and Crewmate Flashlight Size).");
        ClassInjector.RegisterTypeInIl2Cpp<TimerInput>();
        AddComponent<TimerInput>();
        new Harmony(Guid).PatchAll();
        Log.LogInfo($"CustomRoleTimers loaded: seconds {MinSeconds.Value}-{MaxSeconds.Value}, crew vision {MinVision.Value}x-{MaxVision.Value}x");
    }

    public enum Kind { None, Time, Vision }

    // Disabled NumberOptions are copies other mods (e.g. BetterAmongUs) use for their own settings: leave them alone.
    public static Kind GetKind(NumberOption o)
    {
        if (o == null || !o.enabled) return Kind.None;
        if (o.SuffixType == NumberSuffixes.Seconds) return Kind.Time;
        try
        {
            var fs = o.Data?.TryCast<FloatGameSetting>();
            if (fs != null && (fs.OptionName == FloatOptionNames.CrewLightMod || fs.OptionName == FloatOptionNames.CrewmateFlashlightSize))
                return Kind.Vision;
        }
        catch { }
        return Kind.None;
    }

    public static bool IsTime(NumberOption o) => GetKind(o) != Kind.None;

    public static void Widen(NumberOption o)
    {
        var k = GetKind(o);
        if (k == Kind.None) return;
        float max = Math.Max(o.ValidRange.max, k == Kind.Time ? MaxSeconds.Value : MaxVision.Value);
        float min = Math.Min(o.ValidRange.min, k == Kind.Time ? MinSeconds.Value : MinVision.Value);
        if (o.ValidRange.min != min || o.ValidRange.max != max)
            o.ValidRange = new FloatRange(min, max);
    }

    // Goes through the game's own Increase() so the value is saved and synced the normal way.
    public static void SetExact(NumberOption o, float v)
    {
        Widen(o);
        v = o.ValidRange.Clamp(v);
        o.Value = v - o.Increment;
        o.Increase();
        if (Math.Abs(o.Value - v) > 0.01f) L.LogWarning($"Wanted {v}, game kept {o.Value}");
    }
}

[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Initialize))]
static class InitPatch { static void Prefix(NumberOption __instance) => Plugin.Widen(__instance); }

[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Increase))]
static class IncPatch { static void Prefix(NumberOption __instance) => Plugin.Widen(__instance); }

[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Decrease))]
static class DecPatch { static void Prefix(NumberOption __instance) => Plugin.Widen(__instance); }

// Pressing Esc while a value is being typed only cancels the typing (the value goes back to what it was).
// The game would also close the whole settings menu on that same key press, so both places the game
// reacts to Esc ask TimerInput first: a second Esc, with nothing being edited, closes the menu as usual.
[HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.Update))]
static class EscapeControllerPatch { static bool Prefix() => !TimerInput.TryConsumeEscape(); }

[HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Close))]
static class EscapeCloseMenuPatch { static bool Prefix() => !TimerInput.TryConsumeEscape(); }

// Click a seconds or crew vision value box, type a number, press Enter. Esc or clicking elsewhere cancels.
public class TimerInput : MonoBehaviour
{
    public TimerInput(IntPtr ptr) : base(ptr) { }

    private static TimerInput instance;
    // Frame in which an Esc press was used up by cancelling an edit, so nothing else reacts to that press
    private static int escapeUsedFrame = -1;
    // The Esc key that cancelled an edit has not been released yet / the frame it was released in
    private static bool releasePending;
    private static int escapeReleaseFrame = -1;

    private NumberOption editing;
    private string buffer = "";

    public void Awake() { instance = this; }

    // True when this Esc press belongs to the value edit (it cancels the edit and must not close the menu).
    // The game may react to the key going down or to it coming back up, so both halves of the press are
    // kept away from the game together.
    public static bool TryConsumeEscape()
    {
        int frame = Time.frameCount;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            var self = instance;
            if (self != null && self.editing != null)
            {
                Plugin.L.LogInfo("Esc: edit cancelled, old value restored, menu stays open");
                self.Cancel();
                escapeUsedFrame = frame;
                releasePending = true;
                return true;
            }
            return escapeUsedFrame == frame;
        }

        if (Input.GetKeyUp(KeyCode.Escape))
        {
            if (releasePending)
            {
                releasePending = false;
                escapeReleaseFrame = frame;
            }
            return escapeReleaseFrame == frame;
        }

        return false;
    }

    private static bool IsHost() => AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;

    private static NumberOption UnderMouse()
    {
        var cam = Camera.main;
        if (cam == null) return null;
        Vector3 wp = cam.ScreenToWorldPoint(Input.mousePosition);
        foreach (var o in UnityEngine.Object.FindObjectsOfType<NumberOption>())
        {
            if (o == null || !o.gameObject.activeInHierarchy || !Plugin.IsTime(o) || o.ValueText == null) continue;
            var r = o.ValueText.GetComponent<Renderer>();
            if (r == null) continue;
            Bounds b = r.bounds;
            if (wp.x >= b.min.x - 0.35f && wp.x <= b.max.x + 0.35f && wp.y >= b.min.y - 0.15f && wp.y <= b.max.y + 0.15f)
                return o;
        }
        return null;
    }

    // Puts the number back on the box. The value itself never changes while typing (only the text does),
    // and the game only redraws the text of a box when its value changed, so the text is written directly.
    private static void RestoreText(NumberOption o)
    {
        try
        {
            if (o == null || o.WasCollected || o.ValueText == null) return;
            o.ValueText.text = o.GetValueString(o.Value);
            o.oldValue = o.Value;
        }
        catch (Exception e) { Plugin.L.LogWarning($"Could not restore the value text: {e.Message}"); }
    }

    private void Cancel()
    {
        RestoreText(editing);
        editing = null; buffer = "";
    }

    private void Commit()
    {
        if (editing != null && float.TryParse(buffer, NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
            Plugin.SetExact(editing, v);
        else Cancel();
        editing = null; buffer = "";
    }

    public void Update()
    {
        instance = this;
        try
        {
            if (editing != null && (editing.WasCollected || !editing.gameObject.activeInHierarchy)) { editing = null; buffer = ""; }

            if (Input.GetMouseButtonDown(0) && IsHost())
            {
                var hit = UnderMouse();
                if (editing != null && hit != editing) Cancel();
                if (hit != null && editing == null) { editing = hit; buffer = ""; Plugin.L.LogInfo($"Editing {hit.name}"); }
            }
            if (editing == null) return;

            foreach (char c in Input.inputString)
            {
                if (char.IsDigit(c) || (c == '.' && !buffer.Contains('.'))) { if (buffer.Length < 6) buffer += c; }
                else if (c == '\b') { if (buffer.Length > 0) buffer = buffer[..^1]; }
                else if (c == '\n' || c == '\r') { Commit(); return; }
            }
            if (Input.GetKeyDown(KeyCode.Escape)) { TryConsumeEscape(); return; }

            editing.ValueText.text = $"<color=#FFD54A>{buffer}_</color>" + (Plugin.GetKind(editing) == Plugin.Kind.Vision ? "x" : "s");
        }
        catch (Exception e) { Plugin.L.LogError(e); editing = null; buffer = ""; }
    }
}

