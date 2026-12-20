using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace SpeedThree
{
    // ==========================================
    // Single Application History Dialog
    // ==========================================
    public class SingleAppHistoryDialog : Form
    {
        private ComboBox cmbApps;
        private Label lblDlVal, lblUlVal, lblTotalVal, lblPeriodVal;
        private DoubleBufferedDataGridView gridDaily;
        private Button btnExportAppCsv, btnClose;
        private ThemePalette currentTheme;

        public SingleAppHistoryDialog(string initialAppName, ThemePalette theme)
        {
            currentTheme = theme;
            InitializeComponent(initialAppName);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (currentTheme != null)
            {
                NativeMethods.ApplyDarkTitleBar(this.Handle, currentTheme.IsDark);
            }
        }

        private void InitializeComponent(string initialAppName)
        {
            Text = I18n.T("تحلیل جامع مصرف برنامه", "Application Usage History");
            Size = new Size(840, 580);
            MinimumSize = new Size(720, 480);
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
            mainLayout.Padding = new Padding(12);
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));
            Controls.Add(mainLayout);

            // Row 0: Selector Card
            BentoCard cardSelect = new BentoCard();
            cardSelect.Dock = DockStyle.Fill;
            cardSelect.Margin = new Padding(2);
            cardSelect.Padding = new Padding(12, 10, 12, 10);
            cardSelect.CornerRadius = 8;
            cardSelect.ApplyTheme(currentTheme);
            mainLayout.Controls.Add(cardSelect, 0, 0);

            FlowLayoutPanel flowSelect = new FlowLayoutPanel();
            flowSelect.Dock = DockStyle.Fill;
            flowSelect.FlowDirection = FlowDirection.LeftToRight;
            flowSelect.AutoSize = true;
            cardSelect.Controls.Add(flowSelect);

            Label lblSelect = new Label();
            lblSelect.UseCompatibleTextRendering = true;
            lblSelect.Text = I18n.T("انتخاب نرم‌افزار جهت مشاهده تاریخچه:", "Select Application to view history:");
            lblSelect.Font = I18n.UIFont(9f, FontStyle.Bold);
            lblSelect.ForeColor = currentTheme.PrimaryText;
            lblSelect.AutoSize = true;
            lblSelect.Margin = new Padding(0, 6, 10, 0);
            flowSelect.Controls.Add(lblSelect);

            cmbApps = new ComboBox();
            cmbApps.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbApps.Font = new Font("Segoe UI", 9.5f);
            cmbApps.Width = 320;
            cmbApps.BackColor = currentTheme.InputBg;
            cmbApps.ForeColor = currentTheme.PrimaryText;
            cmbApps.FlatStyle = FlatStyle.Flat;
            flowSelect.Controls.Add(cmbApps);

            // Row 1: 4 Mini Stats Cards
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

            statsTable.Controls.Add(CreateMiniStatCard(I18n.T("کل دانلود", "TOTAL DOWNLOAD"), out lblDlVal, currentTheme.AccentBlue), 0, 0);
            statsTable.Controls.Add(CreateMiniStatCard(I18n.T("کل آپلود", "TOTAL UPLOAD"), out lblUlVal, currentTheme.AccentPurple), 1, 0);
            statsTable.Controls.Add(CreateMiniStatCard(I18n.T("مجموع کل", "COMBINED TOTAL"), out lblTotalVal, currentTheme.AccentGreen), 2, 0);
            statsTable.Controls.Add(CreateMiniStatCard(I18n.T("روزهای فعالیت", "ACTIVE DAYS"), out lblPeriodVal, currentTheme.PrimaryText), 3, 0);

            // Row 2: Daily Grid Card
            BentoCard cardGrid = new BentoCard();
            cardGrid.Dock = DockStyle.Fill;
            cardGrid.Margin = new Padding(2);
            cardGrid.Padding = new Padding(12, 10, 12, 10);
            cardGrid.CornerRadius = 8;
            cardGrid.ApplyTheme(currentTheme);
            mainLayout.Controls.Add(cardGrid, 0, 2);

            Label lblDailyTitle = new Label();
            lblDailyTitle.UseCompatibleTextRendering = true;
            lblDailyTitle.Text = I18n.T("ریز مصرف روزانه ثبت‌شده برای این برنامه", "Daily Network History Log for Application");
            lblDailyTitle.Dock = DockStyle.Top;
            lblDailyTitle.Height = 26;
            lblDailyTitle.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            lblDailyTitle.ForeColor = currentTheme.SubtitleText;
            cardGrid.Controls.Add(lblDailyTitle);

            gridDaily = new DoubleBufferedDataGridView();
            gridDaily.Dock = DockStyle.Fill;
            gridDaily.AllowUserToAddRows = false;
            gridDaily.AllowUserToDeleteRows = false;
            gridDaily.ReadOnly = true;
            gridDaily.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridDaily.RowHeadersVisible = false;
            gridDaily.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridDaily.BorderStyle = BorderStyle.None;
            gridDaily.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            gridDaily.EnableHeadersVisualStyles = false;
            gridDaily.BackgroundColor = currentTheme.CardBg;
            gridDaily.GridColor = currentTheme.GridLine;
            gridDaily.DefaultCellStyle.BackColor = currentTheme.CardBg;
            gridDaily.DefaultCellStyle.ForeColor = currentTheme.PrimaryText;
            gridDaily.DefaultCellStyle.SelectionBackColor = currentTheme.ActiveNavBg;
            gridDaily.DefaultCellStyle.SelectionForeColor = currentTheme.ActiveNavText;
            gridDaily.ColumnHeadersDefaultCellStyle.BackColor = currentTheme.CardBg;
            gridDaily.ColumnHeadersDefaultCellStyle.ForeColor = currentTheme.MutedText;
            gridDaily.RowTemplate.Height = 30;

            gridDaily.Columns.Add("DateCol", I18n.T("تاریخ", "Date"));
            gridDaily.Columns.Add("DlCol", I18n.T("دانلود", "Download"));
            gridDaily.Columns.Add("UlCol", I18n.T("آپلود", "Upload"));
            gridDaily.Columns.Add("TotalCol", I18n.T("مجموع ترافیک", "Total Traffic"));
            gridDaily.Columns.Add("ShareCol", I18n.T("سهم از کل", "Share of App"));

            gridDaily.Columns["DateCol"].FillWeight = 22;
            gridDaily.Columns["DlCol"].FillWeight = 20;
            gridDaily.Columns["DlCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridDaily.Columns["UlCol"].FillWeight = 20;
            gridDaily.Columns["UlCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridDaily.Columns["TotalCol"].FillWeight = 22;
            gridDaily.Columns["TotalCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridDaily.Columns["TotalCol"].DefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            gridDaily.Columns["ShareCol"].FillWeight = 16;
            gridDaily.Columns["ShareCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            cardGrid.Controls.Add(gridDaily);
            gridDaily.BringToFront();

            // Row 3: Bottom Action Bar
            Panel pnlBottom = new Panel();
            pnlBottom.Dock = DockStyle.Fill;
            pnlBottom.Padding = new Padding(0, 6, 0, 0);
            mainLayout.Controls.Add(pnlBottom, 0, 3);

            btnExportAppCsv = new Button();
            btnExportAppCsv.Text = I18n.T("📥 خروجی CSV این برنامه", "📥 Export App CSV");
            btnExportAppCsv.Font = new Font("Segoe UI", 8.5f);
            btnExportAppCsv.FlatStyle = FlatStyle.Flat;
            btnExportAppCsv.BackColor = currentTheme.ButtonBg;
            btnExportAppCsv.ForeColor = currentTheme.PrimaryText;
            btnExportAppCsv.FlatAppearance.BorderSize = 0;
            btnExportAppCsv.Height = 32;
            btnExportAppCsv.AutoSize = true;
            btnExportAppCsv.Padding = new Padding(12, 0, 12, 0);
            btnExportAppCsv.Dock = DockStyle.Left;
            btnExportAppCsv.Cursor = Cursors.Hand;
            btnExportAppCsv.Click += delegate {
                ExportCurrentAppToCsv();
            };
            pnlBottom.Controls.Add(btnExportAppCsv);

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

            // Populate combo
            List<AppUsageRecord> apps = UsageHistoryDb.Instance.GetAllApps();
            apps.Sort(delegate(AppUsageRecord a, AppUsageRecord b) {
                return (b.TotalRx + b.TotalTx).CompareTo(a.TotalRx + a.TotalTx);
            });

            int selIndex = 0;
            for (int i = 0; i < apps.Count; i++)
            {
                cmbApps.Items.Add(apps[i].AppName);
                if (!string.IsNullOrEmpty(initialAppName) && string.Equals(apps[i].AppName, initialAppName, StringComparison.OrdinalIgnoreCase))
                {
                    selIndex = i;
                }
            }

            if (cmbApps.Items.Count > 0)
            {
                cmbApps.SelectedIndex = selIndex;
            }

            cmbApps.SelectedIndexChanged += delegate {
                if (cmbApps.SelectedItem != null)
                {
                    LoadAppData(cmbApps.SelectedItem.ToString());
                }
            };

            if (cmbApps.SelectedItem != null)
            {
                LoadAppData(cmbApps.SelectedItem.ToString());
            }
        }

        private BentoCard CreateMiniStatCard(string title, out Label valLabel, Color valColor)
        {
            BentoCard card = new BentoCard();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(2);
            card.Padding = new Padding(10, 8, 10, 8);
            card.CornerRadius = 8;
            card.ApplyTheme(currentTheme);

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            lblTitle.ForeColor = currentTheme.MutedText;
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = 18;
            card.Controls.Add(lblTitle);

            valLabel = new Label();
            valLabel.Text = "—";
            valLabel.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            valLabel.ForeColor = valColor;
            valLabel.Dock = DockStyle.Fill;
            valLabel.TextAlign = ContentAlignment.MiddleLeft;
            card.Controls.Add(valLabel);

            return card;
        }

        private void LoadAppData(string appName)
        {
            AppUsageRecord rec = UsageHistoryDb.Instance.GetApp(appName);
            if (rec != null)
            {
                lblDlVal.Text = FormatUtils.FormatDataSize(rec.TotalRx);
                lblUlVal.Text = FormatUtils.FormatDataSize(rec.TotalTx);
                lblTotalVal.Text = FormatUtils.FormatDataSize(rec.TotalBytes);
            }
            else
            {
                lblDlVal.Text = "0 B";
                lblUlVal.Text = "0 B";
                lblTotalVal.Text = "0 B";
            }

            List<DailyAppUsage> daily = UsageHistoryDb.Instance.GetAppDailyHistory(appName);
            lblPeriodVal.Text = string.Format(I18n.T("{0} روز فعال", "{0} active day(s)"), daily.Count);

            ulong appTotal = rec != null ? rec.TotalBytes : 0;

            gridDaily.SuspendLayout();
            gridDaily.Rows.Clear();

            for (int i = 0; i < daily.Count; i++)
            {
                DailyAppUsage d = daily[i];
                ulong tot = d.TotalBytes;
                double pct = appTotal > 0 ? ((double)tot / (double)appTotal) * 100.0 : 0.0;

                int rIdx = gridDaily.Rows.Add(
                    d.Date,
                    FormatUtils.FormatDataSize(d.Rx),
                    FormatUtils.FormatDataSize(d.Tx),
                    FormatUtils.FormatDataSize(tot),
                    string.Format("{0:0.0}%", pct)
                );

                gridDaily.Rows[rIdx].Cells[1].Style.ForeColor = currentTheme.AccentBlue;
                gridDaily.Rows[rIdx].Cells[2].Style.ForeColor = currentTheme.AccentPurple;
            }

            gridDaily.ResumeLayout();
        }

        private void ExportCurrentAppToCsv()
        {
            if (cmbApps.SelectedItem == null) return;
            string appName = cmbApps.SelectedItem.ToString();

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = I18n.T("خروجی سوابق مصرف روزانه برنامه", "Export Application Daily History");
                sfd.Filter = "CSV File (*.csv)|*.csv";
                sfd.FileName = string.Format(CultureInfo.InvariantCulture, "{0}_Usage_History_{1:yyyy-MM-dd}.csv", appName, DateTime.Now);
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        using (StreamWriter sw = new StreamWriter(sfd.FileName, false, new UTF8Encoding(true)))
                        {
                            sw.WriteLine(string.Format(CultureInfo.InvariantCulture, "USAGE HISTORY REPORT,{0}", FormatUtils.SanitizeCsvCell(appName)));
                            sw.WriteLine(string.Format(CultureInfo.InvariantCulture, "Export Date,{0:yyyy-MM-dd HH:mm:ss}", DateTime.Now));
                            sw.WriteLine();
                            sw.WriteLine("Date,Download Bytes,Download Formatted,Upload Bytes,Upload Formatted,Total Bytes,Total Formatted");

                            List<DailyAppUsage> daily = UsageHistoryDb.Instance.GetAppDailyHistory(appName);
                            for (int i = 0; i < daily.Count; i++)
                            {
                                DailyAppUsage d = daily[i];
                                sw.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},{6}",
                                    d.Date,
                                    d.Rx,
                                    FormatUtils.FormatDataSize(d.Rx),
                                    d.Tx,
                                    FormatUtils.FormatDataSize(d.Tx),
                                    d.TotalBytes,
                                    FormatUtils.FormatDataSize(d.TotalBytes)));
                            }
                        }

                        DialogResult dr = MessageBox.Show(
                            I18n.T("فایل با موفقیت ذخیره شد. آیا مایلید در اکسل باز شود؟", "File saved successfully. Would you like to open it now?"),
                            I18n.T("موفق", "Success"),
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);
                        if (dr == DialogResult.Yes) Process.Start(sfd.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            I18n.T("خطا در ذخیره فایل: ", "Failed to save file: ") + ex.Message,
                            I18n.T("خطا", "Error"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
        }
    }
}
