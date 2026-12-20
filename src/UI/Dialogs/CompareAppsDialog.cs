using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace SpeedThree
{
    // ==========================================
    // Multi-Application Comparison Dialog
    // ==========================================
    public class CompareAppsDialog : Form
    {
        private TextBox txtSearch;
        private CheckedListBox chkListApps;
        private DoubleBufferedDataGridView gridCompare;
        private Label lblCompareSummary;
        private Button btnClose;
        private ThemePalette currentTheme;
        private List<AppUsageRecord> allApps;
        private HashSet<string> selectedAppNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _suppressItemCheck = false;

        public CompareAppsDialog(ThemePalette theme)
        {
            currentTheme = theme;
            allApps = UsageHistoryDb.Instance.GetAllApps();
            allApps.Sort(delegate(AppUsageRecord a, AppUsageRecord b) {
                return (b.TotalRx + b.TotalTx).CompareTo(a.TotalRx + a.TotalTx);
            });

            // Select top 3 apps by default if available
            for (int i = 0; i < Math.Min(3, allApps.Count); i++)
            {
                selectedAppNames.Add(allApps[i].AppName);
            }

            InitializeComponent();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (currentTheme != null)
            {
                NativeMethods.ApplyDarkTitleBar(this.Handle, currentTheme.IsDark);
            }
        }

        private void InitializeComponent()
        {
            Text = I18n.T("مقایسه هم‌زمان مصرف برنامه‌ها", "Application Traffic Comparison");
            Size = new Size(960, 620);
            MinimumSize = new Size(780, 500);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            BackColor = currentTheme.WindowBg;
            ForeColor = currentTheme.PrimaryText;
            Font = new Font("Segoe UI", 9f);
            ShowIcon = false;

            TableLayoutPanel mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 2;
            mainLayout.RowCount = 2;
            mainLayout.Padding = new Padding(12);
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280f));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));
            Controls.Add(mainLayout);

            // Left Card: App Selection & Filter
            BentoCard cardLeft = new BentoCard();
            cardLeft.Dock = DockStyle.Fill;
            cardLeft.Margin = new Padding(2);
            cardLeft.Padding = new Padding(10);
            cardLeft.CornerRadius = 8;
            cardLeft.ApplyTheme(currentTheme);
            mainLayout.Controls.Add(cardLeft, 0, 0);

            Label lblSelectTitle = new Label();
            lblSelectTitle.UseCompatibleTextRendering = true;
            lblSelectTitle.Text = I18n.T("انتخاب نرم‌افزارها جهت مقایسه:", "Select applications to compare:");
            lblSelectTitle.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            lblSelectTitle.ForeColor = currentTheme.SubtitleText;
            lblSelectTitle.Dock = DockStyle.Top;
            lblSelectTitle.Height = 22;
            cardLeft.Controls.Add(lblSelectTitle);

            txtSearch = new TextBox();
            txtSearch.Dock = DockStyle.Top;
            txtSearch.Font = new Font("Segoe UI", 9f);
            txtSearch.BackColor = currentTheme.InputBg;
            txtSearch.ForeColor = currentTheme.PrimaryText;
            txtSearch.BorderStyle = BorderStyle.FixedSingle;
            txtSearch.TextChanged += delegate { RefreshAppList(); };
            cardLeft.Controls.Add(txtSearch);

            FlowLayoutPanel flowQuick = new FlowLayoutPanel();
            flowQuick.Dock = DockStyle.Top;
            flowQuick.Height = 28;
            flowQuick.FlowDirection = FlowDirection.LeftToRight;
            flowQuick.Padding = new Padding(0, 4, 0, 0);
            cardLeft.Controls.Add(flowQuick);

            LinkLabel lnkAll = new LinkLabel();
            lnkAll.Text = I18n.T("انتخاب همه", "Select All");
            lnkAll.Font = new Font("Segoe UI", 8f);
            lnkAll.LinkColor = currentTheme.AccentBlue;
            lnkAll.AutoSize = true;
            lnkAll.LinkClicked += delegate { SetAllChecked(true); };
            flowQuick.Controls.Add(lnkAll);

            Label lblSep = new Label();
            lblSep.Text = "|";
            lblSep.ForeColor = currentTheme.MutedText;
            lblSep.AutoSize = true;
            flowQuick.Controls.Add(lblSep);

            LinkLabel lnkNone = new LinkLabel();
            lnkNone.Text = I18n.T("لغو همه", "Clear All");
            lnkNone.Font = new Font("Segoe UI", 8f);
            lnkNone.LinkColor = currentTheme.AccentBlue;
            lnkNone.AutoSize = true;
            lnkNone.LinkClicked += delegate { SetAllChecked(false); };
            flowQuick.Controls.Add(lnkNone);

            chkListApps = new CheckedListBox();
            chkListApps.Dock = DockStyle.Fill;
            chkListApps.BorderStyle = BorderStyle.None;
            chkListApps.BackColor = currentTheme.CardBg;
            chkListApps.ForeColor = currentTheme.PrimaryText;
            chkListApps.CheckOnClick = true;
            chkListApps.ItemCheck += delegate(object s, ItemCheckEventArgs e) {
                if (_suppressItemCheck) return;
                if (e.Index >= 0 && e.Index < chkListApps.Items.Count)
                {
                    string name = chkListApps.Items[e.Index].ToString();
                    if (e.NewValue == CheckState.Checked)
                    {
                        selectedAppNames.Add(name);
                    }
                    else
                    {
                        selectedAppNames.Remove(name);
                    }
                }
                UpdateComparisonGrid();
            };
            cardLeft.Controls.Add(chkListApps);
            chkListApps.BringToFront();

            // Right Card: Comparison Results
            BentoCard cardRight = new BentoCard();
            cardRight.Dock = DockStyle.Fill;
            cardRight.Margin = new Padding(2);
            cardRight.Padding = new Padding(12, 10, 12, 10);
            cardRight.CornerRadius = 8;
            cardRight.ApplyTheme(currentTheme);
            mainLayout.Controls.Add(cardRight, 1, 0);

            lblCompareSummary = new Label();
            lblCompareSummary.UseCompatibleTextRendering = true;
            lblCompareSummary.Dock = DockStyle.Top;
            lblCompareSummary.Height = 26;
            lblCompareSummary.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            lblCompareSummary.ForeColor = currentTheme.PrimaryText;
            lblCompareSummary.Text = I18n.T("برنامه‌های مورد نظر را از پنل سمت چپ انتخاب نمایید.", "Select applications from the left panel to compare.");
            cardRight.Controls.Add(lblCompareSummary);

            gridCompare = new DoubleBufferedDataGridView();
            gridCompare.Dock = DockStyle.Fill;
            gridCompare.AllowUserToAddRows = false;
            gridCompare.AllowUserToDeleteRows = false;
            gridCompare.ReadOnly = true;
            gridCompare.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridCompare.RowHeadersVisible = false;
            gridCompare.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridCompare.BorderStyle = BorderStyle.None;
            gridCompare.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            gridCompare.EnableHeadersVisualStyles = false;
            gridCompare.BackgroundColor = currentTheme.CardBg;
            gridCompare.GridColor = currentTheme.GridLine;
            gridCompare.DefaultCellStyle.BackColor = currentTheme.CardBg;
            gridCompare.DefaultCellStyle.ForeColor = currentTheme.PrimaryText;
            gridCompare.DefaultCellStyle.SelectionBackColor = currentTheme.ActiveNavBg;
            gridCompare.DefaultCellStyle.SelectionForeColor = currentTheme.ActiveNavText;
            gridCompare.ColumnHeadersDefaultCellStyle.BackColor = currentTheme.CardBg;
            gridCompare.ColumnHeadersDefaultCellStyle.ForeColor = currentTheme.MutedText;
            gridCompare.RowTemplate.Height = 32;

            DataGridViewImageColumn colIcon = new DataGridViewImageColumn();
            colIcon.Name = "IconCol";
            colIcon.HeaderText = "";
            colIcon.Width = 30;
            colIcon.FillWeight = 6;
            colIcon.ImageLayout = DataGridViewImageCellLayout.Zoom;
            colIcon.Resizable = DataGridViewTriState.False;
            gridCompare.Columns.Add(colIcon);

            gridCompare.Columns.Add("AppCol", I18n.T("برنامه", "Application"));
            gridCompare.Columns.Add("DlCol", I18n.T("دانلود", "Download"));
            gridCompare.Columns.Add("UlCol", I18n.T("آپلود", "Upload"));
            gridCompare.Columns.Add("TotalCol", I18n.T("مجموع کل", "Combined Total"));
            gridCompare.Columns.Add("ShareCol", I18n.T("سهم در گروه", "Group Share"));
            gridCompare.Columns.Add("LastCol", I18n.T("آخرین فعالیت", "Last Activity"));

            gridCompare.Columns["AppCol"].FillWeight = 28;
            gridCompare.Columns["DlCol"].FillWeight = 16;
            gridCompare.Columns["DlCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridCompare.Columns["UlCol"].FillWeight = 16;
            gridCompare.Columns["UlCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridCompare.Columns["TotalCol"].FillWeight = 18;
            gridCompare.Columns["TotalCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridCompare.Columns["TotalCol"].DefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            gridCompare.Columns["ShareCol"].FillWeight = 16;
            gridCompare.Columns["ShareCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridCompare.Columns["LastCol"].FillWeight = 18;

            cardRight.Controls.Add(gridCompare);
            gridCompare.BringToFront();

            // Bottom row: Close Button
            Panel pnlBottom = new Panel();
            pnlBottom.Dock = DockStyle.Fill;
            pnlBottom.Padding = new Padding(0, 6, 0, 0);
            mainLayout.Controls.Add(pnlBottom, 1, 1);

            btnClose = new Button();
            btnClose.Text = I18n.T("بستن", "Close");
            btnClose.Font = new Font("Segoe UI", 8.5f);
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.BackColor = currentTheme.ButtonBg;
            btnClose.ForeColor = currentTheme.PrimaryText;
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Height = 32;
            btnClose.Width = 90;
            btnClose.Dock = DockStyle.Right;
            btnClose.Cursor = Cursors.Hand;
            btnClose.Click += delegate { Close(); };
            pnlBottom.Controls.Add(btnClose);

            RefreshAppList();
            UpdateComparisonGrid();
        }

        private void RefreshAppList()
        {
            _suppressItemCheck = true;
            string filter = (txtSearch.Text ?? "").Trim().ToLowerInvariant();
            chkListApps.Items.Clear();

            for (int i = 0; i < allApps.Count; i++)
            {
                string name = allApps[i].AppName;
                if (string.IsNullOrEmpty(filter) || name.ToLowerInvariant().Contains(filter))
                {
                    int idx = chkListApps.Items.Add(name);
                    if (selectedAppNames.Contains(name))
                    {
                        chkListApps.SetItemChecked(idx, true);
                    }
                }
            }
            _suppressItemCheck = false;
        }

        private void SetAllChecked(bool isChecked)
        {
            _suppressItemCheck = true;
            for (int i = 0; i < chkListApps.Items.Count; i++)
            {
                chkListApps.SetItemChecked(i, isChecked);
                string name = chkListApps.Items[i].ToString();
                if (isChecked) selectedAppNames.Add(name); else selectedAppNames.Remove(name);
            }
            _suppressItemCheck = false;
            UpdateComparisonGrid();
        }

        private void UpdateComparisonGrid()
        {
            List<AppUsageRecord> selectedApps = new List<AppUsageRecord>();
            ulong sumTotal = 0;

            for (int i = 0; i < allApps.Count; i++)
            {
                if (selectedAppNames.Contains(allApps[i].AppName))
                {
                    selectedApps.Add(allApps[i]);
                    sumTotal += allApps[i].TotalBytes;
                }
            }

            lblCompareSummary.Text = string.Format(
                I18n.T("تعداد برنامه‌های انتخاب‌شده: {0} مورد | مجموع ترافیک گروه: {1}", "Selected Apps: {0} | Group Traffic Total: {1}"),
                selectedApps.Count,
                FormatUtils.FormatDataSize(sumTotal));

            gridCompare.SuspendLayout();
            gridCompare.Rows.Clear();

            for (int i = 0; i < selectedApps.Count; i++)
            {
                AppUsageRecord app = selectedApps[i];
                ulong tot = app.TotalBytes;
                double pct = sumTotal > 0 ? ((double)tot / (double)sumTotal) * 100.0 : 0.0;
                Image icon = ProcessIconManager.GetIcon(app.AppName);

                int rIdx = gridCompare.Rows.Add(
                    icon,
                    app.AppName,
                    FormatUtils.FormatDataSize(app.TotalRx),
                    FormatUtils.FormatDataSize(app.TotalTx),
                    FormatUtils.FormatDataSize(tot),
                    string.Format("{0:0.0}%", pct),
                    app.LastSeen.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                );

                gridCompare.Rows[rIdx].Cells[2].Style.ForeColor = currentTheme.AccentBlue;
                gridCompare.Rows[rIdx].Cells[3].Style.ForeColor = currentTheme.AccentPurple;
            }

            gridCompare.ResumeLayout();
        }
    }
}
