using System.Diagnostics;
using UnityEngine;

namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// Starts a small helper that waits for Among Us to close and then starts it again, so the Auto Farm can
/// restart the game on its own (a fresh start is the only thing that signs in again after the sign-in was
/// lost). Uses "EBAU Switch\ebau.ps1 relaunch", which keeps the PC awake meanwhile; without that script,
/// a hidden command line starts the game through Steam (or the exe) after 25 seconds.
/// </summary>
internal static class FarmRelauncher
{
    internal static bool Launch(out string how)
    {
        try
        {
            string game = Path.GetDirectoryName(Application.dataPath) ?? "";
            if (game.Length == 0 || !Directory.Exists(game))
            {
                how = "the game folder was not found";
                return false;
            }

            int pid = Environment.ProcessId;
            string script = Path.Combine(game, "EBAU Switch", "ebau.ps1");
            ProcessStartInfo info;

            if (File.Exists(script))
            {
                info = new ProcessStartInfo("powershell.exe",
                    $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{script}\" relaunch -GamePid {pid} -GameDir \"{game}\"");
                how = "EBAU Switch starts it again";
            }
            else
            {
                bool steam = game.Replace('/', '\\').Contains("\\steamapps\\common\\", StringComparison.OrdinalIgnoreCase);
                string start = steam ? "start \"\" \"steam://rungameid/945360\"" : $"start \"\" /d \"{game}\" \"{Path.Combine(game, "Among Us.exe")}\"";
                info = new ProcessStartInfo("cmd.exe", $"/c timeout /t 25 /nobreak >nul & {start}");
                how = steam ? "Steam starts it again in 25 seconds" : "it is started again in 25 seconds";
            }

            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.WorkingDirectory = game;
            using var process = Process.Start(info);
            if (process == null)
            {
                how = "the helper that starts the game again could not be started";
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            how = $"the helper that starts the game again could not be started ({ex.Message})";
            return false;
        }
    }
}
