using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
#if !UNINSTALLER_ONLY
using System.IO.Compression;
#endif
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace GenshinApp.Setup
{
    internal static class ThemeColors
    {
        public static readonly Color BgPrimary = Color.FromArgb(13, 18, 28);
        public static readonly Color BgSurface = Color.FromArgb(21, 29, 43);
        public static readonly Color BgCard = Color.FromArgb(26, 36, 54);
        public static readonly Color BorderSubtle = Color.FromArgb(43, 57, 82);
        public static readonly Color AccentGold = Color.FromArgb(230, 184, 79);
        public static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentDanger = Color.FromArgb(153, 27, 27);
        public static readonly Color TextPrimary = Color.FromArgb(241, 245, 249);
        public static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);
    }

    internal static class SetupProgram
    {
        [STAThread]
        private static int Main(string[] args)
        {
#if UNINSTALLER_ONLY
            InstallOptions options = InstallOptions.Parse(args, true);
#else
            InstallOptions options = InstallOptions.Parse(args, false);
#endif
            if (options.Uninstall)
            {
                return RunUninstallFlow(options);
            }

#if UNINSTALLER_ONLY
            return 1;
#else
            return RunInstallFlow(options);
#endif
        }

        private static int RunUninstallFlow(InstallOptions options)
        {
            string installDir = InstallerServices.ResolveInstallDirectoryFromRunningExecutable();

            if (options.Silent)
            {
                InstallerServices.PerformUninstall(installDir, options.RemoveUserData, true);
                return 0;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new UninstallForm(installDir))
            {
                Application.Run(form);
                return form.Succeeded ? 0 : 1;
            }
        }

#if !UNINSTALLER_ONLY
        private static int RunInstallFlow(InstallOptions options)
        {
            if (options.Silent)
            {
                try
                {
                    PerformPayloadInstallation(options, null);
                    return 0;
                }
                catch
                {
                    return 1;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new SetupWizardForm(options))
            {
                Application.Run(form);
                return form.Succeeded ? 0 : 1;
            }
        }

        internal static void PerformPayloadInstallation(InstallOptions options, Action<int, string> progressCallback)
        {
            string installDir = Path.GetFullPath(options.TargetDirectory);
            Directory.CreateDirectory(installDir);

            string rootWithSep = installDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            var installedRelativeFiles = new List<string>();
            long totalBytes = 0;

            using (Stream resourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(AppMetadata.PayloadResourceName))
            {
                if (resourceStream == null)
                {
                    throw new InvalidOperationException("Вбудований архів додатка не знайдено у файлі інсталятора.");
                }

                using (var archive = new ZipArchive(resourceStream, ZipArchiveMode.Read))
                {
                    int totalEntries = archive.Entries.Count;
                    int processed = 0;

                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        processed++;
                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            continue;
                        }

                        string destPath = Path.GetFullPath(Path.Combine(installDir, entry.FullName));
                        if (!destPath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        string destFolder = Path.GetDirectoryName(destPath);
                        if (!string.IsNullOrEmpty(destFolder))
                        {
                            Directory.CreateDirectory(destFolder);
                        }

                        using (Stream src = entry.Open())
                        using (FileStream dst = File.Create(destPath))
                        {
                            src.CopyTo(dst);
                        }

                        totalBytes += entry.Length;
                        installedRelativeFiles.Add(entry.FullName);

                        if (progressCallback != null && (processed % 8 == 0 || processed == totalEntries))
                        {
                            int percent = Math.Min(90, (int)Math.Round(processed * 90.0 / Math.Max(1, totalEntries)));
                            progressCallback(percent, string.Format("Розпакування файлів: {0}/{1} ({2})", processed, totalEntries, entry.Name));
                        }
                    }
                }
            }

            if (progressCallback != null)
            {
                progressCallback(94, "Створення ярликів запуску...");
            }

            List<string> shortcuts = InstallerServices.CreateStandardShortcuts(
                installDir,
                options.CreateDesktopShortcut,
                options.CreateStartMenuShortcuts);

            if (progressCallback != null)
            {
                progressCallback(97, "Реєстрація додатка в системі Windows...");
            }

            InstallerServices.WriteManifest(installDir, installedRelativeFiles, shortcuts);
            InstallerServices.RegisterUninstallEntry(installDir, totalBytes);

            if (progressCallback != null)
            {
                progressCallback(100, "Встановлення успішно завершено.");
            }
        }
#endif

        internal static Button CreateStyledButton(string text, Color backColor, int width, int height)
        {
            var btn = new Button();
            btn.Text = text;
            btn.Width = width;
            btn.Height = height;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = ThemeColors.BorderSubtle;
            btn.FlatAppearance.BorderSize = 1;
            btn.BackColor = backColor;
            btn.ForeColor = ThemeColors.TextPrimary;
            btn.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        internal static Icon TryGetExecutableIcon()
        {
            try
            {
                return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                return null;
            }
        }
    }

#if !UNINSTALLER_ONLY
    internal sealed class SetupWizardForm : Form
    {
        private readonly InstallOptions _options;
        private readonly Panel _headerPanel;
        private readonly Panel _configPanel;
        private readonly Panel _progressPanel;
        private readonly Panel _donePanel;
        private readonly TextBox _pathBox;
        private readonly CheckBox _desktopCheck;
        private readonly CheckBox _startMenuCheck;
        private readonly CheckBox _launchAfterCheck;
        private readonly ProgressBar _progressBar;
        private readonly Label _progressStatusLabel;
        private readonly Label _doneSummaryLabel;
        private readonly Button _installButton;
        private readonly Button _cancelButton;
        private readonly Button _finishButton;

        public bool Succeeded { get; private set; }

        public SetupWizardForm(InstallOptions options)
        {
            _options = options;

            Text = string.Format("Встановлення {0} v{1}", AppMetadata.AppDisplayName, AppMetadata.AppVersion);
            ClientSize = new Size(600, 420);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = ThemeColors.BgPrimary;
            ForeColor = ThemeColors.TextPrimary;
            Font = new Font("Segoe UI", 9.5F);
            Icon = SetupProgram.TryGetExecutableIcon();

            _headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 84,
                BackColor = ThemeColors.BgSurface,
                Padding = new Padding(18, 14, 18, 10)
            };

            var iconBox = new PictureBox
            {
                Location = new Point(18, 16),
                Size = new Size(48, 48),
                SizeMode = PictureBoxSizeMode.StretchImage
            };
            if (Icon != null)
            {
                iconBox.Image = Icon.ToBitmap();
            }

            var titleLabel = new Label
            {
                Text = string.Format("{0} · Майстер встановлення", AppMetadata.AppDisplayName),
                Location = new Point(78, 15),
                AutoSize = true,
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                ForeColor = ThemeColors.AccentGold
            };

            var subtitleLabel = new Label
            {
                Text = string.Format("{0} (v{1}, win-x64, Release)", AppMetadata.AppSubtitle, AppMetadata.AppVersion),
                Location = new Point(79, 44),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = ThemeColors.TextSecondary
            };

            _headerPanel.Controls.Add(iconBox);
            _headerPanel.Controls.Add(titleLabel);
            _headerPanel.Controls.Add(subtitleLabel);

            _configPanel = new Panel
            {
                Location = new Point(20, 102),
                Size = new Size(560, 246),
                BackColor = ThemeColors.BgCard,
                BorderStyle = BorderStyle.FixedSingle
            };

            var infoLabel = new Label
            {
                Text = "До складу інсталяції входять:\n" +
                       "  • GenshinGui.exe — графічний інтерфейс WPF (каталог, бій, сейви, журнал)\n" +
                       "  • App.exe та App.dll — консольний клієнт (CLI), бізнес-логіка та збереження\n" +
                       "  • Вбудоване середовище .NET 10 (окреме встановлення не потрібне)",
                Location = new Point(16, 14),
                Size = new Size(526, 78),
                ForeColor = ThemeColors.TextPrimary
            };

            var pathLabel = new Label
            {
                Text = "Папка встановлення:",
                Location = new Point(16, 100),
                AutoSize = true,
                ForeColor = ThemeColors.AccentGold,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };

            _pathBox = new TextBox
            {
                Text = _options.TargetDirectory,
                Location = new Point(16, 124),
                Size = new Size(430, 26),
                BackColor = ThemeColors.BgPrimary,
                ForeColor = ThemeColors.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle
            };

            Button browseButton = SetupProgram.CreateStyledButton("Огляд...", ThemeColors.BgSurface, 90, 26);
            browseButton.Location = new Point(454, 123);
            browseButton.Click += OnBrowseClicked;

            _desktopCheck = new CheckBox
            {
                Text = "Створити ярлик на Робочому столі",
                Checked = _options.CreateDesktopShortcut,
                Location = new Point(16, 168),
                AutoSize = true,
                ForeColor = ThemeColors.TextPrimary
            };

            _startMenuCheck = new CheckBox
            {
                Text = "Створити ярлики у меню «Пуск» (GUI, CLI та видалення)",
                Checked = _options.CreateStartMenuShortcuts,
                Location = new Point(16, 198),
                AutoSize = true,
                ForeColor = ThemeColors.TextPrimary
            };

            _configPanel.Controls.Add(infoLabel);
            _configPanel.Controls.Add(pathLabel);
            _configPanel.Controls.Add(_pathBox);
            _configPanel.Controls.Add(browseButton);
            _configPanel.Controls.Add(_desktopCheck);
            _configPanel.Controls.Add(_startMenuCheck);

            _progressPanel = new Panel
            {
                Location = new Point(20, 102),
                Size = new Size(560, 246),
                BackColor = ThemeColors.BgCard,
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };

            var progressTitle = new Label
            {
                Text = "Виконується встановлення файлів додатка...",
                Location = new Point(18, 36),
                AutoSize = true,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ThemeColors.AccentGold
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(18, 84),
                Size = new Size(522, 24),
                Minimum = 0,
                Maximum = 100
            };

            _progressStatusLabel = new Label
            {
                Text = "Підготовка до розпакування...",
                Location = new Point(18, 122),
                Size = new Size(522, 46),
                ForeColor = ThemeColors.TextSecondary
            };

            _progressPanel.Controls.Add(progressTitle);
            _progressPanel.Controls.Add(_progressBar);
            _progressPanel.Controls.Add(_progressStatusLabel);

            _donePanel = new Panel
            {
                Location = new Point(20, 102),
                Size = new Size(560, 246),
                BackColor = ThemeColors.BgCard,
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };

            var doneTitle = new Label
            {
                Text = "Встановлення успішно завершено!",
                Location = new Point(18, 22),
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = ThemeColors.AccentGold
            };

            _doneSummaryLabel = new Label
            {
                Location = new Point(18, 58),
                Size = new Size(524, 114),
                ForeColor = ThemeColors.TextPrimary
            };

            _launchAfterCheck = new CheckBox
            {
                Text = "Запустити Genshin RPG зараз",
                Checked = true,
                Location = new Point(18, 188),
                AutoSize = true,
                ForeColor = ThemeColors.TextPrimary
            };

            _donePanel.Controls.Add(doneTitle);
            _donePanel.Controls.Add(_doneSummaryLabel);
            _donePanel.Controls.Add(_launchAfterCheck);

            _installButton = SetupProgram.CreateStyledButton("Встановити", ThemeColors.AccentBlue, 130, 34);
            _installButton.Location = new Point(332, 366);
            _installButton.Click += OnInstallClicked;

            _cancelButton = SetupProgram.CreateStyledButton("Скасувати", ThemeColors.BgSurface, 110, 34);
            _cancelButton.Location = new Point(470, 366);
            _cancelButton.Click += delegate { Close(); };

            _finishButton = SetupProgram.CreateStyledButton("Готово", ThemeColors.AccentBlue, 130, 34);
            _finishButton.Location = new Point(450, 366);
            _finishButton.Visible = false;
            _finishButton.Click += OnFinishClicked;

            Controls.Add(_headerPanel);
            Controls.Add(_configPanel);
            Controls.Add(_progressPanel);
            Controls.Add(_donePanel);
            Controls.Add(_installButton);
            Controls.Add(_cancelButton);
            Controls.Add(_finishButton);
        }

        private void OnBrowseClicked(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Оберіть папку для встановлення Genshin RPG";
                dlg.SelectedPath = Directory.Exists(_pathBox.Text)
                    ? _pathBox.Text
                    : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(dlg.SelectedPath))
                {
                    string selected = dlg.SelectedPath.TrimEnd(Path.DirectorySeparatorChar);
                    if (!selected.EndsWith(AppMetadata.AppId, StringComparison.OrdinalIgnoreCase) &&
                        Directory.Exists(selected) &&
                        Directory.GetFileSystemEntries(selected).Length > 0)
                    {
                        selected = Path.Combine(selected, AppMetadata.AppId);
                    }
                    _pathBox.Text = selected;
                }
            }
        }

        private void OnInstallClicked(object sender, EventArgs e)
        {
            string targetDir = (_pathBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(targetDir))
            {
                MessageBox.Show(this, "Вкажіть коректний шлях до папки встановлення.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _options.TargetDirectory = Path.GetFullPath(targetDir);
            _options.CreateDesktopShortcut = _desktopCheck.Checked;
            _options.CreateStartMenuShortcuts = _startMenuCheck.Checked;

            _configPanel.Visible = false;
            _progressPanel.Visible = true;
            _installButton.Enabled = false;
            _cancelButton.Enabled = false;

            var worker = new Thread(RunInstallBackground);
            worker.IsBackground = true;
            worker.Start();
        }

        private void RunInstallBackground()
        {
            try
            {
                SetupProgram.PerformPayloadInstallation(_options, UpdateProgress);
                BeginInvoke((MethodInvoker)delegate
                {
                    Succeeded = true;
                    _progressPanel.Visible = false;
                    _donePanel.Visible = true;
                    _installButton.Visible = false;
                    _cancelButton.Visible = false;
                    _finishButton.Visible = true;
                    _doneSummaryLabel.Text = string.Format(
                        "Програму встановлено в папку:\n{0}\n\n" +
                        "  • Графічний додаток: {1}\n" +
                        "  • Консольний режим (CLI): {2}\n" +
                        "  • Дані та сейви: %LocalAppData%\\GenshinApp",
                        _options.TargetDirectory,
                        AppMetadata.GuiExeName,
                        AppMetadata.CliExeName);
                });
            }
            catch (Exception ex)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    MessageBox.Show(
                        this,
                        "Помилка під час встановлення:\n" + ex.Message,
                        Text,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    _progressPanel.Visible = false;
                    _configPanel.Visible = true;
                    _installButton.Enabled = true;
                    _cancelButton.Enabled = true;
                });
            }
        }

        private void UpdateProgress(int percent, string status)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }
            BeginInvoke((MethodInvoker)delegate
            {
                _progressBar.Value = Math.Max(0, Math.Min(100, percent));
                _progressStatusLabel.Text = status;
            });
        }

        private void OnFinishClicked(object sender, EventArgs e)
        {
            if (_launchAfterCheck.Checked)
            {
                string guiExe = Path.Combine(_options.TargetDirectory, AppMetadata.GuiExeName);
                if (File.Exists(guiExe))
                {
                    var psi = new ProcessStartInfo(guiExe);
                    psi.WorkingDirectory = _options.TargetDirectory;
                    Process.Start(psi);
                }
            }
            Close();
        }
    }
