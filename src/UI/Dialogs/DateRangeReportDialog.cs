using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace SpeedThree
{
    // ==========================================
    // Custom Date Range Network Report Dialog
    // ==========================================
    public class DateRangeReportDialog : Form
    {
        private DateTimePicker dtpFrom;
        private DateTimePicker dtpTo;
        private Button btnApply;
        private Button btnPresetToday;
        private Button btnPreset7d;
        private Button btnPreset30d;
        private Button btnPresetThisMonth;

        private Label lblDlVal, lblUlVal, lblTotalVal, lblAvgVal;
        private Label lblGridTitle;
        private Label lblAppCount;
        private DoubleBufferedDataGridView gridApps;
        private Button btnExportCsv;
        private Button btnClose;

        private ThemePalette currentTheme;
        private List<AppRangeUsage> currentList = new List<AppRangeUsage>();
        private ulong currentRx = 0;
        private ulong currentTx = 0;

        public DateRangeReportDialog(ThemePalette theme)
        {
            currentTheme = theme;
            InitializeComponent();
            ApplyTheme();
            LoadReport();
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
            Text = I18n.T("گزارش مصرف در بازه زمانی دلخواه", "Custom Date Range Network Report");
            Size = new Size(920, 640);
            MinimumSize = new Size(800, 520);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            BackColor = currentTheme.WindowBg;
            ForeColor = currentTheme.PrimaryText;
            Font = new Font("Segoe UI", 9f);
            ShowIcon = false;

            TableLayoutPanel mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 1;
            mainLayout.RowCount = 4;
            mainLayout.Padding = new Padding(14);
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72f));  // Row 0: Date selector & presets
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94f));  // Row 1: 4 Mini stats
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // Row 2: Grid card
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));  // Row 3: Bottom actions
            Controls.Add(mainLayout);

            // ==========================================
            // Row 0: Filter Controls Card
            // ==========================================
            BentoCard cardFilter = new BentoCard();
            cardFilter.Dock = DockStyle.Fill;
            cardFilter.Margin = new Padding(2);
            cardFilter.Padding = new Padding(12, 10, 12, 10);
            cardFilter.CornerRadius = 8;
            cardFilter.ApplyTheme(currentTheme);
            mainLayout.Controls.Add(cardFilter, 0, 0);

            FlowLayoutPanel flowFilter = new FlowLayoutPanel();
            flowFilter.Dock = DockStyle.Fill;
            flowFilter.FlowDirection = FlowDirection.LeftToRight;
            flowFilter.WrapContents = false;
            flowFilter.AutoSize = true;
            cardFilter.Controls.Add(flowFilter);

            Label lblFrom = new Label();
            lblFrom.UseCompatibleTextRendering = true;
            lblFrom.Text = I18n.T("از تاریخ:", "From:");
            lblFrom.Font = I18n.UIFont(9f, FontStyle.Bold);
            lblFrom.AutoSize = true;
            lblFrom.Margin = new Padding(0, 7, 4, 0);
            flowFilter.Controls.Add(lblFrom);

            dtpFrom = new DateTimePicker();
            dtpFrom.Format = DateTimePickerFormat.Short;
            dtpFrom.Width = 115;
            dtpFrom.Value = DateTime.Today.AddDays(-7);
            dtpFrom.Margin = new Padding(0, 3, 12, 0);
            flowFilter.Controls.Add(dtpFrom);

            Label lblTo = new Label();
            lblTo.UseCompatibleTextRendering = true;
            lblTo.Text = I18n.T("تا تاریخ:", "To:");
            lblTo.Font = I18n.UIFont(9f, FontStyle.Bold);
            lblTo.AutoSize = true;
            lblTo.Margin = new Padding(0, 7, 4, 0);
            flowFilter.Controls.Add(lblTo);

            dtpTo = new DateTimePicker();
            dtpTo.Format = DateTimePickerFormat.Short;
            dtpTo.Width = 115;
            dtpTo.Value = DateTime.Today;
            dtpTo.Margin = new Padding(0, 3, 14, 0);
            flowFilter.Controls.Add(dtpTo);

            btnApply = CreateButton(I18n.T("🔍 اعمال فیلتر", "🔍 Apply Range"), currentTheme.AccentBlue, Color.White);
            btnApply.Click += delegate { LoadReport(); };
            flowFilter.Controls.Add(btnApply);

            // Separator
            Panel sep = new Panel();
            sep.Width = 1;
            sep.Height = 26;
            sep.BackColor = currentTheme.CardBorder;
            sep.Margin = new Padding(10, 3, 10, 0);
            flowFilter.Controls.Add(sep);

            // Quick Preset Buttons
            btnPresetToday = CreateButton(I18n.T("امروز", "Today"), currentTheme.ButtonBg, currentTheme.PrimaryText);
            btnPresetToday.Click += delegate { SetPreset(DateTime.Today, DateTime.Today); };
            flowFilter.Controls.Add(btnPresetToday);

            btnPreset7d = CreateButton(I18n.T("۷ روز اخیر", "7 Days"), currentTheme.ButtonBg, currentTheme.PrimaryText);
            btnPreset7d.Click += delegate { SetPreset(DateTime.Today.AddDays(-7), DateTime.Today); };
            flowFilter.Controls.Add(btnPreset7d);

            btnPreset30d = CreateButton(I18n.T("۳۰ روز اخیر", "30 Days"), currentTheme.ButtonBg, currentTheme.PrimaryText);
            btnPreset30d.Click += delegate { SetPreset(DateTime.Today.AddDays(-30), DateTime.Today); };
            flowFilter.Controls.Add(btnPreset30d);

            btnPresetThisMonth = CreateButton(I18n.T("ماه جاری", "This Month"), currentTheme.ButtonBg, currentTheme.PrimaryText);
            btnPresetThisMonth.Click += delegate {
                DateTime startOfMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                SetPreset(startOfMonth, DateTime.Today);
            };
            flowFilter.Controls.Add(btnPresetThisMonth);

            // ==========================================
            // Row 1: 4 Mini Stat Cards
            // ==========================================
            DoubleBufferedTableLayout statsTable = new DoubleBufferedTableLayout();
            statsTable.Dock = DockStyle.Fill;
            statsTable.Margin = new Padding(0);
            statsTable.ColumnCount = 4;
            statsTable.RowCount = 1;
            statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            statsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            mainLayout.Controls.Add(statsTable, 0, 1);

            statsTable.Controls.Add(CreateMiniStatCard(I18n.T("کل دانلود در بازه", "PERIOD DOWNLOAD"), out lblDlVal, currentTheme.AccentBlue), 0, 0);
            statsTable.Controls.Add(CreateMiniStatCard(I18n.T("کل آپلود در بازه", "PERIOD UPLOAD"), out lblUlVal, currentTheme.AccentPurple), 1, 0);
            statsTable.Controls.Add(CreateMiniStatCard(I18n.T("مجموع مصرف بازه", "COMBINED TOTAL"), out lblTotalVal, currentTheme.AccentGreen), 2, 0);
            statsTable.Controls.Add(CreateMiniStatCard(I18n.T("میانگین مصرف روزانه", "DAILY AVERAGE"), out lblAvgVal, currentTheme.PrimaryText), 3, 0);

            // ==========================================
            // Row 2: Applications Table Card
            // ==========================================
            BentoCard cardGrid = new BentoCard();
            cardGrid.Dock = DockStyle.Fill;
            cardGrid.Margin = new Padding(2);
            cardGrid.Padding = new Padding(12, 10, 12, 10);
            cardGrid.CornerRadius = 8;
            cardGrid.ApplyTheme(currentTheme);
            mainLayout.Controls.Add(cardGrid, 0, 2);

            Panel pnlGridHeader = new Panel();
            pnlGridHeader.Dock = DockStyle.Top;
            pnlGridHeader.Height = 28;
            cardGrid.Controls.Add(pnlGridHeader);

            lblGridTitle = new Label();
            lblGridTitle.Text = I18n.T("تفکیک ترافیک برنامه‌ها در بازه انتخابی", "Application Traffic Breakdown for Period");
            lblGridTitle.Dock = DockStyle.Left;
            lblGridTitle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            lblGridTitle.ForeColor = currentTheme.SubtitleText;
            lblGridTitle.AutoSize = true;
            pnlGridHeader.Controls.Add(lblGridTitle);

            lblAppCount = new Label();
            lblAppCount.Dock = DockStyle.Right;
            lblAppCount.Font = new Font("Segoe UI", 8.5f);
            lblAppCount.ForeColor = currentTheme.MutedText;
            lblAppCount.TextAlign = ContentAlignment.MiddleRight;
            lblAppCount.AutoSize = true;
            pnlGridHeader.Controls.Add(lblAppCount);

            gridApps = new DoubleBufferedDataGridView();
            gridApps.Dock = DockStyle.Fill;
            gridApps.AllowUserToAddRows = false;
            gridApps.AllowUserToDeleteRows = false;
            gridApps.ReadOnly = true;
            gridApps.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridApps.RowHeadersVisible = false;
            gridApps.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridApps.BorderStyle = BorderStyle.None;
            gridApps.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            gridApps.EnableHeadersVisualStyles = false;
            gridApps.BackgroundColor = currentTheme.CardBg;
            gridApps.GridColor = currentTheme.GridLine;
            gridApps.DefaultCellStyle.BackColor = currentTheme.CardBg;
            gridApps.DefaultCellStyle.ForeColor = currentTheme.PrimaryText;
            gridApps.DefaultCellStyle.SelectionBackColor = currentTheme.ActiveNavBg;
            gridApps.DefaultCellStyle.SelectionForeColor = currentTheme.ActiveNavText;
            gridApps.ColumnHeadersDefaultCellStyle.BackColor = currentTheme.CardBg;
            gridApps.ColumnHeadersDefaultCellStyle.ForeColor = currentTheme.MutedText;
            gridApps.RowTemplate.Height = 32;

            DataGridViewImageColumn colIcon = new DataGridViewImageColumn();
            colIcon.Name = "IconCol";
            colIcon.HeaderText = "";
            colIcon.Width = 30;
            colIcon.FillWeight = 5;
            colIcon.ImageLayout = DataGridViewImageCellLayout.Zoom;
            colIcon.Resizable = DataGridViewTriState.False;
            gridApps.Columns.Add(colIcon);

            gridApps.Columns.Add("AppCol", I18n.T("نام برنامه", "Application"));
            gridApps.Columns.Add("DlCol", I18n.T("دانلود", "Download"));
            gridApps.Columns.Add("UlCol", I18n.T("آپلود", "Upload"));
            gridApps.Columns.Add("TotalCol", I18n.T("مجموع", "Total"));
            gridApps.Columns.Add("ShareCol", I18n.T("سهم از بازه", "Share"));
            gridApps.Columns.Add("DaysCol", I18n.T("روزهای فعال", "Active Days"));

            gridApps.Columns["AppCol"].FillWeight = 28;
            gridApps.Columns["DlCol"].FillWeight = 16;
            gridApps.Columns["DlCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridApps.Columns["UlCol"].FillWeight = 16;
            gridApps.Columns["UlCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridApps.Columns["TotalCol"].FillWeight = 18;
            gridApps.Columns["TotalCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridApps.Columns["TotalCol"].DefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            gridApps.Columns["ShareCol"].FillWeight = 11;
            gridApps.Columns["ShareCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridApps.Columns["DaysCol"].FillWeight = 11;
            gridApps.Columns["DaysCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            cardGrid.Controls.Add(gridApps);
            gridApps.BringToFront();

            // ==========================================
            // Row 3: Bottom Action Bar
            // ==========================================
            Panel bottomBar = new Panel();
            bottomBar.Dock = DockStyle.Fill;
            bottomBar.Padding = new Padding(0, 6, 0, 0);
            mainLayout.Controls.Add(bottomBar, 0, 3);

            btnExportCsv = CreateButton(I18n.T("📥 خروجی گرفتن اکسل برای این بازه", "📥 Export This Period to Excel (CSV)"), Color.FromArgb(16, 185, 129), Color.White);
            btnExportCsv.Dock = DockStyle.Left;
            btnExportCsv.Width = 240;
            btnExportCsv.Click += delegate { ExportRangeToCsv(); };
            bottomBar.Controls.Add(btnExportCsv);

            btnClose = CreateButton(I18n.T("بستن", "Close"), currentTheme.ButtonBg, currentTheme.PrimaryText);
            btnClose.Dock = DockStyle.Right;
            btnClose.Width = 100;
            btnClose.Click += delegate { Close(); };
            bottomBar.Controls.Add(btnClose);
        }

        private void SetPreset(DateTime from, DateTime to)
        {
            dtpFrom.Value = from;
            dtpTo.Value = to;
            LoadReport();
        }

        private void LoadReport()
        {
            DateTime fDate = dtpFrom.Value.Date;
            DateTime tDate = dtpTo.Value.Date;
            if (fDate > tDate)
            {
                DateTime tmp = fDate;
                fDate = tDate;
                tDate = tmp;
                dtpFrom.Value = fDate;
                dtpTo.Value = tDate;
            }

            UsageHistoryDb.Instance.GetTrafficForCustomRange(fDate, tDate, out currentRx, out currentTx, out currentList);

            ulong combined = currentRx + currentTx;
            lblDlVal.Text = FormatUtils.FormatDataSize(currentRx);
            lblUlVal.Text = FormatUtils.FormatDataSize(currentTx);
            lblTotalVal.Text = FormatUtils.FormatDataSize(combined);

            int days = Math.Max(1, (int)(tDate - fDate).TotalDays + 1);
            ulong dailyAvg = combined / (ulong)days;
            lblAvgVal.Text = FormatUtils.FormatDataSize(dailyAvg) + "/d";

            lblAppCount.Text = string.Format(I18n.T("تعداد برنامه‌ها: {0} مورد  |  طول بازه: {1} روز", "Apps: {0}  |  Period: {1} days"), currentList.Count, days);

            gridApps.SuspendLayout();
            gridApps.Rows.Clear();

            for (int i = 0; i < currentList.Count; i++)
            {
                AppRangeUsage a = currentList[i];
                double pct = combined > 0 ? ((double)a.TotalBytes / (double)combined) * 100.0 : 0.0;
                Image icon = ProcessIconManager.GetIcon(a.AppName);

                gridApps.Rows.Add(
                    icon,
                    a.AppName,
                    FormatUtils.FormatDataSize(a.Rx),
                    FormatUtils.FormatDataSize(a.Tx),
                    FormatUtils.FormatDataSize(a.TotalBytes),
                    string.Format("{0:0.0}%", pct),
                    a.ActiveDays.ToString()
                );
            }

            gridApps.ResumeLayout();
        }

        private void ExportRangeToCsv()
        {
            try
            {
                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Title = I18n.T("ذخیره گزارش ترافیک بازه زمانی", "Save Period Network Report");
                    sfd.Filter = "Excel CSV (*.csv)|*.csv|All Files (*.*)|*.*";
                    sfd.FileName = string.Format(CultureInfo.InvariantCulture, "speedthree_Period_{0:yyyyMMdd}_to_{1:yyyyMMdd}.csv", dtpFrom.Value, dtpTo.Value);
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        UsageHistoryDb.Instance.ExportRangeToExcelCsv(sfd.FileName, dtpFrom.Value.Date, dtpTo.Value.Date, currentRx, currentTx, currentList);
                        DialogResult dr = MessageBox.Show(
                            string.Format(I18n.T("گزارش اکسل با موفقیت ذخیره شد:\n\n{0}\n\nآیا مایلید فایل اکنون باز شود؟", "Period report saved successfully:\n\n{0}\n\nOpen file now?"), sfd.FileName),
                            I18n.T("خروجی اکسل آماده شد", "Export Ready"),
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);
                        if (dr == DialogResult.Yes)
                        {
                            Process.Start(sfd.FileName);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private BentoCard CreateMiniStatCard(string title, out Label valLabel, Color accentColor)
        {
            BentoCard card = new BentoCard();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(2);
            card.Padding = new Padding(12, 10, 12, 8);
            card.CornerRadius = 8;
            card.ApplyTheme(currentTheme);

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = 18;
            lblTitle.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            lblTitle.ForeColor = currentTheme.SubtitleText;
            lblTitle.AutoEllipsis = true;
            card.Controls.Add(lblTitle);

            valLabel = new Label();
            valLabel.Text = "—";
            valLabel.Dock = DockStyle.Fill;
            valLabel.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            valLabel.ForeColor = accentColor;
            valLabel.TextAlign = ContentAlignment.MiddleLeft;
            valLabel.AutoEllipsis = true;
            card.Controls.Add(valLabel);
            valLabel.BringToFront();

            return card;
        }

        private Button CreateButton(string text, Color bg, Color fg)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            btn.BackColor = bg;
            btn.ForeColor = fg;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Height = 30;
            btn.AutoSize = true;
            btn.Padding = new Padding(10, 0, 10, 0);
            btn.Margin = new Padding(0, 2, 6, 0);
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private void ApplyTheme()
        {
            BackColor = currentTheme.WindowBg;
            ForeColor = currentTheme.PrimaryText;
        }
    }
}
