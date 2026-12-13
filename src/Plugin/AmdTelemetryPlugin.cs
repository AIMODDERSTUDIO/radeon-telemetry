/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using Frosty.Core;
using Frosty.Core.Attributes;
using FrostySdk;
using FrostySdk.Interfaces;
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Windows;

[assembly: AssemblyVersion("1.4.2.0")]
[assembly: AssemblyFileVersion("1.4.2.0")]
[assembly: AssemblyInformationalVersion("1.4.2+source")]
[assembly: PluginDisplayName("AMD Telemetry Plugin")]
[assembly: PluginAuthor("AI MODDER")]
[assembly: PluginVersion(AmdTelemetry.PluginTools.Version)]
[assembly: PluginValidForProfile((int)ProfileVersion.StarWarsBattlefrontII)]
[assembly: RegisterExecutionAction(typeof(AmdTelemetry.LaunchAction))]

namespace AmdTelemetry
{
    public sealed class LaunchAction : ExecutionAction
    {
        public override Action<ILogger, PluginManagerType, CancellationToken> PreLaunchAction { get { return delegate { }; } }
        public override Action<ILogger, PluginManagerType, CancellationToken> PostLaunchAction { get { return AfterLaunch; } }

        private static void AfterLaunch(ILogger logger, PluginManagerType managerType, CancellationToken cancellation)
        {
            if (managerType != PluginManagerType.ModManager || cancellation.IsCancellationRequested ||
                !string.Equals(ProfilesLibrary.ProfileName, "starwarsbattlefrontii", StringComparison.OrdinalIgnoreCase)) return;
            var prefs = new OverlayPreferences(OverlayPreferences.UserPath);
            if (!prefs.AutoStart) return;
            try
            {
                PluginTools.Start("--autostart");
                logger.Log("AMD Telemetry Plugin handed off overlay startup.");
            }
            catch (Exception error) when (error is IOException || error is InvalidDataException || error is UnauthorizedAccessException ||
                error is System.ComponentModel.Win32Exception || error is InvalidOperationException)
            {
                logger.Log("AMD Telemetry Plugin could not start: {0}", error.Message);
            }
        }
    }

    public static class PluginTools
    {
        internal const string Version = "1.4.2";
        // 1.4.2 changes the Frosty settings view. The packaged overlay runtime is the 1.4.1 build.
        private const string OverlayRuntimeVersion = "1.4.1";

        public static void OpenSettings()
        {
            var app = Application.Current;
            if (app != null && app.Dispatcher.Invoke(WorkspaceSettings.TryOpen)) return;
            Start("--settings");
        }

        internal static void Start(string command)
        {
            var assembly = typeof(PluginTools).Assembly;
            string folder = Path.GetDirectoryName(assembly.Location);
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string prefix = programFiles.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!folder.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Install AMD Telemetry Plugin through Frosty’s Import plugin action.");
            CheckForLinks(folder);
            // Keep local builds separate from previously extracted release binaries.
            string runtime = Path.Combine(folder, "Telemetry-" + OverlayRuntimeVersion + "-" + assembly.ManifestModule.ModuleVersionId.ToString("N"));
            Directory.CreateDirectory(runtime);
            CheckForLinks(runtime);
            string overlay = InstallResource(assembly, runtime, "Battlefront II Telemetry.exe");
            InstallResource(assembly, runtime, "PresentMon.exe");
            InstallResource(assembly, runtime, "PresentMon-LICENSE.txt");
            using (var process = Process.Start(new ProcessStartInfo(overlay, command)
            {
                WorkingDirectory = runtime,
                UseShellExecute = false
            }))
            {
                if (process == null) throw new InvalidOperationException("Windows did not start AMD Telemetry Plugin.");
            }
        }

        private static void CheckForLinks(string folder)
        {
            for (var directory = new DirectoryInfo(folder); directory != null; directory = directory.Parent)
                if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("The telemetry installation folder is a link.");
        }

        private static string InstallResource(Assembly assembly, string folder, string name)
        {
            string path = Path.Combine(folder, name);
            using (Stream resource = assembly.GetManifestResourceStream(name))
            using (var hash = SHA256.Create())
            {
                if (resource == null) throw new InvalidDataException("The telemetry package is missing " + name + ".");
                string expected = Convert.ToBase64String(hash.ComputeHash(resource));
                if (!File.Exists(path))
                {
                    string pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        resource.Position = 0;
                        using (var output = new FileStream(pending, FileMode.CreateNew)) resource.CopyTo(output);
                        try { File.Move(pending, path); }
                        catch (IOException) when (File.Exists(path)) { }
                    }
                    finally { if (File.Exists(pending)) File.Delete(pending); }
                }
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("The telemetry file is a link: " + name);
                using (Stream installed = File.OpenRead(path))
                    if (Convert.ToBase64String(hash.ComputeHash(installed)) != expected)
                        throw new InvalidDataException("The telemetry file changed on disk: " + name);
            }
            return path;
        }
    }
}
