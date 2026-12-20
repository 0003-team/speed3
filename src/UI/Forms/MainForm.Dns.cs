using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Threading;
using System.Windows.Forms;

namespace SpeedThree
{
    public partial class MainForm
    {
        private List<DnsPreset> dnsPresets = null;
        private bool isDnsBenchmarking = false;

        private void BuildDnsView()
        {
            dnsPresets = DnsManager.GetDefaultPresets();

            dnsView = new DoubleBufferedPanel();
            dnsView.Dock = DockStyle.Fill;
            dnsView.Padding = new Padding(0, 4, 0, 0);

            DoubleBufferedTableLayout dnsLayout = new DoubleBufferedTableLayout();
            dnsLayout.Dock = DockStyle.Fill;
            dnsLayout.ColumnCount = 1;
            dnsLayout.RowCount = 3;
            dnsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            dnsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128f)); // Top status & actions card
            dnsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // Middle presets grid
            dnsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92f));  // Bottom custom 2-box DNS card
            dnsView.Controls.Add(dnsLayout);

            // ==========================================
            // ROW 0: TOP STATUS & ADAPTER CARD
            // ==========================================
            cardDnsTop = new BentoCard();
            cardDnsTop.Dock = DockStyle.Fill;
            cardDnsTop.Margin = new Padding(4);
            cardDnsTop.Padding = new Padding(16, 10, 16, 10);
            cardDnsTop.CornerRadius = 10;
            dnsLayout.Controls.Add(cardDnsTop, 0, 0);

            // Header row inside Top Card
            Panel pnlDnsHeader = new Panel();
            pnlDnsHeader.Dock = DockStyle.Top;
            pnlDnsHeader.Height = 30;
            cardDnsTop.Controls.Add(pnlDnsHeader);

            lblDnsTitle = new Label();
            lblDnsTitle.UseMnemonic = false;
            lblDnsTitle.Text = "مدیریت دی‌ان‌اس";
            lblDnsTitle.Font = I18n.UIFont(10f, FontStyle.Bold);
            lblDnsTitle.Dock = DockStyle.Left;
            lblDnsTitle.AutoSize = true;
            pnlDnsHeader.Controls.Add(lblDnsTitle);

            FlowLayoutPanel pnlDnsAdminRight = new FlowLayoutPanel();
            pnlDnsAdminRight.Dock = DockStyle.Right;
            pnlDnsAdminRight.AutoSize = true;
            pnlDnsAdminRight.FlowDirection = FlowDirection.LeftToRight;
            pnlDnsAdminRight.WrapContents = false;
            pnlDnsHeader.Controls.Add(pnlDnsAdminRight);

            lblDnsCurrentBadge = new Label();
            lblDnsCurrentBadge.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            lblDnsCurrentBadge.AutoSize = true;
            lblDnsCurrentBadge.Margin = new Padding(0, 4, 8, 0);
            pnlDnsAdminRight.Controls.Add(lblDnsCurrentBadge);

            btnDnsElevate = CreatePillButton(" اجرای ادمین", Color.FromArgb(245, 158, 11), Color.White);
            btnDnsElevate.UseCompatibleTextRendering = true;
            btnDnsElevate.Image = UiDraw.CreateShieldIcon(Color.White);
            btnDnsElevate.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnDnsElevate.ImageAlign = ContentAlignment.MiddleCenter;
            btnDnsElevate.Height = 26;
            btnDnsElevate.AutoSize = true;
            btnDnsElevate.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnDnsElevate.Padding = new Padding(10, 3, 10, 3);
            btnDnsElevate.Visible = !IsAdmin();
            btnDnsElevate.Click += delegate { ElevateToAdmin(); };
            pnlDnsAdminRight.Controls.Add(btnDnsElevate);

            // Hint row at bottom of Top Card
            lblDnsDohHint = new Label();
            lblDnsDohHint.Dock = DockStyle.Bottom;
            lblDnsDohHint.Height = 20;
            lblDnsDohHint.Font = new Font("Segoe UI", 7.8f);
            lblDnsDohHint.AutoEllipsis = true;
            lblDnsDohHint.Text = "نکته: در صورت فعال بودن Secure DNS (DoH) در مرورگر Chrome یا Edge، مرورگر تنظیمات DNS ویندوز را نادیده می‌گیرد.";
            cardDnsTop.Controls.Add(lblDnsDohHint);

            // Middle controls bar inside Top Card
            FlowLayoutPanel flowDnsControls = new FlowLayoutPanel();
            flowDnsControls.Dock = DockStyle.Fill;
            flowDnsControls.FlowDirection = FlowDirection.LeftToRight;
            flowDnsControls.WrapContents = false;
            flowDnsControls.Padding = new Padding(0, 8, 0, 0);
            cardDnsTop.Controls.Add(flowDnsControls);
            flowDnsControls.BringToFront();

            lblDnsAdapterLabel = new Label();
            lblDnsAdapterLabel.Text = "کارت شبکه:";
            lblDnsAdapterLabel.Font = I18n.UIFont(9f, FontStyle.Bold);
            lblDnsAdapterLabel.AutoSize = true;
            lblDnsAdapterLabel.Margin = new Padding(0, 7, 6, 0);
            flowDnsControls.Controls.Add(lblDnsAdapterLabel);

            cmbDnsAdapters = new ComboBox();
            cmbDnsAdapters.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDnsAdapters.Font = new Font("Segoe UI", 9f);
            cmbDnsAdapters.Width = 210;
            cmbDnsAdapters.DropDownWidth = 290;
            cmbDnsAdapters.FlatStyle = FlatStyle.Flat;
            cmbDnsAdapters.Margin = new Padding(0, 2, 8, 0);
            cmbDnsAdapters.SelectedIndexChanged += delegate { UpdateSelectedAdapterDnsBadge(); };
            flowDnsControls.Controls.Add(cmbDnsAdapters);

            btnDnsResetDhcp = new Button();
            btnDnsResetDhcp.Text = "↻ بازگشت به خودکار (DHCP)";
            btnDnsResetDhcp.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            btnDnsResetDhcp.FlatStyle = FlatStyle.Flat;
            btnDnsResetDhcp.FlatAppearance.BorderSize = 0;
            btnDnsResetDhcp.Height = 30;
            btnDnsResetDhcp.AutoSize = true;
            btnDnsResetDhcp.Padding = new Padding(10, 0, 10, 0);
            btnDnsResetDhcp.Margin = new Padding(0, 1, 8, 0);
            btnDnsResetDhcp.Cursor = Cursors.Hand;
            btnDnsResetDhcp.Click += delegate { OnResetDnsDhcpClick(); };
            flowDnsControls.Controls.Add(btnDnsResetDhcp);

            btnDnsFlush = new Button();
            btnDnsFlush.Text = "پاکسازی کش DNS";
            btnDnsFlush.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            btnDnsFlush.FlatStyle = FlatStyle.Flat;
            btnDnsFlush.FlatAppearance.BorderSize = 0;
            btnDnsFlush.Height = 30;
            btnDnsFlush.AutoSize = true;
            btnDnsFlush.Padding = new Padding(10, 0, 10, 0);
            btnDnsFlush.Margin = new Padding(0, 1, 8, 0);
            btnDnsFlush.Cursor = Cursors.Hand;
            btnDnsFlush.Click += delegate { OnFlushDnsClick(); };
            flowDnsControls.Controls.Add(btnDnsFlush);

            btnDnsBenchmark = CreatePillButton("⚡ تست سرعت همه DNSها", Color.FromArgb(37, 99, 235), Color.White);
            btnDnsBenchmark.Height = 30;
            btnDnsBenchmark.AutoSize = true;
            btnDnsBenchmark.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnDnsBenchmark.Padding = new Padding(10, 4, 10, 4);
            btnDnsBenchmark.Margin = new Padding(0, 1, 0, 0);
            btnDnsBenchmark.Click += delegate { RunDnsBenchmarkAsync(); };
            flowDnsControls.Controls.Add(btnDnsBenchmark);

            // ==========================================
            // ROW 1: DEFAULT PRESETS LIST & LOOKUP BAR
            // ==========================================
            cardDnsList = new BentoCard();
            cardDnsList.Dock = DockStyle.Fill;
            cardDnsList.Margin = new Padding(4);
            cardDnsList.Padding = new Padding(16, 10, 16, 10);
            cardDnsList.CornerRadius = 10;
            dnsLayout.Controls.Add(cardDnsList, 0, 1);

            Panel pnlDnsListTop = new Panel();
            pnlDnsListTop.Dock = DockStyle.Top;
            pnlDnsListTop.Height = 34;
            cardDnsList.Controls.Add(pnlDnsListTop);

            lblDnsListTitle = new Label();
            lblDnsListTitle.Text = "لیست دی‌ان‌اس‌های آماده (جهانی و ضدتحریم)";
            lblDnsListTitle.Font = I18n.UIFont(9.5f, FontStyle.Bold);
            lblDnsListTitle.Dock = DockStyle.Left;
            lblDnsListTitle.AutoSize = true;
            pnlDnsListTop.Controls.Add(lblDnsListTitle);

            FlowLayoutPanel flowLookup = new FlowLayoutPanel();
            flowLookup.Dock = DockStyle.Right;
            flowLookup.AutoSize = true;
            flowLookup.FlowDirection = FlowDirection.LeftToRight;
            flowLookup.WrapContents = false;
            pnlDnsListTop.Controls.Add(flowLookup);

            lblDnsLookupPrompt = new Label();
            lblDnsLookupPrompt.Text = "تست دامنه:";
            lblDnsLookupPrompt.Font = new Font("Segoe UI", 8.5f);
            lblDnsLookupPrompt.AutoSize = true;
            lblDnsLookupPrompt.Margin = new Padding(0, 6, 6, 0);
            flowLookup.Controls.Add(lblDnsLookupPrompt);

            txtDnsLookupDomain = new TextBox();
            txtDnsLookupDomain.Text = "google.com";
            txtDnsLookupDomain.Width = 130;
            txtDnsLookupDomain.BorderStyle = BorderStyle.FixedSingle;
            txtDnsLookupDomain.Margin = new Padding(0, 3, 6, 0);
            flowLookup.Controls.Add(txtDnsLookupDomain);

            btnDnsLookup = new Button();
            btnDnsLookup.Text = "بررسی";
            btnDnsLookup.Font = I18n.UIFont(8.25f, FontStyle.Bold);
            btnDnsLookup.FlatStyle = FlatStyle.Flat;
            btnDnsLookup.FlatAppearance.BorderSize = 0;
            btnDnsLookup.Height = 26;
            btnDnsLookup.AutoSize = true;
            btnDnsLookup.Padding = new Padding(8, 0, 8, 0);
            btnDnsLookup.Margin = new Padding(0, 2, 8, 0);
            btnDnsLookup.Cursor = Cursors.Hand;
            btnDnsLookup.Click += delegate { RunQuickDnsLookupAsync(); };
            flowLookup.Controls.Add(btnDnsLookup);

            lblDnsLookupResult = new Label();
            lblDnsLookupResult.Text = "";
            lblDnsLookupResult.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            lblDnsLookupResult.AutoSize = true;
            lblDnsLookupResult.Margin = new Padding(0, 6, 0, 0);
            flowLookup.Controls.Add(lblDnsLookupResult);

            gridDns = new DoubleBufferedDataGridView();
            gridDns.Dock = DockStyle.Fill;
            gridDns.AllowUserToAddRows = false;
            gridDns.AllowUserToDeleteRows = false;
            gridDns.ReadOnly = true;
            gridDns.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridDns.MultiSelect = false;
            gridDns.RowHeadersVisible = false;
            gridDns.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridDns.BorderStyle = BorderStyle.None;
            gridDns.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            gridDns.EnableHeadersVisualStyles = false;
            gridDns.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            gridDns.ColumnHeadersHeight = 34;
            gridDns.ColumnHeadersDefaultCellStyle.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            gridDns.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
            gridDns.RowTemplate.Height = 32;

            gridDns.Columns.Add("DnsNameCol", "Service Name");
            gridDns.Columns.Add("DnsCatCol", "Category");
            gridDns.Columns.Add("DnsPrimaryCol", "Primary DNS");
            gridDns.Columns.Add("DnsSecondaryCol", "Secondary DNS");
            gridDns.Columns.Add("DnsPingCol", "Response Time");

            DataGridViewButtonColumn colApply = new DataGridViewButtonColumn();
            colApply.Name = "DnsActionCol";
            colApply.HeaderText = "Action";
            colApply.UseColumnTextForButtonValue = false;
            colApply.FlatStyle = FlatStyle.Flat;
            gridDns.Columns.Add(colApply);

            gridDns.Columns["DnsNameCol"].FillWeight = 28;
            gridDns.Columns["DnsNameCol"].DefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            gridDns.Columns["DnsCatCol"].FillWeight = 18;
            gridDns.Columns["DnsPrimaryCol"].FillWeight = 15;
            gridDns.Columns["DnsSecondaryCol"].FillWeight = 15;
            gridDns.Columns["DnsPingCol"].FillWeight = 12;
            gridDns.Columns["DnsPingCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridDns.Columns["DnsActionCol"].FillWeight = 12;

            gridDns.CellContentClick += new DataGridViewCellEventHandler(OnDnsGridCellClick);

            cardDnsList.Controls.Add(gridDns);
            gridDns.BringToFront();

            // ==========================================
            // ROW 2: CUSTOM DNS CARD (2 INPUT BOXES + RUN BUTTON)
            // ==========================================
            cardDnsCustom = new BentoCard();
            cardDnsCustom.Dock = DockStyle.Fill;
            cardDnsCustom.Margin = new Padding(4);
            cardDnsCustom.Padding = new Padding(16, 10, 16, 10);
            cardDnsCustom.CornerRadius = 10;
            dnsLayout.Controls.Add(cardDnsCustom, 0, 2);

            lblDnsCustomTitle = new Label();
            lblDnsCustomTitle.Text = "دی‌ان‌اس سفارشی";
            lblDnsCustomTitle.Font = I18n.UIFont(9.5f, FontStyle.Bold);
            lblDnsCustomTitle.Dock = DockStyle.Top;
            lblDnsCustomTitle.Height = 24;
            cardDnsCustom.Controls.Add(lblDnsCustomTitle);

            FlowLayoutPanel flowCustomDns = new FlowLayoutPanel();
            flowCustomDns.Dock = DockStyle.Fill;
            flowCustomDns.FlowDirection = FlowDirection.LeftToRight;
            flowCustomDns.WrapContents = false;
            flowCustomDns.Padding = new Padding(0, 6, 0, 0);
            cardDnsCustom.Controls.Add(flowCustomDns);
            flowCustomDns.BringToFront();

            string savedP1, savedP2;
            DnsManager.LoadCustomDns(out savedP1, out savedP2);

            lblCustomDns1 = new Label();
            lblCustomDns1.Text = "DNS اول:";
            lblCustomDns1.Font = I18n.UIFont(9f, FontStyle.Bold);
            lblCustomDns1.AutoSize = true;
            lblCustomDns1.Margin = new Padding(0, 6, 6, 0);
            flowCustomDns.Controls.Add(lblCustomDns1);

            txtCustomDns1 = new TextBox();
            txtCustomDns1.Text = savedP1;
            txtCustomDns1.Font = new Font("Segoe UI", 9.5f);
            txtCustomDns1.Width = 155;
            txtCustomDns1.BorderStyle = BorderStyle.FixedSingle;
            txtCustomDns1.Margin = new Padding(0, 2, 16, 0);
            flowCustomDns.Controls.Add(txtCustomDns1);

            lblCustomDns2 = new Label();
            lblCustomDns2.Text = "DNS دوم (اختیاری):";
            lblCustomDns2.Font = I18n.UIFont(9f, FontStyle.Bold);
            lblCustomDns2.AutoSize = true;
            lblCustomDns2.Margin = new Padding(0, 6, 6, 0);
            flowCustomDns.Controls.Add(lblCustomDns2);

            txtCustomDns2 = new TextBox();
            txtCustomDns2.Text = savedP2;
            txtCustomDns2.Font = new Font("Segoe UI", 9.5f);
            txtCustomDns2.Width = 155;
            txtCustomDns2.BorderStyle = BorderStyle.FixedSingle;
            txtCustomDns2.Margin = new Padding(0, 2, 16, 0);
            flowCustomDns.Controls.Add(txtCustomDns2);

            btnApplyCustomDns = CreatePillButton("▶ اجرا و اعمال DNS سفارشی", Color.FromArgb(16, 185, 129), Color.White);
            btnApplyCustomDns.Height = 30;
            btnApplyCustomDns.AutoSize = true;
            btnApplyCustomDns.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnApplyCustomDns.Padding = new Padding(14, 4, 14, 4);
            btnApplyCustomDns.Margin = new Padding(0, 0, 0, 0);
            btnApplyCustomDns.Click += delegate { OnApplyCustomDnsClick(); };
            flowCustomDns.Controls.Add(btnApplyCustomDns);
        }

        private void RefreshDnsView()
        {
            if (dnsView == null || cmbDnsAdapters == null) return;

            if (btnDnsElevate != null) btnDnsElevate.Visible = !IsAdmin();

            // Refresh Adapter List
            string prevId = null;
            NetworkAdapterInfo prevInfo = cmbDnsAdapters.SelectedItem as NetworkAdapterInfo;
            if (prevInfo != null) prevId = prevInfo.Id;

            List<NetworkAdapterInfo> adapters = DnsManager.GetNetworkAdapters();
            cmbDnsAdapters.BeginUpdate();
            cmbDnsAdapters.Items.Clear();
            int selIndex = -1;
            for (int i = 0; i < adapters.Count; i++)
            {
                cmbDnsAdapters.Items.Add(adapters[i]);
                if (prevId != null && adapters[i].Id == prevId) selIndex = i;
            }
            if (selIndex >= 0) cmbDnsAdapters.SelectedIndex = selIndex;
            else if (cmbDnsAdapters.Items.Count > 0) cmbDnsAdapters.SelectedIndex = 0;
            cmbDnsAdapters.EndUpdate();

            UpdateSelectedAdapterDnsBadge();
            PopulateDnsPresetsGrid();
        }

        private void UpdateSelectedAdapterDnsBadge()
        {
            if (lblDnsCurrentBadge == null || cmbDnsAdapters == null) return;

            NetworkAdapterInfo sel = cmbDnsAdapters.SelectedItem as NetworkAdapterInfo;
            if (sel == null)
            {
                lblDnsCurrentBadge.Text = I18n.T("کارت شبکه‌ای یافت نشد", "No network adapter found");
                lblDnsCurrentBadge.ForeColor = currentTheme != null ? currentTheme.MutedText : Color.Gray;
                return;
            }

            string dnsStr = sel.CurrentDns.Count > 0 ? string.Join(" | ", sel.CurrentDns.ToArray()) : "Auto";
            string modeStr = sel.IsDhcpDns ? I18n.T("خودکار (DHCP)", "Auto (DHCP)") : I18n.T("دستی (Static)", "Static");
            bool v6LeakRisk = !sel.IsDhcpDns && sel.IsDhcpDnsV6 && sel.CurrentDnsV6.Count > 0;
            string v6Tag = v6LeakRisk ? I18n.T(" ⚠ نشت IPv6", " ⚠ IPv6 Leak") : "";
            lblDnsCurrentBadge.Text = string.Format(I18n.T("DNS فعلی [{0}]: \u200E{1}\u200E{2}", "Active DNS [{0}]: {1}{2}"), modeStr, dnsStr, v6Tag);
            lblDnsCurrentBadge.ForeColor = v6LeakRisk
                ? Color.FromArgb(245, 158, 11)
                : (sel.IsDhcpDns
                    ? (currentTheme != null ? currentTheme.MutedText : Color.Gray)
                    : Color.FromArgb(16, 185, 129));
        }

        private void PopulateDnsPresetsGrid()
        {
            if (gridDns == null || dnsPresets == null) return;

            NetworkAdapterInfo sel = cmbDnsAdapters != null ? cmbDnsAdapters.SelectedItem as NetworkAdapterInfo : null;
            string activePrimary = (sel != null && sel.CurrentDns.Count > 0) ? sel.CurrentDns[0] : "";

            gridDns.SuspendLayout();
            gridDns.Rows.Clear();

            for (int i = 0; i < dnsPresets.Count; i++)
            {
                DnsPreset p = dnsPresets[i];
                string pingText = "—";
                if (p.IsDhcp) pingText = "System";
                else if (p.LastLatencyMs >= 0) pingText = p.LastLatencyMs + " ms";
                else if (p.LastLatencyMs == -2) pingText = I18n.T("تایم‌اوت", "Timeout");

                bool isActive = (p.IsDhcp && sel != null && sel.IsDhcpDns) ||
                                (!p.IsDhcp && sel != null && !sel.IsDhcpDns && string.Equals(activePrimary, p.Primary, StringComparison.OrdinalIgnoreCase));

                string actionText = isActive
                    ? I18n.T("✓ فعال", "✓ Active")
                    : I18n.T("▶ اعمال", "▶ Apply");

                int rIdx = gridDns.Rows.Add(
                    I18n.T(p.NameFa, p.NameEn),
                    I18n.T(p.CategoryFa, p.CategoryEn),
                    p.Primary,
                    p.Secondary,
                    pingText,
                    actionText
                );
                gridDns.Rows[rIdx].Tag = p;

                if (p.LastLatencyMs >= 0)
                {
                    Color c = p.LastLatencyMs < 80 ? Color.FromArgb(16, 185, 129) :
                              (p.LastLatencyMs < 180 ? Color.FromArgb(245, 158, 11) : Color.FromArgb(239, 68, 68));
                    gridDns.Rows[rIdx].Cells["DnsPingCol"].Style.ForeColor = c;
                    gridDns.Rows[rIdx].Cells["DnsPingCol"].Style.Font = I18n.UIFont(8.5f, FontStyle.Bold);
                }
                else if (p.LastLatencyMs == -2)
                {
                    gridDns.Rows[rIdx].Cells["DnsPingCol"].Style.ForeColor = Color.FromArgb(239, 68, 68);
                }

                DataGridViewButtonCell btnCell = gridDns.Rows[rIdx].Cells["DnsActionCol"] as DataGridViewButtonCell;
                if (btnCell != null)
                {
                    btnCell.Style.BackColor = isActive ? Color.FromArgb(16, 185, 129) : Color.FromArgb(37, 99, 235);
                    btnCell.Style.ForeColor = Color.White;
                    btnCell.Style.SelectionBackColor = isActive ? Color.FromArgb(5, 150, 105) : Color.FromArgb(29, 78, 216);
                    btnCell.Style.SelectionForeColor = Color.White;
                }
            }

            gridDns.ResumeLayout();
        }

        private bool EnsureAdminForDns()
        {
            if (IsAdmin()) return true;

            DialogResult dr = MessageBox.Show(
                I18n.T("تغییر تنظیمات DNS کارت شبکه نیازمند دسترسی ادمین (Administrator) است.\n\nآیا مایلید برنامه اکنون با دسترسی ادمین مجدداً راه‌اندازی شود؟",
                       "Modifying network adapter DNS requires Administrator privileges.\n\nWould you like to restart speedthree as Administrator now?"),
                I18n.T("نیازمند دسترسی ادمین", "Administrator Privileges Required"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (dr == DialogResult.Yes)
            {
                ElevateToAdmin();
            }
            return false;
        }

        private string GetSelectedAdapterName()
        {
            NetworkAdapterInfo sel = cmbDnsAdapters != null ? cmbDnsAdapters.SelectedItem as NetworkAdapterInfo : null;
            return sel != null ? sel.Name : null;
        }

        private void OnDnsGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (gridDns.Columns[e.ColumnIndex].Name == "DnsActionCol")
            {
                DnsPreset p = gridDns.Rows[e.RowIndex].Tag as DnsPreset;
                if (p == null) return;

                if (!EnsureAdminForDns()) return;

                string adapter = GetSelectedAdapterName();
                string err;
                bool ok = p.IsDhcp
                    ? DnsManager.SetDnsDhcp(adapter, out err)
                    : DnsManager.SetDnsStatic(adapter, p.Primary, p.Secondary, p.PrimaryV6, p.SecondaryV6, out err);

                if (ok)
                {
                    RefreshDnsView();
                    MessageBox.Show(
                        string.Format(I18n.T("دی‌ان‌اس «{0}» با موفقیت روی کارت شبکه «{1}» اعمال شد و کش DNS پاکسازی گردید.",
                                             "DNS '{0}' applied successfully on adapter '{1}' and DNS cache flushed."),
                                      I18n.T(p.NameFa, p.NameEn), adapter),
                        I18n.T("تغییر DNS انجام شد", "DNS Updated"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(err, I18n.T("خطای DNS", "DNS Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OnApplyCustomDnsClick()
        {
            if (!EnsureAdminForDns()) return;

            string p1 = txtCustomDns1 != null ? txtCustomDns1.Text.Trim() : "";
            string p2 = txtCustomDns2 != null ? txtCustomDns2.Text.Trim() : "";
            string adapter = GetSelectedAdapterName();

            string err;
            if (DnsManager.SetDnsStatic(adapter, p1, p2, out err))
            {
                DnsManager.SaveCustomDns(p1, p2);
                RefreshDnsView();
                MessageBox.Show(
                    string.Format(I18n.T("دی‌ان‌اس سفارشی با موفقیت روی «{0}» اعمال شد:\nPrimary: {1}{2}",
                                         "Custom DNS applied successfully on '{0}':\nPrimary: {1}{2}"),
                                  adapter, p1, string.IsNullOrEmpty(p2) ? "" : "\nSecondary: " + p2),
                    I18n.T("DNS سفارشی اعمال شد", "Custom DNS Applied"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(err, I18n.T("خطای اعتبارسنجی یا اعمال DNS", "DNS Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnResetDnsDhcpClick()
        {
            if (!EnsureAdminForDns()) return;
            string adapter = GetSelectedAdapterName();
            string err;
            if (DnsManager.SetDnsDhcp(adapter, out err))
            {
                RefreshDnsView();
                MessageBox.Show(
                    string.Format(I18n.T("تنظیمات DNS کارت شبکه «{0}» به حالت خودکار (DHCP) بازگشت.", "DNS reset to Automatic (DHCP) on '{0}'."), adapter),
                    I18n.T("بازگشت به خودکار", "Reset to DHCP"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(err, I18n.T("خطای DNS", "DNS Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnFlushDnsClick()
        {
            bool ok = DnsManager.FlushDnsCache();
            MessageBox.Show(
                ok ? I18n.T("کش DNS سیستم‌عامل با موفقیت پاکسازی شد.", "Windows DNS resolver cache flushed successfully.")
                   : I18n.T("پاکسازی کش با خطا مواجه شد.", "Failed to flush DNS cache."),
                I18n.T("پاکسازی کش DNS", "Flush DNS Cache"),
                MessageBoxButtons.OK,
                ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void RunDnsBenchmarkAsync()
        {
            if (isDnsBenchmarking) return;
            isDnsBenchmarking = true;
            if (btnDnsBenchmark != null)
            {
                btnDnsBenchmark.Enabled = false;
                btnDnsBenchmark.Text = I18n.T("در حال تست...", "Testing...");
            }

            string domain = (txtDnsLookupDomain != null && !string.IsNullOrEmpty(txtDnsLookupDomain.Text.Trim()))
                ? txtDnsLookupDomain.Text.Trim()
                : "google.com";

            List<DnsPreset> targets = new List<DnsPreset>();
            for (int i = 0; i < dnsPresets.Count; i++)
            {
                if (!dnsPresets[i].IsDhcp) targets.Add(dnsPresets[i]);
            }

            ThreadPool.QueueUserWorkItem(delegate {
                try
                {
                    if (targets.Count > 0)
                    {
                        int remaining = targets.Count;
                        using (ManualResetEvent done = new ManualResetEvent(false))
                        {
                            for (int i = 0; i < targets.Count; i++)
                            {
                                DnsPreset preset = targets[i];
                                ThreadPool.QueueUserWorkItem(delegate {
                                    try
                                    {
                                        preset.LastLatencyMs = DnsManager.MeasureDnsQueryLatencyMs(preset.Primary, domain);
                                    }
                                    catch
                                    {
                                        preset.LastLatencyMs = -2;
                                    }
                                    finally
                                    {
                                        if (Interlocked.Decrement(ref remaining) == 0)
                                        {
                                            done.Set();
                                        }
                                    }
                                });
                            }
                            done.WaitOne(5000);
                        }
                    }
                }
                catch { }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new Action(delegate {
                            isDnsBenchmarking = false;
                            if (btnDnsBenchmark != null)
                            {
                                btnDnsBenchmark.Enabled = true;
                                btnDnsBenchmark.Text = I18n.T("⚡ تست سرعت همه DNSها", "⚡ Benchmark All DNS");
                            }
                            PopulateDnsPresetsGrid();
                        }));
                    }
                }
                catch { isDnsBenchmarking = false; }
            });
        }

        private void RunQuickDnsLookupAsync()
        {
            string domain = txtDnsLookupDomain != null ? txtDnsLookupDomain.Text.Trim() : "google.com";
            if (string.IsNullOrEmpty(domain)) return;

            if (lblDnsLookupResult != null)
            {
                lblDnsLookupResult.Text = I18n.T("در حال استعلام...", "Resolving...");
                lblDnsLookupResult.ForeColor = currentTheme != null ? currentTheme.MutedText : Color.Gray;
            }

            NetworkAdapterInfo sel = cmbDnsAdapters != null ? cmbDnsAdapters.SelectedItem as NetworkAdapterInfo : null;
            string dnsIp = (sel != null && sel.CurrentDns.Count > 0) ? sel.CurrentDns[0] : "";

            ThreadPool.QueueUserWorkItem(delegate {
                string outText = "";
                Color outCol = Color.FromArgb(239, 68, 68);

                try
                {
                    List<string> ips;
                    int ms;
                    if (!string.IsNullOrEmpty(dnsIp) && DnsManager.IsValidIPv4(dnsIp))
                    {
                        if (DnsManager.QueryUdpDnsA(dnsIp, domain, 2000, out ips, out ms) && ips.Count > 0)
                        {
                            outText = string.Format("→ {0} ({1} ms)", ips[0], ms);
                            outCol = Color.FromArgb(16, 185, 129);
                        }
                        else
                        {
                            outText = I18n.T("عدم پاسخ از DNS فعال", "No A-record from active DNS");
                        }
                    }
                    else
                    {
                        Stopwatch sw = Stopwatch.StartNew();
                        IPAddress[] hostIps = Dns.GetHostAddresses(domain);
                        sw.Stop();
                        if (hostIps != null && hostIps.Length > 0)
                        {
                            outText = string.Format("→ {0} ({1} ms)", hostIps[0].ToString(), Math.Max(1, sw.ElapsedMilliseconds));
                            outCol = Color.FromArgb(16, 185, 129);
                        }
                        else
                        {
                            outText = I18n.T("پاسخی دریافت نشد", "No response");
                        }
                    }
                }
                catch
                {
                    outText = I18n.T("خطا / نامعتبر", "Failed / Unreachable");
                }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new Action(delegate {
                            if (lblDnsLookupResult != null)
                            {
                                lblDnsLookupResult.Text = outText;
                                lblDnsLookupResult.ForeColor = outCol;
                            }
                        }));
                    }
                }
                catch { }
            });
        }
    }
}
