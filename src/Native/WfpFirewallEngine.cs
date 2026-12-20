using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace SpeedThree
{
    // ==========================================
    // Kernel-Level Windows Filtering Platform (WFP) Engine
    // Blocks both external NIC traffic AND loopback (127.0.0.1 / ::1) proxies
    // ==========================================
    public static class WfpFirewallEngine
    {
        private const uint FWPM_SUBLAYER_FLAG_PERSISTENT = 0x00000001;
        private const uint FWPM_FILTER_FLAG_PERSISTENT = 0x00000001;
        private const uint RPC_C_AUTHN_WINNT = 10;
        private const uint FWP_EMPTY = 0;
        private const uint FWP_BYTE_BLOB_TYPE = 12;
        private const uint FWP_MATCH_EQUAL = 0;
        private const uint FWP_ACTION_BLOCK = 0x00001001;
        private const uint FWP_E_ALREADY_EXISTS = 0x80320009;

        private static readonly Guid SpeedThreeSubLayerGuid = new Guid("8E4A9D21-7C3B-4A1E-B8F2-5C3D1E9A0001");
        private static readonly Guid FWPM_LAYER_ALE_AUTH_CONNECT_V4 = new Guid("c38d57d1-05a7-4c33-904f-7fbceee60e82");
        private static readonly Guid FWPM_LAYER_ALE_AUTH_CONNECT_V6 = new Guid("4a72393b-319f-44bc-84c3-ba54dcb3b6b4");
        private static readonly Guid FWPM_LAYER_ALE_AUTH_RECV_ACCEPT_V4 = new Guid("e1cd9fe7-f4b5-4273-96c0-592e487b8650");
        private static readonly Guid FWPM_LAYER_ALE_AUTH_RECV_ACCEPT_V6 = new Guid("a3b42c97-9f04-4672-b87e-cee9c483257f");
        private static readonly Guid FWPM_CONDITION_ALE_APP_ID = new Guid("d78e1e87-8644-4ea5-9437-d809ecefc971");

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct FWPM_DISPLAY_DATA0
        {
            public string name;
            public string description;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FWP_BYTE_BLOB
        {
            public uint size;
            public IntPtr data;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FWPM_SESSION0
        {
            public Guid sessionKey;
            public FWPM_DISPLAY_DATA0 displayData;
            public uint flags;
            public uint txnWaitTimeoutInMSec;
            public uint processId;
            public IntPtr sid;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string username;
            [MarshalAs(UnmanagedType.Bool)]
            public bool kernelMode;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FWPM_SUBLAYER0
        {
            public Guid subLayerKey;
            public FWPM_DISPLAY_DATA0 displayData;
            public uint flags;
            public IntPtr providerKey;
            public FWP_BYTE_BLOB providerData;
            public ushort weight;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FWP_VALUE0
        {
            public uint type;
            public IntPtr value;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FWPM_FILTER_CONDITION0
        {
            public Guid fieldKey;
            public uint matchType;
            public FWP_VALUE0 conditionValue;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FWPM_ACTION0
        {
            public uint type;
            public Guid filterType;
        }

        [StructLayout(LayoutKind.Explicit, Size = 16)]
        private struct FWPM_FILTER_CONTEXT_UNION
        {
            [FieldOffset(0)] public ulong rawContext;
            [FieldOffset(0)] public Guid providerContextKey;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FWPM_FILTER0
        {
            public Guid filterKey;
            public FWPM_DISPLAY_DATA0 displayData;
            public uint flags;
            public IntPtr providerKey;
            public FWP_BYTE_BLOB providerData;
            public Guid layerKey;
            public Guid subLayerKey;
            public FWP_VALUE0 weight;
            public uint numFilterConditions;
            public IntPtr filterCondition;
            public FWPM_ACTION0 action;
            public FWPM_FILTER_CONTEXT_UNION context;
            public IntPtr reserved;
            public ulong filterId;
            public FWP_VALUE0 effectiveWeight;
        }

        [DllImport("fwpuclnt.dll", CharSet = CharSet.Unicode)]
        private static extern uint FwpmEngineOpen0(string serverName, uint authnService, IntPtr authIdentity, ref FWPM_SESSION0 session, out IntPtr engineHandle);

        [DllImport("fwpuclnt.dll")]
        private static extern uint FwpmEngineClose0(IntPtr engineHandle);

        [DllImport("fwpuclnt.dll", CharSet = CharSet.Unicode)]
        private static extern uint FwpmGetAppIdFromFileName0(string fileName, out IntPtr appId);

        [DllImport("fwpuclnt.dll")]
        private static extern void FwpmFreeMemory0(ref IntPtr p);

        [DllImport("fwpuclnt.dll")]
        private static extern uint FwpmSubLayerAdd0(IntPtr engineHandle, ref FWPM_SUBLAYER0 subLayer, IntPtr sd);

        [DllImport("fwpuclnt.dll")]
        private static extern uint FwpmSubLayerDeleteByKey0(IntPtr engineHandle, ref Guid key);

        [DllImport("fwpuclnt.dll")]
        private static extern uint FwpmFilterAdd0(IntPtr engineHandle, ref FWPM_FILTER0 filter, IntPtr sd, out ulong id);

        [DllImport("fwpuclnt.dll")]
        private static extern uint FwpmFilterDeleteByKey0(IntPtr engineHandle, ref Guid key);

        [DllImport("fwpuclnt.dll")]
        private static extern uint FwpmTransactionBegin0(IntPtr engineHandle, uint flags);

        [DllImport("fwpuclnt.dll")]
        private static extern uint FwpmTransactionCommit0(IntPtr engineHandle);

        [DllImport("fwpuclnt.dll")]
        private static extern uint FwpmTransactionAbort0(IntPtr engineHandle);

        private static Guid ComputeDeterministicGuid(string input)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                byte[] guidBytes = new byte[16];
                Array.Copy(hash, 0, guidBytes, 0, 16);
                return new Guid(guidBytes);
            }
        }

        private static Guid? TryComputeLegacyMd5Guid(string input)
        {
            try
            {
                using (MD5 md5 = MD5.Create())
                {
                    byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
                    return new Guid(hash);
                }
            }
            catch
            {
                // FIPS mode disables MD5; ignore legacy key cleanup
                return null;
            }
        }

        private static Guid GetV4FilterKey(string exePath)
        {
            return ComputeDeterministicGuid("SpeedThree_WFP_V4|" + exePath.ToLowerInvariant());
        }

        private static Guid GetV6FilterKey(string exePath)
        {
            return ComputeDeterministicGuid("SpeedThree_WFP_V6|" + exePath.ToLowerInvariant());
        }

        private static Guid GetRecvV4FilterKey(string exePath)
        {
            return ComputeDeterministicGuid("SpeedThree_WFP_RECV_V4|" + exePath.ToLowerInvariant());
        }

        private static Guid GetRecvV6FilterKey(string exePath)
        {
            return ComputeDeterministicGuid("SpeedThree_WFP_RECV_V6|" + exePath.ToLowerInvariant());
        }

        private static void DeleteAllFilterVariants(IntPtr engineHandle, string exePath)
        {
            if (string.IsNullOrEmpty(exePath)) return;
            string lower = exePath.ToLowerInvariant();

            Guid k1 = GetV4FilterKey(exePath);
            Guid k2 = GetV6FilterKey(exePath);
            Guid k3 = GetRecvV4FilterKey(exePath);
            Guid k4 = GetRecvV6FilterKey(exePath);
            FwpmFilterDeleteByKey0(engineHandle, ref k1);
            FwpmFilterDeleteByKey0(engineHandle, ref k2);
            FwpmFilterDeleteByKey0(engineHandle, ref k3);
            FwpmFilterDeleteByKey0(engineHandle, ref k4);

            Guid? legV4 = TryComputeLegacyMd5Guid("SpeedThree_WFP_V4|" + lower);
            if (legV4.HasValue)
            {
                Guid g = legV4.Value;
                FwpmFilterDeleteByKey0(engineHandle, ref g);
            }
            Guid? legV6 = TryComputeLegacyMd5Guid("SpeedThree_WFP_V6|" + lower);
            if (legV6.HasValue)
            {
                Guid g = legV6.Value;
                FwpmFilterDeleteByKey0(engineHandle, ref g);
            }
        }

        private static uint OpenEngine(out IntPtr engineHandle)
        {
            FWPM_SESSION0 session = new FWPM_SESSION0();
            session.displayData.name = "speedthree Firewall Session";
            session.displayData.description = "speedthree Application Network Control";
            return FwpmEngineOpen0(null, RPC_C_AUTHN_WINNT, IntPtr.Zero, ref session, out engineHandle);
        }

        private static uint EnsureSubLayer(IntPtr engineHandle)
        {
            FWPM_SUBLAYER0 subLayer = new FWPM_SUBLAYER0();
            subLayer.subLayerKey = SpeedThreeSubLayerGuid;
            subLayer.displayData.name = "speedthree_Firewall_Sublayer";
            subLayer.displayData.description = "High-priority sublayer for speedthree app blocking";
            subLayer.flags = FWPM_SUBLAYER_FLAG_PERSISTENT;
            subLayer.weight = 0xFFFF;

            uint err = FwpmSubLayerAdd0(engineHandle, ref subLayer, IntPtr.Zero);
            if (err == FWP_E_ALREADY_EXISTS) return 0;
            return err;
        }

        public static bool AddAppBlock(string exePath, string appName, out uint win32Error)
        {
            win32Error = 0;
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return false;

            IntPtr engineHandle = IntPtr.Zero;
            IntPtr pAppId = IntPtr.Zero;
            IntPtr pCondition = IntPtr.Zero;
            bool inTxn = false;

            try
            {
                win32Error = OpenEngine(out engineHandle);
                if (win32Error != 0) return false;

                win32Error = FwpmTransactionBegin0(engineHandle, 0);
                if (win32Error != 0) return false;
                inTxn = true;

                win32Error = EnsureSubLayer(engineHandle);
                if (win32Error != 0)
                {
                    FwpmTransactionAbort0(engineHandle);
                    inTxn = false;
                    return false;
                }

                win32Error = FwpmGetAppIdFromFileName0(exePath, out pAppId);
                if (win32Error != 0 || pAppId == IntPtr.Zero)
                {
                    FwpmTransactionAbort0(engineHandle);
                    inTxn = false;
                    return false;
                }

                FWPM_FILTER_CONDITION0 cond = new FWPM_FILTER_CONDITION0();
                cond.fieldKey = FWPM_CONDITION_ALE_APP_ID;
                cond.matchType = FWP_MATCH_EQUAL;
                cond.conditionValue.type = FWP_BYTE_BLOB_TYPE;
                cond.conditionValue.value = pAppId;

                pCondition = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(FWPM_FILTER_CONDITION0)));
                Marshal.StructureToPtr(cond, pCondition, false);

                DeleteAllFilterVariants(engineHandle, exePath);

                // 1. Add IPv4 Outbound Block Filter
                FWPM_FILTER0 filterV4 = new FWPM_FILTER0();
                filterV4.filterKey = GetV4FilterKey(exePath);
                filterV4.displayData.name = "speedthree_WFP_BlockV4_" + appName;
                filterV4.displayData.description = "Blocks all IPv4 outbound connections including local loopback proxies";
                filterV4.flags = FWPM_FILTER_FLAG_PERSISTENT;
                filterV4.layerKey = FWPM_LAYER_ALE_AUTH_CONNECT_V4;
                filterV4.subLayerKey = SpeedThreeSubLayerGuid;
                filterV4.weight.type = FWP_EMPTY;
                filterV4.numFilterConditions = 1;
                filterV4.filterCondition = pCondition;
                filterV4.action.type = FWP_ACTION_BLOCK;

                ulong idOut;
                win32Error = FwpmFilterAdd0(engineHandle, ref filterV4, IntPtr.Zero, out idOut);
                if (win32Error != 0)
                {
                    FwpmTransactionAbort0(engineHandle);
                    inTxn = false;
                    return false;
                }

                // 2. Add IPv4 Inbound Block Filter
                FWPM_FILTER0 filterRecvV4 = filterV4;
                filterRecvV4.filterKey = GetRecvV4FilterKey(exePath);
                filterRecvV4.displayData.name = "speedthree_WFP_BlockRecvV4_" + appName;
                filterRecvV4.displayData.description = "Blocks all IPv4 inbound connections";
                filterRecvV4.layerKey = FWPM_LAYER_ALE_AUTH_RECV_ACCEPT_V4;
                uint errRecvV4 = FwpmFilterAdd0(engineHandle, ref filterRecvV4, IntPtr.Zero, out idOut);
                if (errRecvV4 != 0)
                {
                    win32Error = errRecvV4;
                    FwpmTransactionAbort0(engineHandle);
                    inTxn = false;
                    return false;
                }

                // 3. Add IPv6 Outbound & Inbound Block Filters (non-fatal only if IPv6 stack is disabled)
                FWPM_FILTER0 filterV6 = filterV4;
                filterV6.filterKey = GetV6FilterKey(exePath);
                filterV6.displayData.name = "speedthree_WFP_BlockV6_" + appName;
                filterV6.displayData.description = "Blocks all IPv6 outbound connections including local loopback proxies";
                filterV6.layerKey = FWPM_LAYER_ALE_AUTH_CONNECT_V6;
                FwpmFilterAdd0(engineHandle, ref filterV6, IntPtr.Zero, out idOut);

                FWPM_FILTER0 filterRecvV6 = filterV4;
                filterRecvV6.filterKey = GetRecvV6FilterKey(exePath);
                filterRecvV6.displayData.name = "speedthree_WFP_BlockRecvV6_" + appName;
                filterRecvV6.displayData.description = "Blocks all IPv6 inbound connections";
                filterRecvV6.layerKey = FWPM_LAYER_ALE_AUTH_RECV_ACCEPT_V6;
                FwpmFilterAdd0(engineHandle, ref filterRecvV6, IntPtr.Zero, out idOut);

                win32Error = FwpmTransactionCommit0(engineHandle);
                inTxn = false;
                return win32Error == 0;
            }
            catch
            {
                if (inTxn && engineHandle != IntPtr.Zero)
                {
                    try { FwpmTransactionAbort0(engineHandle); } catch { }
                }
                return false;
            }
            finally
            {
                if (pCondition != IntPtr.Zero) Marshal.FreeHGlobal(pCondition);
                if (pAppId != IntPtr.Zero) FwpmFreeMemory0(ref pAppId);
                if (engineHandle != IntPtr.Zero) FwpmEngineClose0(engineHandle);
            }
        }

        public static bool RemoveAppBlock(string exePath)
        {
            if (string.IsNullOrEmpty(exePath)) return false;

            IntPtr engineHandle = IntPtr.Zero;
            bool inTxn = false;
            try
            {
                if (OpenEngine(out engineHandle) != 0) return false;
                if (FwpmTransactionBegin0(engineHandle, 0) == 0) inTxn = true;

                DeleteAllFilterVariants(engineHandle, exePath);

                if (inTxn)
                {
                    FwpmTransactionCommit0(engineHandle);
                    inTxn = false;
                }
                return true;
            }
            catch
            {
                if (inTxn && engineHandle != IntPtr.Zero)
                {
                    try { FwpmTransactionAbort0(engineHandle); } catch { }
                }
                return false;
            }
            finally
            {
                if (engineHandle != IntPtr.Zero) FwpmEngineClose0(engineHandle);
            }
        }

        public static void CleanupAllSublayer(List<BlockedAppRule> rules)
        {
            IntPtr engineHandle = IntPtr.Zero;
            bool inTxn = false;
            try
            {
                if (OpenEngine(out engineHandle) != 0) return;
                if (FwpmTransactionBegin0(engineHandle, 0) == 0) inTxn = true;

                if (rules != null)
                {
                    for (int i = 0; i < rules.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(rules[i].ExePath))
                        {
                            DeleteAllFilterVariants(engineHandle, rules[i].ExePath);
                        }
                    }
                }

                Guid subKey = SpeedThreeSubLayerGuid;
                FwpmSubLayerDeleteByKey0(engineHandle, ref subKey);

                if (inTxn)
                {
                    FwpmTransactionCommit0(engineHandle);
                    inTxn = false;
                }
            }
            catch
            {
                if (inTxn && engineHandle != IntPtr.Zero)
                {
                    try { FwpmTransactionAbort0(engineHandle); } catch { }
                }
            }
            finally
            {
                if (engineHandle != IntPtr.Zero) FwpmEngineClose0(engineHandle);
            }
        }

        public static void CloseActiveTcpConnections(string exePath, string appName)
        {
            try
            {
                HashSet<int> targetPids = new HashSet<int>();
                string procName = !string.IsNullOrEmpty(appName) ? appName : Path.GetFileNameWithoutExtension(exePath);
                Process[] procs = Process.GetProcessesByName(procName);

                for (int i = 0; i < procs.Length; i++)
                {
                    using (Process p = procs[i])
                    {
                        try
                        {
                            string pPath = ProcessIconManager.GetExecutablePath(p.Id);
                            if (string.IsNullOrEmpty(pPath) || string.Equals(pPath, exePath, StringComparison.OrdinalIgnoreCase))
                            {
                                targetPids.Add(p.Id);
                            }
                        }
                        catch
                        {
                            targetPids.Add(p.Id);
                        }
                    }
                }

                CloseActiveTcpConnectionsForPids(targetPids);
            }
            catch { }
        }

        public static int CloseActiveTcpConnectionsForPid(int pid)
        {
            if (pid <= 0) return 0;
            HashSet<int> targetPids = new HashSet<int>();
            targetPids.Add(pid);
            return CloseActiveTcpConnectionsForPids(targetPids);
        }

        private static int CloseActiveTcpConnectionsForPids(HashSet<int> targetPids)
        {
            int closedCount = 0;
            try
            {
                if (targetPids == null || targetPids.Count == 0) return 0;

                int size = 0;
                NativeMethods.GetExtendedTcpTable(IntPtr.Zero, ref size, false, 2, NativeMethods.TCP_TABLE_CLASS.TCP_TABLE_OWNER_PID_ALL, 0);
                if (size <= 0) return 0;

                IntPtr pTable = Marshal.AllocHGlobal(size);
                try
                {
                    if (NativeMethods.GetExtendedTcpTable(pTable, ref size, false, 2, NativeMethods.TCP_TABLE_CLASS.TCP_TABLE_OWNER_PID_ALL, 0) == 0)
                    {
                        int count = Marshal.ReadInt32(pTable);
                        IntPtr pRow = (IntPtr)((long)pTable + 4);
                        int rowSize = Marshal.SizeOf(typeof(NativeMethods.MIB_TCPROW_OWNER_PID));

                        for (int i = 0; i < count; i++)
                        {
                            NativeMethods.MIB_TCPROW_OWNER_PID row = (NativeMethods.MIB_TCPROW_OWNER_PID)Marshal.PtrToStructure(pRow, typeof(NativeMethods.MIB_TCPROW_OWNER_PID));
                            // State 2 is MIB_TCP_STATE_LISTEN; kill all non-listening sockets of target PIDs
                            if (targetPids.Contains(row.owningPid) && row.state != 2)
                            {
                                NativeMethods.MIB_TCPROW tcpRow = new NativeMethods.MIB_TCPROW();
                                tcpRow.dwState = NativeMethods.MIB_TCP_STATE_DELETE_TCB;
                                tcpRow.dwLocalAddr = row.localAddr;
                                tcpRow.dwLocalPort = (uint)((row.localPort1 << 0) | (row.localPort2 << 8) | (row.localPort3 << 16) | (row.localPort4 << 24));
                                tcpRow.dwRemoteAddr = row.remoteAddr;
                                tcpRow.dwRemotePort = (uint)((row.remotePort1 << 0) | (row.remotePort2 << 8) | (row.remotePort3 << 16) | (row.remotePort4 << 24));
                                if (NativeMethods.SetTcpEntry(ref tcpRow) == 0)
                                {
                                    closedCount++;
                                }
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
            catch { }
            return closedCount;
        }
    }
}
