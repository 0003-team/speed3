using System;
using System.Collections.Generic;

namespace SpeedThree
{
    public class DnsPreset
    {
        public string NameFa;
        public string NameEn;
        public string CategoryFa;
        public string CategoryEn;
        public string Primary;
        public string Secondary;
        public string PrimaryV6;
        public string SecondaryV6;
        public bool IsDhcp;
        public int LastLatencyMs = -1; // -1: not tested, -2: timeout/error, >=0: ms
    }

    public class NetworkAdapterInfo
    {
        public string Id;
        public string Name;
        public string Description;
        public bool IsUp;
        public bool IsVirtualOrTun;
        public bool IsDhcpDns;
        public bool IsDhcpDnsV6 = true;
        public List<string> CurrentDns = new List<string>();
        public List<string> CurrentDnsV6 = new List<string>();

        public override string ToString()
        {
            string tag = IsVirtualOrTun ? " [Virtual/VPN]" : (IsUp ? " [Active]" : " [Down]");
            return Name + tag;
        }
    }
}
