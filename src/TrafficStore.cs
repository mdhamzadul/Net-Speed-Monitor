using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NetSpeedMonitor
{
    internal enum TrafficPeriod
    {
        Session = 0,
        Hourly = 1,
        Daily = 2,
        Monthly = 3
    }

    internal sealed class TrafficRecord
    {
        public string Key;
        public long RxBytes;
        public long TxBytes;
    }

    internal sealed class TrafficStore
    {
        private readonly object _lock = new object();
        private readonly Dictionary<string, TrafficRecord> _hourly = new Dictionary<string, TrafficRecord>();
        private readonly Dictionary<string, TrafficRecord> _daily = new Dictionary<string, TrafficRecord>();
        private readonly Dictionary<string, TrafficRecord> _monthly = new Dictionary<string, TrafficRecord>();
        private DateTime _lastSaveUtc = DateTime.UtcNow;
        private bool _dirty;

        public static string StorePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "NetSpeedMonitor");
                return Path.Combine(dir, "traffic.dat");
            }
        }

        public TrafficStore()
        {
            Load();
        }

        public void AddDelta(long rxDelta, long txDelta)
        {
            if (rxDelta <= 0 && txDelta <= 0) return;

            DateTime now = DateTime.Now;
            string hKey = now.ToString("yyyy-MM-dd HH:00");
            string dKey = now.ToString("yyyy-MM-dd");
            string mKey = now.ToString("yyyy-MM");

            lock (_lock)
            {
                AddTo(_hourly, hKey, rxDelta, txDelta);
                AddTo(_daily, dKey, rxDelta, txDelta);
                AddTo(_monthly, mKey, rxDelta, txDelta);
                _dirty = true;

                if ((DateTime.UtcNow - _lastSaveUtc).TotalSeconds >= 10)
                {
                    SaveInternal();
                }
            }
        }

        public TrafficRecord GetCurrent(TrafficPeriod period)
        {
            DateTime now = DateTime.Now;
            lock (_lock)
            {
                switch (period)
                {
                    case TrafficPeriod.Hourly:
                        return GetOrEmpty(_hourly, now.ToString("yyyy-MM-dd HH:00"));
                    case TrafficPeriod.Daily:
                        return GetOrEmpty(_daily, now.ToString("yyyy-MM-dd"));
                    case TrafficPeriod.Monthly:
                        return GetOrEmpty(_monthly, now.ToString("yyyy-MM"));
                    default:
                        return new TrafficRecord { Key = "Session" };
                }
            }
        }

        public List<TrafficRecord> GetHistory(TrafficPeriod period)
        {
            lock (_lock)
            {
                Dictionary<string, TrafficRecord> src;
                switch (period)
                {
                    case TrafficPeriod.Hourly: src = _hourly; break;
                    case TrafficPeriod.Daily: src = _daily; break;
                    case TrafficPeriod.Monthly: src = _monthly; break;
                    default: return new List<TrafficRecord>();
                }

                return src.Values
                    .OrderByDescending(r => r.Key, StringComparer.Ordinal)
                    .Select(r => new TrafficRecord { Key = r.Key, RxBytes = r.RxBytes, TxBytes = r.TxBytes })
                    .ToList();
            }
        }

        public void ClearPeriod(TrafficPeriod period)
        {
            lock (_lock)
            {
                switch (period)
                {
                    case TrafficPeriod.Hourly: _hourly.Clear(); break;
                    case TrafficPeriod.Daily: _daily.Clear(); break;
                    case TrafficPeriod.Monthly: _monthly.Clear(); break;
                }
                _dirty = true;
                SaveInternal();
            }
        }

        public void Flush()
        {
            lock (_lock)
            {
                if (_dirty) SaveInternal();
            }
        }

        public void ExportTo(string filePath)
        {
            lock (_lock)
            {
                SaveInternal();
                var lines = new List<string> { "Type,Period,DownloadBytes,UploadBytes" };
                foreach (var r in _hourly.Values) lines.Add("H," + r.Key + "," + r.RxBytes + "," + r.TxBytes);
                foreach (var r in _daily.Values) lines.Add("D," + r.Key + "," + r.RxBytes + "," + r.TxBytes);
                foreach (var r in _monthly.Values) lines.Add("M," + r.Key + "," + r.RxBytes + "," + r.TxBytes);
                File.WriteAllLines(filePath, lines);
            }
        }

        public int ImportAndSync(string filePath)
        {
            int synced = 0;
            string[] lines = File.ReadAllLines(filePath);
            lock (_lock)
            {
                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("Type,")) continue;
                    string[] parts = line.Contains(",") ? line.Split(',') : line.Split('|');
                    if (parts.Length != 4) continue;

                    long rx, tx;
                    if (!long.TryParse(parts[2], out rx) || !long.TryParse(parts[3], out tx)) continue;

                    Dictionary<string, TrafficRecord> target = null;
                    if (parts[0] == "H") target = _hourly;
                    else if (parts[0] == "D") target = _daily;
                    else if (parts[0] == "M") target = _monthly;
                    if (target == null) continue;

                    TrafficRecord existing;
                    if (target.TryGetValue(parts[1], out existing))
                    {
                        existing.RxBytes = Math.Max(existing.RxBytes, rx);
                        existing.TxBytes = Math.Max(existing.TxBytes, tx);
                    }
                    else
                    {
                        target[parts[1]] = new TrafficRecord { Key = parts[1], RxBytes = rx, TxBytes = tx };
                    }
                    synced++;
                }

                _dirty = true;
                SaveInternal();
            }
            return synced;
        }

        private static void AddTo(Dictionary<string, TrafficRecord> dict, string key, long rx, long tx)
        {
            TrafficRecord rec;
            if (!dict.TryGetValue(key, out rec))
            {
                rec = new TrafficRecord { Key = key };
                dict[key] = rec;
            }
            rec.RxBytes += rx;
            rec.TxBytes += tx;
        }

        private static TrafficRecord GetOrEmpty(Dictionary<string, TrafficRecord> dict, string key)
        {
            TrafficRecord rec;
            if (dict.TryGetValue(key, out rec))
            {
                return new TrafficRecord { Key = rec.Key, RxBytes = rec.RxBytes, TxBytes = rec.TxBytes };
            }
            return new TrafficRecord { Key = key };
        }

        private void Load()
        {
            if (!File.Exists(StorePath)) return;
            try
            {
                foreach (string line in File.ReadAllLines(StorePath))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] parts = line.Split('|');
                    if (parts.Length != 4) continue;

                    long rx, tx;
                    if (!long.TryParse(parts[2], out rx) || !long.TryParse(parts[3], out tx)) continue;

                    var rec = new TrafficRecord { Key = parts[1], RxBytes = rx, TxBytes = tx };
                    if (parts[0] == "H") _hourly[rec.Key] = rec;
                    else if (parts[0] == "D") _daily[rec.Key] = rec;
                    else if (parts[0] == "M") _monthly[rec.Key] = rec;
                }
            }
            catch
            {
                // Ignore corrupted file
            }
        }

        private void SaveInternal()
        {
            try
            {
                string dir = Path.GetDirectoryName(StorePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                Prune(_hourly, 72);
                Prune(_daily, 90);
                Prune(_monthly, 36);

                var lines = new List<string>();
                foreach (var r in _hourly.Values) lines.Add("H|" + r.Key + "|" + r.RxBytes + "|" + r.TxBytes);
                foreach (var r in _daily.Values) lines.Add("D|" + r.Key + "|" + r.RxBytes + "|" + r.TxBytes);
                foreach (var r in _monthly.Values) lines.Add("M|" + r.Key + "|" + r.RxBytes + "|" + r.TxBytes);

                File.WriteAllLines(StorePath, lines);
                _dirty = false;
                _lastSaveUtc = DateTime.UtcNow;
            }
            catch
            {
                // Ignore transient I/O errors
            }
        }

        private static void Prune(Dictionary<string, TrafficRecord> dict, int maxEntries)
        {
            if (dict.Count <= maxEntries) return;
            foreach (string oldKey in dict.Keys.OrderBy(k => k, StringComparer.Ordinal).Take(dict.Count - maxEntries).ToList())
            {
                dict.Remove(oldKey);
            }
        }
    }
}
