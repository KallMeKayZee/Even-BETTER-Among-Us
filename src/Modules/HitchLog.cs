using BetterAmongUs.Data;
using BetterAmongUs.Data.Config;
using HarmonyLib;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BetterAmongUs.Modules;

/// <summary>
/// Optional performance log (off by default). When on, every frame slower than the threshold is written to
/// Better_Data\Diagnostics\hitches.log with the time EBAU's own code took in that frame (per patched method),
/// a few of the game's menu methods, garbage collections and the button under the mouse. A summary line
/// every 30 seconds gives the frame-time spread. Used to find stutters; costs a little while it is on.
/// </summary>
internal static class HitchLog
{
    private const string Section = "Diagnostics";

    private static readonly BAUConfigEntry<bool> _enabled = new(Section, "HitchLog", false,
        "Write slow frames to Better_Data/Diagnostics/hitches.log, with the EBAU code that ran in them. Takes effect at the next start.");
    private static readonly BAUConfigEntry<int> _thresholdMs = new(Section, "HitchMs", 34,
        "A frame slower than this (milliseconds) is written to the hitch log.");
    private static readonly BAUConfigEntry<bool> _deep = new(Section, "HitchDeep", false,
        "Also time the game's own per-frame and mouse-hover methods (slower start, more detail). Takes effect at the next start.");

    private static readonly Dictionary<MethodBase, (long Ticks, int Calls)> _frame = [];
    private static readonly List<float> _window = [];
    private static StreamWriter? _writer;
    private static bool _active;
    private static int _gc0;
    private static float _summaryAt;
    private static int _hitches;
    private static int _mainThread = -1;
    private static long _updateAt, _lateAt, _prevUpdateAt;

    internal static bool Active => _active;

    // Game methods worth timing even though EBAU does not patch them: the menu's hover handling and sounds
    private static IEnumerable<MethodBase?> GameMethods()
    {
        yield return AccessTools.Method(typeof(PassiveButtonManager), nameof(PassiveButtonManager.Update));
        yield return AccessTools.Method(typeof(PassiveButtonManager), nameof(PassiveButtonManager.HandleMouseOver));
        yield return AccessTools.Method(typeof(PassiveButtonManager), nameof(PassiveButtonManager.HandleMouseOut));
        yield return AccessTools.Method(typeof(SoundManager), nameof(SoundManager.PlaySound));
    }

    // The game's own menu-hover and per-frame methods worth timing. A fixed list: timing every Update in the
    // game crashes it (hooking a base class and its subclass together recurses forever)
    private static readonly string[] DeepList =
    [
        "ButtonRolloverHandler.DoMouseOver", "ButtonRolloverHandler.DoMouseOut",
        "ButtonAnimRolloverHandler.DoMouseOver", "ButtonAnimRolloverHandler.DoMouseOut",
        "TextRolloverHandler.DoMouseOver", "TextRolloverHandler.DoMouseOut",
        "PassiveButton.ReceiveMouseOver", "PassiveButton.ReceiveMouseOut",
        "PassiveButton.SetPassiveButtonHoverStateActive", "PassiveButton.SetPassiveButtonHoverStateInactive",
        "HoverAnimBehaviour.Update", "MMOnlineManager.Update", "StarGen.Update", "SoundManager.Update",
        "FriendsListButton.Update", "AutoParallaxController.Update",
    ];

    private static IEnumerable<MethodBase> DeepGameMethods()
    {
        var assembly = typeof(PassiveButtonManager).Assembly;
        foreach (string entry in DeepList)
        {
            int dot = entry.IndexOf('.');
            MethodInfo? m = null;
            try
            {
                var type = assembly.GetType(entry[..dot]) ?? assembly.GetType("Il2Cpp" + entry[..dot]);
                if (type != null)
                    m = type.GetMethod(entry[(dot + 1)..], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
            }
            catch
            {
            }

            if (m != null)
                yield return m;
        }
    }

    /// <summary>Called once after all patches are applied.</summary>
    internal static void Initialize(Harmony harmony)
    {
        if (!_enabled.Value)
            return;

        try
        {
            string folder = Path.Combine(BetterDataManager.Folders.fileFolderPath, "Diagnostics");
            Directory.CreateDirectory(folder);
            _writer = new StreamWriter(Path.Combine(folder, "hitches.log"), append: true, Encoding.UTF8) { AutoFlush = true };
            _writer.WriteLine();
            _writer.WriteLine($"==== {DateTime.Now:yyyy-MM-dd HH:mm:ss} EBAU {EvenBetter.VERSION_STRING}, threshold {_thresholdMs.Value} ms ====");
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "HitchLog");
            return;
        }

        var prefix = new HarmonyMethod(typeof(HitchLog), nameof(TimePrefix)) { priority = Priority.First };
        var postfix = new HarmonyMethod(typeof(HitchLog), nameof(TimePostfix)) { priority = Priority.Last };

        var targets = new HashSet<MethodBase>();
        foreach (var method in harmony.GetPatchedMethods())
            targets.Add(method);
        foreach (var method in GameMethods())
        {
            if (method != null)
                targets.Add(method);
        }

        if (_deep.Value)
        {
            foreach (var method in DeepGameMethods())
                targets.Add(method);
        }

        // EBAU's own per-frame components
        Type[] types;
        try
        {
            types = typeof(HitchLog).Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types.Where(t => t != null).ToArray()!;
        }

        foreach (var type in types)
        {
            if (!typeof(MonoBehaviour).IsAssignableFrom(type))
                continue;
            foreach (string name in new[] { "Update", "LateUpdate", "FixedUpdate" })
            {
                var m = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (m != null && !m.IsAbstract)
                    targets.Add(m);
            }
        }

        int ok = 0, failed = 0;
        foreach (var target in targets)
        {
            try
            {
                if (_deep.Value)
                    _writer.WriteLine($"   + {Describe(target)}");
                harmony.Patch(target, prefix: prefix, postfix: postfix);
                ok++;
            }
            catch (Exception ex)
            {
                failed++;
                if (failed <= 20)
                    _writer.WriteLine($"   (not timed: {Describe(target)}: {ex.GetType().Name})");
            }
        }

        _writer.WriteLine($"   timing {ok} methods ({failed} could not be timed)");
        _mainThread = Environment.CurrentManagedThreadId;
        _active = true;
        _gc0 = GC.CollectionCount(0);
        _summaryAt = Time.realtimeSinceStartup + 30f;
        BAUPlugin.Logger.Log($"Hitch log on: timing {ok} methods, frames over {_thresholdMs.Value} ms go to Better_Data/Diagnostics/hitches.log.", "HitchLog");
    }

