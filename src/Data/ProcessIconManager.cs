using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace SpeedThree
{
    // ==========================================
    // Real Application Icon Extractor & Cache
    // ==========================================
    public static class ProcessIconManager
    {
        private static Dictionary<string, Image> cache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private static Dictionary<string, string> knownPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static Image defaultIcon = null;

        public static void RegisterExePath(string processName, string exePath)
        {
            if (string.IsNullOrEmpty(processName) || string.IsNullOrEmpty(exePath)) return;
            if (File.Exists(exePath))
            {
                knownPaths[processName] = exePath;
            }
        }

        public static Image GetIcon(string processName)
        {
            return GetIcon(0, processName);
        }

        public static Image GetIcon(int pid, string processName)
        {
            if (string.IsNullOrEmpty(processName)) return GetDefaultIcon();
            string key = processName.ToLower();

            Image cachedImg;
            if (cache.TryGetValue(key, out cachedImg) && cachedImg != null)
            {
                return cachedImg;
            }

            string exePath = null;

            // 1. If PID is provided, try to extract path from running process
            if (pid > 0)
            {
                exePath = GetExecutablePath(pid);
            }

            // 2. If no PID or PID path failed, try resolving by process name if running
            if (string.IsNullOrEmpty(exePath))
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(processName);
                    if (procs != null && procs.Length > 0)
                    {
                        for (int i = 0; i < procs.Length; i++)
                        {
                            exePath = GetExecutablePath(procs[i].Id);
                            if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath)) break;
                        }
                    }
                }
                catch { }
            }

            // 3. If still null, check our known paths memory
            if (string.IsNullOrEmpty(exePath))
            {
                string kp;
                if (knownPaths.TryGetValue(processName, out kp) && File.Exists(kp))
                {
                    exePath = kp;
                }
            }

            // 4. If still null, search Windows Registry App Paths & common locations
            if (string.IsNullOrEmpty(exePath))
            {
                exePath = FindInstalledExePath(processName);
            }

            // 5. Extract icon from discovered exePath
            Image result = null;
            if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
            {
                knownPaths[processName] = exePath;
                try
                {
                    using (Icon ico = Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (ico != null)
                        {
                            Bitmap bmp = new Bitmap(18, 18);
                            using (Graphics g = Graphics.FromImage(bmp))
                            {
                                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                g.SmoothingMode = SmoothingMode.AntiAlias;
                                g.DrawIcon(ico, new Rectangle(0, 0, 18, 18));
                            }
                            result = bmp;
                        }
                    }
                }
                catch { }
            }

            if (result != null)
            {
                cache[key] = result;
                return result;
            }

            // Do not permanently cache defaultIcon so that as soon as the app starts, it updates!
            return GetDefaultIcon();
        }

        private static string FindInstalledExePath(string processName)
        {
            string cleanName = processName.Trim();
            if (cleanName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                cleanName = cleanName.Substring(0, cleanName.Length - 4);
            }

            // A. Check Windows App Paths in Registry (HKLM & HKCU)
            try
            {
                string[] subKeys = new string[] {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + cleanName + ".exe",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\" + cleanName + ".exe"
                };

                foreach (string subKey in subKeys)
                {
                    using (RegistryKey rk = Registry.LocalMachine.OpenSubKey(subKey))
                    {
                        if (rk != null)
                        {
                            object v = rk.GetValue("");
                            if (v != null)
                            {
                                string p = v.ToString().Trim('"', ' ');
                                if (File.Exists(p)) return p;
                            }
                        }
                    }
                    using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(subKey))
                    {
                        if (rk != null)
                        {
                            object v = rk.GetValue("");
                            if (v != null)
                            {
                                string p = v.ToString().Trim('"', ' ');
                                if (File.Exists(p)) return p;
                            }
                        }
                    }
                }
            }
            catch { }

            // B. Common known application folders
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string roamApp = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                string progFiles86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

                string[] candidates = new string[] {
                    Path.Combine(roamApp, @"Telegram Desktop\Telegram.exe"),
                    Path.Combine(localApp, @"Programs\telegram\Telegram.exe"),
                    Path.Combine(localApp, @"Programs\antigravity\Antigravity.exe"),
                    Path.Combine(progFiles, @"Google\Chrome\Application\chrome.exe"),
                    Path.Combine(progFiles86, @"Google\Chrome\Application\chrome.exe"),
                    Path.Combine(progFiles, @"BraveSoftware\Brave-Browser\Application\brave.exe"),
                    Path.Combine(progFiles, @"Mozilla Firefox\firefox.exe"),
                    Path.Combine(progFiles86, @"Microsoft\Edge\Application\msedge.exe"),
                    Path.Combine(progFiles, @"Microsoft\Edge\Application\msedge.exe"),
                    Path.Combine(localApp, @"Programs\Microsoft VS Code\Code.exe"),
                    Path.Combine(localApp, @"Discord\Update.exe"),
                    Path.Combine(localApp, @"Spotify\Spotify.exe"),
                    Path.Combine(localApp, @"ABDownloadManager\ABDownloadManager.exe"),
                    Path.Combine(progFiles, @"v2rayN\v2rayN.exe"),
                    @"C:\v2rayN-windows-64\v2rayN.exe"
                };

                for (int i = 0; i < candidates.Length; i++)
                {
                    string cand = candidates[i];
                    if (File.Exists(cand))
                    {
                        string fn = Path.GetFileNameWithoutExtension(cand);
                        if (string.Equals(fn, cleanName, StringComparison.OrdinalIgnoreCase))
                        {
                            return cand;
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        public static string ResolveExePath(int pid, string processName)
        {
            string exePath = null;
            if (pid > 0) exePath = GetExecutablePath(pid);
            if (string.IsNullOrEmpty(exePath) && !string.IsNullOrEmpty(processName))
            {
                string kp;
                if (knownPaths.TryGetValue(processName, out kp) && File.Exists(kp)) exePath = kp;
            }
            if (string.IsNullOrEmpty(exePath) && !string.IsNullOrEmpty(processName))
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(processName);
                    for (int i = 0; i < procs.Length; i++)
                    {
                        exePath = GetExecutablePath(procs[i].Id);
                        if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath)) break;
                    }
                }
                catch { }
            }
            if (string.IsNullOrEmpty(exePath) && !string.IsNullOrEmpty(processName))
            {
                exePath = FindInstalledExePath(processName);
            }
            if (!string.IsNullOrEmpty(exePath) && !string.IsNullOrEmpty(processName) && File.Exists(exePath))
            {
                knownPaths[processName] = exePath;
            }
            return exePath;
        }

        public static string GetExecutablePath(int pid)
        {
            if (pid <= 0) return null;
            IntPtr hProcess = NativeMethods.OpenProcess(0x1000, false, pid);
            if (hProcess != IntPtr.Zero)
            {
                try
                {
                    StringBuilder sb = new StringBuilder(1024);
                    int size = 1024;
                    if (NativeMethods.QueryFullProcessImageName(hProcess, 0, sb, ref size))
                    {
                        return sb.ToString();
                    }
                }
                finally
                {
                    NativeMethods.CloseHandle(hProcess);
                }
            }
            return null;
        }

        private static Image GetDefaultIcon()
        {
            if (defaultIcon != null) return defaultIcon;

            Bitmap bmp = new Bitmap(18, 18);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(37, 99, 235)))
                {
                    g.FillEllipse(bg, 2, 2, 14, 14);
                }
                using (Pen p = new Pen(Color.White, 1.8f))
                {
                    g.DrawEllipse(p, 5, 5, 8, 8);
                }
            }
            defaultIcon = bmp;
            return defaultIcon;
        }
    }
}
