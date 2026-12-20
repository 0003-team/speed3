using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace SpeedThree
{
    public class UsageHistoryDb
    {
        private static readonly UsageHistoryDb _instance = new UsageHistoryDb();
        public static UsageHistoryDb Instance { get { return _instance; } }

        private readonly object _lock = new object();
        private readonly string _dbPath;
        private bool _dirty = false;
        private DateTime _lastSaveTime = DateTime.MinValue;

        public DateTime FirstRun { get; private set; }
        public ulong LifetimeRx { get; private set; }
        public ulong LifetimeTx { get; private set; }

        private readonly Dictionary<string, HourlyUsage> _hourlySystem = new Dictionary<string, HourlyUsage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AppUsageRecord> _apps = new Dictionary<string, AppUsageRecord>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DailyAppUsage> _dailyApps = new Dictionary<string, DailyAppUsage>(StringComparer.OrdinalIgnoreCase);

        private UsageHistoryDb() : this(GetDefaultDbPath())
        {
        }

        internal UsageHistoryDb(string dbPath)
        {
            _dbPath = !string.IsNullOrEmpty(dbPath) ? dbPath : "usage_history.dat";
            FirstRun = DateTime.Now;
            LifetimeRx = 0;
            LifetimeTx = 0;

            LoadFromDisk();
        }

        private static string GetDefaultDbPath()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "speedthree");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "usage_history.dat");
            }
            catch
            {
                return "usage_history.dat";
            }
        }

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly PersianCalendar LegacyPersianCal = new PersianCalendar();

        private static bool TryParseGregorianOrLegacyPersian(string raw, out DateTime result, out bool wasLegacyPersian)
        {
            result = DateTime.MinValue;
            wasLegacyPersian = false;
            if (string.IsNullOrEmpty(raw)) return false;

            string s = raw.Trim();
            string[] exactFormats = new string[] {
                "o",
                "yyyy-MM-dd HH:00",
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-dd HH:mm",
                "yyyy-MM-dd"
            };

            DateTime parsed;
            if (DateTime.TryParseExact(s, exactFormats, Inv, DateTimeStyles.RoundtripKind, out parsed))
            {
                if (parsed.Year >= 1300 && parsed.Year <= 1550)
                {
                    try
                    {
                        result = LegacyPersianCal.ToDateTime(parsed.Year, parsed.Month, parsed.Day, parsed.Hour, parsed.Minute, parsed.Second, 0);
                        wasLegacyPersian = true;
                        return true;
                    }
                    catch { }
                }
                result = parsed;
                return true;
            }

            // Handle legacy Persian calendar dates with 31-day months (e.g. Ordibehesht/Tir 31) that fail Gregorian TryParseExact
            if (s.Length >= 10 && s[4] == '-' && s[7] == '-')
            {
                int y, m, d;
                if (int.TryParse(s.Substring(0, 4), NumberStyles.Integer, Inv, out y) &&
                    int.TryParse(s.Substring(5, 2), NumberStyles.Integer, Inv, out m) &&
                    int.TryParse(s.Substring(8, 2), NumberStyles.Integer, Inv, out d) &&
                    y >= 1300 && y <= 1550)
                {
                    int hh = 0, mm = 0, ss = 0;
                    if (s.Length >= 16 && (s[10] == ' ' || s[10] == 'T') && s[13] == ':')
                    {
                        int.TryParse(s.Substring(11, 2), NumberStyles.Integer, Inv, out hh);
                        int.TryParse(s.Substring(14, 2), NumberStyles.Integer, Inv, out mm);
                        if (s.Length >= 19 && s[16] == ':')
                        {
                            int.TryParse(s.Substring(17, 2), NumberStyles.Integer, Inv, out ss);
                        }
                    }
                    try
                    {
                        result = LegacyPersianCal.ToDateTime(y, m, d, hh, mm, ss, 0);
                        wasLegacyPersian = true;
                        return true;
                    }
                    catch { }
                }
            }

            if (DateTime.TryParse(s, Inv, DateTimeStyles.RoundtripKind, out parsed))
            {
                if (parsed.Year >= 1300 && parsed.Year <= 1550)
                {
                    try
                    {
                        result = LegacyPersianCal.ToDateTime(parsed.Year, parsed.Month, parsed.Day, parsed.Hour, parsed.Minute, parsed.Second, 0);
                        wasLegacyPersian = true;
                        return true;
                    }
                    catch { }
                }
                result = parsed;
                return true;
            }

            return false;
        }

        public void AddSystemTraffic(ulong rx, ulong tx)
        {
            if (rx == 0 && tx == 0) return;

            lock (_lock)
            {
                LifetimeRx += rx;
                LifetimeTx += tx;

                string hourKey = DateTime.Now.ToString("yyyy-MM-dd HH:00", Inv);
                HourlyUsage hu;
                if (!_hourlySystem.TryGetValue(hourKey, out hu))
                {
                    hu = new HourlyUsage();
                    hu.HourKey = hourKey;
                    _hourlySystem[hourKey] = hu;
                }
                hu.Rx += rx;
                hu.Tx += tx;

                _dirty = true;
            }

            CheckAutoSave();
        }

        public void AddAppTraffic(string appName, ulong rx, ulong tx)
        {
            if (string.IsNullOrEmpty(appName)) appName = "Unknown";
            string key = appName.Trim();

            lock (_lock)
            {
                AppUsageRecord rec;
                if (!_apps.TryGetValue(key, out rec))
                {
                    rec = new AppUsageRecord();
                    rec.AppName = key;
                    rec.FirstSeen = DateTime.Now;
                    _apps[key] = rec;
                }
                rec.TotalRx += rx;
                rec.TotalTx += tx;
                rec.LastSeen = DateTime.Now;

                if (rx > 0 || tx > 0)
                {
                    string todayStr = DateTime.Today.ToString("yyyy-MM-dd", Inv);
                    string dailyKey = todayStr + "|" + key.ToLowerInvariant();
                    DailyAppUsage dau;
                    if (!_dailyApps.TryGetValue(dailyKey, out dau))
                    {
                        dau = new DailyAppUsage();
                        dau.Date = todayStr;
                        dau.AppName = key;
                        _dailyApps[dailyKey] = dau;
                    }
                    dau.Rx += rx;
                    dau.Tx += tx;
                }

                _dirty = true;
            }

            CheckAutoSave();
        }

        private void CheckAutoSave()
        {
            bool shouldSave = false;
            lock (_lock)
            {
                if (_dirty && (DateTime.Now - _lastSaveTime).TotalSeconds >= 30)
                {
                    _lastSaveTime = DateTime.Now;
                    shouldSave = true;
                }
            }

            if (shouldSave)
            {
                ThreadPool.QueueUserWorkItem(delegate {
                    SaveToDisk(false);
                });
            }
        }

        public void SaveToDisk(bool force)
        {
            lock (_lock)
            {
                if (!force && !_dirty) return;

                try
                {
                    string tmpPath = _dbPath + ".tmp";
                    string bakPath = _dbPath + ".bak";
                    DateTime cutoffHourly = DateTime.Today.AddDays(-90);
                    DateTime cutoffDaily = DateTime.Today.AddDays(-180);

                    using (StreamWriter sw = new StreamWriter(tmpPath, false, Encoding.UTF8))
                    {
                        sw.WriteLine("[META]");
                        sw.WriteLine("FirstRun|" + FirstRun.ToString("o", Inv));
                        sw.WriteLine("LifetimeRx|" + LifetimeRx.ToString(Inv));
                        sw.WriteLine("LifetimeTx|" + LifetimeTx.ToString(Inv));

                        sw.WriteLine("[HOURLY]");
                        foreach (var kvp in _hourlySystem)
                        {
                            DateTime dt;
                            bool wasLegacy;
                            if (TryParseGregorianOrLegacyPersian(kvp.Key, out dt, out wasLegacy))
                            {
                                if (dt < cutoffHourly) continue;
                            }
                            sw.WriteLine(kvp.Key + "|" + kvp.Value.Rx.ToString(Inv) + "|" + kvp.Value.Tx.ToString(Inv));
                        }

                        sw.WriteLine("[APPS]");
                        foreach (var kvp in _apps)
                        {
                            var a = kvp.Value;
                            sw.WriteLine(a.AppName + "|" + a.TotalRx.ToString(Inv) + "|" + a.TotalTx.ToString(Inv) + "|" + a.FirstSeen.ToString("o", Inv) + "|" + a.LastSeen.ToString("o", Inv));
                        }

                        sw.WriteLine("[DAILY_APPS]");
                        foreach (var kvp in _dailyApps)
                        {
                            var d = kvp.Value;
                            DateTime dt;
                            bool wasLegacy;
                            if (TryParseGregorianOrLegacyPersian(d.Date, out dt, out wasLegacy))
                            {
                                if (dt < cutoffDaily) continue;
                            }
                            sw.WriteLine(d.Date + "|" + d.AppName + "|" + d.Rx.ToString(Inv) + "|" + d.Tx.ToString(Inv));
                        }
                    }

                    if (File.Exists(_dbPath))
                    {
                        try
                        {
                            File.Replace(tmpPath, _dbPath, bakPath, true);
                        }
                        catch
                        {
                            File.Delete(_dbPath);
                            File.Move(tmpPath, _dbPath);
                        }
                    }
                    else
                    {
                        File.Move(tmpPath, _dbPath);
                    }

                    _dirty = false;
                    _lastSaveTime = DateTime.Now;
                }
                catch { }
            }
        }

        private void LoadFromDisk()
        {
            lock (_lock)
            {
                if (!File.Exists(_dbPath)) return;

                bool migratedLegacyDates = false;
                try
                {
                    string currentSection = "";
                    string[] lines = File.ReadAllLines(_dbPath, Encoding.UTF8);

                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (string.IsNullOrEmpty(line)) continue;

                        if (line.StartsWith("[") && line.EndsWith("]"))
                        {
                            currentSection = line.ToUpperInvariant();
                            continue;
                        }

                        string[] parts = line.Split('|');

                        if (currentSection == "[META]" && parts.Length >= 2)
                        {
                            if (parts[0] == "FirstRun")
                            {
                                DateTime fr;
                                bool wasLegacy;
                                if (TryParseGregorianOrLegacyPersian(parts[1], out fr, out wasLegacy))
                                {
                                    FirstRun = fr;
                                    if (wasLegacy) migratedLegacyDates = true;
                                }
                            }
                            else if (parts[0] == "LifetimeRx")
                            {
                                ulong rx;
                                if (ulong.TryParse(parts[1], NumberStyles.Integer, Inv, out rx)) LifetimeRx = rx;
                            }
                            else if (parts[0] == "LifetimeTx")
                            {
                                ulong tx;
                                if (ulong.TryParse(parts[1], NumberStyles.Integer, Inv, out tx)) LifetimeTx = tx;
                            }
                        }
                        else if (currentSection == "[HOURLY]" && parts.Length >= 3)
                        {
                            ulong rx, tx;
                            if (ulong.TryParse(parts[1], NumberStyles.Integer, Inv, out rx) && ulong.TryParse(parts[2], NumberStyles.Integer, Inv, out tx))
                            {
                                string hourKey = parts[0];
                                DateTime hdt;
                                bool wasLegacy;
                                if (TryParseGregorianOrLegacyPersian(hourKey, out hdt, out wasLegacy))
                                {
                                    hourKey = hdt.ToString("yyyy-MM-dd HH:00", Inv);
                                    if (wasLegacy) migratedLegacyDates = true;
                                }

                                HourlyUsage hu;
                                if (_hourlySystem.TryGetValue(hourKey, out hu))
                                {
                                    hu.Rx += rx;
                                    hu.Tx += tx;
                                }
                                else
                                {
                                    hu = new HourlyUsage();
                                    hu.HourKey = hourKey;
                                    hu.Rx = rx;
                                    hu.Tx = tx;
                                    _hourlySystem[hourKey] = hu;
                                }
                            }
                        }
                        else if (currentSection == "[APPS]" && parts.Length >= 5)
                        {
                            ulong rx, tx;
                            DateTime fs, ls;
                            if (ulong.TryParse(parts[1], NumberStyles.Integer, Inv, out rx) && ulong.TryParse(parts[2], NumberStyles.Integer, Inv, out tx))
                            {
                                AppUsageRecord rec = new AppUsageRecord();
                                rec.AppName = parts[0];
                                rec.TotalRx = rx;
                                rec.TotalTx = tx;
                                bool legacyFs, legacyLs;
                                if (!TryParseGregorianOrLegacyPersian(parts[3], out fs, out legacyFs)) fs = DateTime.Now;
                                if (!TryParseGregorianOrLegacyPersian(parts[4], out ls, out legacyLs)) ls = DateTime.Now;
                                if (legacyFs || legacyLs) migratedLegacyDates = true;
                                rec.FirstSeen = fs;
                                rec.LastSeen = ls;
                                _apps[rec.AppName] = rec;
                            }
                        }
                        else if (currentSection == "[DAILY_APPS]" && parts.Length >= 4)
                        {
                            ulong rx, tx;
                            if (ulong.TryParse(parts[2], NumberStyles.Integer, Inv, out rx) && ulong.TryParse(parts[3], NumberStyles.Integer, Inv, out tx))
                            {
                                string dateStr = parts[0];
                                DateTime ddt;
                                bool wasLegacy;
                                if (TryParseGregorianOrLegacyPersian(dateStr, out ddt, out wasLegacy))
                                {
                                    dateStr = ddt.ToString("yyyy-MM-dd", Inv);
                                    if (wasLegacy) migratedLegacyDates = true;
                                }

                                string dailyKey = dateStr + "|" + parts[1].ToLowerInvariant();
                                DailyAppUsage dau;
                                if (_dailyApps.TryGetValue(dailyKey, out dau))
                                {
                                    dau.Rx += rx;
                                    dau.Tx += tx;
                                }
                                else
                                {
                                    dau = new DailyAppUsage();
                                    dau.Date = dateStr;
                                    dau.AppName = parts[1];
                                    dau.Rx = rx;
                                    dau.Tx = tx;
                                    _dailyApps[dailyKey] = dau;
                                }
                            }
                        }
                    }

                    if (migratedLegacyDates)
                    {
                        _dirty = true;
                        SaveToDisk(true);
                    }
                }
                catch { }
            }
        }

        public void GetLifetimeTraffic(out ulong rx, out ulong tx)
        {
            lock (_lock)
            {
                rx = LifetimeRx;
                tx = LifetimeTx;
            }
        }

        public void GetTrafficForPeriod(DateTime since, out ulong rx, out ulong tx)
        {
            rx = 0;
            tx = 0;
            string sinceKey = since.ToString("yyyy-MM-dd HH:00", Inv);

            lock (_lock)
            {
                foreach (var kvp in _hourlySystem)
                {
                    if (string.Compare(kvp.Key, sinceKey, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        rx += kvp.Value.Rx;
                        tx += kvp.Value.Tx;
                    }
                }
            }
        }

        public void GetLast24HoursTraffic(out ulong rx, out ulong tx)
        {
            GetTrafficForPeriod(DateTime.Now.AddHours(-24), out rx, out tx);
        }

        public void GetLast7DaysTraffic(out ulong rx, out ulong tx)
        {
            GetTrafficForPeriod(DateTime.Today.AddDays(-7), out rx, out tx);
        }

        public void GetLast30DaysTraffic(out ulong rx, out ulong tx)
        {
            GetTrafficForPeriod(DateTime.Today.AddDays(-30), out rx, out tx);
        }

        public List<AppUsageRecord> GetAllApps()
        {
            lock (_lock)
            {
                return new List<AppUsageRecord>(_apps.Values);
            }
        }

        public AppUsageRecord GetApp(string appName)
        {
            if (string.IsNullOrEmpty(appName)) return null;
            lock (_lock)
            {
                AppUsageRecord rec;
                if (_apps.TryGetValue(appName, out rec)) return rec;
                return null;
            }
        }

        public void GetAppTodayTraffic(string appName, out ulong rx, out ulong tx)
        {
            rx = 0;
            tx = 0;
            if (string.IsNullOrEmpty(appName)) return;
            string dailyKey = DateTime.Today.ToString("yyyy-MM-dd", Inv) + "|" + appName.ToLowerInvariant();
            lock (_lock)
            {
                DailyAppUsage dau;
                if (_dailyApps.TryGetValue(dailyKey, out dau))
                {
                    rx = dau.Rx;
                    tx = dau.Tx;
                }
            }
        }

        public List<DailyAppUsage> GetAppDailyHistory(string appName)
        {
            List<DailyAppUsage> list = new List<DailyAppUsage>();
            if (string.IsNullOrEmpty(appName)) return list;
            string target = appName.ToLowerInvariant();

            lock (_lock)
            {
                foreach (var kvp in _dailyApps)
                {
                    if (kvp.Value.AppName.Equals(target, StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(kvp.Value);
                    }
                }
            }

            list.Sort(delegate(DailyAppUsage a, DailyAppUsage b) {
                return string.Compare(b.Date, a.Date, StringComparison.Ordinal);
            });

            return list;
        }

        public void GetTrafficForCustomRange(DateTime fromDate, DateTime toDate, out ulong totalRx, out ulong totalTx, out List<AppRangeUsage> appUsageList)
        {
            totalRx = 0;
            totalTx = 0;
            appUsageList = new List<AppRangeUsage>();

            DateTime startDate = fromDate.Date;
            DateTime endDate = toDate.Date;
            if (startDate > endDate)
            {
                DateTime tmp = startDate;
                startDate = endDate;
                endDate = tmp;
            }

            string startStr = startDate.ToString("yyyy-MM-dd", Inv);
            string endStr = endDate.ToString("yyyy-MM-dd", Inv);

            lock (_lock)
            {
                // 1. Calculate system-level totals from hourly records
                string startHour = startStr + " 00:00";
                string endHour = endStr + " 23:59";
                foreach (var kvp in _hourlySystem)
                {
                    if (string.Compare(kvp.Key, startHour, StringComparison.OrdinalIgnoreCase) >= 0 &&
                        string.Compare(kvp.Key, endHour, StringComparison.OrdinalIgnoreCase) <= 0)
                    {
                        totalRx += kvp.Value.Rx;
                        totalTx += kvp.Value.Tx;
                    }
                }

                // 2. Aggregate per-app daily records
                Dictionary<string, AppRangeUsage> map = new Dictionary<string, AppRangeUsage>(StringComparer.OrdinalIgnoreCase);

                foreach (var kvp in _dailyApps)
                {
                    DailyAppUsage dau = kvp.Value;
                    if (string.Compare(dau.Date, startStr, StringComparison.Ordinal) >= 0 &&
                        string.Compare(dau.Date, endStr, StringComparison.Ordinal) <= 0)
                    {
                        AppRangeUsage aru;
                        if (!map.TryGetValue(dau.AppName, out aru))
                        {
                            aru = new AppRangeUsage();
                            aru.AppName = dau.AppName;
                            map[dau.AppName] = aru;
                        }
                        aru.Rx += dau.Rx;
                        aru.Tx += dau.Tx;
                        if (dau.Rx > 0 || dau.Tx > 0)
                        {
                            aru.ActiveDays++;
                        }
                    }
                }

                appUsageList = new List<AppRangeUsage>(map.Values);
            }

            appUsageList.Sort(delegate(AppRangeUsage a, AppRangeUsage b) {
                return b.TotalBytes.CompareTo(a.TotalBytes);
            });
        }

        public void ExportRangeToExcelCsv(string filePath, DateTime fromDate, DateTime toDate, ulong totalRx, ulong totalTx, List<AppRangeUsage> appList)
        {
            lock (_lock)
            {
                using (StreamWriter sw = new StreamWriter(filePath, false, new UTF8Encoding(true)))
                {
                    sw.WriteLine("SPEEDTHREE CUSTOM PERIOD NETWORK USAGE REPORT");
                    sw.WriteLine(string.Format(Inv, "Report Generated,{0:yyyy-MM-dd HH:mm:ss}", DateTime.Now));
                    sw.WriteLine(string.Format(Inv, "Period Range,{0:yyyy-MM-dd} to {1:yyyy-MM-dd}", fromDate, toDate));
                    sw.WriteLine(string.Format(Inv, "Total Download (Bytes),{0}", totalRx));
                    sw.WriteLine(string.Format(Inv, "Total Upload (Bytes),{0}", totalTx));
                    sw.WriteLine(string.Format(Inv, "Combined Total (Bytes),{0}", totalRx + totalTx));
                    sw.WriteLine("");
                    sw.WriteLine("Application,Download (Bytes),Upload (Bytes),Total (Bytes),Active Days");

                    for (int i = 0; i < appList.Count; i++)
                    {
                        AppRangeUsage a = appList[i];
                        sw.WriteLine(string.Format(Inv, "{0},{1},{2},{3},{4}",
                            FormatUtils.SanitizeCsvCell(a.AppName),
                            a.Rx,
                            a.Tx,
                            a.TotalBytes,
                            a.ActiveDays));
                    }
                }
            }
        }

        public void ExportToExcelCsv(string filePath)
        {
            lock (_lock)
            {
                using (StreamWriter sw = new StreamWriter(filePath, false, new UTF8Encoding(true)))
                {
                    sw.WriteLine("SPEEDTHREE PERSISTENT NETWORK USAGE REPORT");
                    sw.WriteLine(string.Format(Inv, "Report Generated,{0:yyyy-MM-dd HH:mm:ss}", DateTime.Now));
                    sw.WriteLine(string.Format(Inv, "Database First Run,{0:yyyy-MM-dd HH:mm:ss}", FirstRun));
                    sw.WriteLine();

                    sw.WriteLine("--- LIFETIME TOTALS ---");
                    sw.WriteLine("Metric,Bytes,Formatted");
                    sw.WriteLine(string.Format(Inv, "Lifetime Download,{0},{1}", LifetimeRx, FormatUtils.FormatDataSize(LifetimeRx)));
                    sw.WriteLine(string.Format(Inv, "Lifetime Upload,{0},{1}", LifetimeTx, FormatUtils.FormatDataSize(LifetimeTx)));
                    sw.WriteLine(string.Format(Inv, "Lifetime Combined,{0},{1}", LifetimeRx + LifetimeTx, FormatUtils.FormatDataSize(LifetimeRx + LifetimeTx)));
                    sw.WriteLine();

                    ulong r24, t24, r7, t7, r30, t30;
                    GetLast24HoursTraffic(out r24, out t24);
                    GetLast7DaysTraffic(out r7, out t7);
                    GetLast30DaysTraffic(out r30, out t30);

                    sw.WriteLine("--- RECENT TIMEFRAMES ---");
                    sw.WriteLine("Timeframe,Download,Upload,Total");
                    sw.WriteLine(string.Format(Inv, "Last 24 Hours,{0},{1},{2}", FormatUtils.FormatDataSize(r24), FormatUtils.FormatDataSize(t24), FormatUtils.FormatDataSize(r24 + t24)));
                    sw.WriteLine(string.Format(Inv, "Last 7 Days,{0},{1},{2}", FormatUtils.FormatDataSize(r7), FormatUtils.FormatDataSize(t7), FormatUtils.FormatDataSize(r7 + t7)));
                    sw.WriteLine(string.Format(Inv, "Last 30 Days,{0},{1},{2}", FormatUtils.FormatDataSize(r30), FormatUtils.FormatDataSize(t30), FormatUtils.FormatDataSize(r30 + t30)));
                    sw.WriteLine();

                    List<AppUsageRecord> appsList = new List<AppUsageRecord>(_apps.Values);
                    appsList.Sort(delegate(AppUsageRecord a, AppUsageRecord b) {
                        return (b.TotalRx + b.TotalTx).CompareTo(a.TotalRx + a.TotalTx);
                    });

                    ulong allApps = 0;
                    for (int i = 0; i < appsList.Count; i++) allApps += (appsList[i].TotalRx + appsList[i].TotalTx);

                    sw.WriteLine("--- APPLICATION USAGE BREAKDOWN ---");
                    sw.WriteLine("Rank,Application Name,Download Bytes,Download Formatted,Upload Bytes,Upload Formatted,Total Bytes,Total Formatted,Share Percentage,First Seen,Last Seen");
                    for (int i = 0; i < appsList.Count; i++)
                    {
                        AppUsageRecord a = appsList[i];
                        ulong tot = a.TotalRx + a.TotalTx;
                        double pct = allApps > 0 ? ((double)tot / (double)allApps) * 100.0 : 0.0;
                        sw.WriteLine(string.Format(Inv, "{0},{1},{2},{3},{4},{5},{6},{7},{8:0.0}%,{9:yyyy-MM-dd HH:mm},{10:yyyy-MM-dd HH:mm}",
                            i + 1,
                            FormatUtils.SanitizeCsvCell(a.AppName),
                            a.TotalRx,
                            FormatUtils.FormatDataSize(a.TotalRx),
                            a.TotalTx,
                            FormatUtils.FormatDataSize(a.TotalTx),
                            tot,
                            FormatUtils.FormatDataSize(tot),
                            pct,
                            a.FirstSeen,
                            a.LastSeen));
                    }
                    sw.WriteLine();

                    List<DailyAppUsage> dailyList = new List<DailyAppUsage>(_dailyApps.Values);
                    dailyList.Sort(delegate(DailyAppUsage a, DailyAppUsage b) {
                        int c = string.Compare(b.Date, a.Date, StringComparison.Ordinal);
                        if (c != 0) return c;
                        return (b.Rx + b.Tx).CompareTo(a.Rx + a.Tx);
                    });

                    sw.WriteLine("--- DAILY APPLICATION LOGS ---");
                    sw.WriteLine("Date,Application Name,Download Bytes,Download Formatted,Upload Bytes,Upload Formatted,Total Bytes,Total Formatted");
                    for (int i = 0; i < dailyList.Count; i++)
                    {
                        DailyAppUsage d = dailyList[i];
                        sw.WriteLine(string.Format(Inv, "{0},{1},{2},{3},{4},{5},{6},{7}",
                            d.Date,
                            FormatUtils.SanitizeCsvCell(d.AppName),
                            d.Rx,
                            FormatUtils.FormatDataSize(d.Rx),
                            d.Tx,
                            FormatUtils.FormatDataSize(d.Tx),
                            d.Rx + d.Tx,
                            FormatUtils.FormatDataSize(d.Rx + d.Tx)));
                    }
                }
            }
        }

        public void ClearAllData()
        {
            lock (_lock)
            {
                LifetimeRx = 0;
                LifetimeTx = 0;
                FirstRun = DateTime.Now;
                _hourlySystem.Clear();
                _apps.Clear();
                _dailyApps.Clear();
                _dirty = true;
                SaveToDisk(true);
            }
        }
    }
}
