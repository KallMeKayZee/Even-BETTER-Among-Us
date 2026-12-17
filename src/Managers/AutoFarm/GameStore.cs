namespace BetterAmongUs.Managers.AutoFarm;

/// <summary>
/// Which store this copy of Among Us came from, by its folder, and how to start it again the way that store does.
/// A restart has to go through the store: Epic Games signs the game in when its launcher starts it, and the
/// Microsoft Store version only reaches its Xbox save and sign-in when it is started as the Store app.
/// </summary>
internal static class GameStore
{
    internal enum Kind { Steam, Epic, MicrosoftStore, Other }

    internal const string SteamUri = "steam://rungameid/945360";
    internal const string EpicUri = "com.epicgames.launcher://apps/33956bcb55d4452d8c47e16b94e294bd%3A729a86a5146640a2ace9e8c595414c56%3A963137e4c29d4c79a81323b8fab03a40?action=launch&silent=true";
    internal const string StoreApp = @"shell:AppsFolder\Innersloth.AmongUs_fw5x688tam7rm!Game";

    internal static Kind Detect(string gameDir)
    {
        string dir = (gameDir ?? "").Replace('/', '\\');
        if (dir.Contains(@"\steamapps\common\", StringComparison.OrdinalIgnoreCase))
            return Kind.Steam;
        if (Directory.Exists(Path.Combine(dir, ".egstore")) || dir.Contains(@"\Epic Games\", StringComparison.OrdinalIgnoreCase))
            return Kind.Epic;
        if (dir.Contains(@"\XboxGames\", StringComparison.OrdinalIgnoreCase) || dir.Contains(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase)
            || File.Exists(Path.Combine(dir, "MicrosoftGame.config")))
            return Kind.MicrosoftStore;
        return Kind.Other;
    }

    /// <summary>The cmd.exe "start" command that starts the game again.</summary>
    internal static string CmdStart(string gameDir) => Detect(gameDir) switch
    {
        Kind.Steam => $"start \"\" \"{SteamUri}\"",
        Kind.Epic => $"start \"\" \"{EpicUri}\"",
        Kind.MicrosoftStore => $"start \"\" explorer.exe \"{StoreApp}\"",
        _ => $"start \"\" /d \"{gameDir}\" \"{Path.Combine(gameDir, "Among Us.exe")}\"",
    };

    internal static string Name(string gameDir) => Detect(gameDir) switch
    {
        Kind.Steam => "Steam",
        Kind.Epic => "the Epic Games Launcher",
        Kind.MicrosoftStore => "the Microsoft Store app",
        _ => "its exe",
    };

    /// <summary>PowerShell that starts Among Us the way its store does, for the watch scripts (needs $GameDir).</summary>
    internal const string PowerShellStart = """
function Start-AmongUs([string]$game) {
    if ($game -match '\\steamapps\\common\\') { Start-Process 'steam://rungameid/945360' }
    elseif ((Test-Path -LiteralPath (Join-Path $game '.egstore')) -or $game -match '\\Epic Games\\') { Start-Process 'com.epicgames.launcher://apps/33956bcb55d4452d8c47e16b94e294bd%3A729a86a5146640a2ace9e8c595414c56%3A963137e4c29d4c79a81323b8fab03a40?action=launch&silent=true' }
    elseif ($game -match '\\(XboxGames|WindowsApps)\\' -or (Test-Path -LiteralPath (Join-Path $game 'MicrosoftGame.config'))) {
        $pfn = (Get-AppxPackage -Name 'Innersloth.AmongUs' -ErrorAction SilentlyContinue | Select-Object -First 1).PackageFamilyName
        if (-not $pfn) { $pfn = 'Innersloth.AmongUs_fw5x688tam7rm' }
        Start-Process 'explorer.exe' "shell:AppsFolder\$pfn!Game"
    }
    else { Start-Process -FilePath (Join-Path $game 'Among Us.exe') -WorkingDirectory $game }
}
""";
}
