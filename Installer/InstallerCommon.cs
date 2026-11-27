using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace GenshinApp.Setup
{
    /// <summary>
    /// Shared metadata, shortcuts, registry, and cleanup helpers for the installer and uninstaller.
    /// </summary>
    internal static class AppMetadata
    {
        public const string AppId = "GenshinApp";
        public const string AppDisplayName = "Genshin RPG";
        public const string AppSubtitle = "Каталог персонажів та покрокова текстова гра";
        public const string AppVersion = "1.0.0";
        public const string Publisher = "Булаєнко Дмитро (КН35, Коледж «Оптіма»)";
        public const string GuiExeName = "GenshinGui.exe";
        public const string CliExeName = "App.exe";
        public const string UninstallExeName = "Uninstall.exe";
        public const string ManifestFileName = "install_manifest.txt";
        public const string PayloadResourceName = "GenshinApp.Setup.payload.zip";
        public const string UninstallRegistrySubKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\GenshinApp";
    }

    internal sealed class InstallOptions
    {
        public bool Silent;
        public bool Uninstall;
        public bool CreateDesktopShortcut = true;
        public bool CreateStartMenuShortcuts = true;
        public bool RemoveUserData;
        public bool NoLaunch;
        public string TargetDirectory = InstallerServices.GetDefaultInstallDirectory();

        public static InstallOptions Parse(string[] args, bool defaultUninstall)
        {
            var opts = new InstallOptions();
            opts.Uninstall = defaultUninstall;

            if (args == null)
            {
                return opts;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string arg = (args[i] ?? string.Empty).Trim();
                if (arg.Length == 0)
                {
                    continue;
                }

                if (string.Equals(arg, "/S", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "--silent", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "-s", StringComparison.OrdinalIgnoreCase))
                {
                    opts.Silent = true;
                }
                else if (string.Equals(arg, "--uninstall", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "/U", StringComparison.OrdinalIgnoreCase))
                {
                    opts.Uninstall = true;
                }
                else if (string.Equals(arg, "--no-shortcuts", StringComparison.OrdinalIgnoreCase))
                {
                    opts.CreateDesktopShortcut = false;
                    opts.CreateStartMenuShortcuts = false;
                }
                else if (string.Equals(arg, "--remove-user-data", StringComparison.OrdinalIgnoreCase))
                {
                    opts.RemoveUserData = true;
                }
                else if (string.Equals(arg, "--no-launch", StringComparison.OrdinalIgnoreCase))
                {
                    opts.NoLaunch = true;
                }
                else if (arg.StartsWith("--dir=", StringComparison.OrdinalIgnoreCase))
                {
                    string val = arg.Substring("--dir=".Length).Trim().Trim('"');
                    if (val.Length > 0)
                    {
                        opts.TargetDirectory = Path.GetFullPath(val);
                    }
                }
                else if (string.Equals(arg, "--dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    string val = (args[++i] ?? string.Empty).Trim().Trim('"');
                    if (val.Length > 0)
                    {
                        opts.TargetDirectory = Path.GetFullPath(val);
                    }
                }
            }

            return opts;
        }
    }

    internal static class InstallerServices
    {
        public static string GetDefaultInstallDirectory()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(localAppData))
            {
                localAppData = AppDomain.CurrentDomain.BaseDirectory;
            }
            return Path.Combine(localAppData, "Programs", AppMetadata.AppId);
        }

        public static string GetUserDataDirectory()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return string.IsNullOrEmpty(localAppData)
                ? string.Empty
                : Path.Combine(localAppData, AppMetadata.AppId);
        }

        public static string GetStartMenuFolderPath()
        {
            string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            return Path.Combine(programs, AppMetadata.AppDisplayName);
        }

        public static string ResolveInstallDirectoryFromRunningExecutable()
        {
            string exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
                ?? AppDomain.CurrentDomain.BaseDirectory;
            string manifestHere = Path.Combine(exeDir, AppMetadata.ManifestFileName);
            if (File.Exists(manifestHere))
            {
                return Path.GetFullPath(exeDir);
            }

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AppMetadata.UninstallRegistrySubKey))
                {
                    if (key != null)
                    {
                        object loc = key.GetValue("InstallLocation");
                        if (loc is string && !string.IsNullOrEmpty((string)loc))
                        {
                            return Path.GetFullPath((string)loc);
                        }
                    }
                }
            }
            catch
            {
            }

            return GetDefaultInstallDirectory();
        }

        public static void CreateShortcut(
            string shortcutPath,
            string targetPath,
            string workingDirectory,
            string description,
            string iconPath)
        {
            string parentDir = Path.GetDirectoryName(shortcutPath);
            if (!string.IsNullOrEmpty(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                throw new InvalidOperationException("WScript.Shell COM component is unavailable.");
            }

            object shell = null;
            object shortcut = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { shortcutPath });

                Type shortcutType = shortcut.GetType();
                shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDirectory });
                shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
                if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
                {
                    shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconPath + ",0" });
                }
                shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                if (shortcut != null && Marshal.IsComObject(shortcut))
                {
                    Marshal.FinalReleaseComObject(shortcut);
                }
                if (shell != null && Marshal.IsComObject(shell))
                {
                    Marshal.FinalReleaseComObject(shell);
                }
            }
        }

        public static List<string> CreateStandardShortcuts(string installDir, bool desktop, bool startMenu)
        {
            var created = new List<string>();
            string guiExe = Path.Combine(installDir, AppMetadata.GuiExeName);
            string cliExe = Path.Combine(installDir, AppMetadata.CliExeName);
            string uninstallExe = Path.Combine(installDir, AppMetadata.UninstallExeName);

            if (desktop)
            {
                string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (!string.IsNullOrEmpty(desktopDir))
                {
                    string lnk = Path.Combine(desktopDir, AppMetadata.AppDisplayName + ".lnk");
                    CreateShortcut(lnk, guiExe, installDir, AppMetadata.AppSubtitle, guiExe);
                    created.Add(lnk);
                }
            }

            if (startMenu)
            {
                string menuDir = GetStartMenuFolderPath();
                Directory.CreateDirectory(menuDir);

                string guiLnk = Path.Combine(menuDir, "Genshin RPG (GUI).lnk");
                CreateShortcut(guiLnk, guiExe, installDir, AppMetadata.AppSubtitle, guiExe);
                created.Add(guiLnk);

                if (File.Exists(cliExe))
                {
                    string cliLnk = Path.Combine(menuDir, "Genshin RPG (CLI).lnk");
                    CreateShortcut(cliLnk, cliExe, installDir, "Консольний інтерфейс Genshin RPG", cliExe);
                    created.Add(cliLnk);
                }

                if (File.Exists(uninstallExe))
                {
                    string uninstLnk = Path.Combine(menuDir, "Видалити Genshin RPG.lnk");
                    CreateShortcut(uninstLnk, uninstallExe, installDir, "Видалити додаток Genshin RPG", uninstallExe);
                    created.Add(uninstLnk);
                }
            }

            return created;
        }

        public static void RegisterUninstallEntry(string installDir, long estimatedSizeBytes)
        {
            string guiExe = Path.Combine(installDir, AppMetadata.GuiExeName);
            string uninstallExe = Path.Combine(installDir, AppMetadata.UninstallExeName);

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppMetadata.UninstallRegistrySubKey))
            {
                if (key == null)
                {
                    return;
                }

                key.SetValue("DisplayName", AppMetadata.AppDisplayName, RegistryValueKind.String);
                key.SetValue("DisplayVersion", AppMetadata.AppVersion, RegistryValueKind.String);
                key.SetValue("Publisher", AppMetadata.Publisher, RegistryValueKind.String);
                key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                key.SetValue("DisplayIcon", guiExe, RegistryValueKind.String);
                key.SetValue("UninstallString", string.Format("\"{0}\"", uninstallExe), RegistryValueKind.String);
                key.SetValue("QuietUninstallString", string.Format("\"{0}\" /S", uninstallExe), RegistryValueKind.String);
                key.SetValue("EstimatedSize", (int)Math.Max(1, estimatedSizeBytes / 1024), RegistryValueKind.DWord);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        public static void WriteManifest(string installDir, IEnumerable<string> relativeFiles, IEnumerable<string> shortcutPaths)
        {
            string manifestPath = Path.Combine(installDir, AppMetadata.ManifestFileName);
            var lines = new List<string>();
            foreach (string rel in relativeFiles)
            {
                lines.Add("FILE:" + rel);
            }
            foreach (string lnk in shortcutPaths)
            {
                lines.Add("SHORTCUT:" + lnk);
            }
            File.WriteAllLines(manifestPath, lines.ToArray(), System.Text.Encoding.UTF8);
        }

        public static void PerformUninstall(string installDir, bool removeUserData, bool scheduleSelfDelete)
        {
            string normalizedDir = Path.GetFullPath(installDir);
            string currentExe = Path.GetFullPath(Assembly.GetExecutingAssembly().Location);
            string manifestPath = Path.Combine(normalizedDir, AppMetadata.ManifestFileName);

            var filesToDelete = new List<string>();
            var shortcutsToDelete = new List<string>();

            if (File.Exists(manifestPath))
            {
                string[] lines = File.ReadAllLines(manifestPath, System.Text.Encoding.UTF8);
                foreach (string raw in lines)
                {
                    string line = (raw ?? string.Empty).Trim();
                    if (line.StartsWith("FILE:", StringComparison.Ordinal))
                    {
                        string rel = line.Substring("FILE:".Length);
                        string candidate = Path.GetFullPath(Path.Combine(normalizedDir, rel));
                        if (IsPathInsideDirectory(candidate, normalizedDir))
                        {
                            filesToDelete.Add(candidate);
                        }
                    }
                    else if (line.StartsWith("SHORTCUT:", StringComparison.Ordinal))
                    {
                        shortcutsToDelete.Add(line.Substring("SHORTCUT:".Length));
                    }
                }
            }
            else
            {
                string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (!string.IsNullOrEmpty(desktopDir))
                {
                    shortcutsToDelete.Add(Path.Combine(desktopDir, AppMetadata.AppDisplayName + ".lnk"));
                }
                string menuDir = GetStartMenuFolderPath();
                shortcutsToDelete.Add(Path.Combine(menuDir, "Genshin RPG (GUI).lnk"));
                shortcutsToDelete.Add(Path.Combine(menuDir, "Genshin RPG (CLI).lnk"));
                shortcutsToDelete.Add(Path.Combine(menuDir, "Видалити Genshin RPG.lnk"));

                if (Directory.Exists(normalizedDir))
                {
                    foreach (string f in Directory.GetFiles(normalizedDir, "*", SearchOption.AllDirectories))
                    {
                        filesToDelete.Add(Path.GetFullPath(f));
                    }
                }
            }

            foreach (string lnk in shortcutsToDelete)
            {
                TryDeleteFile(lnk);
            }

            string startMenuFolder = GetStartMenuFolderPath();
            TryDeleteEmptyDirectory(startMenuFolder);

            bool deferCurrentExe = false;
            foreach (string file in filesToDelete)
            {
                if (string.Equals(file, currentExe, StringComparison.OrdinalIgnoreCase))
                {
                    deferCurrentExe = true;
                    continue;
                }
                TryDeleteFile(file);
            }

            TryDeleteFile(manifestPath);
            DeleteEmptySubdirectories(normalizedDir);

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(AppMetadata.UninstallRegistrySubKey, false);
            }
            catch
            {
            }

            if (removeUserData)
            {
                string userData = GetUserDataDirectory();
                if (!string.IsNullOrEmpty(userData) && Directory.Exists(userData))
                {
                    try
                    {
                        Directory.Delete(userData, true);
                    }
                    catch
                    {
                    }
                }
            }

            if (scheduleSelfDelete && deferCurrentExe && File.Exists(currentExe))
            {
                ScheduleSelfCleanup(currentExe, normalizedDir);
            }
            else
            {
                TryDeleteEmptyDirectory(normalizedDir);
            }
        }

        public static bool IsPathInsideDirectory(string filePath, string rootDirectory)
        {
            string rootWithSep = Path.GetFullPath(rootDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string fullFile = Path.GetFullPath(filePath);
            return fullFile.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase);
        }

        private static void TryDeleteFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }
            try
            {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
            }
            catch
            {
            }
        }

        private static void TryDeleteEmptyDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                return;
            }
            try
            {
                if (Directory.GetFileSystemEntries(dir).Length == 0)
                {
                    Directory.Delete(dir, false);
                }
            }
            catch
            {
            }
        }

        private static void DeleteEmptySubdirectories(string rootDir)
        {
            if (!Directory.Exists(rootDir))
            {
                return;
            }
            try
            {
                foreach (string sub in Directory.GetDirectories(rootDir))
                {
                    DeleteEmptySubdirectories(sub);
                    TryDeleteEmptyDirectory(sub);
                }
            }
            catch
            {
            }
        }

        private static void ScheduleSelfCleanup(string exePath, string installDir)
        {
            try
            {
                string cmdArgs = string.Format(
                    "/c ping 127.0.0.1 -n 2 > nul & del /f /q \"{0}\" & rmdir \"{1}\" 2>nul",
                    exePath,
                    installDir);

                var psi = new ProcessStartInfo("cmd.exe", cmdArgs);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch
            {
            }
        }
    }
}
