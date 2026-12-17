using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetSpeedMonitorSetup
{
    internal sealed class SetupForm : Form
    {
        private const string AppName = "Net Speed Monitor";
        private const string AppVersion = "1.0.0";
        private const string ExeName = "NetSpeedMonitor.exe";
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NetSpeedMonitor";

        private int _step;
        private readonly Panel _contentPanel;
        private readonly Button _backBtn;
        private readonly Button _nextBtn;
        private readonly Button _cancelBtn;

        private TextBox _pathBox;
        private CheckBox _startMenuCheck;
        private CheckBox _desktopCheck;
        private CheckBox _autoStartCheck;
        private ProgressBar _progressBar;
        private Label _installStatusLbl;
        private CheckBox _launchAfterCheck;

        private string _installDir;
        private bool _createStartMenu = true;
        private bool _createDesktop = false;
        private bool _enableAutoStart = true;

        public SetupForm()
        {
            _installDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "NetSpeedMonitor");

            Text = AppName + " Setup";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(500, 360);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;

            var sidebar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(148, 312),
                BackColor = Color.FromArgb(20, 34, 56)
            };
            sidebar.Controls.Add(new Label
            {
                Text = "Net Speed\nMonitor",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                Location = new Point(16, 26),
                Size = new Size(120, 60)
            });
            sidebar.Controls.Add(new Label
            {
                Text = "Version " + AppVersion + "\nTaskbar Widget",
                ForeColor = Color.FromArgb(165, 185, 210),
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(16, 90),
                Size = new Size(120, 40)
            });

            sidebar.Controls.Add(new Panel
            {
                Location = new Point(16, 200),
                Size = new Size(116, 1),
                BackColor = Color.FromArgb(46, 66, 96)
            });
            sidebar.Controls.Add(new Label
            {
                Text = "About Me",
                ForeColor = Color.FromArgb(165, 185, 210),
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(16, 210),
                AutoSize = true
            });
            sidebar.Controls.Add(new Label
            {
                Text = "Hamza",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(16, 228),
                AutoSize = true
            });
            sidebar.Controls.Add(CreateLinkedInButton(16, 256));
            Controls.Add(sidebar);

            _contentPanel = new Panel
            {
                Location = new Point(148, 0),
                Size = new Size(352, 312),
                BackColor = Color.White
            };
            Controls.Add(_contentPanel);

            var footer = new Panel
            {
                Location = new Point(0, 312),
                Size = new Size(500, 48),
                BackColor = Color.FromArgb(245, 246, 248)
            };
            footer.Controls.Add(new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(500, 1),
                BackColor = Color.FromArgb(220, 224, 230)
            });

            _backBtn = new Button { Text = "< Back", Location = new Point(226, 11), Size = new Size(80, 27) };
            _nextBtn = new Button { Text = "Next >", Location = new Point(312, 11), Size = new Size(84, 27) };
            _cancelBtn = new Button { Text = "Cancel", Location = new Point(406, 11), Size = new Size(80, 27) };

            _backBtn.Click += (s, e) => ShowStep(_step - 1);
            _nextBtn.Click += (s, e) => HandleNext();
            _cancelBtn.Click += (s, e) => Close();

            AcceptButton = _nextBtn;
            CancelButton = _cancelBtn;

            footer.Controls.Add(_backBtn);
            footer.Controls.Add(_nextBtn);
            footer.Controls.Add(_cancelBtn);
            Controls.Add(footer);

            ShowStep(0);
        }

        private static Button CreateLinkedInButton(int x, int y)
        {
            const string linkedInUrl = "https://www.linkedin.com/in/md-hamzadul-islam-29b1691b5/";

            var bmp = new Bitmap(18, 18);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var bgBrush = new SolidBrush(Color.FromArgb(10, 102, 194)))
            using (var fgBrush = new SolidBrush(Color.White))
            using (var f = new Font("Segoe UI", 7.2f, FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.FillRectangle(bgBrush, 0, 0, 17, 17);
                g.DrawString("in", f, fgBrush, new RectangleF(0, 0, 18, 18), sf);
            }

            var btn = new Button
            {
                Text = " LinkedIn",
                Image = bmp,
                ImageAlign = ContentAlignment.MiddleLeft,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                Location = new Point(x, y),
                Size = new Size(116, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 48, 76),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(60, 86, 122);
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 64, 100);
            btn.Click += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo(linkedInUrl) { UseShellExecute = true }); } catch { }
            };

            var tip = new ToolTip();
            tip.SetToolTip(btn, linkedInUrl);
            return btn;
        }

        private void ShowStep(int step)
        {
            _step = step;
            _contentPanel.Controls.Clear();

            if (step == 0)
            {
                _contentPanel.Controls.Add(new Label
                {
                    Text = "Welcome to the Net Speed Monitor Setup Wizard",
                    Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                    Location = new Point(20, 24),
                    Size = new Size(312, 48)
                });
                _contentPanel.Controls.Add(new Label
                {
                    Text =
                        "This wizard will install Net Speed Monitor v" + AppVersion + " on your computer.\n\n" +
                        "Features:\n" +
                        "  - Live upload & download speed inside your Windows Taskbar\n" +
                        "  - Persistent Hourly, Daily & Monthly traffic history\n" +
                        "  - Automatic GitHub updates every 7 days\n\n" +
                        "Click Next to continue, or Cancel to exit Setup.",
                    Location = new Point(20, 82),
                    Size = new Size(312, 190)
                });

                _backBtn.Enabled = false;
                _nextBtn.Text = "Next >";
                _nextBtn.Enabled = true;
                _cancelBtn.Enabled = true;
            }
            else if (step == 1)
            {
                _contentPanel.Controls.Add(new Label
                {
                    Text = "Install Location & Options",
                    Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                    Location = new Point(20, 22),
                    Size = new Size(312, 26)
                });
                _contentPanel.Controls.Add(new Label
                {
                    Text = "Destination Folder:",
                    Location = new Point(20, 58),
                    AutoSize = true
                });

                _pathBox = new TextBox
                {
                    Text = _installDir,
                    Location = new Point(20, 80),
                    Size = new Size(230, 24)
                };
                var browseBtn = new Button
                {
                    Text = "Browse...",
                    Location = new Point(256, 79),
                    Size = new Size(76, 25)
                };
                browseBtn.Click += (s, e) =>
                {
                    using (var fbd = new FolderBrowserDialog { SelectedPath = _pathBox.Text })
                    {
                        if (fbd.ShowDialog(this) == DialogResult.OK)
                        {
                            _pathBox.Text = Path.Combine(fbd.SelectedPath, "NetSpeedMonitor");
                        }
                    }
                };
                _contentPanel.Controls.Add(_pathBox);
                _contentPanel.Controls.Add(browseBtn);

                _startMenuCheck = new CheckBox
                {
                    Text = "Create Start Menu shortcut",
                    Location = new Point(20, 128),
                    AutoSize = true,
                    Checked = _createStartMenu
                };
                _desktopCheck = new CheckBox
                {
                    Text = "Create Desktop shortcut",
                    Location = new Point(20, 156),
                    AutoSize = true,
                    Checked = _createDesktop
                };
                _autoStartCheck = new CheckBox
                {
                    Text = "Start automatically with Windows",
                    Location = new Point(20, 184),
                    AutoSize = true,
                    Checked = _enableAutoStart
                };

                _contentPanel.Controls.Add(_startMenuCheck);
                _contentPanel.Controls.Add(_desktopCheck);
                _contentPanel.Controls.Add(_autoStartCheck);

                _backBtn.Enabled = true;
                _nextBtn.Text = "Install";
                _nextBtn.Enabled = true;
                _cancelBtn.Enabled = true;
            }
            else if (step == 2)
            {
                _contentPanel.Controls.Add(new Label
                {
                    Text = "Installing Net Speed Monitor...",
                    Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                    Location = new Point(20, 24),
                    Size = new Size(312, 26)
                });
                _installStatusLbl = new Label
                {
                    Text = "Preparing installation...",
                    Location = new Point(20, 68),
                    Size = new Size(312, 22)
                };
                _progressBar = new ProgressBar
                {
                    Location = new Point(20, 96),
                    Size = new Size(312, 22),
                    Minimum = 0,
                    Maximum = 100,
                    Value = 10
                };
                _contentPanel.Controls.Add(_installStatusLbl);
                _contentPanel.Controls.Add(_progressBar);

                _backBtn.Enabled = false;
                _nextBtn.Enabled = false;
                _cancelBtn.Enabled = false;

                ThreadPool.QueueUserWorkItem(_ => RunInstall());
            }
            else if (step == 3)
            {
                _contentPanel.Controls.Add(new Label
                {
                    Text = "Completing the Net Speed Monitor Setup Wizard",
                    Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                    Location = new Point(20, 24),
                    Size = new Size(312, 48)
                });
                _contentPanel.Controls.Add(new Label
                {
                    Text = "Net Speed Monitor has been installed on your computer.\n\nClick Finish to close Setup.",
                    Location = new Point(20, 84),
                    Size = new Size(312, 70)
                });
                _launchAfterCheck = new CheckBox
                {
                    Text = "Launch Net Speed Monitor",
                    Location = new Point(20, 166),
                    AutoSize = true,
                    Checked = true
                };
                _contentPanel.Controls.Add(_launchAfterCheck);

                _backBtn.Enabled = false;
                _nextBtn.Text = "Finish";
                _nextBtn.Enabled = true;
                _cancelBtn.Enabled = false;
            }
        }

        private void HandleNext()
        {
            if (_step == 0)
            {
                ShowStep(1);
            }
            else if (_step == 1)
            {
                string dir = _pathBox.Text.Trim();
                if (string.IsNullOrEmpty(dir))
                {
                    MessageBox.Show(this, "Please select a valid installation folder.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _installDir = dir;
                _createStartMenu = _startMenuCheck.Checked;
                _createDesktop = _desktopCheck.Checked;
                _enableAutoStart = _autoStartCheck.Checked;
                ShowStep(2);
            }
            else if (_step == 3)
            {
                if (_launchAfterCheck != null && _launchAfterCheck.Checked)
                {
                    string targetExe = Path.Combine(_installDir, ExeName);
                    try { Process.Start(new ProcessStartInfo(targetExe) { UseShellExecute = true }); } catch { }
                }
                Close();
            }
        }

        private void RunInstall()
        {
            try
            {
                UpdateProgress(20, "Stopping running instance...");
                StopRunningApp();

                UpdateProgress(45, "Extracting NetSpeedMonitor.exe...");
                Directory.CreateDirectory(_installDir);
                string targetExe = Path.Combine(_installDir, ExeName);
                ExtractEmbeddedExe(targetExe);

                string uninstallExe = Path.Combine(_installDir, "Uninstall.exe");
                File.Copy(Application.ExecutablePath, uninstallExe, true);

                UpdateProgress(70, "Creating shortcuts...");
                if (_createStartMenu)
                {
                    string startMenuDir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                        "Net Speed Monitor");
                    Directory.CreateDirectory(startMenuDir);
                    CreateShortcut(Path.Combine(startMenuDir, "Net Speed Monitor.lnk"), targetExe, _installDir);
                    CreateShortcut(Path.Combine(startMenuDir, "Uninstall Net Speed Monitor.lnk"), uninstallExe, _installDir, "--uninstall");
                }
                if (_createDesktop)
                {
                    string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    CreateShortcut(Path.Combine(desktopDir, "Net Speed Monitor.lnk"), targetExe, _installDir);
                }

                UpdateProgress(90, "Registering application...");
                SetAutoStart(targetExe, _enableAutoStart);
                RegisterUninstaller(_installDir, targetExe, uninstallExe);

                UpdateProgress(100, "Done!");
                Thread.Sleep(250);
                BeginInvoke((Action)(() => ShowStep(3)));
            }
            catch (Exception ex)
            {
                BeginInvoke((Action)(() =>
                {
                    MessageBox.Show(this, "Installation failed:\n" + ex.Message, AppName + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    ShowStep(1);
                }));
            }
        }

        private void UpdateProgress(int value, string status)
        {
            if (IsDisposed) return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (IsDisposed) return;
                    if (_progressBar != null) _progressBar.Value = Math.Min(100, Math.Max(0, value));
                    if (_installStatusLbl != null) _installStatusLbl.Text = status;
                }));
            }
            catch { }
        }

        private static void ExtractEmbeddedExe(string destPath)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream src = asm.GetManifestResourceStream("NetSpeedMonitor.exe"))
            {
                if (src == null) throw new InvalidOperationException("Embedded NetSpeedMonitor.exe resource not found.");
                using (FileStream dst = new FileStream(destPath, FileMode.Create, FileAccess.Write))
                {
                    src.CopyTo(dst);
                }
            }
        }

        private static void StopRunningApp()
        {
            foreach (Process p in Process.GetProcessesByName("NetSpeedMonitor"))
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(2000);
                }
                catch { }
                finally
                {
                    p.Dispose();
                }
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string arguments = "")
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath + ",0" });
            if (!string.IsNullOrEmpty(arguments))
            {
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments });
            }
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        private static void SetAutoStart(string targetExe, bool enable)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            {
                if (key == null) return;
                if (enable) key.SetValue("NetSpeedMonitor", "\"" + targetExe + "\"");
                else if (key.GetValue("NetSpeedMonitor") != null) key.DeleteValue("NetSpeedMonitor", false);
            }
        }

        private static void RegisterUninstaller(string installDir, string targetExe, string uninstallExe)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
            {
                if (key == null) return;
                key.SetValue("DisplayName", AppName);
                key.SetValue("DisplayVersion", AppVersion);
                key.SetValue("Publisher", "Hamza");
                key.SetValue("InstallLocation", installDir);
                key.SetValue("DisplayIcon", targetExe);
                key.SetValue("UninstallString", "\"" + uninstallExe + "\" --uninstall");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        internal static void RunUninstall()
        {
            DialogResult res = MessageBox.Show(
                "Are you sure you want to uninstall Net Speed Monitor?",
                "Uninstall Net Speed Monitor",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (res != DialogResult.Yes) return;

            StopRunningApp();

            string installDir = Path.GetDirectoryName(Application.ExecutablePath);

            try
            {
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (runKey != null) runKey.DeleteValue("NetSpeedMonitor", false);
                }
                Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false);
            }
            catch { }

            try
            {
                string startMenuDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    "Net Speed Monitor");
                if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true);

                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "Net Speed Monitor.lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);
            }
            catch { }

            try
            {
                string targetExe = Path.Combine(installDir, ExeName);
                if (File.Exists(targetExe)) File.Delete(targetExe);
            }
            catch { }

            MessageBox.Show("Net Speed Monitor has been uninstalled.", "Uninstall Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);

            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 >nul & rmdir /s /q \"" + installDir + "\"")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
            catch { }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args != null && args.Length > 0 && string.Equals(args[0], "--uninstall", StringComparison.OrdinalIgnoreCase))
            {
                SetupForm.RunUninstall();
                return;
            }

            Application.Run(new SetupForm());
        }
    }
}
