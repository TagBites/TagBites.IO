#nullable enable

using System.Diagnostics;
using System.Runtime.CompilerServices;
using File = System.IO.File;
using Path = System.IO.Path;

namespace TagBites.IO.Tests.Core;

// Starts the test servers from docker-compose.tests.yml once per assembly load, so no manual "docker compose up -d" is needed.
internal static class DockerTestServicesBootstrap
{
    [ModuleInitializer]
    public static void EnsureRunning()
    {
        var composeFile = FindComposeFile(AppContext.BaseDirectory);
        if (composeFile == null)
            return;

        try
        {
            var startInfo = new ProcessStartInfo("docker", $"compose -f \"{composeFile}\" up -d")
            {
                WorkingDirectory = Path.GetDirectoryName(composeFile),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            using var process = Process.Start(startInfo);
            if (process == null)
                return;

            // Output must be drained, not just redirected - minio and azurite log enough during startup to fill the pipe buffer and block the child process forever.
            process.OutputDataReceived += (_, _) => { };
            process.ErrorDataReceived += (_, _) => { };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            // Generous timeout: the first run on a machine may need to pull several images.
            process.WaitForExit(300_000);
        }
        catch
        {
            // Docker isn't installed/running - tests that need it will fail with a clear connection error instead; tests that don't (Local/Zip/Memory) are unaffected.
        }
    }

    private static string? FindComposeFile(string startDirectory)
    {
        var directory = new System.IO.DirectoryInfo(startDirectory);
        for (var i = 0; i < 10 && directory != null; i++, directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "docker-compose.tests.yml");
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }
}