    private static void TimePrefix(out long __state) => __state = Stopwatch.GetTimestamp();

    private static void TimePostfix(long __state, MethodBase __originalMethod)
    {
        if (!_active || __originalMethod == null || Environment.CurrentManagedThreadId != _mainThread)
            return;

        long elapsed = Stopwatch.GetTimestamp() - __state;
        _frame.TryGetValue(__originalMethod, out var entry);
        _frame[__originalMethod] = (entry.Ticks + elapsed, entry.Calls + 1);
    }

    /// <summary>Called once per frame (from a runner's Update): checks the frame that just ended.</summary>
    internal static void Tick()
    {
        if (!_active || _writer == null)
            return;

        try
        {
            _prevUpdateAt = _updateAt;
            _updateAt = Stopwatch.GetTimestamp();
            float ms = Time.unscaledDeltaTime * 1000f;
            _window.Add(ms);
            int gc = GC.CollectionCount(0);

            if (ms >= _thresholdMs.Value)
            {
                _hitches++;
                var sb = new StringBuilder();
                sb.Append($"{DateTime.Now:HH:mm:ss.fff} frame {ms:F0} ms | scene {SceneManager.GetActiveScene().name}");
                if (gc != _gc0)
                    sb.Append($" | managed GC x{gc - _gc0}");
                sb.Append($" | hover {Hovered()}");
                sb.Append($" | mouse {Input.mousePosition.x:F0},{Input.mousePosition.y:F0}");

                double total = 0;
                foreach (var kv in _frame)
                    total += kv.Value.Ticks;
                sb.Append($" | timed code {total * 1000.0 / Stopwatch.Frequency:F1} ms");
                if (_prevUpdateAt != 0 && _lateAt > _prevUpdateAt && _lateAt < _updateAt)
                {
                    // Update -> LateUpdate of the last frame is the game's scripts; LateUpdate -> this Update is
                    // drawing, waiting for the screen, reading input and the engine's early-frame work
                    double scripts = (_lateAt - _prevUpdateAt) * 1000.0 / Stopwatch.Frequency;
                    double between = (_updateAt - _lateAt) * 1000.0 / Stopwatch.Frequency;
                    sb.Append($" | scripts {scripts:F1} ms, draw+input {between:F1} ms");
                }

                foreach (var kv in _frame.OrderByDescending(k => k.Value.Ticks).Take(6))
                {
                    double t = kv.Value.Ticks * 1000.0 / Stopwatch.Frequency;
                    if (t < 0.2)
                        break;
                    sb.Append($"\n      {t,7:F2} ms  x{kv.Value.Calls,-4} {Describe(kv.Key)}");
                }

                _writer.WriteLine(sb.ToString());
            }

            _gc0 = gc;
            _frame.Clear();

            if (Time.realtimeSinceStartup >= _summaryAt)
            {
                _summaryAt = Time.realtimeSinceStartup + 30f;
                if (_window.Count > 0)
                {
                    _window.Sort();
                    float p50 = _window[_window.Count / 2];
                    float p99 = _window[Math.Min(_window.Count - 1, (int)(_window.Count * 0.99f))];
                    float max = _window[^1];
                    _writer.WriteLine($"{DateTime.Now:HH:mm:ss} summary: {_window.Count} frames, median {p50:F1} ms, 99% {p99:F1} ms, worst {max:F0} ms, {_hitches} slow | scene {SceneManager.GetActiveScene().name}");
                }
                _window.Clear();
                _hitches = 0;
            }
        }
        catch (Exception ex)
        {
            _active = false;
            BAUPlugin.Logger.Error(ex, "HitchLog");
        }
    }

    /// <summary>Called once per frame from a runner's LateUpdate.</summary>
    internal static void LateTick()
    {
        if (_active)
            _lateAt = Stopwatch.GetTimestamp();
    }

    private static string Hovered()
    {
        try
        {
            if (!PassiveButtonManager.InstanceExists)
                return "-";
            var over = PassiveButtonManager.Instance.currentOver;
            return over != null ? over.name : "-";
        }
        catch
        {
            return "?";
        }
    }

    private static string Describe(MethodBase m) => $"{m.DeclaringType?.Name}.{m.Name}";

    // The per-frame runner (shared with the Auto Farm) exists from the first main menu on
    [HarmonyPatch]
    private static class RunnerPatch
    {
        [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
        [HarmonyPostfix]
        private static void MainMenuManager_Start_Postfix()
        {
            if (_active)
                BetterAmongUs.Managers.AutoFarm.FarmBridge.EnsureRunner();
        }
    }
}
