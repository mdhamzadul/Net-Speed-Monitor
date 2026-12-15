using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;

namespace NetSpeedMonitor
{
    internal sealed class NetworkSampler
    {
        private readonly Dictionary<string, long> _lastRx = new Dictionary<string, long>();
        private readonly Dictionary<string, long> _lastTx = new Dictionary<string, long>();
        private DateTime _lastSampleTime = DateTime.MinValue;
        private string _selectedInterfaceId = "ALL";

        public long SessionRxBytes { get; private set; }
        public long SessionTxBytes { get; private set; }
        public double DownloadBytesPerSec { get; private set; }
        public double UploadBytesPerSec { get; private set; }
        public TrafficStore Store { get; private set; }

        public NetworkSampler(TrafficStore store)
        {
            Store = store;
        }

        public string SelectedInterfaceId
        {
            get { return _selectedInterfaceId; }
            set { _selectedInterfaceId = string.IsNullOrEmpty(value) ? "ALL" : value; }
        }

        public static List<NetworkInterface> GetActiveInterfaces()
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(ni =>
                    ni.OperationalStatus == OperationalStatus.Up &&
                    ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                    ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                .OrderBy(ni => ni.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public void Sample()
        {
            DateTime now = DateTime.UtcNow;
            double elapsedSec = _lastSampleTime == DateTime.MinValue
                ? 0
                : (now - _lastSampleTime).TotalSeconds;

            long totalRxDelta = 0;
            long totalTxDelta = 0;

            var interfaces = NetworkInterface.GetAllNetworkInterfaces();
            var seenIds = new HashSet<string>();

            foreach (var ni in interfaces)
            {
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                {
                    continue;
                }

                if (_selectedInterfaceId != "ALL" && ni.Id != _selectedInterfaceId)
                {
                    continue;
                }

                if (_selectedInterfaceId == "ALL" && ni.OperationalStatus != OperationalStatus.Up)
                {
                    continue;
                }

                IPInterfaceStatistics stats;
                try
                {
                    stats = ni.GetIPStatistics();
                }
                catch
                {
                    continue;
                }

                seenIds.Add(ni.Id);
                long rx = stats.BytesReceived;
                long tx = stats.BytesSent;

                long prevRx;
                long prevTx;
                if (_lastRx.TryGetValue(ni.Id, out prevRx) &&
                    _lastTx.TryGetValue(ni.Id, out prevTx))
                {
                    long rxDelta = rx >= prevRx ? rx - prevRx : 0;
                    long txDelta = tx >= prevTx ? tx - prevTx : 0;
                    totalRxDelta += rxDelta;
                    totalTxDelta += txDelta;
                }

                _lastRx[ni.Id] = rx;
                _lastTx[ni.Id] = tx;
            }

            foreach (var key in _lastRx.Keys.Where(k => !seenIds.Contains(k)).ToList())
            {
                _lastRx.Remove(key);
                _lastTx.Remove(key);
            }

            if (elapsedSec > 0.1)
            {
                DownloadBytesPerSec = totalRxDelta / elapsedSec;
                UploadBytesPerSec = totalTxDelta / elapsedSec;
                SessionRxBytes += totalRxDelta;
                SessionTxBytes += totalTxDelta;
                if (Store != null)
                {
                    Store.AddDelta(totalRxDelta, totalTxDelta);
                }
            }
            else
            {
                DownloadBytesPerSec = 0;
                UploadBytesPerSec = 0;
            }

            _lastSampleTime = now;
        }

        public void ResetSession()
        {
            SessionRxBytes = 0;
            SessionTxBytes = 0;
        }
    }

    internal static class SpeedFormatter
    {
        public static string FormatSpeed(double bytesPerSec, SpeedUnit unit, int decimals)
        {
            string fmt = decimals == 0 ? "0" : (decimals == 1 ? "0.0" : "0.00");

            if (unit == SpeedUnit.BitsPerSec)
            {
                double bits = bytesPerSec * 8.0;
                if (bits < 1000.0) return string.Format("{0:0} bps", bits);
                if (bits < 1000000.0) return (bits / 1000.0).ToString(fmt) + " Kbps";
                if (bits < 1000000000.0) return (bits / 1000000.0).ToString(fmt) + " Mbps";
                return (bits / 1000000000.0).ToString(fmt) + " Gbps";
            }

            if (bytesPerSec < 1024.0) return string.Format("{0:0} B/s", bytesPerSec);
            if (bytesPerSec < 1024.0 * 1024.0) return (bytesPerSec / 1024.0).ToString(fmt) + " KB/s";
            if (bytesPerSec < 1024.0 * 1024.0 * 1024.0) return (bytesPerSec / (1024.0 * 1024.0)).ToString(fmt) + " MB/s";
            return (bytesPerSec / (1024.0 * 1024.0 * 1024.0)).ToString(fmt) + " GB/s";
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 1024) return string.Format("{0} B", bytes);
            if (bytes < 1024L * 1024L) return string.Format("{0:0.0} KB", bytes / 1024.0);
            if (bytes < 1024L * 1024L * 1024L) return string.Format("{0:0.00} MB", bytes / (1024.0 * 1024.0));
            return string.Format("{0:0.00} GB", bytes / (1024.0 * 1024.0 * 1024.0));
        }
    }
}
