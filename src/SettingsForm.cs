using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.NetworkInformation;
using System.Threading;
using System.Windows.Forms;

namespace NetSpeedMonitor
{
    internal sealed class SettingsForm : Form
    {
        private sealed class ComboItem
        {
            public string Text;
            public string Value;
            public override string ToString() { return Text; }
        }

        private readonly AppConfig _working;
        private readonly NetworkSampler _sampler;
        private readonly Action<AppConfig> _onApply;

        private ComboBox _ifaceCombo;
        private CheckBox _autoStartCheck;
        private CheckBox _autoUpdateCheck;
        private Button _checkUpdateBtn;
        private Label _updateStatusLbl;

        private NumericUpDown _offsetNum;
        private NumericUpDown _fontSizeNum;
        private ComboBox _labelStyleCombo;
        private Button _ulColorBtn;
        private Button _dlColorBtn;
        private Button _textColorBtn;

        private ComboBox _trafficPeriodCombo;
        private Label _dlTitleLbl;
        private Label _ulTitleLbl;
        private Label _allTitleLbl;
        private Label _dlTotalLbl;
        private Label _ulTotalLbl;
        private Label _allTotalLbl;
        private Button _resetTrafficBtn;
        private ListView _trafficList;

        private readonly TabControl _tabs;

        public SettingsForm(AppConfig current, NetworkSampler sampler, Action<AppConfig> onApply, int initialTab = 0)
        {
            _working = current.Clone();
            _sampler = sampler;
            _onApply = onApply;

            Text = "Net Speed Monitor - Configuration";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 360);
            Font = new Font("Segoe UI", 9f);

            _tabs = new TabControl
            {
                Location = new Point(12, 12),
                Size = new Size(396, 296)
            };

            _tabs.TabPages.Add(BuildGeneralTab());
            _tabs.TabPages.Add(BuildLayoutTab());
            _tabs.TabPages.Add(BuildTrafficTab());
            if (initialTab >= 0 && initialTab < _tabs.TabPages.Count)
            {
                _tabs.SelectedIndex = initialTab;
            }
            Controls.Add(_tabs);

            var okBtn = new Button { Text = "OK", Location = new Point(156, 320), Size = new Size(80, 28) };
            var cancelBtn = new Button { Text = "Cancel", Location = new Point(242, 320), Size = new Size(80, 28) };
            var applyBtn = new Button { Text = "Apply", Location = new Point(328, 320), Size = new Size(80, 28) };

            okBtn.Click += (s, e) => { ApplyChanges(); DialogResult = DialogResult.OK; Close(); };
            cancelBtn.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            applyBtn.Click += (s, e) => ApplyChanges();

            AcceptButton = okBtn;
            CancelButton = cancelBtn;

            Controls.Add(okBtn);
            Controls.Add(cancelBtn);
            Controls.Add(applyBtn);
        }

