using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using BetterAmongUs.Patches.Client;
using BetterAmongUs.Utilities;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// A test of the Settings menu, run only when Better_Data/selftest-settings exists (the number of rounds is its text).
/// On the main menu it gives the Settings menu a new tab list over and over, makes the game collect garbage, and checks
/// whether the list was freed, first set the old way and then EBAU's way. Every twentieth round it opens and closes Settings.
/// The result goes to Better_Data/settings-selftest.txt. It deletes the switch file when it starts, so it runs once.
/// </summary>
internal static class SettingsSelfTest
{
    private static string Folder => BetterAmongUs.Data.BetterDataManager.Folders.fileFolderPath;
    private static string Flag => Path.Combine(Folder, "selftest-settings");

    private static int _step = -1;
    private static float _at;
    private static int _rounds;
    private static int _round;
    private static int _bad;
    private static int _collected;
    private static int _cycle = 500;
    private static int _mode;
    private static int _tries;
    private static IntPtr _handle;
    private static IntPtr _canary;
    private static readonly System.Random Rng = new(1);
    private static readonly string[] Modes = { "old way", "told the collector", "told the collector and held (EBAU)" };
    private static OptionsMenuBehaviour? _menu;
    private static readonly List<TabGroup> _tabs = new();
    private static readonly StringBuilder _log = new();

    private static float Now => Time.realtimeSinceStartup;

    internal static void Tick()
    {
        if (_step == -2)
            return;
        if (_step == -1)
        {
            if (!File.Exists(Flag))
            {
                _step = -2;
                return;
            }
            if (!int.TryParse(File.ReadAllText(Flag).Trim(), out _rounds))
                _rounds = 300;
            File.Delete(Flag);
            _step = 0;
            _at = Now + 10f;
            return;
        }
        if (Now < _at)
            return;

        try
        {
            Step();
        }
        catch (Exception ex)
        {
            _log.AppendLine($"ERROR at step {_step}, round {_round}: {ex}");
            Finish();
        }
    }

    private static void Step()
    {
        switch (_step)
        {
            case 0:
                _menu = UnityEngine.Object.FindObjectsOfType<OptionsMenuBehaviour>(true).FirstOrDefault(m => m != null);
                if (_menu == null || UnityEngine.Object.FindObjectOfType<MainMenuManager>() == null)
                {
                    if (++_tries > 60)
                    {
                        _log.AppendLine("settings menu not found");
                        Finish();
                        return;
                    }
                    _at = Now + 1f;
                    return;
                }
                _menu.Open();
                _at = Now + 1f;
                _step = 1;
                return;
            case 1:
                foreach (var tab in _menu!.Tabs)
                    _tabs.Add(tab);
                _log.AppendLine($"settings open, {_tabs.Count} tabs, {_rounds} rounds");
                _menu.Close();
                _at = Now + 0.5f;
                _step = 2;
                return;
            case 2:
                // Up to a whole collection first, so the menu's list changes at a random point of one
                Churn(IntPtr.Zero, Rng.Next(1, Math.Max(2, _cycle)));
                _handle = Set(_mode);
                _canary = Canary();
                // Lets go of .NET's own handles, then carries on until a collection has finished
                GC.Collect();
                GC.WaitForPendingFinalizers();
                int took = Churn(_canary, 6000);
                if (took < 6000)
                    _cycle = took;
                _step = 4;
                return;
            case 4:
                if (IL2CPP.il2cpp_gchandle_get_target(_canary) == IntPtr.Zero)
                    _collected++;
                bool lost = IL2CPP.il2cpp_gchandle_get_target(_handle) == IntPtr.Zero;
                IL2CPP.il2cpp_gchandle_free(_canary);
                IL2CPP.il2cpp_gchandle_free(_handle);
                if (lost)
                    _bad++;
                // A lost list is replaced before anything reads it, because reading it is what crashes
                if (lost || _mode != 2)
                    OptionsMenuBehaviourPatch.SetTabs(_menu!, _tabs);
                if (_round % 20 == 0)
                {
                    _menu!.Open();
                    _at = Now + 0.05f;
                    _step = 5;
                    return;
                }
                NextRound();
                return;
            case 5:
                _menu!.OpenTabGroup(_round / 20 % _tabs.Count);
                _menu.Close();
                _at = Now + 0.3f;
                NextRound();
                return;
            default:
                Finish();
                return;
        }
    }

    private static void NextRound()
    {
        _step = 2;
        if (++_round < _rounds)
            return;
        _log.AppendLine($"{Modes[_mode]}: cycle {_cycle}, {_round} rounds, garbage collected in {_collected}, tab list lost in {_bad}");
        _round = _collected = _bad = 0;
        if (++_mode >= Modes.Length)
            _step = 6;
    }

    // Gives the menu a new list and returns a weak handle to it, which goes empty when the game frees the list
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IntPtr Set(int mode)
    {
        if (mode == 0)
            _menu!.Tabs = _tabs.ToArray();
        else if (mode == 1)
            GcSafe.SetField(_menu!, nameof(OptionsMenuBehaviour.Tabs), GcSafe.ToGameArray(_tabs));
        else
            OptionsMenuBehaviourPatch.SetTabs(_menu!, _tabs);

        IntPtr field = IL2CPP.il2cpp_class_get_field_from_name(IL2CPP.il2cpp_object_get_class(_menu!.Pointer), nameof(OptionsMenuBehaviour.Tabs));
        return IL2CPP.il2cpp_gchandle_new_weakref(Marshal.ReadIntPtr(_menu.Pointer + (int)IL2CPP.il2cpp_field_get_offset(field)), false);
    }

    // Makes garbage and collects it in small steps like the game does, until the weak handle goes empty or the steps run out
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Churn(IntPtr until, int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            IL2CPP.il2cpp_array_new(Il2CppClassPointerStore<TabGroup>.NativeClassPtr, 8000);
            IL2CPP.il2cpp_gc_collect_a_little();
            if (until != IntPtr.Zero && IL2CPP.il2cpp_gchandle_get_target(until) == IntPtr.Zero)
                return i;
        }
        return steps;
    }

    // A list nothing points to: it going away shows that a collection really ran
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IntPtr Canary()
        => IL2CPP.il2cpp_gchandle_new_weakref(IL2CPP.il2cpp_array_new(Il2CppClassPointerStore<TabGroup>.NativeClassPtr, (ulong)_tabs.Count), false);

    private static void Finish()
    {
        _step = -2;
        _log.AppendLine("finished");
        try
        {
            File.WriteAllText(Path.Combine(Folder, "settings-selftest.txt"), _log.ToString(), new UTF8Encoding(false));
        }
        catch
        {
            // Test only
        }
    }
}
