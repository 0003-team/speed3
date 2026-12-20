using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SpeedThree
{
    public partial class MainForm
    {
        private void BuildSettingsView()
        {
            settingsView = new DoubleBufferedPanel();
            settingsView.Dock = DockStyle.Fill;
            settingsView.Padding = new Padding(10, 10, 10, 10);

            pnlSettingsScroll = new DoubleBufferedPanel();
            pnlSettingsScroll.Dock = DockStyle.Fill;
            pnlSettingsScroll.AutoScroll = true;
            pnlSettingsScroll.Padding = new Padding(6, 4, 12, 16);
            settingsView.Controls.Add(pnlSettingsScroll);

            cardSettingsMain = new BentoCard();
            cardSettingsMain.Dock = DockStyle.Top;
            cardSettingsMain.Height = 440;
            cardSettingsMain.CornerRadius = 12;
            cardSettingsMain.Padding = new Padding(22, 16, 22, 16);
            cardSettingsMain.Margin = new Padding(0, 0, 0, 16);
            pnlSettingsScroll.Controls.Add(cardSettingsMain);

            // 0. Header Panel
            Panel pnlHeader = new Panel();
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Height = 54;
            pnlHeader.Padding = new Padding(0, 0, 0, 8);

            lblSettingsHeaderTitle = new Label();
            lblSettingsHeaderTitle.Text = I18n.T("تنظیمات و ترجیحات برنامه", "Settings & Preferences");
            lblSettingsHeaderTitle.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            lblSettingsHeaderTitle.Dock = DockStyle.Top;
            lblSettingsHeaderTitle.Height = 26;
            lblSettingsHeaderTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblSettingsHeaderTitle.AutoEllipsis = true;
            lblSettingsHeaderTitle.UseMnemonic = false;
            settingsHeaders.Add(lblSettingsHeaderTitle);

            lblSettingsHeaderSub = new Label();
            lblSettingsHeaderSub.Text = I18n.T("پیکربندی اجرای سیستمی، تنظیمات زبان و مدیریت داده‌های ثبت‌شده مصرف شبکه", "System startup configuration, language options, and database storage management");
            lblSettingsHeaderSub.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            lblSettingsHeaderSub.Dock = DockStyle.Top;
            lblSettingsHeaderSub.Height = 20;
            lblSettingsHeaderSub.TextAlign = ContentAlignment.MiddleLeft;
            lblSettingsHeaderSub.AutoEllipsis = true;
            lblSettingsHeaderSub.UseMnemonic = false;
            settingsSubtitles.Add(lblSettingsHeaderSub);

            // DockStyle.Top lays out from highest index (back) to index 0 (front)
            pnlHeader.Controls.Add(lblSettingsHeaderSub);
            pnlHeader.Controls.Add(lblSettingsHeaderTitle);

            Panel div0 = CreateSettingDivider();

            // 1. Windows Startup Button
            btnToggleStartup = new Button();
            btnToggleStartup.Size = new Size(150, 38);
            btnToggleStartup.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            btnToggleStartup.FlatStyle = FlatStyle.Flat;
            btnToggleStartup.Cursor = Cursors.Hand;
            btnToggleStartup.UseMnemonic = false;
            btnToggleStartup.Click += delegate {
                bool currentlyOn = IsAutoStartEnabled();
                bool newState = !currentlyOn;
                if (SetAutoStart(newState))
                {
                    UpdateStartupButtonState(newState);
                    if (newState)
                    {
                        MessageBox.Show(
                            I18n.T("نرم‌افزار با موفقیت به استارت‌آپ ویندوز اضافه شد و با روشن شدن سیستم در پس‌زمینه اجرا خواهد شد.", "SpeedThree was successfully registered to Windows startup and will launch in background on boot."),
                            I18n.T("اجرای خودکار فعال شد", "Startup Enabled"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show(
                            I18n.T("اجرای خودکار نرم‌افزار در استارت‌آپ ویندوز غیرفعال شد.", "SpeedThree was removed from Windows startup."),
                            I18n.T("اجرای خودکار غیرفعال شد", "Startup Disabled"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                }
            };
            UpdateStartupButtonState(IsAutoStartEnabled());

            lblRow1Title = new Label();
            lblRow1Title.Text = I18n.T("اجرای خودکار همگام با شروع ویندوز", "Launch on Windows Startup");
            lblRow1Sub = new Label();
            lblRow1Sub.Text = I18n.T("Start with Windows — اجرای برنامه در پس‌زمینه با بالا آمدن ویندوز جهت ثبت مداوم مصرف اینترنت", "Run SpeedThree automatically in background on Windows boot for continuous logging");

            Panel row1 = CreateSettingRow(
                "🚀",
                lblRow1Title,
                lblRow1Sub,
                btnToggleStartup);

            Panel div1 = CreateSettingDivider();

            // 2. Language Switcher (Segmented Button)
            FlowLayoutPanel pnlLangSwitch = new FlowLayoutPanel();
            pnlLangSwitch.Size = new Size(185, 38);
            pnlLangSwitch.Margin = new Padding(0);
            pnlLangSwitch.Padding = new Padding(0);
            pnlLangSwitch.WrapContents = false;

            btnLangFa = new Button();
            btnLangFa.Text = "فارسی";
            btnLangFa.Size = new Size(88, 36);
            btnLangFa.FlatStyle = FlatStyle.Flat;
            btnLangFa.Cursor = Cursors.Hand;
            btnLangFa.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnLangFa.UseMnemonic = false;
            btnLangFa.Click += delegate {
                if (I18n.Current != AppLanguage.Persian)
                {
                    I18n.Current = AppLanguage.Persian;
                    I18n.SavePreference();
                    ApplyLanguageToAll();
                    ApplyThemeToAll(currentTheme);
                }
            };

            btnLangEn = new Button();
            btnLangEn.Text = "English";
            btnLangEn.Size = new Size(88, 36);
            btnLangEn.FlatStyle = FlatStyle.Flat;
            btnLangEn.Cursor = Cursors.Hand;
            btnLangEn.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnLangEn.UseMnemonic = false;
            btnLangEn.Click += delegate {
                if (I18n.Current != AppLanguage.English)
                {
                    I18n.Current = AppLanguage.English;
                    I18n.SavePreference();
                    ApplyLanguageToAll();
                    ApplyThemeToAll(currentTheme);
                }
            };

            pnlLangSwitch.Controls.Add(btnLangFa);
            pnlLangSwitch.Controls.Add(btnLangEn);

            lblRow2Title = new Label();
            lblRow2Title.Text = I18n.T("زبان رابط کاربری", "Interface Language");
            lblRow2Sub = new Label();
            lblRow2Sub.Text = I18n.T("Display Language — تغییر زبان منوها، اعلان‌ها و گزارش‌های خروجی نرم‌افزار", "Switch between Persian and English across all views and dialogs");

            Panel row2 = CreateSettingRow(
                "🌐",
                lblRow2Title,
                lblRow2Sub,
                pnlLangSwitch);

            Panel div2 = CreateSettingDivider();

            // 3. Clear Data Button
            btnClearData = new Button();
            btnClearData.Text = I18n.T("پاکسازی کامل اطلاعات", "Reset All Data");
            btnClearData.Size = new Size(185, 38);
            btnClearData.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            btnClearData.FlatStyle = FlatStyle.Flat;
            btnClearData.FlatAppearance.BorderSize = 0;
            btnClearData.BackColor = Color.FromArgb(220, 38, 38);
            btnClearData.ForeColor = Color.White;
            btnClearData.Cursor = Cursors.Hand;
            btnClearData.UseMnemonic = false;
            btnClearData.Click += delegate {
                // Confirmation 1 of 3
                DialogResult r1 = MessageBox.Show(
                    I18n.T("آیا مطمئن هستید که می‌خواهید تمام تاریخچه ترافیک، لاگ‌های ساعتی و آمار مصرف برنامه‌ها را پاک کنید؟\n\nاین عملیات دائمی است و داده‌ها به هیچ وجه قابل بازیابی نخواهند بود.\n\n(مرحله ۱ از ۳: تایید اولیه)", "Are you sure you want to permanently reset all network traffic history, hourly logs, and app statistics?\n\nThis operation cannot be undone.\n\n(Step 1 of 3: Initial Confirmation)"),
                    I18n.T("هشدار پاکسازی اطلاعات (مرحله ۱ از ۳)", "Reset Data Warning (Step 1 of 3)"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (r1 != DialogResult.Yes) return;

                // Confirmation 2 of 3
                DialogResult r2 = MessageBox.Show(
                    I18n.T("هشدار امنیتی: کلیه گزارش‌های ثبت‌شده روزانه، ترافیک ۳۰ روز اخیر و تفکیک مصرف برنامه‌ها ریست خواهند شد.\n\nآیا واقعاً قصد ادامه عملیات را دارید؟\n\n(مرحله ۲ از ۳: تایید امنیتی)", "Security Warning: All logged daily reports, past 30-day bandwidth records, and application history will be wiped.\n\nDo you really wish to proceed?\n\n(Step 2 of 3: Security Confirmation)"),
                    I18n.T("تایید امنیتی پاکسازی (مرحله ۲ از ۳)", "Security Confirmation (Step 2 of 3)"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (r2 != DialogResult.Yes) return;

                // Confirmation 3 of 3
                DialogResult r3 = MessageBox.Show(
                    I18n.T("تایید نهایی: این آخرین هشدار است. با تایید این مرحله، پایگاه داده فوراً پاک شده و کلیه شمارنده‌ها صفر خواهند شد.\n\nآیا تایید نهایی را صادر می‌کنید؟\n\n(مرحله ۳ از ۳: تایید قطعی)", "Final Warning: This is your last chance. Confirming will immediately wipe the database and zero out all lifetime counters.\n\nDo you confirm final execution?\n\n(Step 3 of 3: Final Confirmation)"),
                    I18n.T("تایید نهایی و بازگشت‌ناپذیر (مرحله ۳ از ۳)", "Final Confirmation (Step 3 of 3)"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Stop,
                    MessageBoxDefaultButton.Button2);
                if (r3 != DialogResult.Yes) return;

                UsageHistoryDb.Instance.ClearAllData();
                RefreshHistoryDashboard();

                MessageBox.Show(
                    I18n.T("تمامی سوابق و تاریخچه مصرف اینترنت با موفقیت پاکسازی و ریست شدند.", "All network usage history and database records were successfully reset."),
                    I18n.T("پاکسازی تکمیل شد", "Database Cleared"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            };

            lblRow3Title = new Label();
            lblRow3Title.Text = I18n.T("پاکسازی کامل تاریخچه و اطلاعات", "Reset All History & Database");
            lblRow3Sub = new Label();
            lblRow3Sub.Text = I18n.T("Reset All History — حذف قطعی کلیه لاگ‌های مصرف ثبت‌شده روی سیستم (نیازمند ۳ مرحله تایید)", "Permanently wipe all offline logs and app statistics (requires 3 confirmations)");

            Panel row3 = CreateSettingRow(
                "🗑",
                lblRow3Title,
                lblRow3Sub,
                btnClearData);

            Panel div3 = CreateSettingDivider();

            // 4. Open Local Data Folder
            btnOpenDataFolder = new Button();
            btnOpenDataFolder.Text = I18n.T("باز کردن پوشه داده‌ها", "Open Data Folder");
            btnOpenDataFolder.Size = new Size(180, 38);
            btnOpenDataFolder.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnOpenDataFolder.FlatStyle = FlatStyle.Flat;
            btnOpenDataFolder.Cursor = Cursors.Hand;
            btnOpenDataFolder.UseMnemonic = false;
            btnOpenDataFolder.Click += delegate {
                try
                {
                    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "speedthree");
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    Process.Start("explorer.exe", dir);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(I18n.T("خطا در باز کردن پوشه داده‌ها: ", "Failed to open data folder: ") + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            lblRow4Title = new Label();
            lblRow4Title.Text = I18n.T("پوشه ذخیره‌سازی داده‌های برنامه", "Application Data Folder");
            lblRow4Sub = new Label();
            lblRow4Sub.Text = I18n.T("Local Storage — دسترسی مستقیم به فایل‌های دیتابیس و لاگ‌های آفلاین در پوشه AppData", "Direct access to offline database files and logs in AppData folder");

            Panel row4 = CreateSettingRow(
                "📁",
                lblRow4Title,
                lblRow4Sub,
                btnOpenDataFolder);

            Panel div4 = CreateSettingDivider();

            // 5. Check for Updates (GitHub Releases)
            btnCheckUpdates = new Button();
            btnCheckUpdates.Text = I18n.T("بررسی بروزرسانی", "Check for Updates");
            btnCheckUpdates.Size = new Size(180, 38);
            btnCheckUpdates.Font = I18n.UIFont(9f, FontStyle.Bold);
            btnCheckUpdates.FlatStyle = FlatStyle.Flat;
            btnCheckUpdates.Cursor = Cursors.Hand;
            btnCheckUpdates.UseMnemonic = false;
            btnCheckUpdates.Click += delegate { RunUpdateCheckAsync(false); };

            lblRow5Title = new Label();
            lblRow5Title.Text = I18n.T("بررسی بروزرسانی از گیتهاب", "Software Updates (GitHub)");
            lblRow5Sub = new Label();
            lblRow5Sub.Text = string.Format(I18n.T("نسخه فعلی: \u200E{0}\u200E — بررسی انتشار نسخه جدید در مخزن رسمی", "Current version: {0} — check GitHub Releases for updates"), GetAppVersionString());

            Panel row5 = CreateSettingRow(
                "↻",
                lblRow5Title,
                lblRow5Sub,
                btnCheckUpdates);

            // Add all controls to cardSettingsMain in reverse visual order because DockStyle.Top lays out back-to-front
            cardSettingsMain.Controls.Add(row5);
            cardSettingsMain.Controls.Add(div4);
            cardSettingsMain.Controls.Add(row4);
            cardSettingsMain.Controls.Add(div3);
            cardSettingsMain.Controls.Add(row3);
            cardSettingsMain.Controls.Add(div2);
            cardSettingsMain.Controls.Add(row2);
            cardSettingsMain.Controls.Add(div1);
            cardSettingsMain.Controls.Add(row1);
            cardSettingsMain.Controls.Add(div0);
            cardSettingsMain.Controls.Add(pnlHeader);
        }

        private void ScheduleStartupUpdateCheck()
        {
            if (_startupUpdateChecked) return;
            _startupUpdateChecked = true;

            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 5000;
            t.Tick += delegate {
                t.Stop();
                t.Dispose();
                RunUpdateCheckAsync(true);
            };
            t.Start();
        }

        private void RunUpdateCheckAsync(bool silent)
        {
            if (_isCheckingUpdates) return;
            _isCheckingUpdates = true;

            if (!silent && btnCheckUpdates != null)
            {
                btnCheckUpdates.Enabled = false;
                btnCheckUpdates.Text = I18n.T("در حال بررسی...", "Checking...");
            }

            string currentVer = GetAppVersionString();
            ThreadPool.QueueUserWorkItem(delegate {
                UpdateInfo result = UpdateChecker.CheckForUpdates(currentVer);
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new Action(delegate {
                            OnUpdateCheckCompleted(result, silent);
                        }));
                    }
                    else
                    {
                        _isCheckingUpdates = false;
                    }
                }
                catch
                {
                    _isCheckingUpdates = false;
                }
            });
        }

        private void OnUpdateCheckCompleted(UpdateInfo info, bool silent)
        {
            _isCheckingUpdates = false;
            if (btnCheckUpdates != null)
            {
                btnCheckUpdates.Enabled = true;
                btnCheckUpdates.Text = I18n.T("بررسی بروزرسانی", "Check for Updates");
            }

            if (info == null || !info.Success)
            {
                if (!silent)
                {
                    MessageBox.Show(
                        I18n.T("بررسی بروزرسانی ناموفق بود. اتصال اینترنت یا دسترسی به گیتهاب را بررسی کنید.",
                               "Failed to check for updates. Please check your internet connection or GitHub access."),
                        I18n.T("بروزرسانی برنامه", "Software Updates"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                return;
            }

            if (info.IsUpdateAvailable)
            {
                string msg = string.Format(
                    I18n.T("نسخه جدیدی از speedthree منتشر شده است!\n\nنسخه فعلی: {0}\nنسخه جدید: {1}\n\nآیا صفحه دانلود در گیتهاب باز شود؟",
                           "A new version of speedthree is available!\n\nCurrent version: {0}\nLatest version: {1}\n\nWould you like to open the GitHub Release page?"),
                    info.CurrentVersion,
                    info.LatestVersion);

                if (silent && !this.Visible && notifyIcon != null)
                {
                    notifyIcon.ShowBalloonTip(
                        6000,
                        "speedthree Update Available",
                        string.Format("Version {0} is available on GitHub.", info.LatestVersion),
                        ToolTipIcon.Info);
                    return;
                }

                DialogResult dr = MessageBox.Show(
                    msg,
                    I18n.T("نسخه جدید در دسترس است", "Update Available"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information);

                if (dr == DialogResult.Yes)
                {
                    OpenBrowserUrl(info.ReleaseUrl);
                }
            }
            else if (!silent)
            {
                MessageBox.Show(
                    string.Format(
                        I18n.T("شما از آخرین نسخه برنامه ({0}) استفاده می‌کنید.",
                               "You are already using the latest version ({0})."),
                        info.CurrentVersion),
                    I18n.T("برنامه بروز است", "Up to Date"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private Panel CreateSettingDivider()
        {
            Panel div = new Panel();
            div.Dock = DockStyle.Top;
            div.Height = 1;
            div.Margin = new Padding(0);
            settingsDividers.Add(div);
            return div;
        }

        private Panel CreateSettingRow(string icon, Label lblTitle, Label lblSub, Control actionControl)
        {
            Panel row = new Panel();
            row.Dock = DockStyle.Top;
            row.Height = 74;
            row.Padding = new Padding(0, 8, 0, 8);

            // Action Control Panel (Right docked)
            Panel pnlAction = new Panel();
            pnlAction.Dock = DockStyle.Right;
            pnlAction.Width = actionControl.Width + 12;
            actionControl.Location = new Point(6, Math.Max(0, (pnlAction.Height - actionControl.Height) / 2));
            pnlAction.Controls.Add(actionControl);
            pnlAction.Resize += delegate {
                actionControl.Location = new Point(6, Math.Max(0, (pnlAction.ClientSize.Height - actionControl.Height) / 2));
            };
            row.Controls.Add(pnlAction);

            // Icon Badge Panel (Left docked inside wrapper)
            Panel pnlIconWrap = new Panel();
            pnlIconWrap.Dock = DockStyle.Left;
            pnlIconWrap.Width = 56;
            pnlIconWrap.Padding = new Padding(0);

            BentoCard pnlIconBadge = new BentoCard();
            pnlIconBadge.Size = new Size(44, 44);
            pnlIconBadge.CornerRadius = 10;
            pnlIconBadge.Padding = new Padding(0);
            pnlIconBadge.Location = new Point(4, Math.Max(0, (pnlIconWrap.Height - 44) / 2));
            pnlIconWrap.Controls.Add(pnlIconBadge);
            pnlIconWrap.Resize += delegate {
                pnlIconBadge.Location = new Point(4, Math.Max(0, (pnlIconWrap.ClientSize.Height - 44) / 2));
            };

            Label lblIcon = new Label();
            lblIcon.Text = icon;
            lblIcon.Font = new Font("Segoe UI Emoji", 15f, FontStyle.Regular);
            lblIcon.Dock = DockStyle.Fill;
            lblIcon.TextAlign = ContentAlignment.MiddleCenter;
            lblIcon.UseMnemonic = false;
            pnlIconBadge.Controls.Add(lblIcon);

            settingsIcons.Add(lblIcon);
            settingsIconBadges.Add(pnlIconBadge);
            row.Controls.Add(pnlIconWrap);

            // Text Panel (Middle Fill)
            Panel pnlTexts = new Panel();
            pnlTexts.Dock = DockStyle.Fill;
            pnlTexts.Padding = new Padding(12, 4, 12, 4);

            lblTitle.Font = new Font("Segoe UI", 10.25f, FontStyle.Bold);
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = 26;
            lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblTitle.AutoEllipsis = true;
            lblTitle.UseMnemonic = false;
            settingsHeaders.Add(lblTitle);

            lblSub.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            lblSub.Dock = DockStyle.Top;
            lblSub.Height = 22;
            lblSub.TextAlign = ContentAlignment.MiddleLeft;
            lblSub.AutoEllipsis = true;
            lblSub.UseMnemonic = false;
            settingsSubtitles.Add(lblSub);

            pnlTexts.Controls.Add(lblSub);
            pnlTexts.Controls.Add(lblTitle);

            row.Controls.Add(pnlTexts);
            pnlTexts.BringToFront();

            return row;
        }

        private bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (rk == null) return false;
                    object val = rk.GetValue("speedthree");
                    return val != null;
                }
            }
            catch { return false; }
        }

        private bool SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (rk == null) return false;
                    if (enable)
                    {
                        rk.SetValue("speedthree", "\"" + Application.ExecutablePath + "\" --minimized");
                    }
                    else
                    {
                        rk.DeleteValue("speedthree", false);
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("خطا در تنظیم رجیستری ویندوز:\n", "Failed to update Windows Registry:\n") + ex.Message, I18n.T("خطای رجیستری", "Registry Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void UpgradeAutoStartArgumentIfNeeded()
        {
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (rk == null) return;
                    object val = rk.GetValue("speedthree");
                    if (val == null) return;

                    string currentCmd = val.ToString().Trim();
                    string exePath = Application.ExecutablePath;
                    string quotedExe = "\"" + exePath + "\"";
                    if (string.Equals(currentCmd, exePath, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(currentCmd, quotedExe, StringComparison.OrdinalIgnoreCase))
                    {
                        rk.SetValue("speedthree", quotedExe + " --minimized");
                    }
                }
            }
            catch { }
        }

        private void UpdateStartupButtonState(bool isEnabled)
        {
            if (btnToggleStartup == null) return;
            if (isEnabled)
            {
                btnToggleStartup.Text = I18n.T("✓ فعال", "✓ Enabled (ON)");
                btnToggleStartup.BackColor = Color.FromArgb(16, 185, 129);
                btnToggleStartup.ForeColor = Color.White;
                btnToggleStartup.FlatAppearance.BorderColor = Color.FromArgb(16, 185, 129);
            }
            else
            {
                btnToggleStartup.Text = I18n.T("○ غیرفعال", "○ Disabled (OFF)");
                btnToggleStartup.BackColor = currentTheme != null ? currentTheme.ButtonBg : Color.FromArgb(240, 240, 240);
                btnToggleStartup.ForeColor = currentTheme != null ? currentTheme.MutedText : Color.Gray;
                btnToggleStartup.FlatAppearance.BorderColor = currentTheme != null ? currentTheme.ButtonBorder : Color.LightGray;
            }
        }
    }
}