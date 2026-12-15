using AmongUs.Data;
using BetterAmongUs.Modules;
using System.Text;
using UnityEngine;

namespace BetterAmongUs.Managers;

/// <summary>
/// A test of EBAU's news in the announcements, run only when Better_Data/selftest-news exists. On the main menu it
/// opens the announcements, writes what each item shows (its number, title, the "new" mark and the EBAU logo) to
/// Better_Data/news-selftest.txt with screenshots, opens the oldest EBAU item (v1.0.0) once, and deletes the switch file.
/// </summary>
internal static class NewsSelfTest
{
    private static string Folder => BetterAmongUs.Data.BetterDataManager.Folders.fileFolderPath;
    private static string Flag => Path.Combine(Folder, "selftest-news");

    private static int _step = -1;
    private static float _at;
    private static AnnouncementPopUp? _popup;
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
            _step = 0;
            _at = Now + 15f;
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
                var menu = UnityEngine.Object.FindObjectOfType<MainMenuManager>();
                if (menu == null || menu.announcementPopUp == null)
                {
                    Wait(2f, 0);
                    return;
                }
                _popup = menu.announcementPopUp;
                if (!_popup.gameObject.activeInHierarchy)
                    _popup.Show();
                Wait(5f, 1);
                return;
            }
            case 1:
            {
                Shot("news-1-list.png");
                Describe("opened");
                Wait(1.5f, 2);
                return;
            }
            case 2:
            {
                var oldest = _popup!.visibleAnnouncements.ToArray().Where(p => p != null && EbauNews.IsEbau(p.AnnouncementNumber))
                    .OrderBy(p => p.AnnouncementNumber).FirstOrDefault();
                if (oldest == null)
                {
                    _log.AppendLine("No EBAU item in the list.");
                    Finish();
                    return;
                }
                _log.AppendLine("Clicking " + oldest.AnnouncementNumber);
                oldest.PassiveButton.OnClick.Invoke();
                Wait(2.5f, 3);
                return;
            }
            case 3:
            {
                Shot("news-2-opened.png");
                Describe("after opening the oldest EBAU item (v1.0.0)");
                // Every EBAU item must open; opening one here may count as reading it, so those marks are put back
                var read = DataManager.Player.Announcements.AnnouncementsRead;
                var before = new HashSet<int>(read.ToArray());
                foreach (var a in DataManager.Player.Announcements.AllAnnouncements.ToArray().Where(x => EbauNews.IsEbau(x.Number)).OrderBy(x => x.Number))
                {
                    try
                    {
                        _popup!.UpdateAnnouncementText(a.Number, false);
                        _log.AppendLine($"opens: {a.ShortTitle}");
                    }
                    catch (Exception ex)
                    {
                        _log.AppendLine($"FAILS: {a.ShortTitle}: {ex.Message.Split('\n')[0]}");
                    }
                }
                int restored = 0;
                foreach (int number in read.ToArray())
                {
                    if (!before.Contains(number))
                    {
                        read.Remove(number);
                        restored++;
                    }
                }
                _log.AppendLine($"read marks added by the check and taken back: {restored}");
                Wait(1f, 4);
                return;
            }
            case 4:
            {
                _popup!.Close();
                Finish();
                return;
            }
        }
    }

    private static void Describe(string when)
    {
        _log.AppendLine("--- " + when);
        try
        {
            var read = DataManager.Player.Announcements.AnnouncementsRead;
            _log.AppendLine($"read list: {read.Count} numbers, latest {DataManager.Player.Announcements.LatestAnnouncementNumber}");
            foreach (var panel in _popup!.visibleAnnouncements.ToArray())
            {
                if (panel == null)
                    continue;
                bool logo = panel.transform.Find("ModLabel") != null;
                bool mark = panel.NewIcon != null && panel.NewIcon.gameObject.activeInHierarchy && panel.NewIcon.enabled;
                _log.AppendLine($"{panel.AnnouncementNumber,7}  new={(mark ? "YES" : "no ")}  logo={(logo ? "YES" : "no ")}  read={read.Contains(panel.AnnouncementNumber)}  date={panel.DateText.text}  {panel.TitleText.text}");
            }
            if (_popup!.NewIcon() is var icon && icon != null)
                _log.AppendLine("new mark at " + icon.transform.localPosition);
            _log.AppendLine("title: " + _popup.Title.text + " | " + _popup.SubTitle.text);
            string body = _popup.AnnouncementBodyText.text ?? "";
            _log.AppendLine("body: " + body.Length + " chars: " + body[..Math.Min(400, body.Length)].Replace("\n", "\\n"));
        }
        catch (Exception ex)
        {
            _log.AppendLine("describe failed: " + ex.Message);
        }
    }

    private static SpriteRenderer? NewIcon(this AnnouncementPopUp popup)
    {
        foreach (var panel in popup.visibleAnnouncements.ToArray())
        {
            if (panel != null && panel.NewIcon != null)
                return panel.NewIcon;
        }
        return null;
    }

    private static void Finish()
    {
        _step = -2;
        try
        {
            File.WriteAllText(Path.Combine(Folder, "news-selftest.txt"), _log.ToString(), new UTF8Encoding(false));
            File.Delete(Flag);
        }
        catch
        {
        }
    }
}
