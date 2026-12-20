using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace SpeedThree
{
    // ==========================================
    // Windows DNS Switcher, Cache Flusher & UDP Port-53 Benchmarker
    // ==========================================
    public static class DnsManager
    {
        private static readonly string CustomDnsPath;
        private static int _txSeed = Environment.TickCount;

        static DnsManager()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "speedthree");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                CustomDnsPath = Path.Combine(dir, "custom_dns.ini");
            }
            catch
            {
                CustomDnsPath = "custom_dns.ini";
            }
        }

        public static List<DnsPreset> GetDefaultPresets()
        {
            List<DnsPreset> list = new List<DnsPreset>();

            list.Add(MakePreset("حالت خودکار (DHCP / ISP)", "Automatic (DHCP / ISP)", "سیستم", "System", "Auto", "Auto", "", "", true));
            list.Add(MakePreset("کلودفلر (Cloudflare)", "Cloudflare DNS", "سرعت و امنیت", "Global Speed", "1.1.1.1", "1.0.0.1", "2606:4700:4700::1111", "2606:4700:4700::1001", false));
            list.Add(MakePreset("گوگل (Google Public DNS)", "Google Public DNS", "جهانی پایدار", "Global Stable", "8.8.8.8", "8.8.4.4", "2001:4860:4860::8888", "2001:4860:4860::8844", false));
            list.Add(MakePreset("کوآد۹ (Quad9 Security)", "Quad9 Security DNS", "امنیت / ضد بدافزار", "Security", "9.9.9.9", "149.112.112.112", "2620:fe::fe", "2620:fe::9", false));
            list.Add(MakePreset("اوپن دی‌ان‌اس (OpenDNS)", "Cisco OpenDNS", "جهانی", "Global", "208.67.222.222", "208.67.220.220", "2620:119:35::35", "2620:119:53::53", false));
            list.Add(MakePreset("شکن (Shecan)", "Shecan (Anti-Sanction)", "ضدتحریم ایران", "Anti-Sanction", "178.22.122.100", "185.51.200.2", "", "", false));
            list.Add(MakePreset("رادار گیم (Radar Game)", "Radar Game DNS", "گیم و ضدتحریم", "Gaming / Bypass", "10.202.10.10", "10.202.10.11", "", "", false));
            list.Add(MakePreset("۴۰۳ آنلاین (403.online)", "403.online DNS", "ضدتحریم ایران", "Anti-Sanction", "10.202.10.202", "10.202.10.102", "", "", false));
            list.Add(MakePreset("الکترو (Electro)", "Electro DNS", "گیم و ضدتحریم", "Gaming / Bypass", "78.157.42.100", "78.157.42.101", "", "", false));
            list.Add(MakePreset("بگذر (Begzar)", "Begzar DNS", "ضدتحریم ایران", "Anti-Sanction", "185.55.226.26", "185.55.225.25", "", "", false));

            return list;
        }

        private static DnsPreset MakePreset(string nameFa, string nameEn, string catFa, string catEn, string p1, string p2, string p1v6, string p2v6, bool isDhcp)
        {
            DnsPreset d = new DnsPreset();
            d.NameFa = nameFa;
            d.NameEn = nameEn;
            d.CategoryFa = catFa;
            d.CategoryEn = catEn;
            d.Primary = p1;
            d.Secondary = p2;
            d.PrimaryV6 = p1v6;
            d.SecondaryV6 = p2v6;
            d.IsDhcp = isDhcp;
            return d;
        }

        public static void LoadCustomDns(out string primary, out string secondary)
        {
            primary = "";
            secondary = "";
            try
            {
                if (!File.Exists(CustomDnsPath)) return;
                string[] lines = File.ReadAllLines(CustomDnsPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].StartsWith("Primary=")) primary = lines[i].Substring(8).Trim();
                    else if (lines[i].StartsWith("Secondary=")) secondary = lines[i].Substring(10).Trim();
                }
            }
            catch { }
        }

        public static void SaveCustomDns(string primary, string secondary)
        {
            try
            {
                string content = string.Format("Primary={0}\r\nSecondary={1}\r\n", primary ?? "", secondary ?? "");
                File.WriteAllText(CustomDnsPath, content, Encoding.UTF8);
            }
            catch { }
        }

        public static List<NetworkAdapterInfo> GetNetworkAdapters()
        {
            List<NetworkAdapterInfo> result = new List<NetworkAdapterInfo>();
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                    {
                        // Still check if it's a named TUN like singbox_tun only to skip or label properly
                    }

                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    string descLower = (nic.Description ?? "").ToLowerInvariant();
                    string nameLower = (nic.Name ?? "").ToLowerInvariant();
                    if (descLower.Contains("loopback") || descLower.Contains("miniport") || descLower.Contains("kernel debug")) continue;

                    bool isVirtual = descLower.Contains("wintun") || descLower.Contains("tap-windows") ||
                                     descLower.Contains("vmware") || descLower.Contains("virtualbox") ||
                                     descLower.Contains("hyper-v") || descLower.Contains("tunnel") ||
                                     nameLower.Contains("singbox") || nameLower.Contains("vethernet");

                    NetworkAdapterInfo info = new NetworkAdapterInfo();
                    info.Id = nic.Id;
                    info.Name = nic.Name;
                    info.Description = nic.Description;
                    info.IsUp = nic.OperationalStatus == OperationalStatus.Up;
                    info.IsVirtualOrTun = isVirtual;

                    try
                    {
                        IPInterfaceProperties props = nic.GetIPProperties();
                        if (props != null && props.DnsAddresses != null)
                        {
                            for (int d = 0; d < props.DnsAddresses.Count; d++)
                            {
                                IPAddress ip = props.DnsAddresses[d];
                                if (ip.AddressFamily == AddressFamily.InterNetwork)
                                {
                                    info.CurrentDns.Add(ip.ToString());
                                }
                                else if (ip.AddressFamily == AddressFamily.InterNetworkV6)
                                {
                                    string v6 = ip.ToString();
                                    // Ignore Windows site-local unconfigured IPv6 DNS placeholders (fec0:0:0:ffff::1..3)
                                    if (!v6.StartsWith("fec0:0:0:ffff:", StringComparison.OrdinalIgnoreCase))
                                    {
                                        info.CurrentDnsV6.Add(v6);
                                    }
                                }
                            }
                        }
                    }
                    catch { }

                    info.IsDhcpDns = CheckIsDhcpDnsFromRegistry(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\" + nic.Id);
                    info.IsDhcpDnsV6 = CheckIsDhcpDnsFromRegistry(@"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\Interfaces\" + nic.Id);
                    result.Add(info);
                }
            }
            catch { }

            result.Sort(delegate(NetworkAdapterInfo a, NetworkAdapterInfo b) {
                int scoreA = (a.IsUp ? 10 : 0) + (!a.IsVirtualOrTun ? 5 : 0);
                int scoreB = (b.IsUp ? 10 : 0) + (!b.IsVirtualOrTun ? 5 : 0);
                return scoreB.CompareTo(scoreA);
            });

            return result;
        }

        private static bool CheckIsDhcpDnsFromRegistry(string keyPath)
        {
            if (string.IsNullOrEmpty(keyPath)) return true;
            try
            {
                using (RegistryKey rk = Registry.LocalMachine.OpenSubKey(keyPath, false))
                {
                    if (rk != null)
                    {
                        object ns = rk.GetValue("NameServer");
                        if (ns != null && !string.IsNullOrEmpty(ns.ToString().Trim()))
                        {
                            return false;
                        }
                    }
                }
            }
            catch { }
            return true;
        }

        public static bool IsValidIPv4(string ipStr)
        {
            if (string.IsNullOrEmpty(ipStr)) return false;
            IPAddress ip;
            if (IPAddress.TryParse(ipStr.Trim(), out ip))
            {
                return ip.AddressFamily == AddressFamily.InterNetwork;
            }
            return false;
        }

        public static bool IsValidIPv6(string ipStr)
        {
            if (string.IsNullOrEmpty(ipStr)) return false;
            IPAddress ip;
            if (IPAddress.TryParse(ipStr.Trim(), out ip))
            {
                return ip.AddressFamily == AddressFamily.InterNetworkV6;
            }
            return false;
        }

        public static bool SetDnsDhcp(string adapterName, out string errorMsg)
        {
            errorMsg = "";
            if (string.IsNullOrEmpty(adapterName))
            {
                errorMsg = I18n.T("کارت شبکه‌ای انتخاب نشده است.", "No network adapter selected.");
                return false;
            }
            if (!MainForm.IsAdmin())
            {
                errorMsg = I18n.T("تغییر تنظیمات DNS نیازمند دسترسی ادمین (Administrator) است.", "Changing DNS settings requires Administrator privileges.");
                return false;
            }

            string err;
            bool ok = RunNetsh(string.Format("interface ipv4 set dnsservers name=\"{0}\" source=dhcp", adapterName), out err);
            if (!ok)
            {
                errorMsg = !string.IsNullOrEmpty(err) ? err : I18n.T("خطا در بازگردانی DNS به حالت خودکار.", "Failed to reset DNS to DHCP.");
                return false;
            }

            // Also restore IPv6 DNS to automatic DHCPv6/RA
            string errV6;
            RunNetsh(string.Format("interface ipv6 set dnsservers name=\"{0}\" source=dhcp", adapterName), out errV6);

            FlushDnsCache();
            return true;
        }

        public static bool SetDnsStatic(string adapterName, string primary, string secondary, out string errorMsg)
        {
            return SetDnsStatic(adapterName, primary, secondary, null, null, out errorMsg);
        }

        public static bool SetDnsStatic(string adapterName, string primary, string secondary, string primaryV6, string secondaryV6, out string errorMsg)
        {
            errorMsg = "";
            if (string.IsNullOrEmpty(adapterName))
            {
                errorMsg = I18n.T("کارت شبکه‌ای انتخاب نشده است.", "No network adapter selected.");
                return false;
            }
            if (!MainForm.IsAdmin())
            {
                errorMsg = I18n.T("تغییر تنظیمات DNS نیازمند دسترسی ادمین (Administrator) است.", "Changing DNS settings requires Administrator privileges.");
                return false;
            }

            string p1 = (primary ?? "").Trim();
            string p2 = (secondary ?? "").Trim();
            string p1v6 = (primaryV6 ?? "").Trim();
            string p2v6 = (secondaryV6 ?? "").Trim();

            if (!IsValidIPv4(p1))
            {
                errorMsg = I18n.T("آدرس DNS اول (Primary) معتبر نیست. مثال صحیح: 1.1.1.1", "Primary DNS address is not a valid IPv4 address (e.g. 1.1.1.1).");
                return false;
            }

            if (!string.IsNullOrEmpty(p2) && !IsValidIPv4(p2))
            {
                errorMsg = I18n.T("آدرس DNS دوم (Secondary) معتبر نیست. در صورت تمایل می‌توانید آن را خالی بگذارید.", "Secondary DNS address is not a valid IPv4 address. Leave empty if optional.");
                return false;
            }

            string err;
            bool ok1 = RunNetsh(string.Format("interface ipv4 set dnsservers name=\"{0}\" source=static address={1} register=primary validate=no", adapterName, p1), out err);
            if (!ok1)
            {
                errorMsg = !string.IsNullOrEmpty(err) ? err : I18n.T("خطا در تنظیم DNS اول.", "Failed to set Primary DNS.");
                return false;
            }

            if (!string.IsNullOrEmpty(p2))
            {
                string err2;
                bool ok2 = RunNetsh(string.Format("interface ipv4 add dnsservers name=\"{0}\" address={1} index=2 validate=no", adapterName, p2), out err2);
                if (!ok2)
                {
                    errorMsg = !string.IsNullOrEmpty(err2) ? err2 : I18n.T("DNS اول تنظیم شد اما تنظیم DNS دوم با خطا مواجه شد.", "Primary DNS set, but failed to add Secondary DNS.");
                    return false;
                }
            }

            // Prevent IPv6 DNS leaks: either set matching static IPv6 DNS or clear automatic IPv6 DNS servers
            string errV6;
            if (IsValidIPv6(p1v6))
            {
                if (RunNetsh(string.Format("interface ipv6 set dnsservers name=\"{0}\" source=static address={1} register=primary validate=no", adapterName, p1v6), out errV6))
                {
                    if (IsValidIPv6(p2v6))
                    {
                        string errV6Sec;
                        RunNetsh(string.Format("interface ipv6 add dnsservers name=\"{0}\" address={1} index=2 validate=no", adapterName, p2v6), out errV6Sec);
                    }
                }
            }
            else
            {
                RunNetsh(string.Format("interface ipv6 set dnsservers name=\"{0}\" source=static address=none", adapterName), out errV6);
            }

            FlushDnsCache();
            return true;
        }

        public static bool FlushDnsCache()
        {
            try
            {
                uint res = NativeMethods.DnsFlushResolverCache();
                if (res != 0) return true;
            }
            catch { }

            string err;
            return RunCommand("ipconfig", "/flushdns", out err);
        }

        private static bool RunNetsh(string args, out string output)
        {
            return RunCommand("netsh", args, out output);
        }

        private static bool RunCommand(string fileName, string args, out string output)
        {
            output = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(fileName, args);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;

                using (Process p = Process.Start(psi))
                {
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit(6000);
                    output = !string.IsNullOrEmpty(stderr) ? stderr.Trim() : stdout.Trim();
                    return p.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                output = ex.Message;
                return false;
            }
        }

        public static int MeasureDnsQueryLatencyMs(string dnsIp, string domain)
        {
            List<string> dummy;
            int ms;
            QueryUdpDnsA(dnsIp, domain, 1500, out dummy, out ms);
            return ms;
        }

        public static bool QueryUdpDnsA(string dnsIp, string domain, int timeoutMs, out List<string> resolvedIps, out int latencyMs)
        {
            resolvedIps = new List<string>();
            latencyMs = -2;

            if (!IsValidIPv4(dnsIp) || string.IsNullOrEmpty(domain)) return false;

            try
            {
                ushort txId = (ushort)(Interlocked.Increment(ref _txSeed) & 0xFFFF);
                byte[] query = BuildDnsQueryPacket(txId, domain.Trim());

                using (UdpClient udp = new UdpClient())
                {
                    udp.Client.SendTimeout = timeoutMs;
                    udp.Client.ReceiveTimeout = timeoutMs;
                    IPEndPoint ep = new IPEndPoint(IPAddress.Parse(dnsIp.Trim()), 53);

                    Stopwatch sw = Stopwatch.StartNew();
                    udp.Send(query, query.Length, ep);
                    IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                    byte[] resp = udp.Receive(ref remote);
                    sw.Stop();

                    if (resp != null && resp.Length >= 12)
                    {
                        ushort respId = (ushort)((resp[0] << 8) | resp[1]);
                        bool isResponse = (resp[2] & 0x80) != 0;
                        int rcode = resp[3] & 0x0F;
                        if (respId == txId && isResponse && rcode == 0)
                        {
                            latencyMs = (int)Math.Max(1, sw.ElapsedMilliseconds);
                            resolvedIps = ParseDnsARecords(resp);
                            return true;
                        }
                    }
                }
            }
            catch
            {
                latencyMs = -2;
            }
            return false;
        }

        private static byte[] BuildDnsQueryPacket(ushort txId, string domain)
        {
            List<byte> pkt = new List<byte>();
            // Header (12 bytes)
            pkt.Add((byte)(txId >> 8));
            pkt.Add((byte)(txId & 0xFF));
            pkt.Add(0x01); pkt.Add(0x00); // Flags: Standard query + Recursion Desired
            pkt.Add(0x00); pkt.Add(0x01); // QDCOUNT = 1
            pkt.Add(0x00); pkt.Add(0x00); // ANCOUNT = 0
            pkt.Add(0x00); pkt.Add(0x00); // NSCOUNT = 0
            pkt.Add(0x00); pkt.Add(0x00); // ARCOUNT = 0

            // QNAME
            string[] labels = domain.Split(new char[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < labels.Length; i++)
            {
                byte[] lb = Encoding.ASCII.GetBytes(labels[i]);
                if (lb.Length > 63) continue;
                pkt.Add((byte)lb.Length);
                for (int j = 0; j < lb.Length; j++) pkt.Add(lb[j]);
            }
            pkt.Add(0x00); // Root label terminator

            pkt.Add(0x00); pkt.Add(0x01); // QTYPE = A (1)
            pkt.Add(0x00); pkt.Add(0x01); // QCLASS = IN (1)

            return pkt.ToArray();
        }

        private static List<string> ParseDnsARecords(byte[] resp)
        {
            List<string> ips = new List<string>();
            if (resp.Length < 12) return ips;

            int qdCount = (resp[4] << 8) | resp[5];
            int anCount = (resp[6] << 8) | resp[7];
            int pos = 12;

            // Skip Questions
            for (int q = 0; q < qdCount; q++)
            {
                pos = SkipDnsName(resp, pos);
                if (pos < 0 || pos + 4 > resp.Length) return ips;
                pos += 4; // QTYPE + QCLASS
            }

            // Parse Answers
            for (int a = 0; a < anCount; a++)
            {
                pos = SkipDnsName(resp, pos);
                if (pos < 0 || pos + 10 > resp.Length) break;

                int rType = (resp[pos] << 8) | resp[pos + 1];
                int rdLen = (resp[pos + 8] << 8) | resp[pos + 9];
                pos += 10;

                if (pos + rdLen > resp.Length) break;

                if (rType == 1 && rdLen == 4) // A Record IPv4
                {
                    string ip = string.Format("{0}.{1}.{2}.{3}", resp[pos], resp[pos + 1], resp[pos + 2], resp[pos + 3]);
                    if (!ips.Contains(ip)) ips.Add(ip);
                }
                pos += rdLen;
            }

            return ips;
        }

        private static int SkipDnsName(byte[] buf, int pos)
        {
            while (pos < buf.Length)
            {
                byte len = buf[pos];
                if (len == 0) return pos + 1;
                if ((len & 0xC0) == 0xC0) return pos + 2; // Compression pointer
                pos += 1 + len;
            }
            return -1;
        }
    }
}
