using System;
using System.Collections.Generic;
using System.Drawing;

namespace SpeedThree
{
    public class NetAppModel
    {
        public int Pid { get; set; }
        public string ProcessName { get; set; }
        public string ExePath { get; set; }
        public bool IsBlockedByFirewall { get; set; }
        public Image AppIcon { get; set; }
        public int TcpCount { get; set; }
        public int UdpCount { get; set; }
        public List<string> RemoteEndpoints { get; set; }
        public List<SocketConnectionInfo> Connections { get; set; }
        public string State { get; set; }
        public long MemoryBytes { get; set; }
        public double DownloadBytesPerSec { get; set; }
        public double UploadBytesPerSec { get; set; }
        public ulong IntervalBytesIn { get; set; }
        public ulong IntervalBytesOut { get; set; }

        public NetAppModel()
        {
            RemoteEndpoints = new List<string>();
            Connections = new List<SocketConnectionInfo>();
        }
    }

    public class SocketConnectionInfo
    {
        public string Protocol { get; set; }
        public string LocalIp { get; set; }
        public int LocalPort { get; set; }
        public string RemoteIp { get; set; }
        public int RemotePort { get; set; }
        public string State { get; set; }
        public double DownloadBytesPerSec { get; set; }
        public double UploadBytesPerSec { get; set; }
    }

    public class TcpConnectionSnapshot
    {
        public ulong PrevBytesIn;
        public ulong PrevBytesOut;
        public DateTime LastTime;
    }
}