#endif

    internal sealed class UninstallForm : Form
    {
        private readonly string _installDir;
        private readonly CheckBox _removeUserDataCheck;

        public bool Succeeded { get; private set; }

        public UninstallForm(string installDir)
        {
            _installDir = installDir;

            Text = string.Format("Видалення {0}", AppMetadata.AppDisplayName);
            ClientSize = new Size(520, 245);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = ThemeColors.BgPrimary;
            ForeColor = ThemeColors.TextPrimary;
            Font = new Font("Segoe UI", 9.5F);
            Icon = SetupProgram.TryGetExecutableIcon();

            var card = new Panel
            {
                Location = new Point(16, 16),
                Size = new Size(488, 160),
                BackColor = ThemeColors.BgCard,
                BorderStyle = BorderStyle.FixedSingle
            };

            var title = new Label
            {
                Text = string.Format("Видалити {0}?", AppMetadata.AppDisplayName),
                Location = new Point(16, 14),
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = ThemeColors.AccentGold
            };

            var info = new Label
            {
                Text = string.Format("Буде видалено файли програми з папки:\n{0}\nта ярлики запуску.", _installDir),
                Location = new Point(16, 48),
                Size = new Size(456, 56),
                ForeColor = ThemeColors.TextPrimary
            };

            _removeUserDataCheck = new CheckBox
            {
                Text = "Також видалити збережені ігри та кеш (%LocalAppData%\\GenshinApp)",
                Checked = false,
                Location = new Point(16, 118),
                AutoSize = true,
                ForeColor = ThemeColors.TextSecondary
            };

            card.Controls.Add(title);
            card.Controls.Add(info);
            card.Controls.Add(_removeUserDataCheck);

            Button uninstallBtn = SetupProgram.CreateStyledButton("Видалити", ThemeColors.AccentDanger, 120, 32);
            uninstallBtn.Location = new Point(256, 192);
            uninstallBtn.Click += OnUninstallClicked;

            Button cancelBtn = SetupProgram.CreateStyledButton("Скасувати", ThemeColors.BgSurface, 120, 32);
            cancelBtn.Location = new Point(384, 192);
            cancelBtn.Click += delegate { Close(); };

            Controls.Add(card);
            Controls.Add(uninstallBtn);
            Controls.Add(cancelBtn);
        }

        private void OnUninstallClicked(object sender, EventArgs e)
        {
            InstallerServices.PerformUninstall(_installDir, _removeUserDataCheck.Checked, true);
            Succeeded = true;
            MessageBox.Show(
                this,
                string.Format("{0} успішно видалено з комп'ютера.", AppMetadata.AppDisplayName),
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            Close();
        }
    }
}
