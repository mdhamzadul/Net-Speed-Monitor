using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NetSpeedMonitor
{
    internal static class NativeMethods
    {
        internal static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        internal const uint SWP_NOACTIVATE = 0x0010;
        internal const uint SWP_SHOWWINDOW = 0x0040;

        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        internal static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        internal static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        internal static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        internal static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);
    }

    internal sealed class SpeedBarForm : Form
    {
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private readonly TrafficStore _trafficStore = new TrafficStore();
        private readonly NetworkSampler _sampler;
        private readonly Timer _timer;
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _menu;

        private AppConfig _config;
        private Font _valueFont;
        private Font _prefixFont;
        private SettingsForm _openSettings;

        private bool _dragging;
        private Point _dragOffset;
        private string _dlText = "0 B/s";
        private string _ulText = "0 B/s";
        private Color _resolvedBg = Color.FromArgb(24, 24, 28);
        private bool _updateCheckInProgress;

        public SpeedBarForm()
        {
            _sampler = new NetworkSampler(_trafficStore);
            _config = AppConfig.Load();
            _sampler.SelectedInterfaceId = _config.InterfaceId;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(124, 48);
            DoubleBuffered = true;

            RebuildFonts();

            _menu = new ContextMenuStrip();
            _menu.Opening += (s, e) => RebuildMenu();
            ContextMenuStrip = _menu;

            _trayIcon = new NotifyIcon
            {
                Icon = CreateTrayIcon(),
                Visible = true,
                Text = "Net Speed Monitor",
                ContextMenuStrip = _menu
            };
            _trayIcon.DoubleClick += (s, e) => OpenConfiguration();

            ApplyConfig(_config, false);

            _timer = new Timer { Interval = _config.UpdateIntervalMs };
            _timer.Tick += (s, e) => TickUpdate();
            _timer.Start();
            TickUpdate();
            MaybeAutoCheckForUpdates();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            OpenConfiguration();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && !_config.DockToTaskbar)
            {
                _dragging = true;
                _dragOffset = e.Location;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                Location = new Point(
                    Left + e.X - _dragOffset.X,
                    Top + e.Y - _dragOffset.Y);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && _dragging)
            {
                _dragging = false;
                _config.CustomX = Left;
                _config.CustomY = Top;
                _config.Save();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(_resolvedBg);

            string ulPrefix;
            string dlPrefix;
            GetPrefixes(out ulPrefix, out dlPrefix);

            int rowHeight = 16;
            int totalTextHeight = rowHeight * 2;
            int topY = Math.Max(2, (Height - totalTextHeight) / 2);
            int prefixX = 4;
            int valueX = GetPrefixWidth();

            using (var ulBrush = new SolidBrush(_config.UploadColor))
            using (var dlBrush = new SolidBrush(_config.DownloadColor))
            using (var textBrush = new SolidBrush(_config.TextColor))
            using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                var topPrefixRect = new RectangleF(prefixX, topY, valueX - prefixX, rowHeight);
                var topValueRect = new RectangleF(valueX, topY, Width - valueX - 2, rowHeight);

                var botPrefixRect = new RectangleF(prefixX, topY + rowHeight, valueX - prefixX, rowHeight);
                var botValueRect = new RectangleF(valueX, topY + rowHeight, Width - valueX - 2, rowHeight);

                g.DrawString(ulPrefix, _prefixFont, ulBrush, topPrefixRect, sf);
                g.DrawString(_ulText, _valueFont, textBrush, topValueRect, sf);

                g.DrawString(dlPrefix, _prefixFont, dlBrush, botPrefixRect, sf);
                g.DrawString(_dlText, _valueFont, textBrush, botValueRect, sf);
            }
        }

        private void GetPrefixes(out string ul, out string dl)
        {
            switch (_config.Labels)
            {
                case LabelStyle.Letters:
                    ul = "U:";
                    dl = "D:";
                    break;
                case LabelStyle.ShortWords:
                    ul = "UL:";
                    dl = "DL:";
                    break;
                default:
                    ul = "▲";
                    dl = "▼";
                    break;
            }
        }

        private void TickUpdate()
        {
            _sampler.Sample();
            _dlText = SpeedFormatter.FormatSpeed(_sampler.DownloadBytesPerSec, _config.Unit, _config.DecimalPlaces);
            _ulText = SpeedFormatter.FormatSpeed(_sampler.UploadBytesPerSec, _config.Unit, _config.DecimalPlaces);

            string tooltip = string.Format("DL: {0} | UL: {1}", _dlText, _ulText);
            _trayIcon.Text = tooltip.Length > 63 ? tooltip.Substring(0, 63) : tooltip;

            if (_config.DockToTaskbar && Visible)
            {
                SyncWithTaskbar();
            }

            Invalidate();
            MaybeAutoCheckForUpdates();
        }

        private void MaybeAutoCheckForUpdates()
        {
            if (_updateCheckInProgress || !Updater.ShouldAutoCheck(_config)) return;
            _updateCheckInProgress = true;

            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    UpdateCheckResult result = Updater.CheckForUpdate();
                    if (result.Status == UpdateCheckStatus.UpdateAvailable)
                    {
                        string err;
                        if (Updater.DownloadAndApplyUpdate(result.DownloadUrl, out err))
                        {
                            BeginInvoke((Action)(() =>
                            {
                                _config.LastUpdateCheckUtc = DateTime.UtcNow;
                                _config.Save();
                                Application.Exit();
                            }));
                            return;
                        }
                    }

                    BeginInvoke((Action)(() =>
                    {
                        if (result.Status != UpdateCheckStatus.Error)
                        {
                            _config.LastUpdateCheckUtc = DateTime.UtcNow;
                            _config.Save();
                        }
                        _updateCheckInProgress = false;
                    }));
                }
                catch
                {
                    try
                    {
                        BeginInvoke((Action)(() => { _updateCheckInProgress = false; }));
                    }
                    catch { }
                }
            });
        }

        private void SyncWithTaskbar()
        {
            IntPtr taskbar = NativeMethods.FindWindow("Shell_TrayWnd", null);
            if (taskbar == IntPtr.Zero) return;

            NativeMethods.RECT tbRect;
            if (!NativeMethods.GetWindowRect(taskbar, out tbRect)) return;

            IntPtr tray = NativeMethods.FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null);
            NativeMethods.RECT trayRect;
            int rightAnchor = (tray != IntPtr.Zero && NativeMethods.GetWindowRect(tray, out trayRect))
                ? trayRect.Left
                : tbRect.Right - 220;

            int barHeight = Math.Max(32, tbRect.Bottom - tbRect.Top);
            int barWidth = MeasureDesiredWidth();
            int x = rightAnchor - barWidth - _config.TaskbarOffsetPx;
            int y = tbRect.Top;

            _resolvedBg = SampleScreenColor(Math.Max(0, x - 8), tbRect.Top + 4, _config.BackgroundColor);

            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                x, y, barWidth, barHeight,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }

        private int GetPrefixWidth()
        {
            switch (_config.Labels)
            {
                case LabelStyle.Letters: return 20;
                case LabelStyle.ShortWords: return 26;
                default: return 16;
            }
        }

        private int MeasureDesiredWidth()
        {
            int prefixWidth = GetPrefixWidth();
            Size measured = TextRenderer.MeasureText("999.9 Kbps", _valueFont);
            return Math.Max(78, prefixWidth + measured.Width + 2);
        }

        private static Color SampleScreenColor(int x, int y, Color fallback)
        {
            IntPtr hdc = NativeMethods.GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero) return fallback;
            try
            {
                uint pixel = NativeMethods.GetPixel(hdc, x, y);
                if (pixel == 0xFFFFFFFF) return fallback;
                int r = (int)(pixel & 0x000000FF);
                int g = (int)((pixel & 0x0000FF00) >> 8);
                int b = (int)((pixel & 0x00FF0000) >> 16);
                return Color.FromArgb(r, g, b);
            }
            catch
            {
                return fallback;
            }
            finally
            {
                NativeMethods.ReleaseDC(IntPtr.Zero, hdc);
            }
        }

        private void ApplyConfig(AppConfig updated, bool save)
        {
            _config = updated;
            _sampler.SelectedInterfaceId = _config.InterfaceId;

            if (_timer != null)
            {
                _timer.Interval = _config.UpdateIntervalMs;
            }

            RebuildFonts();

            if (_config.DockToTaskbar)
            {
                SyncWithTaskbar();
            }
            else
            {
                _resolvedBg = _config.BackgroundColor;
                Size = new Size(MeasureDesiredWidth(), 42);
                if (_config.CustomX >= 0 && _config.CustomY >= 0)
                {
                    Location = new Point(_config.CustomX, _config.CustomY);
                }
            }

            if (save)
            {
                _config.Save();
            }

            Invalidate();
        }

        private void RebuildFonts()
        {
            if (_valueFont != null) _valueFont.Dispose();
            if (_prefixFont != null) _prefixFont.Dispose();
            _valueFont = new Font("Segoe UI", _config.FontSize, FontStyle.Bold);
            _prefixFont = new Font("Segoe UI", Math.Max(7.0f, _config.FontSize - 1.0f), FontStyle.Bold);
        }

        private void OpenConfiguration(int initialTab = 0)
        {
            if (_openSettings != null && !_openSettings.IsDisposed)
            {
                _openSettings.Activate();
                return;
            }

            _openSettings = new SettingsForm(_config, _sampler, cfg => ApplyConfig(cfg, false), initialTab);
            _openSettings.Show();
        }

        private void ToggleVisibility()
        {
            if (Visible)
            {
                Hide();
            }
            else
            {
                Show();
                if (_config.DockToTaskbar) SyncWithTaskbar();
            }
        }

        private void RebuildMenu()
        {
            _menu.Items.Clear();

            var configItem = new ToolStripMenuItem("Configuration...");
            configItem.Font = new Font(_menu.Font, FontStyle.Bold);
            configItem.Click += (s, e) => OpenConfiguration();
            _menu.Items.Add(configItem);

            _menu.Items.Add(new ToolStripSeparator());

            string sessionText = string.Format(
                "Traffic: ▼ {0}  ▲ {1}",
                SpeedFormatter.FormatBytes(_sampler.SessionRxBytes),
                SpeedFormatter.FormatBytes(_sampler.SessionTxBytes));
            var trafficMenu = new ToolStripMenuItem(sessionText);

            TrafficRecord hourRec = _trafficStore.GetCurrent(TrafficPeriod.Hourly);
            TrafficRecord dayRec = _trafficStore.GetCurrent(TrafficPeriod.Daily);
            TrafficRecord monthRec = _trafficStore.GetCurrent(TrafficPeriod.Monthly);

            trafficMenu.DropDownItems.Add(new ToolStripMenuItem(string.Format(
                "Session: ▼ {0}  ▲ {1}",
                SpeedFormatter.FormatBytes(_sampler.SessionRxBytes),
                SpeedFormatter.FormatBytes(_sampler.SessionTxBytes))) { Enabled = false });
            trafficMenu.DropDownItems.Add(new ToolStripMenuItem(string.Format(
                "Hourly: ▼ {0}  ▲ {1}",
                SpeedFormatter.FormatBytes(hourRec.RxBytes),
                SpeedFormatter.FormatBytes(hourRec.TxBytes))) { Enabled = false });
            trafficMenu.DropDownItems.Add(new ToolStripMenuItem(string.Format(
                "Daily: ▼ {0}  ▲ {1}",
                SpeedFormatter.FormatBytes(dayRec.RxBytes),
                SpeedFormatter.FormatBytes(dayRec.TxBytes))) { Enabled = false });
            trafficMenu.DropDownItems.Add(new ToolStripMenuItem(string.Format(
                "Monthly: ▼ {0}  ▲ {1}",
                SpeedFormatter.FormatBytes(monthRec.RxBytes),
                SpeedFormatter.FormatBytes(monthRec.TxBytes))) { Enabled = false });

            trafficMenu.DropDownItems.Add(new ToolStripSeparator());
            var openHistoryItem = new ToolStripMenuItem("Open Traffic History...");
            openHistoryItem.Click += (s, e) => OpenConfiguration(2);
            trafficMenu.DropDownItems.Add(openHistoryItem);

            _menu.Items.Add(trafficMenu);

            var exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += (s, e) => Close();
            _menu.Items.Add(exitItem);
        }

        private static Icon CreateTrayIcon()
        {
            using (var bmp = new Bitmap(16, 16))
            using (var g = Graphics.FromImage(bmp))
            using (var ulPen = new Pen(Color.FromArgb(110, 210, 255), 2f))
            using (var dlPen = new Pen(Color.FromArgb(120, 235, 160), 2f))
            {
                g.Clear(Color.FromArgb(24, 24, 28));
                g.DrawLine(ulPen, 5, 13, 5, 3);
                g.DrawLine(ulPen, 2, 6, 5, 3);
                g.DrawLine(ulPen, 8, 6, 5, 3);

                g.DrawLine(dlPen, 11, 3, 11, 13);
                g.DrawLine(dlPen, 8, 10, 11, 13);
                g.DrawLine(dlPen, 14, 10, 11, 13);

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
                _trafficStore.Flush();
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _menu.Dispose();
                if (_valueFont != null) _valueFont.Dispose();
                if (_prefixFont != null) _prefixFont.Dispose();
                if (_openSettings != null && !_openSettings.IsDisposed) _openSettings.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Updater.CleanupOldUpdateFiles();
            NativeMethods.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SpeedBarForm());
        }
    }
}
