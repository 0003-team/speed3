using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SpeedThree
{
    public partial class MainForm
    {
        private void UpdateBandwidth()
        {
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                long currentRx = 0;
                long currentTx = 0;
                string activeNicName = "";
                string localIp = "";

                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus == OperationalStatus.Up && nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    {
                        IPv4InterfaceStatistics stats = nic.GetIPv4Statistics();
                        currentRx += stats.BytesReceived;
                        currentTx += stats.BytesSent;

                        if (string.IsNullOrEmpty(activeNicName))
                        {
                            activeNicName = nic.Name;
                            IPInterfaceProperties ipProps = nic.GetIPProperties();
                            foreach (UnicastIPAddressInformation addr in ipProps.UnicastAddresses)
                            {
                                if (addr.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                                {
                                    localIp = addr.Address.ToString();
                                    break;
                                }
                            }
                        }
                    }
                }

                DateTime now = DateTime.Now;
                if (prevTime != DateTime.MinValue)
                {
                    double elapsedSec = (now - prevTime).TotalSeconds;
                    if (elapsedSec > 0.2)
                    {
                        long diffRx = Math.Max(0, currentRx - prevBytesRx);
                        long diffTx = Math.Max(0, currentTx - prevBytesTx);

                        if (diffRx > 0 || diffTx > 0)
                        {
                            UsageHistoryDb.Instance.AddSystemTraffic((ulong)diffRx, (ulong)diffTx);
                        }

                        float dlKbSec = (float)((diffRx / 1024.0) / elapsedSec);
                        float ulKbSec = (float)((diffTx / 1024.0) / elapsedSec);

                        totalSessionRxMb += (diffRx / (1024.0 * 1024.0));
                        totalSessionTxMb += (diffTx / (1024.0 * 1024.0));

                        barChart.AddSample(dlKbSec, ulKbSec);
                        taskbarWidget.UpdateSpeeds(dlKbSec, ulKbSec);

                        bool dlActive = dlKbSec > 2.0f;
                        bool ulActive = ulKbSec > 2.0f;
                        UpdateTrayIcon(dlActive, ulActive, dlKbSec, ulKbSec);

                        string dlStr = dlKbSec >= 1024 ? string.Format("{0:0.0} MB/s", dlKbSec / 1024.0) : string.Format("{0:0.0} KB/s", dlKbSec);
                        string ulStr = ulKbSec >= 1024 ? string.Format("{0:0.0} MB/s", ulKbSec / 1024.0) : string.Format("{0:0.0} KB/s", ulKbSec);

                        if (dlKbSec > peakDlKbSec) peakDlKbSec = dlKbSec;
                        if (ulKbSec > peakUlKbSec) peakUlKbSec = ulKbSec;

                        lblDlValue.Text = dlStr;
                        lblDlSub.Text = string.Format(I18n.T("▲ اوج: \u200E{0}\u200E", "▲ Peak: {0}"), FormatSpeed(peakDlKbSec * 1024.0));

                        lblUlValue.Text = ulStr;
                        lblUlSub.Text = string.Format(I18n.T("▲ اوج: \u200E{0}\u200E", "▲ Peak: {0}"), FormatSpeed(peakUlKbSec * 1024.0));

                        int donutVal = 0;
                        if (peakDlKbSec > 1.0f)
                        {
                            donutVal = Math.Min(100, Math.Max(0, (int)((dlKbSec / peakDlKbSec) * 100)));
                        }
                        donutDl.Value = donutVal;

                        lblPeakBanner.Text = string.Format(I18n.T("زنده: \u200E↓ {0}  |  ↑ {1}\u200E", "Live: ↓ {0}  |  ↑ {1}"), dlStr, ulStr);
                        UpdateDlCardLayout();
                        UpdateUlCardLayout();
                        UpdatePeakBannerLayout();
                    }
                }

                prevBytesRx = currentRx;
                prevBytesTx = currentTx;
                prevTime = now;

                if (!string.IsNullOrEmpty(activeNicName))
                {
                    lblActiveAdapter.Text = activeNicName;
                    lblActiveIp.Text = "IP: " + localIp;
                    lblSessionData.Text = string.Format(I18n.T("ترافیک نشست: \u200E{0:0.0} MB\u200E", "Total Session: {0:0.0} MB"), totalSessionRxMb + totalSessionTxMb);
                }
            }
            catch { }
        }

        private void UpdateCpuRam()
        {
            try
            {
                NativeMethods.MEMORYSTATUSEX mem = new NativeMethods.MEMORYSTATUSEX();
                int ramPct = 0;
                double usedGb = 0, totalGb = 0;
                if (NativeMethods.GlobalMemoryStatusEx(mem))
                {
                    totalGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                    double availGb = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
                    usedGb = totalGb - availGb;
                    ramPct = (int)mem.dwMemoryLoad;
                }

                ulong idle, kernel, user;
                int cpuPct = 0;
                if (NativeMethods.GetSystemTimes(out idle, out kernel, out user))
                {
                    if (!isFirstCpu && idle >= prevIdle && kernel >= prevKernel && user >= prevUser)
                    {
                        ulong idleDiff = idle - prevIdle;
                        ulong totalDiff = (kernel - prevKernel) + (user - prevUser);
                        if (totalDiff > 0 && idleDiff <= totalDiff)
                        {
                            cpuPct = (int)Math.Round((1.0 - ((double)idleDiff / totalDiff)) * 100.0);
                        }
                    }
                    prevIdle = idle;
                    prevKernel = kernel;
                    prevUser = user;
                    isFirstCpu = false;
                }

                lblCpuValue.Text = string.Format("CPU: {0}%", cpuPct);
                progCpu.Value = Math.Max(0, Math.Min(100, cpuPct));

                lblRamValue.Text = string.Format("RAM: {0}%", ramPct);
                progRam.Value = Math.Max(0, Math.Min(100, ramPct));

                lblSysSub.Text = string.Format(I18n.T("رم: \u200E{0:0.0} GB\u200E از \u200E{1:0.0} GB\u200E مصرف‌شده", "RAM: {0:0.0} GB / {1:0.0} GB Used"), usedGb, totalGb);
            }
            catch { }
        }

        private static bool IsLoopbackOrZeroIPv4(uint addrNetworkOrder)
        {
            return addrNetworkOrder == 0 || (addrNetworkOrder & 0xFF) == 127;
        }

        private static string FormatTcpState(uint state)
        {
            switch (state)
            {
                case 1: return "CLOSED";
                case 2: return "LISTEN";
                case 3: return "SYN_SENT";
                case 4: return "SYN_RCVD";
                case 5: return "ESTABLISHED";
                case 6: return "FIN_WAIT1";
                case 7: return "FIN_WAIT2";
                case 8: return "CLOSE_WAIT";
                case 9: return "CLOSING";
                case 10: return "LAST_ACK";
                case 11: return "TIME_WAIT";
                case 12: return "DELETE_TCB";
                default: return "UNKNOWN";
            }
        }

        private void ScanNetworkProcesses()
        {
            try
            {
                Dictionary<int, NetAppModel> map = new Dictionary<int, NetAppModel>();

                bool isAdmin = IsAdmin();
                IntPtr pRw = IntPtr.Zero;
                IntPtr pRod = IntPtr.Zero;
                if (isAdmin)
                {
                    try
                    {
                        NativeMethods.TCP_ESTATS_DATA_RW_v0 rw = new NativeMethods.TCP_ESTATS_DATA_RW_v0();
                        rw.EnableCollection = true;
                        pRw = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NativeMethods.TCP_ESTATS_DATA_RW_v0)));
                        Marshal.StructureToPtr(rw, pRw, false);

                        pRod = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NativeMethods.TCP_ESTATS_DATA_ROD_v0)));
                    }
                    catch
                    {
                        if (pRw != IntPtr.Zero) { Marshal.FreeHGlobal(pRw); pRw = IntPtr.Zero; }
                        if (pRod != IntPtr.Zero) { Marshal.FreeHGlobal(pRod); pRod = IntPtr.Zero; }
                    }
                }

                int size = 0;
                NativeMethods.GetExtendedTcpTable(IntPtr.Zero, ref size, true, 2, NativeMethods.TCP_TABLE_CLASS.TCP_TABLE_OWNER_PID_ALL, 0);
                if (size > 0)
                {
                    IntPtr pTable = Marshal.AllocHGlobal(size);
                    try
                    {
                        if (NativeMethods.GetExtendedTcpTable(pTable, ref size, true, 2, NativeMethods.TCP_TABLE_CLASS.TCP_TABLE_OWNER_PID_ALL, 0) == 0)
                        {
                            int count = Marshal.ReadInt32(pTable);
                            IntPtr pRow = (IntPtr)((long)pTable + 4);
                            int rowSize = Marshal.SizeOf(typeof(NativeMethods.MIB_TCPROW_OWNER_PID));

                            DateTime nowUtc = DateTime.UtcNow;

                            for (int i = 0; i < count; i++)
                            {
                                NativeMethods.MIB_TCPROW_OWNER_PID row = (NativeMethods.MIB_TCPROW_OWNER_PID)Marshal.PtrToStructure(pRow, typeof(NativeMethods.MIB_TCPROW_OWNER_PID));
                                int pid = row.owningPid;
                                if (pid > 0)
                                {
                                    NetAppModel model;
                                    if (!map.TryGetValue(pid, out model))
                                    {
                                        model = new NetAppModel();
                                        model.Pid = pid;
                                        map[pid] = model;
                                    }
                                    model.TcpCount++;

                                    bool hasRemote = row.state != 2 && row.remoteAddr != 0;
                                    string remoteIpStr = hasRemote ? row.RemoteAddress.ToString() : "*";
                                    int remotePortVal = hasRemote ? row.RemotePort : 0;

                                    SocketConnectionInfo sock = new SocketConnectionInfo();
                                    sock.Protocol = "TCP";
                                    sock.LocalIp = row.LocalAddress.ToString();
                                    sock.LocalPort = row.LocalPort;
                                    sock.RemoteIp = remoteIpStr;
                                    sock.RemotePort = remotePortVal;
                                    sock.State = FormatTcpState(row.state);

                                    bool isLocalOrLoopback = IsLoopbackOrZeroIPv4(row.remoteAddr) || IsLoopbackOrZeroIPv4(row.localAddr);
                                    if (!isLocalOrLoopback)
                                    {
                                        string ep = string.Format("{0}:{1}", remoteIpStr, remotePortVal);
                                        if (!model.RemoteEndpoints.Contains(ep) && model.RemoteEndpoints.Count < 4)
                                        {
                                            model.RemoteEndpoints.Add(ep);
                                        }
                                    }

                                    if (row.state == 5) model.State = "ESTABLISHED";
                                    else if (string.IsNullOrEmpty(model.State)) model.State = "Active (TCP)";

                                    // Per-connection live throughput tracking (exclude loopback & zero/listening sockets)
                                    if (!isLocalOrLoopback && isAdmin && pRw != IntPtr.Zero && pRod != IntPtr.Zero)
                                    {
                                        NativeMethods.MIB_TCPROW tcpRow = new NativeMethods.MIB_TCPROW();
                                        tcpRow.dwState = row.state;
                                        tcpRow.dwLocalAddr = row.localAddr;
                                        tcpRow.dwLocalPort = (uint)((row.localPort1 << 0) | (row.localPort2 << 8) | (row.localPort3 << 16) | (row.localPort4 << 24));
                                        tcpRow.dwRemoteAddr = row.remoteAddr;
                                        tcpRow.dwRemotePort = (uint)((row.remotePort1 << 0) | (row.remotePort2 << 8) | (row.remotePort3 << 16) | (row.remotePort4 << 24));

                                        NativeMethods.SetPerTcpConnectionEStats(ref tcpRow, NativeMethods.TCP_ESTATS_TYPE.TcpConnectionEstatsData, pRw, 0, (uint)Marshal.SizeOf(typeof(NativeMethods.TCP_ESTATS_DATA_RW_v0)), 0);

                                        uint getRes = NativeMethods.GetPerTcpConnectionEStats(ref tcpRow, NativeMethods.TCP_ESTATS_TYPE.TcpConnectionEstatsData, pRw, 0, (uint)Marshal.SizeOf(typeof(NativeMethods.TCP_ESTATS_DATA_RW_v0)), IntPtr.Zero, 0, 0, pRod, 0, (uint)Marshal.SizeOf(typeof(NativeMethods.TCP_ESTATS_DATA_ROD_v0)));
                                        if (getRes == 0)
                                        {
                                            NativeMethods.TCP_ESTATS_DATA_ROD_v0 rod = (NativeMethods.TCP_ESTATS_DATA_ROD_v0)Marshal.PtrToStructure(pRod, typeof(NativeMethods.TCP_ESTATS_DATA_ROD_v0));
                                            string connKey = string.Format("{0}:{1}->{2}:{3}", row.localAddr, row.LocalPort, row.remoteAddr, row.RemotePort);

                                            TcpConnectionSnapshot snap;
                                            if (tcpSnapshots.TryGetValue(connKey, out snap))
                                            {
                                                double dt = (nowUtc - snap.LastTime).TotalSeconds;
                                                if (dt >= 0.2)
                                                {
                                                    ulong deltaIn = rod.DataBytesIn >= snap.PrevBytesIn ? (rod.DataBytesIn - snap.PrevBytesIn) : 0;
                                                    ulong deltaOut = rod.DataBytesOut >= snap.PrevBytesOut ? (rod.DataBytesOut - snap.PrevBytesOut) : 0;

                                                    model.IntervalBytesIn += deltaIn;
                                                    model.IntervalBytesOut += deltaOut;

                                                    if (dt < 10.0)
                                                    {
                                                        double sockDl = deltaIn / dt;
                                                        double sockUl = deltaOut / dt;
                                                        sock.DownloadBytesPerSec = sockDl;
                                                        sock.UploadBytesPerSec = sockUl;
                                                        model.DownloadBytesPerSec += sockDl;
                                                        model.UploadBytesPerSec += sockUl;
                                                    }

                                                    snap.PrevBytesIn = rod.DataBytesIn;
                                                    snap.PrevBytesOut = rod.DataBytesOut;
                                                    snap.LastTime = nowUtc;
                                                }
                                            }
                                            else
                                            {
                                                snap = new TcpConnectionSnapshot();
                                                snap.PrevBytesIn = rod.DataBytesIn;
                                                snap.PrevBytesOut = rod.DataBytesOut;
                                                snap.LastTime = nowUtc;
                                                tcpSnapshots[connKey] = snap;
                                            }
                                        }
                                    }

                                    model.Connections.Add(sock);
                                }
                                pRow = (IntPtr)((long)pRow + rowSize);
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(pTable);
                    }
                }

                if (pRw != IntPtr.Zero) Marshal.FreeHGlobal(pRw);
                if (pRod != IntPtr.Zero) Marshal.FreeHGlobal(pRod);

                int udpSize = 0;
                NativeMethods.GetExtendedUdpTable(IntPtr.Zero, ref udpSize, true, 2, NativeMethods.UDP_TABLE_CLASS.UDP_TABLE_OWNER_PID, 0);
                if (udpSize > 0)
                {
                    IntPtr pUdpTable = Marshal.AllocHGlobal(udpSize);
                    try
                    {
                        if (NativeMethods.GetExtendedUdpTable(pUdpTable, ref udpSize, true, 2, NativeMethods.UDP_TABLE_CLASS.UDP_TABLE_OWNER_PID, 0) == 0)
                        {
                            int count = Marshal.ReadInt32(pUdpTable);
                            IntPtr pRow = (IntPtr)((long)pUdpTable + 4);
                            int rowSize = Marshal.SizeOf(typeof(NativeMethods.MIB_UDPROW_OWNER_PID));

                            for (int i = 0; i < count; i++)
                            {
                                NativeMethods.MIB_UDPROW_OWNER_PID row = (NativeMethods.MIB_UDPROW_OWNER_PID)Marshal.PtrToStructure(pRow, typeof(NativeMethods.MIB_UDPROW_OWNER_PID));
                                int pid = row.owningPid;
                                if (pid > 0)
                                {
                                    NetAppModel model;
                                    if (!map.TryGetValue(pid, out model))
                                    {
                                        model = new NetAppModel();
                                        model.Pid = pid;
                                        map[pid] = model;
                                    }
                                    model.UdpCount++;
                                    SocketConnectionInfo udpSock = new SocketConnectionInfo();
                                    udpSock.Protocol = "UDP";
                                    udpSock.LocalIp = row.LocalAddress.ToString();
                                    udpSock.LocalPort = row.LocalPort;
                                    udpSock.RemoteIp = "*";
                                    udpSock.RemotePort = 0;
                                    udpSock.State = "UDP";
                                    model.Connections.Add(udpSock);
                                    if (string.IsNullOrEmpty(model.State)) model.State = "Active (UDP)";
                                }
                                pRow = (IntPtr)((long)pRow + rowSize);
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(pUdpTable);
                    }
                }

                // Cleanup stale closed connections from snapshot cache
                DateTime cutoff = DateTime.UtcNow.AddSeconds(-10);
                List<string> staleKeys = new List<string>();
                foreach (KeyValuePair<string, TcpConnectionSnapshot> kv in tcpSnapshots)
                {
                    if (kv.Value.LastTime < cutoff) staleKeys.Add(kv.Key);
                }
                for (int s = 0; s < staleKeys.Count; s++) tcpSnapshots.Remove(staleKeys[s]);

                List<NetAppModel> list = new List<NetAppModel>();
                int totalTcp = 0;
                int totalUdp = 0;

                foreach (KeyValuePair<int, NetAppModel> kv in map)
                {
                    NetAppModel m = kv.Value;
                    try
                    {
                        Process p = Process.GetProcessById(m.Pid);
                        m.ProcessName = p.ProcessName;
                        m.MemoryBytes = p.WorkingSet64;
                    }
                    catch
                    {
                        m.ProcessName = m.Pid == 4 ? "System" : "Unknown";
                    }

                    m.AppIcon = ProcessIconManager.GetIcon(m.Pid, m.ProcessName);
                    m.ExePath = ProcessIconManager.ResolveExePath(m.Pid, m.ProcessName);
                    m.IsBlockedByFirewall = FirewallManager.Instance.IsAppBlocked(m.ProcessName, m.ExePath);

                    if (m.IntervalBytesIn > 0 || m.IntervalBytesOut > 0)
                    {
                        UsageHistoryDb.Instance.AddAppTraffic(m.ProcessName, m.IntervalBytesIn, m.IntervalBytesOut);
                    }
                    else if (m.TcpCount > 0 || m.UdpCount > 0)
                    {
                        UsageHistoryDb.Instance.AddAppTraffic(m.ProcessName, 0, 0);
                    }

                    totalTcp += m.TcpCount;
                    totalUdp += m.UdpCount;
                    list.Add(m);
                }

                list.Sort(delegate(NetAppModel a, NetAppModel b)
                {
                    double aSpeed = a.DownloadBytesPerSec + a.UploadBytesPerSec;
                    double bSpeed = b.DownloadBytesPerSec + b.UploadBytesPerSec;
                    if (Math.Abs(aSpeed - bSpeed) > 50.0)
                    {
                        return bSpeed.CompareTo(aSpeed);
                    }
                    int aNet = a.RemoteEndpoints.Count > 0 ? 1 : 0;
                    int bNet = b.RemoteEndpoints.Count > 0 ? 1 : 0;
                    if (aNet != bNet) return bNet - aNet;
                    return (b.TcpCount + b.UdpCount) - (a.TcpCount + a.UdpCount);
                });

                currentAppList = list;

                lblTcpCount.Text = "● TCP: " + totalTcp + " sockets";
                lblUdpCount.Text = "● UDP: " + totalUdp + " sockets";
                UpdateUlCardLayout();

                ApplyFilterToGrid();
            }
            catch { }
        }

        private void ApplyFilterToGrid()
        {
            if (_isAppContextMenuOpen) return;

            try
            {
                string search = txtSearch.Text.Trim().ToLower();
                bool internetOnly = chkInternetOnly.Checked;

                int selectedPid = -1;
                if (gridApps.SelectedRows.Count > 0)
                {
                    object val = gridApps.SelectedRows[0].Cells["PID"].Value;
                    if (val != null) int.TryParse(val.ToString(), out selectedPid);
                }

                gridApps.SuspendLayout();
                gridApps.Rows.Clear();

                bool isAdmin = IsAdmin();
                int displayedCount = 0;
                for (int i = 0; i < currentAppList.Count; i++)
                {
                    NetAppModel m = currentAppList[i];

                    if (internetOnly && m.RemoteEndpoints.Count == 0 && m.State != "ESTABLISHED")
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(search))
                    {
                        bool matchName = m.ProcessName != null && m.ProcessName.ToLower().Contains(search);
                        bool matchPid = m.Pid.ToString().Contains(search);
                        bool matchRemote = false;
                        for (int r = 0; r < m.RemoteEndpoints.Count; r++)
                        {
                            if (m.RemoteEndpoints[r].Contains(search)) { matchRemote = true; break; }
                        }
                        if (!matchName && !matchPid && !matchRemote) continue;
                    }

                    string proto = "";
                    if (m.TcpCount > 0 && m.UdpCount > 0) proto = "TCP + UDP";
                    else if (m.TcpCount > 0) proto = "TCP";
                    else proto = "UDP";

                    string sockStr = string.Format("{0} sockets", m.TcpCount + m.UdpCount);
                    double memMb = m.MemoryBytes / (1024.0 * 1024.0);
                    string remoteStr = m.RemoteEndpoints.Count > 0 ? string.Join(", ", m.RemoteEndpoints.ToArray()) : "Listening / Local";

                    string dlText = "--";
                    string ulText = "--";
                    if (isAdmin)
                    {
                        dlText = FormatSpeed(m.DownloadBytesPerSec);
                        ulText = FormatSpeed(m.UploadBytesPerSec);
                    }

                    string stateText = m.IsBlockedByFirewall
                        ? I18n.T("● مسدود (فایروال)", "● Blocked (Firewall)")
                        : (m.State ?? "Active");

                    int rIndex = gridApps.Rows.Add(
                        m.AppIcon,
                        m.ProcessName,
                        m.Pid.ToString(),
                        dlText,
                        ulText,
                        proto,
                        sockStr,
                        stateText,
                        string.Format("{0:0.0} MB", memMb),
                        remoteStr
                    );
                    gridApps.Rows[rIndex].Tag = m;

                    if (m.IsBlockedByFirewall)
                    {
                        Color mutedGray = currentTheme.IsDark ? Color.FromArgb(100, 116, 139) : Color.FromArgb(148, 163, 184);
                        Color mutedBg = currentTheme.IsDark ? Color.FromArgb(18, 24, 36) : Color.FromArgb(241, 245, 249);
                        gridApps.Rows[rIndex].DefaultCellStyle.ForeColor = mutedGray;
                        gridApps.Rows[rIndex].DefaultCellStyle.BackColor = mutedBg;
                        gridApps.Rows[rIndex].DefaultCellStyle.SelectionForeColor = mutedGray;
                        gridApps.Rows[rIndex].Cells[7].Style.ForeColor = Color.FromArgb(239, 68, 68);
                        gridApps.Rows[rIndex].Cells[7].Style.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);

                        string tip = I18n.T("نکته: این برنامه در فایروال مسدود شده و دسترسی به اینترنت ندارد.", "Note: This application is blocked in the Firewall and has no internet access.");
                        for (int c = 0; c < gridApps.Rows[rIndex].Cells.Count; c++)
                        {
                            gridApps.Rows[rIndex].Cells[c].ToolTipText = tip;
                        }
                    }
                    else if (isAdmin)
                    {
                        if (m.DownloadBytesPerSec > 1024.0)
                        {
                            gridApps.Rows[rIndex].Cells[3].Style.ForeColor = currentTheme.AccentBlue;
                            gridApps.Rows[rIndex].Cells[3].Style.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
                        }
                        if (m.UploadBytesPerSec > 1024.0)
                        {
                            gridApps.Rows[rIndex].Cells[4].Style.ForeColor = currentTheme.AccentPurple;
                            gridApps.Rows[rIndex].Cells[4].Style.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
                        }
                    }

                    if (m.Pid == selectedPid)
                    {
                        gridApps.Rows[rIndex].Selected = true;
                    }

                    displayedCount++;
                }

                if (isAdmin)
                {
                    lblCount.Text = string.Format(I18n.T("برنامه‌های فعال شبکه ({0})", "Network-Active Applications ({0})"), displayedCount);
                }
                else
                {
                    lblCount.Text = string.Format(I18n.T("برنامه‌های فعال شبکه ({0})  •  [جهت سرعت لحظه‌ای با ادمین اجرا کنید]", "Network-Active Applications ({0})  •  [Run as Admin for live per-app speed]"), displayedCount);
                }
                gridApps.ResumeLayout();
            }
            catch { }
        }

        private void InitializeAppGridContextMenu()
        {
            appGridMenu = new ContextMenuStrip();
            appGridMenu.ShowImageMargin = false;
            appGridMenu.Font = I18n.UIFont(9f, FontStyle.Regular);

            appCtxHeader = new ToolStripMenuItem("Process");
            appCtxHeader.Enabled = false;
            appCtxHeader.Font = I18n.UIFont(8.75f, FontStyle.Bold);

            appCtxBlockToggle = new ToolStripMenuItem(I18n.T("× مسدود کردن اینترنت (فایروال)", "× Block Internet (Firewall)"));
            appCtxBlockToggle.Click += delegate { OnCtxToggleBlockApp(); };

            appCtxCloseTcp = new ToolStripMenuItem(I18n.T("× بستن اتصالات فعال (TCP)", "× Close Active TCP Connections"));
            appCtxCloseTcp.Click += delegate { OnCtxCloseTcpConnections(); };

            appCtxHistory = new ToolStripMenuItem(I18n.T("📜 مشاهده تاریخچه مصرف", "📜 View App Usage History"));
            appCtxHistory.Click += delegate { OnCtxViewAppHistory(); };

            appCtxOpenFolder = new ToolStripMenuItem(I18n.T("📂 باز کردن محل فایل (.exe)", "📂 Open File Location"));
            appCtxOpenFolder.Click += delegate { OnCtxOpenFileLocation(); };

            appCtxCopyInfo = new ToolStripMenuItem(I18n.T("📋 کپی نام و آی‌پی‌های مقصد", "📋 Copy Process & Endpoints"));
            appCtxCopyInfo.Click += delegate { OnCtxCopyAppInfo(); };

            appGridMenu.Items.Add(appCtxHeader);
            appGridMenu.Items.Add(new ToolStripSeparator());
            appGridMenu.Items.Add(appCtxBlockToggle);
            appGridMenu.Items.Add(appCtxCloseTcp);
            appGridMenu.Items.Add(new ToolStripSeparator());
            appGridMenu.Items.Add(appCtxHistory);
            appGridMenu.Items.Add(appCtxOpenFolder);
            appGridMenu.Items.Add(appCtxCopyInfo);

            appGridMenu.Opening += new CancelEventHandler(OnAppGridMenuOpening);
            appGridMenu.Closed += delegate { _isAppContextMenuOpen = false; };

            gridApps.ContextMenuStrip = appGridMenu;
            gridApps.CellMouseDown += new DataGridViewCellMouseEventHandler(OnAppGridCellMouseDown);
        }

        private void OnAppGridCellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && e.RowIndex < gridApps.Rows.Count)
            {
                gridApps.ClearSelection();
                gridApps.Rows[e.RowIndex].Selected = true;
                if (gridApps.Columns.Contains("Name"))
                {
                    gridApps.CurrentCell = gridApps.Rows[e.RowIndex].Cells["Name"];
                }
            }
        }

        private void OnAppGridMenuOpening(object sender, CancelEventArgs e)
        {
            Point clientPt = gridApps != null ? gridApps.PointToClient(Cursor.Position) : Point.Empty;
            if (gridApps != null && gridApps.ClientRectangle.Contains(clientPt))
            {
                DataGridView.HitTestInfo ht = gridApps.HitTest(clientPt.X, clientPt.Y);
                if (ht.Type != DataGridViewHitTestType.Cell || ht.RowIndex < 0)
                {
                    e.Cancel = true;
                    return;
                }
            }

            if (gridApps == null || gridApps.SelectedRows.Count == 0)
            {
                e.Cancel = true;
                return;
            }

            NetAppModel m = gridApps.SelectedRows[0].Tag as NetAppModel;
            if (m == null)
            {
                e.Cancel = true;
                return;
            }

            _ctxMenuTargetApp = m;
            _isAppContextMenuOpen = true;

            string appName = !string.IsNullOrEmpty(m.ProcessName) ? m.ProcessName : "Unknown";
            appCtxHeader.Text = string.Format("{0} (PID: {1})", appName, m.Pid);

            bool isProtected = FirewallManager.Instance.IsProtected(m.ProcessName, m.ExePath);
            if (isProtected)
            {
                appCtxBlockToggle.Enabled = false;
                appCtxBlockToggle.Text = I18n.T("🛡 پروسه سیستمی (محافظت‌شده)", "🛡 Protected System Process");
            }
            else if (m.IsBlockedByFirewall)
            {
                appCtxBlockToggle.Enabled = true;
                appCtxBlockToggle.Text = I18n.T("✓ رفع انسداد در فایروال", "✓ Unblock in Firewall");
            }
            else
            {
                appCtxBlockToggle.Enabled = true;
                appCtxBlockToggle.Text = I18n.T("× مسدود کردن اینترنت (فایروال)", "× Block Internet (Firewall)");
            }

            appCtxCloseTcp.Enabled = !isProtected && m.TcpCount > 0;
            appCtxCloseTcp.Text = I18n.T("× بستن اتصالات فعال (TCP)", "× Close Active TCP Connections");
            appCtxHistory.Text = I18n.T("📜 مشاهده تاریخچه مصرف", "📜 View App Usage History");

            string exePath = !string.IsNullOrEmpty(m.ExePath) ? m.ExePath : ProcessIconManager.ResolveExePath(m.Pid, m.ProcessName);
            appCtxOpenFolder.Enabled = !string.IsNullOrEmpty(exePath) && File.Exists(exePath);
            appCtxOpenFolder.Text = I18n.T("📂 باز کردن محل فایل (.exe)", "📂 Open File Location");
            appCtxCopyInfo.Text = I18n.T("📋 کپی نام و آی‌پی‌های مقصد", "📋 Copy Process & Endpoints");
        }

        private void OnCtxToggleBlockApp()
        {
            NetAppModel m = _ctxMenuTargetApp;
            if (m == null) return;
            if (!EnsureAdminForFirewall()) return;

            string exePath = !string.IsNullOrEmpty(m.ExePath) ? m.ExePath : ProcessIconManager.ResolveExePath(m.Pid, m.ProcessName);

            if (m.IsBlockedByFirewall)
            {
                string err;
                if (FirewallManager.Instance.UnblockApp(m.ProcessName, exePath, out err))
                {
                    ScanNetworkProcesses();
                    RefreshFirewallView();
                }
                else
                {
                    MessageBox.Show(err, I18n.T("خطای فایروال", "Firewall Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                {
                    DialogResult dr = MessageBox.Show(
                        string.Format(I18n.T("مسیر فایل اجرایی برای «{0}» یافت نشد.\nآیا مایلید فایل .exe آن را دستی انتخاب کنید؟", "Executable path for '{0}' could not be located.\nWould you like to browse for its .exe file manually?"), m.ProcessName),
                        I18n.T("مسیر فایل یافت نشد", "Executable Not Found"),
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);
                    if (dr == DialogResult.Yes)
                    {
                        OnBrowseBlockExeClick();
                    }
                    return;
                }
                ConfirmAndBlockApp(m.ProcessName, exePath);
            }
        }

        private void OnCtxCloseTcpConnections()
        {
            NetAppModel m = _ctxMenuTargetApp;
            if (m == null) return;
            if (!EnsureAdminForFirewall()) return;

            int closed = WfpFirewallEngine.CloseActiveTcpConnectionsForPid(m.Pid);
            ScanNetworkProcesses();

            string msg = closed > 0
                ? string.Format(I18n.T("{0} اتصال فعال TCP برای «{1}» بسته شد.", "Closed {0} active TCP connection(s) for '{1}'."), closed, m.ProcessName)
                : I18n.T("اتصال TCP فعالی برای بستن یافت نشد.", "No active non-listening TCP connections found to close.");

            MessageBox.Show(msg, I18n.T("بستن اتصالات", "Close Connections"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnCtxViewAppHistory()
        {
            NetAppModel m = _ctxMenuTargetApp;
            if (m == null || string.IsNullOrEmpty(m.ProcessName)) return;
            ShowSingleAppHistoryDialog(m.ProcessName);
        }

        private void OnCtxOpenFileLocation()
        {
            NetAppModel m = _ctxMenuTargetApp;
            if (m == null) return;

            string exePath = !string.IsNullOrEmpty(m.ExePath) ? m.ExePath : ProcessIconManager.ResolveExePath(m.Pid, m.ProcessName);
            if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
            {
                try
                {
                    Process.Start("explorer.exe", "/select,\"" + exePath + "\"");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show(
                    I18n.T("مسیر فایل اجرایی این برنامه در دسترس نیست.", "Executable file path is not available for this process."),
                    I18n.T("فایل یافت نشد", "File Not Found"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private void OnCtxCopyAppInfo()
        {
            NetAppModel m = _ctxMenuTargetApp;
            if (m == null) return;

            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(string.Format("App: {0} (PID: {1})", m.ProcessName, m.Pid));
                if (!string.IsNullOrEmpty(m.ExePath)) sb.AppendLine("Path: " + m.ExePath);
                if (m.RemoteEndpoints != null && m.RemoteEndpoints.Count > 0)
                {
                    sb.AppendLine("Endpoints: " + string.Join(", ", m.RemoteEndpoints.ToArray()));
                }
                Clipboard.SetText(sb.ToString().TrimEnd());
            }
            catch { }
        }
    }
}