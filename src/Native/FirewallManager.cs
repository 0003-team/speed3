using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace SpeedThree
{
    public class BlockedAppRule
    {
        public string RuleName;
        public string AppName;
        public string ExePath;
        public DateTime BlockedAt;
    }

    // ==========================================
    // Windows Advanced Firewall Manager
    // Zero-Dependency COM + Netsh Engine
    // ==========================================
    public class FirewallManager
    {
        private static readonly FirewallManager _instance = new FirewallManager();
        public static FirewallManager Instance { get { return _instance; } }

        private const string RulePrefix = "speedthree_Block_";
        private readonly object _lock = new object();
        private readonly string _stateFilePath;

        private readonly Dictionary<string, BlockedAppRule> _rulesByPath = new Dictionary<string, BlockedAppRule>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _blockedAppNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> ProtectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "system", "idle", "svchost", "csrss", "wininit", "winlogon",
            "services", "lsass", "smss", "explorer", "dwm", "fontdrvhost",
            "registry", "memory compression", "secure system", "spoolsv",
            "audiodg", "speedthree", "speed3"
        };

        private FirewallManager()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "speedthree");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                _stateFilePath = Path.Combine(dir, "firewall_rules.dat");
            }
            catch
            {
                _stateFilePath = "firewall_rules.dat";
            }

            LoadState();
        }

        public void SyncWfpRules()
        {
            if (!MainForm.IsAdmin()) return;
            List<BlockedAppRule> snapshot;
            lock (_lock)
            {
                snapshot = new List<BlockedAppRule>(_rulesByPath.Values);
            }
            for (int i = 0; i < snapshot.Count; i++)
            {
                try
                {
                    if (!string.IsNullOrEmpty(snapshot[i].ExePath) && File.Exists(snapshot[i].ExePath))
                    {
                        uint wfpErr;
                        WfpFirewallEngine.AddAppBlock(snapshot[i].ExePath, snapshot[i].AppName, out wfpErr);
                        WfpFirewallEngine.CloseActiveTcpConnections(snapshot[i].ExePath, snapshot[i].AppName);
                    }
                }
                catch { }
            }
        }

        public bool IsProtected(string appName, string exePath)
        {
            if (!string.IsNullOrEmpty(appName))
            {
                string clean = appName.Trim();
                if (clean.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    clean = clean.Substring(0, clean.Length - 4);
                }
                if (ProtectedNames.Contains(clean)) return true;
            }

            if (!string.IsNullOrEmpty(exePath))
            {
                try
                {
                    if (string.Equals(Path.GetFullPath(exePath), Path.GetFullPath(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                    string fn = Path.GetFileNameWithoutExtension(exePath);
                    if (ProtectedNames.Contains(fn)) return true;
                }
                catch { }
            }

            return false;
        }

        public bool IsAppBlocked(string appName, string exePath)
        {
            lock (_lock)
            {
                if (!string.IsNullOrEmpty(exePath) && _rulesByPath.ContainsKey(exePath))
                {
                    return true;
                }
                if (!string.IsNullOrEmpty(appName))
                {
                    string clean = appName.Trim();
                    if (clean.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        clean = clean.Substring(0, clean.Length - 4);
                    }
                    if (_blockedAppNames.Contains(clean)) return true;
                }
                return false;
            }
        }

        public List<BlockedAppRule> GetBlockedRules()
        {
            lock (_lock)
            {
                List<BlockedAppRule> list = new List<BlockedAppRule>(_rulesByPath.Values);
                list.Sort(delegate(BlockedAppRule a, BlockedAppRule b) {
                    return b.BlockedAt.CompareTo(a.BlockedAt);
                });
                return list;
            }
        }

        public int BlockedCount
        {
            get
            {
                lock (_lock)
                {
                    return _rulesByPath.Count;
                }
            }
        }

        public bool BlockApp(string appName, string exePath, out string errorMsg)
        {
            errorMsg = "";

            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
            {
                errorMsg = I18n.T("مسیر فایل اجرایی برنامه (.exe) یافت نشد.", "Application executable path (.exe) could not be located.");
                return false;
            }

            if (IsProtected(appName, exePath))
            {
                errorMsg = I18n.T("امکان مسدودسازی پروسه‌های حیاتی و سیستمی ویندوز یا خود برنامه وجود ندارد.", "Core Windows system processes and speedthree itself are protected.");
                return false;
            }

            if (!MainForm.IsAdmin())
            {
                errorMsg = I18n.T("تغییر قوانین فایروال ویندوز نیازمند اجرای برنامه با دسترسی ادمین (Administrator) است.", "Modifying Windows Firewall rules requires Administrator privileges.");
                return false;
            }

            string cleanName = !string.IsNullOrEmpty(appName) ? appName.Trim() : Path.GetFileNameWithoutExtension(exePath);
            if (cleanName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                cleanName = cleanName.Substring(0, cleanName.Length - 4);
            }

            string ruleName = BuildRuleName(cleanName, exePath);

            // 1. Register Kernel WFP block filters (IPv4 + IPv6, covers direct + loopback 127.0.0.1 proxy)
            uint wfpErr;
            bool wfpOk = WfpFirewallEngine.AddAppBlock(exePath, cleanName, out wfpErr);

            // 2. Also register standard Windows Defender Firewall rule for OS visibility
            TryRemoveWindowsFirewallRule(ruleName);
            bool fwOk = TryAddWindowsFirewallRule(ruleName, exePath);
            if (!fwOk)
            {
                fwOk = TryAddViaNetsh(ruleName, exePath);
            }

            if (!wfpOk && !fwOk)
            {
                errorMsg = string.Format(I18n.T("ثبت قانون در فایروال ویندوز با خطا مواجه شد (کد: 0x{0:X8}). مطمئن شوید سرویس BFE و فایروال فعال هستند.", "Failed to register firewall rule (Code: 0x{0:X8}). Ensure BFE and Firewall services are running."), wfpErr);
                return false;
            }

            // 3. Sever any already-open TCP connections for this app without killing the process
            WfpFirewallEngine.CloseActiveTcpConnections(exePath, cleanName);

            lock (_lock)
            {
                BlockedAppRule rule = new BlockedAppRule();
                rule.RuleName = ruleName;
                rule.AppName = cleanName;
                rule.ExePath = exePath;
                rule.BlockedAt = DateTime.Now;

                _rulesByPath[exePath] = rule;
                _blockedAppNames.Add(cleanName);
                SaveState();
            }

            return true;
        }

        public bool UnblockApp(string exePath, out string errorMsg)
        {
            return UnblockApp(null, exePath, out errorMsg);
        }

        public bool UnblockApp(string appName, string exePath, out string errorMsg)
        {
            errorMsg = "";

            if (!MainForm.IsAdmin())
            {
                errorMsg = I18n.T("حذف قوانین فایروال نیازمند دسترسی ادمین (Administrator) است.", "Removing Windows Firewall rules requires Administrator privileges.");
                return false;
            }

            string cleanName = !string.IsNullOrEmpty(appName) ? appName.Trim() : "";
            if (cleanName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                cleanName = cleanName.Substring(0, cleanName.Length - 4);
            }

            BlockedAppRule existing = null;
            lock (_lock)
            {
                if (!string.IsNullOrEmpty(exePath))
                {
                    _rulesByPath.TryGetValue(exePath, out existing);
                }

                if (existing == null && !string.IsNullOrEmpty(cleanName))
                {
                    foreach (var kvp in _rulesByPath)
                    {
                        if (string.Equals(kvp.Value.AppName, cleanName, StringComparison.OrdinalIgnoreCase))
                        {
                            existing = kvp.Value;
                            break;
                        }
                    }
                }
            }

            if (existing != null)
            {
                WfpFirewallEngine.RemoveAppBlock(existing.ExePath);

                bool ok = TryRemoveWindowsFirewallRule(existing.RuleName);
                if (!ok)
                {
                    TryRemoveViaNetsh(existing.RuleName);
                }

                lock (_lock)
                {
                    _rulesByPath.Remove(existing.ExePath);
                    RebuildNameSet();
                    SaveState();
                }
                return true;
            }

            errorMsg = I18n.T("قانون مسدودسازی برای این برنامه یافت نشد.", "No active firewall block rule was found for this application.");
            return false;
        }

        public bool UnblockAll(out string errorMsg)
        {
            errorMsg = "";

            if (!MainForm.IsAdmin())
            {
                errorMsg = I18n.T("آزادسازی قوانین فایروال نیازمند دسترسی ادمین (Administrator) است.", "Clearing Windows Firewall rules requires Administrator privileges.");
                return false;
            }

            List<BlockedAppRule> snapshot;
            lock (_lock)
            {
                snapshot = new List<BlockedAppRule>(_rulesByPath.Values);
            }

            WfpFirewallEngine.CleanupAllSublayer(snapshot);

            for (int i = 0; i < snapshot.Count; i++)
            {
                if (!TryRemoveWindowsFirewallRule(snapshot[i].RuleName))
                {
                    TryRemoveViaNetsh(snapshot[i].RuleName);
                }
            }

            lock (_lock)
            {
                _rulesByPath.Clear();
                _blockedAppNames.Clear();
                SaveState();
            }

            return true;
        }

        private void RebuildNameSet()
        {
            _blockedAppNames.Clear();
            foreach (var kvp in _rulesByPath)
            {
                if (!string.IsNullOrEmpty(kvp.Value.AppName))
                {
                    _blockedAppNames.Add(kvp.Value.AppName);
                }
            }
        }

        private string BuildRuleName(string cleanName, string exePath)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(exePath.ToLowerInvariant()));
                StringBuilder sb = new StringBuilder(12);
                for (int i = 0; i < 6; i++)
                {
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                }
                return string.Format("{0}{1}_{2}", RulePrefix, cleanName, sb.ToString());
            }
        }

        private bool TryAddWindowsFirewallRule(string ruleName, string exePath)
        {
            try
            {
                Type policyType = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
                Type ruleType = Type.GetTypeFromProgID("HNetCfg.FWRule");
                if (policyType == null || ruleType == null) return false;

                object policy = Activator.CreateInstance(policyType);
                object rule = Activator.CreateInstance(ruleType);

                ruleType.InvokeMember("Name", BindingFlags.SetProperty, null, rule, new object[] { ruleName });
                ruleType.InvokeMember("Description", BindingFlags.SetProperty, null, rule, new object[] { "Blocked outbound network access via speedthree Firewall" });
                ruleType.InvokeMember("ApplicationName", BindingFlags.SetProperty, null, rule, new object[] { exePath });
                ruleType.InvokeMember("Direction", BindingFlags.SetProperty, null, rule, new object[] { 2 }); // NET_FW_RULE_DIR_OUT = 2
                ruleType.InvokeMember("Action", BindingFlags.SetProperty, null, rule, new object[] { 0 });    // NET_FW_ACTION_BLOCK = 0
                ruleType.InvokeMember("Enabled", BindingFlags.SetProperty, null, rule, new object[] { true });
                ruleType.InvokeMember("Profiles", BindingFlags.SetProperty, null, rule, new object[] { 0x7FFFFFFF }); // All profiles

                object rules = policyType.InvokeMember("Rules", BindingFlags.GetProperty, null, policy, null);
                rules.GetType().InvokeMember("Add", BindingFlags.InvokeMethod, null, rules, new object[] { rule });
                return true;
            }
            catch
            {
                return false;
            }
        }

        private bool TryRemoveWindowsFirewallRule(string ruleName)
        {
            try
            {
                Type policyType = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
                if (policyType == null) return false;

                object policy = Activator.CreateInstance(policyType);
                object rules = policyType.InvokeMember("Rules", BindingFlags.GetProperty, null, policy, null);
                rules.GetType().InvokeMember("Remove", BindingFlags.InvokeMethod, null, rules, new object[] { ruleName });
                return true;
            }
            catch
            {
                return false;
            }
        }

        private bool TryAddViaNetsh(string ruleName, string exePath)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("netsh", string.Format("advfirewall firewall add rule name=\"{0}\" dir=out action=block program=\"{1}\" enable=yes profile=any", ruleName, exePath));
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(4000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private bool TryRemoveViaNetsh(string ruleName)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("netsh", string.Format("advfirewall firewall delete rule name=\"{0}\"", ruleName));
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(4000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private void SaveState()
        {
            try
            {
                string tmp = _stateFilePath + ".tmp";
                using (StreamWriter sw = new StreamWriter(tmp, false, Encoding.UTF8))
                {
                    foreach (var kvp in _rulesByPath)
                    {
                        BlockedAppRule r = kvp.Value;
                        sw.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}", r.RuleName, r.AppName, r.ExePath, r.BlockedAt.ToString("o", CultureInfo.InvariantCulture)));
                    }
                }
                if (File.Exists(_stateFilePath)) File.Delete(_stateFilePath);
                File.Move(tmp, _stateFilePath);
            }
            catch { }
        }

        private void LoadState()
        {
            lock (_lock)
            {
                if (!File.Exists(_stateFilePath)) return;
                try
                {
                    string[] lines = File.ReadAllLines(_stateFilePath, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string[] parts = lines[i].Split('|');
                        if (parts.Length >= 4)
                        {
                            BlockedAppRule r = new BlockedAppRule();
                            r.RuleName = parts[0];
                            r.AppName = parts[1];
                            r.ExePath = parts[2];
                            DateTime dt;
                            if (!DateTime.TryParse(parts[3], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dt)) dt = DateTime.Now;
                            r.BlockedAt = dt;
                            if (!string.IsNullOrEmpty(r.ExePath))
                            {
                                _rulesByPath[r.ExePath] = r;
                                _blockedAppNames.Add(r.AppName);
                            }
                        }
                    }
                }
                catch { }
            }
        }
    }
}
