using System.Text;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// A test of the cosmetics search, run only when Better_Data/selftest-wardrobe exists (lines "tab|search").
/// From the main menu it opens the cosmetics screen, opens each tab, puts each search in the search box,
/// and writes what was shown to Better_Data/wardrobe-selftest.txt with screenshots. It deletes the switch
/// file when done, so it runs once.
/// </summary>
internal static class WardrobeSelfTest
{
    private static string Folder => BetterAmongUs.Data.BetterDataManager.Folders.fileFolderPath;
    private static string Flag => Path.Combine(Folder, "selftest-wardrobe");

    private static int _step = -1;
    private static float _at;
    private static int _i;
    private static int _tries;
    private static readonly List<(string tab, string query)> _cases = new();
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
            foreach (var line in File.ReadAllLines(Flag))
            {
                var parts = line.Split('|');
                if (parts.Length == 2)
                    _cases.Add((parts[0].Trim().ToLowerInvariant(), parts[1].Trim()));
            }
            _step = 0;
            _at = Now + 8f;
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
            _log.AppendLine("ERROR at step " + _step + ": " + ex);
            Finish();
        }
    }

    private static void Wait(float seconds, int next)
    {
        _at = Now + seconds;
        _step = next;
    }

    private static void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(Folder, name));

    private static void Step()
    {
        switch (_step)
        {
            case 0:
            {
                var mm = UnityEngine.Object.FindObjectOfType<MainMenuManager>();
                if (mm == null)
                {
                    if (++_tries > 30)
                    {
                        _log.AppendLine("main menu not found");
                        Finish();
                        return;
                    }
                    Wait(1f, 0);
                    return;
                }
                Shot("wardrobe-test-0-mainmenu.png");
                _tries = 0;
                Wait(1.5f, 1);
                return;
            }
            case 1:
            {
                var mm = UnityEngine.Object.FindObjectOfType<MainMenuManager>();
                mm.inventoryButton.OnClick.Invoke();
                _log.AppendLine("pressed the cosmetics button");
                Wait(3f, 2);
                return;
            }
            case 2:
            {
                var menu = PlayerCustomizationMenu.Instance;
                if (menu == null || !menu.gameObject.activeInHierarchy)
                {
                    if (++_tries > 10)
                    {
                        _log.AppendLine("cosmetics screen did not open");
                        Finish();
                        return;
                    }
                    Wait(1f, 2);
                    return;
                }
                _log.AppendLine("cosmetics screen open, " + menu.Tabs.Length + " tabs");
                Wait(0.5f, 3);
                return;
            }
            case 3:
            {
                var (tabName, _) = _cases[_i];
                var menu = PlayerCustomizationMenu.Instance;
                InventoryTab? tab = null;
                foreach (var b in menu.Tabs)
                {
                    if (b != null && b.Tab != null && Name(b.Tab) == tabName)
                        tab = b.Tab;
                }
                if (tab == null && tabName == "cosmicubes" && menu.cubesTab != null)
                    tab = menu.cubesTab;
                if (tab == null)
                {
                    _log.AppendLine($"[{tabName}] tab not found");
                    Next();
                    return;
                }
                menu.OpenTab(tab);
                Wait(1.5f, 4);
                return;
            }
            case 4:
                WardrobeSearch.TestQuery(_cases[_i].query);
                Wait(1f, 5);
                return;
            case 5:
            {
                var (tabName, query) = _cases[_i];
                _log.Append($"[{tabName}] \"{query}\": ").Append(WardrobeSearch.TestReport()).AppendLine();
                Shot($"wardrobe-test-{_i + 1}-{tabName}-{Safe(query)}.png");
                Wait(0.6f, 6);
                return;
            }
            case 6:
                Next();
                return;
            case 7:
            {
                // Cleared: every tile back
                _log.Append("cleared: ").Append(WardrobeSearch.TestReport()).AppendLine();
                var open = PlayerCustomizationMenu.Instance;
                if (open != null)
                    open.Close(false);
                Wait(2f, 8);
                return;
            }
            case 8:
                Shot("wardrobe-test-9-mainmenu-after.png");
                Wait(1f, 9);
                return;
            default:
                Finish();
                return;
        }
    }

    private static void Next()
    {
        _i++;
        if (_i < _cases.Count)
        {
            Wait(0.2f, 3);
            return;
        }
        WardrobeSearch.TestQuery("");
        Wait(1f, 7);
    }

    private static string Name(InventoryTab t)
    {
        if (t.TryCast<HatsTab>() != null) return "hats";
        if (t.TryCast<SkinsTab>() != null) return "skins";
        if (t.TryCast<VisorsTab>() != null) return "visors";
        if (t.TryCast<PetsTab>() != null) return "pets";
        if (t.TryCast<NameplatesTab>() != null) return "nameplates";
        if (t.TryCast<CubesTab>() != null) return "cosmicubes";
        return "other";
    }

    private static string Safe(string q) => new string(q.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

    private static void Finish()
    {
        _step = -2;
        try
        {
            File.WriteAllText(Path.Combine(Folder, "wardrobe-selftest.txt"), _log.ToString(), new UTF8Encoding(false));
            File.Delete(Flag);
        }
        catch
        {
            // Test only
        }
    }
}
