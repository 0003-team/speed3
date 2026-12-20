using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace SpeedThree
{
    public partial class MainForm
    {
        private void BuildFirewallView()
        {
            firewallView = new DoubleBufferedPanel();
            firewallView.Dock = DockStyle.Fill;
            firewallView.Padding = new Padding(0, 4, 0, 0);

            DoubleBufferedTableLayout fwLayout = new DoubleBufferedTableLayout();
            fwLayout.Dock = DockStyle.Fill;
            fwLayout.ColumnCount = 1;
            fwLayout.RowCount = 2;
            fwLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            fwLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 118f));
            fwLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            firewallView.Controls.Add(fwLayout);

            // ==========================================
            // TOP CARD: Controls & Quick Block Bar
            // ==========================================
            cardFwTop = new BentoCard();
            cardFwTop.Dock = DockStyle.Fill;
            cardFwTop.Margin = new Padding(4);
            cardFwTop.Padding = new Padding(16, 12, 16, 12);
            cardFwTop.CornerRadius = 10;
            fwLayout.Controls.Add(cardFwTop, 0, 0);

            // Header Line inside Top Card
            Panel pnlFwTopHeader = new Panel();
            pnlFwTopHeader.Dock = DockStyle.Top;
            pnlFwTopHeader.Height = 34;
            cardFwTop.Controls.Add(pnlFwTopHeader);

            lblFwTitle = new Label();
            lblFwTitle.UseMnemonic = false;
            lblFwTitle.Text = "فایروال و مسدودسازی برنامه‌ها";
            lblFwTitle.Font = I18n.UIFont(10f, FontStyle.Bold);
            lblFwTitle.Dock = DockStyle.Left;
            lblFwTitle.AutoSize = true;
            pnlFwTopHeader.Controls.Add(lblFwTitle);

            FlowLayoutPanel pnlFwAdminRight = new FlowLayoutPanel();
            pnlFwAdminRight.Dock = DockStyle.Right;
            pnlFwAdminRight.AutoSize = true;
            pnlFwAdminRight.FlowDirection = FlowDirection.LeftToRight;
            pnlFwAdminRight.WrapContents = false;
            pnlFwTopHeader.Controls.Add(pnlFwAdminRight);

            lblFwStatus = new Label();
            lblFwStatus.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            lblFwStatus.AutoSize = true;
            lblFwStatus.Margin = new Padding(0, 5, 8, 0);
            pnlFwAdminRight.Controls.Add(lblFwStatus);

            btnFwElevate = CreatePillButton(" اجرای ادمین", Color.FromArgb(245, 158, 11), Color.White);
            btnFwElevate.UseCompatibleTextRendering = true;
            btnFwElevate.Image = UiDraw.CreateShieldIcon(Color.White);
            btnFwElevate.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnFwElevate.ImageAlign = ContentAlignment.MiddleCenter;
            btnFwElevate.Height = 28;
            btnFwElevate.AutoSize = true;
            btnFwElevate.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnFwElevate.Padding = new Padding(10, 4, 10, 4);
            btnFwElevate.Visible = !IsAdmin();
            btnFwElevate.Click += delegate { ElevateToAdmin(); };
            pnlFwAdminRight.Controls.Add(btnFwElevate);

            // Actions Line inside Top Card
            FlowLayoutPanel flowFwActions = new FlowLayoutPanel();
            flowFwActions.Dock = DockStyle.Bottom;
            flowFwActions.Height = 44;
            flowFwActions.FlowDirection = FlowDirection.LeftToRight;
            flowFwActions.WrapContents = false;
            flowFwActions.Padding = new Padding(0, 6, 0, 0);
            cardFwTop.Controls.Add(flowFwActions);

            lblFwSelectPrompt = new Label();
            lblFwSelectPrompt.Text = "انتخاب سریع برنامه:";
            lblFwSelectPrompt.Font = I18n.UIFont(9f, FontStyle.Bold);
            lblFwSelectPrompt.AutoSize = true;
            lblFwSelectPrompt.Margin = new Padding(0, 6, 8, 0);
            flowFwActions.Controls.Add(lblFwSelectPrompt);

            cmbFwQuickApp = new ComboBox();
            cmbFwQuickApp.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbFwQuickApp.Font = new Font("Segoe UI", 9.5f);
            cmbFwQuickApp.Width = 220;
            cmbFwQuickApp.DropDownWidth = 280;
            cmbFwQuickApp.FlatStyle = FlatStyle.Flat;
            cmbFwQuickApp.Margin = new Padding(0, 2, 8, 0);
            flowFwActions.Controls.Add(cmbFwQuickApp);

            btnFwBlockSelected = CreatePillButton("× مسدود کردن", Color.FromArgb(239, 68, 68), Color.White);
            btnFwBlockSelected.Height = 30;
            btnFwBlockSelected.AutoSize = true;
            btnFwBlockSelected.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnFwBlockSelected.Padding = new Padding(10, 4, 10, 4);
            btnFwBlockSelected.Margin = new Padding(0, 1, 6, 0);
            btnFwBlockSelected.Click += delegate { OnBlockQuickAppClick(); };
            flowFwActions.Controls.Add(btnFwBlockSelected);

            btnFwBrowseExe = new Button();
            btnFwBrowseExe.Text = "انتخاب فایل دستی (.exe)";
            btnFwBrowseExe.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            btnFwBrowseExe.FlatStyle = FlatStyle.Flat;
            btnFwBrowseExe.FlatAppearance.BorderSize = 0;
            btnFwBrowseExe.Height = 30;
            btnFwBrowseExe.AutoSize = true;
            btnFwBrowseExe.Padding = new Padding(10, 0, 10, 0);
            btnFwBrowseExe.Margin = new Padding(0, 1, 6, 0);
            btnFwBrowseExe.Cursor = Cursors.Hand;
            btnFwBrowseExe.Click += delegate { OnBrowseBlockExeClick(); };
            flowFwActions.Controls.Add(btnFwBrowseExe);

            btnFwUnblockAll = new Button();
            btnFwUnblockAll.Text = "رفع انسداد همه";
            btnFwUnblockAll.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            btnFwUnblockAll.FlatStyle = FlatStyle.Flat;
            btnFwUnblockAll.FlatAppearance.BorderSize = 0;
            btnFwUnblockAll.Height = 30;
            btnFwUnblockAll.AutoSize = true;
            btnFwUnblockAll.Padding = new Padding(10, 0, 10, 0);
            btnFwUnblockAll.Margin = new Padding(0, 1, 0, 0);
            btnFwUnblockAll.Cursor = Cursors.Hand;
            btnFwUnblockAll.Click += delegate { OnUnblockAllClick(); };
            flowFwActions.Controls.Add(btnFwUnblockAll);

            // ==========================================
            // BOTTOM CARD: Blocked Applications Grid
            // ==========================================
            cardFwList = new BentoCard();
            cardFwList.Dock = DockStyle.Fill;
            cardFwList.Margin = new Padding(4);
            cardFwList.Padding = new Padding(16, 12, 16, 12);
            cardFwList.CornerRadius = 10;
            fwLayout.Controls.Add(cardFwList, 0, 1);

            Panel pnlFwListHeader = new Panel();
            pnlFwListHeader.Dock = DockStyle.Top;
            pnlFwListHeader.Height = 30;
            cardFwList.Controls.Add(pnlFwListHeader);

            lblFwListTitle = new Label();
            lblFwListTitle.Text = "لیست برنامه‌های مسدودشده در فایروال";
            lblFwListTitle.Font = I18n.UIFont(9.5f, FontStyle.Bold);
            lblFwListTitle.Dock = DockStyle.Left;
            lblFwListTitle.AutoSize = true;
            pnlFwListHeader.Controls.Add(lblFwListTitle);

            lblFwBlockedCount = new Label();
            lblFwBlockedCount.Text = "0 برنامه مسدود";
            lblFwBlockedCount.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            lblFwBlockedCount.Dock = DockStyle.Right;
            lblFwBlockedCount.TextAlign = ContentAlignment.MiddleRight;
            lblFwBlockedCount.AutoSize = true;
            pnlFwListHeader.Controls.Add(lblFwBlockedCount);

            gridFirewall = new DoubleBufferedDataGridView();
            gridFirewall.Dock = DockStyle.Fill;
            gridFirewall.AllowUserToAddRows = false;
            gridFirewall.AllowUserToDeleteRows = false;
            gridFirewall.ReadOnly = true;
            gridFirewall.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridFirewall.MultiSelect = false;
            gridFirewall.RowHeadersVisible = false;
            gridFirewall.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridFirewall.BorderStyle = BorderStyle.None;
            gridFirewall.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            gridFirewall.EnableHeadersVisualStyles = false;
            gridFirewall.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            gridFirewall.ColumnHeadersHeight = 34;
            gridFirewall.ColumnHeadersDefaultCellStyle.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            gridFirewall.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
            gridFirewall.RowTemplate.Height = 36;

            DataGridViewImageColumn colIcon = new DataGridViewImageColumn();
            colIcon.Name = "FwIconCol";
            colIcon.HeaderText = "";
            colIcon.Width = 32;
            colIcon.FillWeight = 5;
            colIcon.ImageLayout = DataGridViewImageCellLayout.Zoom;
            colIcon.Resizable = DataGridViewTriState.False;
            gridFirewall.Columns.Add(colIcon);

            gridFirewall.Columns.Add("FwAppCol", "Application");
            gridFirewall.Columns.Add("FwPathCol", "Executable Path");
            gridFirewall.Columns.Add("FwDateCol", "Blocked At");
            gridFirewall.Columns.Add("FwStatusCol", "Status");

            DataGridViewButtonColumn colAction = new DataGridViewButtonColumn();
            colAction.Name = "FwActionCol";
            colAction.HeaderText = "Action";
            colAction.UseColumnTextForButtonValue = false;
            colAction.FlatStyle = FlatStyle.Flat;
            gridFirewall.Columns.Add(colAction);

            gridFirewall.Columns["FwAppCol"].FillWeight = 18;
            gridFirewall.Columns["FwAppCol"].DefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            gridFirewall.Columns["FwPathCol"].FillWeight = 40;
            gridFirewall.Columns["FwDateCol"].FillWeight = 14;
            gridFirewall.Columns["FwStatusCol"].FillWeight = 11;
            gridFirewall.Columns["FwStatusCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridFirewall.Columns["FwActionCol"].FillWeight = 12;

            gridFirewall.CellContentClick += new DataGridViewCellEventHandler(OnFirewallGridCellClick);

            cardFwList.Controls.Add(gridFirewall);
            gridFirewall.BringToFront();
        }

        private void RefreshFirewallView()
        {
            if (firewallView == null || gridFirewall == null) return;

            bool admin = IsAdmin();
            if (lblFwStatus != null)
            {
                lblFwStatus.Text = admin
                    ? I18n.T("● دسترسی ادمین فعال — کنترل کامل فایروال ویندوز", "● Admin Active — Full Windows Firewall Control")
                    : I18n.T("● نیاز به دسترسی ادمین برای تغییر قوانین فایروال", "● Admin Privileges Required to Modify Firewall");
                lblFwStatus.ForeColor = admin ? Color.FromArgb(16, 185, 129) : Color.FromArgb(245, 158, 11);
            }
            if (btnFwElevate != null) btnFwElevate.Visible = !admin;

            // Populate quick app combo with running & history apps (excluding protected and already blocked)
            if (cmbFwQuickApp != null)
            {
                string prevSelected = cmbFwQuickApp.SelectedItem != null ? cmbFwQuickApp.SelectedItem.ToString() : null;
                HashSet<string> appNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < currentAppList.Count; i++)
                {
                    NetAppModel m = currentAppList[i];
                    if (!string.IsNullOrEmpty(m.ProcessName) &&
                        !FirewallManager.Instance.IsProtected(m.ProcessName, m.ExePath) &&
                        !FirewallManager.Instance.IsAppBlocked(m.ProcessName, m.ExePath))
                    {
                        appNames.Add(m.ProcessName);
                    }
                }

                List<AppUsageRecord> histApps = UsageHistoryDb.Instance.GetAllApps();
                for (int i = 0; i < histApps.Count; i++)
                {
                    string name = histApps[i].AppName;
                    if (!string.IsNullOrEmpty(name) &&
                        !FirewallManager.Instance.IsProtected(name, null) &&
                        !FirewallManager.Instance.IsAppBlocked(name, null))
                    {
                        appNames.Add(name);
                    }
                }

                List<string> sortedNames = new List<string>(appNames);
                sortedNames.Sort(StringComparer.OrdinalIgnoreCase);

                cmbFwQuickApp.BeginUpdate();
                cmbFwQuickApp.Items.Clear();
                for (int i = 0; i < sortedNames.Count; i++)
                {
                    cmbFwQuickApp.Items.Add(sortedNames[i]);
                }
                if (prevSelected != null && cmbFwQuickApp.Items.Contains(prevSelected))
                {
                    cmbFwQuickApp.SelectedItem = prevSelected;
                }
                else if (cmbFwQuickApp.Items.Count > 0)
                {
                    cmbFwQuickApp.SelectedIndex = 0;
                }
                cmbFwQuickApp.EndUpdate();
            }

            // Populate blocked apps grid
            List<BlockedAppRule> rules = FirewallManager.Instance.GetBlockedRules();
            if (lblFwBlockedCount != null)
            {
                lblFwBlockedCount.Text = string.Format(I18n.T("تعداد مسدودی: {0} برنامه", "Blocked: {0} app(s)"), rules.Count);
            }

            gridFirewall.SuspendLayout();
            gridFirewall.Rows.Clear();

            for (int i = 0; i < rules.Count; i++)
            {
                BlockedAppRule r = rules[i];
                Image icon = ProcessIconManager.GetIcon(r.AppName);
                int rowIdx = gridFirewall.Rows.Add(
                    icon,
                    r.AppName,
                    r.ExePath,
                    r.BlockedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                    I18n.T("● مسدود", "● Blocked"),
                    I18n.T("✓ آزادسازی", "✓ Unblock")
                );

                gridFirewall.Rows[rowIdx].Tag = r.ExePath;
                gridFirewall.Rows[rowIdx].Cells["FwStatusCol"].Style.ForeColor = Color.FromArgb(239, 68, 68);
                gridFirewall.Rows[rowIdx].Cells["FwStatusCol"].Style.Font = I18n.UIFont(8.5f, FontStyle.Bold);

                DataGridViewButtonCell btnCell = gridFirewall.Rows[rowIdx].Cells["FwActionCol"] as DataGridViewButtonCell;
                if (btnCell != null)
                {
                    btnCell.Style.BackColor = Color.FromArgb(16, 185, 129);
                    btnCell.Style.ForeColor = Color.White;
                    btnCell.Style.SelectionBackColor = Color.FromArgb(5, 150, 105);
                    btnCell.Style.SelectionForeColor = Color.White;
                }
            }

            gridFirewall.ResumeLayout();
        }

        private bool EnsureAdminForFirewall()
        {
            if (IsAdmin()) return true;

            DialogResult dr = MessageBox.Show(
                I18n.T("برای تغییر قوانین فایروال ویندوز، برنامه باید با دسترسی ادمین (Administrator) اجرا شود.\n\nآیا مایلید برنامه اکنون با دسترسی ادمین مجدداً راه‌اندازی شود؟",
                       "Modifying Windows Firewall rules requires Administrator privileges.\n\nWould you like to restart speedthree as Administrator now?"),
                I18n.T("نیازمند دسترسی ادمین", "Administrator Privileges Required"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (dr == DialogResult.Yes)
            {
                ElevateToAdmin();
            }
            return false;
        }

        private void OnBlockQuickAppClick()
        {
            if (cmbFwQuickApp == null || cmbFwQuickApp.SelectedItem == null)
            {
                MessageBox.Show(
                    I18n.T("لطفاً ابتدا یک برنامه را از لیست انتخاب کنید یا فایل آن را به صورت دستی برگزینید.", "Please select an application from the dropdown or browse an .exe file."),
                    I18n.T("عدم انتخاب", "No Selection"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (!EnsureAdminForFirewall()) return;

            string appName = cmbFwQuickApp.SelectedItem.ToString();
            string exePath = null;

            for (int i = 0; i < currentAppList.Count; i++)
            {
                if (string.Equals(currentAppList[i].ProcessName, appName, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrEmpty(currentAppList[i].ExePath))
                {
                    exePath = currentAppList[i].ExePath;
                    break;
                }
            }

            if (string.IsNullOrEmpty(exePath))
            {
                exePath = ProcessIconManager.ResolveExePath(0, appName);
            }

            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
            {
                DialogResult dr = MessageBox.Show(
                    string.Format(I18n.T("مسیر فایل اجرایی برای '{0}' به طور خودکار یافت نشد.\nآیا مایلید فایل .exe آن را به صورت دستی انتخاب کنید؟", "Executable path for '{0}' could not be located automatically.\nWould you like to browse for its .exe file manually?"), appName),
                    I18n.T("مسیر فایل یافت نشد", "Executable Not Found"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (dr == DialogResult.Yes)
                {
                    OnBrowseBlockExeClick();
                }
                return;
            }

            ConfirmAndBlockApp(appName, exePath);
        }

        private void OnBrowseBlockExeClick()
        {
            if (!EnsureAdminForFirewall()) return;

            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = I18n.T("انتخاب فایل اجرایی برنامه برای مسدودسازی اینترنت", "Select Application Executable (.exe) to Block");
                ofd.Filter = "Applications (*.exe)|*.exe";
                ofd.Multiselect = false;

                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    string exePath = ofd.FileName;
                    string appName = Path.GetFileNameWithoutExtension(exePath);
                    ConfirmAndBlockApp(appName, exePath);
                }
            }
        }

        private void ConfirmAndBlockApp(string appName, string exePath)
        {
            string lower = (appName ?? "").ToLowerInvariant();
            bool isVpnCore = lower == "xray" || lower == "sing-box" || lower == "v2rayn" || lower == "v2ray";
            string msg = isVpnCore
                ? string.Format(I18n.T("هشدار: برنامه «{0}» هسته اتصال VPN/پراکسی سیستم است.\nمسدود کردن آن ممکن است اینترنت مرورگرها و برنامه‌های متصل به پراکسی را قطع کند.\n\nمسیر فایل:\n{1}\n\nآیا از مسدودسازی آن مطمئن هستید؟",
                                       "Warning: '{0}' is a VPN/Proxy core.\nBlocking it may cut internet for browsers routed through the proxy.\n\nExecutable path:\n{1}\n\nAre you sure you want to block it?"), appName, exePath)
                : string.Format(I18n.T("آیا مطمئن هستید که می‌خواهید دسترسی اینترنت برنامه «{0}» را مسدود کنید؟\n(هم اتصال مستقیم و هم اتصال از طریق پراکسی/VPN قطع می‌شود)\n\nمسیر فایل:\n{1}",
                                       "Are you sure you want to block internet access for '{0}'?\n(Blocks both direct and local proxy/VPN traffic)\n\nExecutable path:\n{1}"), appName, exePath);

            DialogResult confirm = MessageBox.Show(
                msg,
                I18n.T("تایید مسدودسازی فایروال", "Confirm Firewall Block"),
                MessageBoxButtons.YesNo,
                isVpnCore ? MessageBoxIcon.Warning : MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            string err;
            if (FirewallManager.Instance.BlockApp(appName, exePath, out err))
            {
                RefreshFirewallView();
                ScanNetworkProcesses();
            }
            else
            {
                MessageBox.Show(err, I18n.T("خطای فایروال", "Firewall Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnUnblockAllClick()
        {
            if (FirewallManager.Instance.BlockedCount == 0) return;
            if (!EnsureAdminForFirewall()) return;

            DialogResult dr = MessageBox.Show(
                I18n.T("آیا مطمئن هستید که می‌خواهید دسترسی اینترنت تمام برنامه‌های مسدودشده را آزاد کنید؟", "Are you sure you want to unblock all applications in the Firewall?"),
                I18n.T("تایید رفع انسداد همگانی", "Confirm Unblock All"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (dr == DialogResult.Yes)
            {
                string err;
                if (FirewallManager.Instance.UnblockAll(out err))
                {
                    RefreshFirewallView();
                    ScanNetworkProcesses();
                }
                else
                {
                    MessageBox.Show(err, I18n.T("خطای فایروال", "Firewall Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OnFirewallGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (gridFirewall.Columns[e.ColumnIndex].Name == "FwActionCol")
            {
                if (!EnsureAdminForFirewall()) return;

                string exePath = gridFirewall.Rows[e.RowIndex].Tag as string;
                if (!string.IsNullOrEmpty(exePath))
                {
                    string err;
                    if (FirewallManager.Instance.UnblockApp(exePath, out err))
                    {
                        RefreshFirewallView();
                        ScanNetworkProcesses();
                    }
                    else
                    {
                        MessageBox.Show(err, I18n.T("خطای فایروال", "Firewall Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
    }
}
