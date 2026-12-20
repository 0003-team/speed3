using System;

namespace SpeedThree
{
    public class HourlyUsage
    {
        public string HourKey; // "yyyy-MM-dd HH:00"
        public ulong Rx;
        public ulong Tx;
    }

    public class AppUsageRecord
    {
        public string AppName;
        public ulong TotalRx;
        public ulong TotalTx;
        public DateTime FirstSeen;
        public DateTime LastSeen;

        public ulong TotalBytes { get { return TotalRx + TotalTx; } }
    }

    public class DailyAppUsage
    {
        public string Date; // "yyyy-MM-dd"
        public string AppName;
        public ulong Rx;
        public ulong Tx;

        public ulong TotalBytes { get { return Rx + Tx; } }
    }

    public class AppRangeUsage
    {
        public string AppName;
        public ulong Rx;
        public ulong Tx;
        public int ActiveDays;

        public ulong TotalBytes { get { return Rx + Tx; } }
    }
}
