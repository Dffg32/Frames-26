using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the Windows game into Build/Juegardo/Juegardo.exe, with the Jugar.bat launcher next to it.
// The server goes in Build/Juegardo/Servidor (see the documentation, section 9.3).
// From the editor: menu Juegardo > Crear .exe para Windows.
// From the command line (with the project closed in the editor):
//   Unity.exe -batchmode -quit -projectPath <project> -executeMethod BuildGame.Windows -logFile build.log
//
// It's a development build on purpose: the game talks to the local server over plain HTTP
// (http://localhost:5080), and the project only allows HTTP in development builds (see NetworkSettings.cs).
public static class BuildGame
{
    const string OutputFolder = "Build/Juegardo";

    // Jugar.bat, written next to the game: starts the server from the Servidor folder (published there
    // with dotnet publish), then the game, and stops that server when the game closes.
    static readonly string[] Launcher =
    {
        "@echo off",
        "rem Starts the Juegardo server (for accounts, saved games and the ranking) and then the game.",
        "rem The server closes by itself when the game does.",
        "cd /d \"%~dp0\"",
        "",
        "set \"ASPNETCORE_ENVIRONMENT=Development\"",
        "set \"ASPNETCORE_URLS=http://localhost:5080\"",
        "start \"Servidor de Juegardo\" /min /d \"%~dp0Servidor\" \"%~dp0Servidor\\JuegardoApi.exe\"",
        "",
        "rem Give the server a moment to create the database before the game starts.",
        "timeout /t 3 /nobreak >nul",
        "",
        "rem A hidden helper starts the game, waits for it to close and then stops the server from this",
        "rem folder only (another copy of the game running its own server is left alone).",
        "start \"\" /min powershell -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -Command \"$game = Start-Process -FilePath '%~dp0Juegardo.exe' -WorkingDirectory '%~dp0' -PassThru; $game.WaitForExit(); Get-Process JuegardoApi -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq '%~dp0Servidor\\JuegardoApi.exe' } | Stop-Process -Force\"",
        "",
    };

    [MenuItem("Juegardo/Crear .exe para Windows")]
    public static void Windows()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(OutputFolder, "Juegardo.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development,
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            // IL2CPP leaves its debug files here; they aren't needed to play.
            var backup = Path.Combine(OutputFolder, "Juegardo_BackUpThisFolder_ButDontShipItWithYourGame");
            if (Directory.Exists(backup)) Directory.Delete(backup, true);
            File.WriteAllText(Path.Combine(OutputFolder, "Jugar.bat"), string.Join("\r\n", Launcher));
            Debug.Log($"Juego compilado en {Path.GetFullPath(OutputFolder)}");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(options.locationPathName);
        }
        else
        {
            Debug.LogError($"La compilación ha fallado: {report.summary.result} ({report.summary.totalErrors} errores)");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