        private TabPage BuildGeneralTab()
        {
            var page = new TabPage("General");
            int y = 20;

            AddRowLabel(page, "Network Interface:", 16, y);
            _ifaceCombo = new ComboBox
            {
                Location = new Point(150, y - 3),
                Width = 220,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            var allItem = new ComboItem { Text = "All Active Interfaces", Value = "ALL" };
            _ifaceCombo.Items.Add(allItem);
            int selectedIdx = 0;
            foreach (NetworkInterface ni in NetworkSampler.GetActiveInterfaces())
            {
                int idx = _ifaceCombo.Items.Add(new ComboItem { Text = ni.Name, Value = ni.Id });
                if (ni.Id == _working.InterfaceId) selectedIdx = idx;
            }
            _ifaceCombo.SelectedIndex = selectedIdx;
            page.Controls.Add(_ifaceCombo);

            y += 34;
            _autoStartCheck = new CheckBox
            {
                Text = "Start automatically with Windows",
                Location = new Point(150, y),
                AutoSize = true,
                Checked = _working.AutoStart
            };
            page.Controls.Add(_autoStartCheck);

            y += 28;
            _autoUpdateCheck = new CheckBox
            {
                Text = "Auto-update every 7 days",
                Location = new Point(150, y),
                AutoSize = true,
                Checked = _working.AutoUpdate
            };
            page.Controls.Add(_autoUpdateCheck);

            y += 28;
            _checkUpdateBtn = new Button
            {
                Text = "Check for Updates",
                Location = new Point(150, y - 2),
                Size = new Size(130, 26)
            };
            _checkUpdateBtn.Click += (s, e) => CheckForUpdatesManually();
            page.Controls.Add(_checkUpdateBtn);

            _updateStatusLbl = new Label
            {
                Text = "v" + Updater.CurrentVersion,
                Location = new Point(288, y + 3),
                AutoSize = true,
                ForeColor = Color.FromArgb(90, 96, 106)
            };
            page.Controls.Add(_updateStatusLbl);

            var aboutBox = new GroupBox
            {
                Text = "About Me",
                Location = new Point(14, 144),
                Size = new Size(360, 112)
            };

            var nameLbl = new Label
            {
                Text = "Hamza",
                Location = new Point(14, 22),
                AutoSize = true,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
            };
            aboutBox.Controls.Add(nameLbl);

            var tip = new ToolTip();
            var liBtn = CreateSocialButton(
                "LinkedIn",
                Color.FromArgb(10, 102, 194),
                "in",
                14, 56,
                "https://www.linkedin.com/in/md-hamzadul-islam-29b1691b5/",
                tip);
            var ghBtn = CreateSocialButton(
                "GitHub Repo",
                Color.FromArgb(36, 41, 47),
                "GH",
                140, 56,
                "https://github.com/mdhamzadul/Net-Speed-Monitor",
                tip);

            aboutBox.Controls.Add(liBtn);
            aboutBox.Controls.Add(ghBtn);
            page.Controls.Add(aboutBox);

            return page;
        }

        private TabPage BuildLayoutTab()
        {
            var page = new TabPage("Layout");
            int y = 20;

            AddRowLabel(page, "Taskbar Offset (px):", 16, y);
            _offsetNum = new NumericUpDown
            {
                Location = new Point(160, y - 3),
                Width = 90,
                Minimum = -600,
                Maximum = 600,
                Value = _working.TaskbarOffsetPx
            };
            page.Controls.Add(_offsetNum);

            y += 34;
            AddRowLabel(page, "Font Size:", 16, y);
            _fontSizeNum = new NumericUpDown
            {
                Location = new Point(160, y - 3),
                Width = 90,
                Minimum = 7,
                Maximum = 14,
                DecimalPlaces = 1,
                Increment = 0.5m,
                Value = (decimal)_working.FontSize
            };
            page.Controls.Add(_fontSizeNum);

            y += 34;
            AddRowLabel(page, "Prefix Labels:", 16, y);
            _labelStyleCombo = new ComboBox
            {
                Location = new Point(160, y - 3),
                Width = 180,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _labelStyleCombo.Items.AddRange(new object[] { "Arrows (▲ / ▼)", "Letters (U: / D:)", "Short (UL: / DL:)" });
            _labelStyleCombo.SelectedIndex = (int)_working.Labels;
            page.Controls.Add(_labelStyleCombo);

            y += 38;
            AddRowLabel(page, "Colors:", 16, y + 4);
            _ulColorBtn = CreateColorButton("Upload", 100, y, _working.UploadColor, c => _working.UploadColor = c);
            _dlColorBtn = CreateColorButton("Download", 192, y, _working.DownloadColor, c => _working.DownloadColor = c);
            _textColorBtn = CreateColorButton("Text", 284, y, _working.TextColor, c => _working.TextColor = c);

            page.Controls.AddRange(new Control[] { _ulColorBtn, _dlColorBtn, _textColorBtn });
            return page;
        }

        private TabPage BuildTrafficTab()
        {
            var page = new TabPage("Traffic");

            _trafficPeriodCombo = new ComboBox
            {
                Location = new Point(274, 12),
                Width = 102,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _trafficPeriodCombo.Items.AddRange(new object[] { "Session", "Hourly", "Daily", "Monthly" });
            _trafficPeriodCombo.SelectedIndex = 0;
            _trafficPeriodCombo.SelectedIndexChanged += (s, e) => RefreshTrafficView();
            page.Controls.Add(_trafficPeriodCombo);

            int y = 16;
            _dlTitleLbl = new Label { Text = "Downloaded:", Location = new Point(14, y), AutoSize = true };
            _dlTotalLbl = new Label { Location = new Point(135, y), AutoSize = true, Font = new Font(Font, FontStyle.Bold) };
            page.Controls.Add(_dlTitleLbl);
            page.Controls.Add(_dlTotalLbl);

            y += 22;
            _ulTitleLbl = new Label { Text = "Uploaded:", Location = new Point(14, y), AutoSize = true };
            _ulTotalLbl = new Label { Location = new Point(135, y), AutoSize = true, Font = new Font(Font, FontStyle.Bold) };
            page.Controls.Add(_ulTitleLbl);
            page.Controls.Add(_ulTotalLbl);

            y += 22;
            _allTitleLbl = new Label { Text = "Total:", Location = new Point(14, y), AutoSize = true };
            _allTotalLbl = new Label { Location = new Point(135, y), AutoSize = true, Font = new Font(Font, FontStyle.Bold) };
            page.Controls.Add(_allTitleLbl);
            page.Controls.Add(_allTotalLbl);

            _resetTrafficBtn = new Button { Text = "Reset", Location = new Point(274, 46), Size = new Size(102, 26) };
            _resetTrafficBtn.Click += (s, e) =>
            {
                var period = (TrafficPeriod)_trafficPeriodCombo.SelectedIndex;
                if (period == TrafficPeriod.Session)
                {
                    _sampler.ResetSession();
                }
                else if (_sampler.Store != null)
                {
                    _sampler.Store.ClearPeriod(period);
                }
                RefreshTrafficView();
            };
            page.Controls.Add(_resetTrafficBtn);

            _trafficList = new ListView
            {
                Location = new Point(14, 86),
                Size = new Size(362, 134),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true
            };
            _trafficList.Columns.Add("Period", 118);
            _trafficList.Columns.Add("Download", 78);
            _trafficList.Columns.Add("Upload", 78);
            _trafficList.Columns.Add("Total", 78);
            page.Controls.Add(_trafficList);

            var exportBtn = new Button
            {
                Text = "Download Backup",
                Location = new Point(14, 228),
                Size = new Size(132, 28)
            };
            exportBtn.Click += (s, e) =>
            {
                if (_sampler.Store == null) return;
                string downloadsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                using (var dlg = new SaveFileDialog
                {
                    Title = "Save Traffic History Backup",
                    InitialDirectory = Directory.Exists(downloadsDir) ? downloadsDir : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    Filter = "CSV Backup (*.csv)|*.csv|All Files (*.*)|*.*",
                    FileName = "NetSpeedMonitor_Traffic_" + DateTime.Now.ToString("yyyy-MM-dd") + ".csv"
                })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        _sampler.Store.ExportTo(dlg.FileName);
                        MessageBox.Show(this, "Traffic history backup saved.", "Backup Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            };
            page.Controls.Add(exportBtn);

            var importBtn = new Button
            {
                Text = "Upload && Sync",
                Location = new Point(154, 228),
                Size = new Size(122, 28)
            };
            importBtn.Click += (s, e) =>
            {
                if (_sampler.Store == null) return;
                string downloadsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                using (var dlg = new OpenFileDialog
                {
                    Title = "Select Traffic History Backup to Sync",
                    InitialDirectory = Directory.Exists(downloadsDir) ? downloadsDir : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    Filter = "CSV Backup (*.csv)|*.csv|All Files (*.*)|*.*"
                })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        int count = _sampler.Store.ImportAndSync(dlg.FileName);
                        RefreshTrafficView();
                        MessageBox.Show(this, string.Format("Synced {0} traffic records.", count), "Sync Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            };
            page.Controls.Add(importBtn);

            RefreshTrafficView();
            return page;
        }

        private void RefreshTrafficView()
        {
            var period = (TrafficPeriod)_trafficPeriodCombo.SelectedIndex;
            long rx = 0;
            long tx = 0;

            if (period == TrafficPeriod.Session)
            {
                _dlTitleLbl.Text = "Session Download:";
                _ulTitleLbl.Text = "Session Upload:";
                _allTitleLbl.Text = "Session Total:";
                _resetTrafficBtn.Text = "Reset Session";
                rx = _sampler.SessionRxBytes;
                tx = _sampler.SessionTxBytes;
                _trafficList.Visible = false;
            }
            else
            {
                string prefix = period == TrafficPeriod.Hourly ? "This Hour" : (period == TrafficPeriod.Daily ? "Today" : "This Month");
                _dlTitleLbl.Text = prefix + " Down:";
                _ulTitleLbl.Text = prefix + " Up:";
                _allTitleLbl.Text = prefix + " Total:";
                _resetTrafficBtn.Text = "Clear " + period.ToString();

                if (_sampler.Store != null)
                {
                    TrafficRecord cur = _sampler.Store.GetCurrent(period);
                    rx = cur.RxBytes;
                    tx = cur.TxBytes;
                }

                _trafficList.Items.Clear();
                if (_sampler.Store != null)
                {
                    foreach (TrafficRecord rec in _sampler.Store.GetHistory(period))
                    {
                        var item = new ListViewItem(rec.Key);
                        item.SubItems.Add(SpeedFormatter.FormatBytes(rec.RxBytes));
                        item.SubItems.Add(SpeedFormatter.FormatBytes(rec.TxBytes));
                        item.SubItems.Add(SpeedFormatter.FormatBytes(rec.RxBytes + rec.TxBytes));
                        _trafficList.Items.Add(item);
                    }
                }
                _trafficList.Visible = true;
            }

            _dlTotalLbl.Text = SpeedFormatter.FormatBytes(rx);
            _ulTotalLbl.Text = SpeedFormatter.FormatBytes(tx);
            _allTotalLbl.Text = SpeedFormatter.FormatBytes(rx + tx);
        }

        private Button CreateColorButton(string label, int x, int y, Color initial, Action<Color> onPick)
        {
            var btn = new Button
            {
                Text = label,
                Location = new Point(x, y),
                Size = new Size(84, 26),
                BackColor = initial,
                ForeColor = initial.GetBrightness() < 0.5f ? Color.White : Color.Black,
                FlatStyle = FlatStyle.Flat
            };
            btn.Click += (s, e) =>
            {
                using (var dlg = new ColorDialog { Color = btn.BackColor, FullOpen = true })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        btn.BackColor = dlg.Color;
                        btn.ForeColor = dlg.Color.GetBrightness() < 0.5f ? Color.White : Color.Black;
                        onPick(dlg.Color);
                    }
                }
            };
            return btn;
        }

        private static Button CreateSocialButton(
            string text, Color badgeColor, string badgeText, int x, int y, string url, ToolTip tip)
        {
            var bmp = new Bitmap(18, 18);
            using (var g = Graphics.FromImage(bmp))
            using (var bgBrush = new SolidBrush(badgeColor))
            using (var fgBrush = new SolidBrush(Color.White))
            using (var f = new Font("Segoe UI", 7.2f, FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.FillRectangle(bgBrush, 0, 0, 17, 17);
                g.DrawString(badgeText, f, fgBrush, new RectangleF(0, 0, 18, 18), sf);
            }

            var btn = new Button
            {
                Text = " " + text,
                Image = bmp,
                ImageAlign = ContentAlignment.MiddleLeft,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                Location = new Point(x, y),
                Size = new Size(116, 32),
                FlatStyle = FlatStyle.System,
                Cursor = Cursors.Hand
            };
            // FlatStyle.System ignores Image, so use FlatStyle.Flat for crisp icon + text
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = Color.FromArgb(200, 204, 212);
            btn.BackColor = Color.White;
            btn.Click += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
            };
            tip.SetToolTip(btn, url);
            return btn;
        }

        private static void AddRowLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true
            });
        }

        private void CheckForUpdatesManually()
        {
            _checkUpdateBtn.Enabled = false;
            _updateStatusLbl.Text = "Checking...";
            _updateStatusLbl.ForeColor = Color.FromArgb(90, 96, 106);

            ThreadPool.QueueUserWorkItem(_ =>
            {
                UpdateCheckResult result = Updater.CheckForUpdate();
                if (IsDisposed) return;

                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed) return;

                        if (result.Status == UpdateCheckStatus.UpdateAvailable)
                        {
                            _updateStatusLbl.Text = "Updating to v" + result.LatestVersion + "...";
                            _updateStatusLbl.ForeColor = Color.FromArgb(0, 102, 204);

                            ThreadPool.QueueUserWorkItem(__ =>
                            {
                                string err;
                                bool ok = Updater.DownloadAndApplyUpdate(result.DownloadUrl, out err);
                                if (IsDisposed) return;
                                try
                                {
                                    BeginInvoke((Action)(() =>
                                    {
                                        if (IsDisposed) return;
                                        if (ok)
                                        {
                                            _working.LastUpdateCheckUtc = DateTime.UtcNow;
                                            _working.Save();
                                            Application.Exit();
                                        }
                                        else
                                        {
                                            _checkUpdateBtn.Enabled = true;
                                            _updateStatusLbl.Text = "Update failed";
                                            _updateStatusLbl.ForeColor = Color.FromArgb(196, 43, 28);
                                            MessageBox.Show(this, "Could not apply update:\n" + err, "Update", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                        }
                                    }));
                                }
                                catch { }
                            });
                            return;
                        }

                        _checkUpdateBtn.Enabled = true;
                        if (result.Status == UpdateCheckStatus.UpToDate || result.Status == UpdateCheckStatus.NoReleases)
                        {
                            _working.LastUpdateCheckUtc = DateTime.UtcNow;
                            _working.Save();
                            _updateStatusLbl.Text = "Up to date (v" + Updater.CurrentVersion + ")";
                            _updateStatusLbl.ForeColor = Color.FromArgb(16, 124, 16);
                        }
                        else
                        {
                            _updateStatusLbl.Text = "Check failed";
                            _updateStatusLbl.ForeColor = Color.FromArgb(196, 43, 28);
                            MessageBox.Show(this, "Could not check for updates:\n" + result.ErrorMessage, "Update", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }));
                }
                catch { }
            });
        }

        private void ApplyChanges()
        {
            var selectedIface = _ifaceCombo.SelectedItem as ComboItem;
            _working.InterfaceId = selectedIface != null ? selectedIface.Value : "ALL";
            _working.Unit = SpeedUnit.BitsPerSec;
            _working.UpdateIntervalMs = 1250;
            _working.DecimalPlaces = 1;
            _working.AutoStart = _autoStartCheck.Checked;
            _working.AutoUpdate = _autoUpdateCheck.Checked;

            _working.DockToTaskbar = true;
            _working.TaskbarOffsetPx = (int)_offsetNum.Value;
            _working.FontSize = (float)_fontSizeNum.Value;
            _working.Labels = (LabelStyle)_labelStyleCombo.SelectedIndex;
            _working.AutoMatchTaskbarColor = true;

            _working.Save();
            _onApply(_working.Clone());
        }
    }
}
