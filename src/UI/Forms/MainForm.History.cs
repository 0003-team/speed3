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
        private void BuildHistoryView()
        {
            historyView = new DoubleBufferedPanel();
            historyView.Dock = DockStyle.Fill;
            historyView.Padding = new Padding(0, 4, 0, 0);

            DoubleBufferedTableLayout histTable = new DoubleBufferedTableLayout();
            histTable.Dock = DockStyle.Fill;
            histTable.ColumnCount = 1;
            histTable.RowCount = 3;
            histTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            histTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 102f)); // Top row: 2 boxes
            histTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 102f)); // Middle row: 3 boxes
            histTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));   // Actions and Apps Table
            historyView.Controls.Add(histTable);

            // ==========================================
            // ROW 0: 2 BENTO BOXES (LIFETIME DOWNLOAD & LIFETIME UPLOAD)
            // ==========================================
            DoubleBufferedTableLayout topRowTable = new DoubleBufferedTableLayout();
            topRowTable.Dock = DockStyle.Fill;
            topRowTable.Margin = new Padding(0);
            topRowTable.ColumnCount = 2;
            topRowTable.RowCount = 1;
            topRowTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            topRowTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            topRowTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            histTable.Controls.Add(topRowTable, 0, 0);

            BentoCard boxTotalDl = CreateHistoryBox("LIFETIME DOWNLOAD (کل دانلود)", "⬇", out lblHistTotalDlVal, out lblHistTotalDlSub);
            lblHistTotalDlVal.ForeColor = Color.FromArgb(14, 165, 233);
            topRowTable.Controls.Add(boxTotalDl, 0, 0);

            BentoCard boxTotalUl = CreateHistoryBox("LIFETIME UPLOAD (کل آپلود)", "⬆", out lblHistTotalUlVal, out lblHistTotalUlSub);
            lblHistTotalUlVal.ForeColor = Color.FromArgb(168, 85, 247);
            topRowTable.Controls.Add(boxTotalUl, 1, 0);

            // ==========================================
            // ROW 1: 3 BENTO BOXES (30 DAYS, 7 DAYS, 24 HOURS)
            // ==========================================
            DoubleBufferedTableLayout midRowTable = new DoubleBufferedTableLayout();
            midRowTable.Dock = DockStyle.Fill;
            midRowTable.Margin = new Padding(0);
            midRowTable.ColumnCount = 3;
            midRowTable.RowCount = 1;
            midRowTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            midRowTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            midRowTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            midRowTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            histTable.Controls.Add(midRowTable, 0, 1);

            BentoCard box30d = CreateHistoryBox("LAST 30 DAYS (مصرف ۳۰ روز اخیر)", "📅", out lblHist30dVal, out lblHist30dSub);
            midRowTable.Controls.Add(box30d, 0, 0);

            BentoCard box7d = CreateHistoryBox("LAST 7 DAYS (مصرف ۷ روز اخیر)", "📊", out lblHist7dVal, out lblHist7dSub);
            midRowTable.Controls.Add(box7d, 1, 0);

            BentoCard box24h = CreateHistoryBox("LAST 24 HOURS (مصرف ۲۴ ساعت اخیر)", "⏱", out lblHist24hVal, out lblHist24hSub);
            midRowTable.Controls.Add(box24h, 2, 0);

            // ==========================================
            // ROW 2: ACTIONS PANEL & APPLICATION USAGE LOG (BOTTOM ~30%+)
            // ==========================================
            cardHistActions = new BentoCard();
            cardHistActions.Dock = DockStyle.Fill;
            cardHistActions.Margin = new Padding(4);
            cardHistActions.Padding = new Padding(14, 12, 14, 12);
            cardHistActions.CornerRadius = 10;
            histTable.Controls.Add(cardHistActions, 0, 2);

            // Top action bar inside cardHistActions
            Panel pnlHistToolbar = new Panel();
            pnlHistToolbar.Dock = DockStyle.Top;
            pnlHistToolbar.Height = 44;
            pnlHistToolbar.Padding = new Padding(0, 0, 0, 8);
            cardHistActions.Controls.Add(pnlHistToolbar);

            FlowLayoutPanel flowButtons = new FlowLayoutPanel();
            flowButtons.Dock = DockStyle.Left;
            flowButtons.AutoSize = true;
            flowButtons.WrapContents = false;
            flowButtons.Margin = new Padding(0);
            flowButtons.Padding = new Padding(0);
            pnlHistToolbar.Controls.Add(flowButtons);

            btnSingleApp = new Button();
            btnSingleApp.Text = "مشاهده مصرف برنامه خاص";
            btnSingleApp.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            btnSingleApp.FlatStyle = FlatStyle.Flat;
            btnSingleApp.FlatAppearance.BorderSize = 0;
            btnSingleApp.Height = 32;
            btnSingleApp.AutoSize = true;
            btnSingleApp.Padding = new Padding(12, 0, 12, 0);
            btnSingleApp.Cursor = Cursors.Hand;
            btnSingleApp.Click += delegate {
                string selApp = null;
                if (gridHistApps.SelectedRows.Count > 0)
                {
                    object v = gridHistApps.SelectedRows[0].Cells["AppCol"].Value;
                    if (v != null) selApp = v.ToString();
                }
                ShowSingleAppHistoryDialog(selApp);
            };
            flowButtons.Controls.Add(btnSingleApp);

            btnCompareApps = new Button();
            btnCompareApps.Text = "مقایسه چند برنامه";
            btnCompareApps.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            btnCompareApps.FlatStyle = FlatStyle.Flat;
            btnCompareApps.FlatAppearance.BorderSize = 0;
            btnCompareApps.Height = 32;
            btnCompareApps.AutoSize = true;
            btnCompareApps.Margin = new Padding(8, 0, 0, 0);
            btnCompareApps.Padding = new Padding(12, 0, 12, 0);
            btnCompareApps.Cursor = Cursors.Hand;
            btnCompareApps.Click += delegate {
                ShowCompareAppsDialog();
            };
            flowButtons.Controls.Add(btnCompareApps);

            btnDateRange = new Button();
            btnDateRange.Text = "گزارش بازه دلخواه";
            btnDateRange.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            btnDateRange.FlatStyle = FlatStyle.Flat;
            btnDateRange.FlatAppearance.BorderSize = 0;
            btnDateRange.Height = 32;
            btnDateRange.AutoSize = true;
            btnDateRange.Margin = new Padding(8, 0, 0, 0);
            btnDateRange.Padding = new Padding(12, 0, 12, 0);
            btnDateRange.Cursor = Cursors.Hand;
            if (currentTheme != null)
            {
                btnDateRange.BackColor = currentTheme.ButtonBg;
                btnDateRange.ForeColor = currentTheme.PrimaryText;
                btnDateRange.FlatAppearance.MouseOverBackColor = currentTheme.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }
            btnDateRange.Click += delegate {
                ShowDateRangeReportDialog();
            };
            flowButtons.Controls.Add(btnDateRange);

            btnExportExcel = new Button();
            btnExportExcel.Text = "خروجی اکسل (CSV)";
            btnExportExcel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnExportExcel.FlatStyle = FlatStyle.Flat;
            btnExportExcel.FlatAppearance.BorderSize = 0;
            btnExportExcel.Height = 32;
            btnExportExcel.AutoSize = true;
            btnExportExcel.Margin = new Padding(8, 0, 0, 0);
            btnExportExcel.Padding = new Padding(14, 0, 14, 0);
            btnExportExcel.BackColor = Color.FromArgb(16, 185, 129);
            btnExportExcel.ForeColor = Color.White;
            btnExportExcel.Cursor = Cursors.Hand;
            btnExportExcel.Click += delegate {
                ExportHistoryToExcel();
            };
            flowButtons.Controls.Add(btnExportExcel);

            lblHistAppCount = new Label();
            lblHistAppCount.Dock = DockStyle.Right;
            lblHistAppCount.TextAlign = ContentAlignment.MiddleRight;
            lblHistAppCount.Font = new Font("Segoe UI", 8.25f);
            lblHistAppCount.Text = "در حال بارگذاری داده‌های تاریخی...";
            lblHistAppCount.AutoSize = false;
            lblHistAppCount.AutoEllipsis = true;
            lblHistAppCount.Width = 350;
            pnlHistToolbar.Controls.Add(lblHistAppCount);

            pnlHistToolbar.Resize += delegate {
                lblHistAppCount.Width = Math.Max(120, pnlHistToolbar.ClientSize.Width - flowButtons.Width - 14);
            };

            // DataGridView of Apps
            gridHistApps = new DoubleBufferedDataGridView();
            gridHistApps.Dock = DockStyle.Fill;
            gridHistApps.AllowUserToAddRows = false;
            gridHistApps.AllowUserToDeleteRows = false;
            gridHistApps.ReadOnly = true;
            gridHistApps.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridHistApps.MultiSelect = false;
            gridHistApps.RowHeadersVisible = false;
            gridHistApps.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridHistApps.BorderStyle = BorderStyle.None;
            gridHistApps.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            gridHistApps.EnableHeadersVisualStyles = false;
            gridHistApps.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            gridHistApps.ColumnHeadersHeight = 34;
            gridHistApps.ColumnHeadersDefaultCellStyle.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            gridHistApps.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
            gridHistApps.RowTemplate.Height = 34;

            DataGridViewImageColumn colIcon = new DataGridViewImageColumn();
            colIcon.Name = "IconCol";
            colIcon.HeaderText = "";
            colIcon.Width = 32;
            colIcon.FillWeight = 5;
            colIcon.ImageLayout = DataGridViewImageCellLayout.Zoom;
            colIcon.Resizable = DataGridViewTriState.False;
            gridHistApps.Columns.Add(colIcon);

            gridHistApps.Columns.Add("AppCol", "Application (نام برنامه)");
            gridHistApps.Columns.Add("DlCol", "Total DL (دانلود کل)");
            gridHistApps.Columns.Add("UlCol", "Total UL (آپلود کل)");
            gridHistApps.Columns.Add("TotalCol", "Combined (مجموع مصرف)");
            gridHistApps.Columns.Add("ShareCol", "Share (سهم)");
            gridHistApps.Columns.Add("FirstCol", "First Activity (اولین فعالیت)");
            gridHistApps.Columns.Add("LastCol", "Last Activity (آخرین فعالیت)");

            gridHistApps.Columns["AppCol"].FillWeight = 26;
            gridHistApps.Columns["DlCol"].FillWeight = 13;
            gridHistApps.Columns["DlCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridHistApps.Columns["UlCol"].FillWeight = 13;
            gridHistApps.Columns["UlCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridHistApps.Columns["TotalCol"].FillWeight = 15;
            gridHistApps.Columns["TotalCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridHistApps.Columns["TotalCol"].DefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            gridHistApps.Columns["ShareCol"].FillWeight = 9;
            gridHistApps.Columns["ShareCol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridHistApps.Columns["FirstCol"].FillWeight = 12;
            gridHistApps.Columns["LastCol"].FillWeight = 12;

            gridHistApps.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) {
                if (e.RowIndex >= 0 && e.RowIndex < gridHistApps.Rows.Count)
                {
                    object val = gridHistApps.Rows[e.RowIndex].Cells["AppCol"].Value;
                    if (val != null) ShowSingleAppHistoryDialog(val.ToString());
                }
            };

            cardHistActions.Controls.Add(gridHistApps);
            gridHistApps.BringToFront();
        }

        private BentoCard CreateHistoryBox(string title, string icon, out Label valLabel, out Label subLabel)
        {
            BentoCard box = new BentoCard();
            box.Dock = DockStyle.Fill;
            box.Margin = new Padding(4);
            box.Padding = new Padding(14, 10, 14, 8);
            box.CornerRadius = 10;

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            lblTitle.Location = new Point(14, 12);
            lblTitle.Size = new Size(Math.Max(40, box.ClientSize.Width - 66), 18);
            lblTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblTitle.AutoEllipsis = true;
            box.Controls.Add(lblTitle);
            historyKeyLabels.Add(lblTitle);
            historyTitleLabels.Add(lblTitle);

            Label lblIcon = new Label();
            lblIcon.Text = icon;
            lblIcon.Font = new Font("Segoe UI Emoji", 11.5f, FontStyle.Regular);
            lblIcon.UseCompatibleTextRendering = true;
            lblIcon.Location = new Point(Math.Max(60, box.ClientSize.Width - 48), 8);
            lblIcon.Size = new Size(32, 24);
            lblIcon.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblIcon.TextAlign = ContentAlignment.MiddleCenter;
            box.Controls.Add(lblIcon);
            historyKeyLabels.Add(lblIcon);

            valLabel = new Label();
            valLabel.Text = "—";
            valLabel.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            valLabel.Location = new Point(13, 36);
            valLabel.Size = new Size(Math.Max(60, box.ClientSize.Width - 26), 28);
            valLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            valLabel.AutoEllipsis = true;
            box.Controls.Add(valLabel);
            historyValLabels.Add(valLabel);

            subLabel = new Label();
            subLabel.Text = "";
            subLabel.Font = new Font("Segoe UI", 7.5f);
            subLabel.Location = new Point(14, 66);
            subLabel.Size = new Size(Math.Max(60, box.ClientSize.Width - 28), 18);
            subLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            subLabel.AutoEllipsis = true;
            box.Controls.Add(subLabel);
            historySubLabels.Add(subLabel);

            box.Resize += delegate
            {
                lblIcon.Location = new Point(Math.Max(60, box.ClientSize.Width - 48), 8);
                lblTitle.Size = new Size(Math.Max(40, box.ClientSize.Width - 66), 18);
            };

            historyBoxes.Add(box);
            return box;
        }

        private void RefreshHistoryDashboard()
        {
            try
            {
                ulong totalRx, totalTx;
                UsageHistoryDb.Instance.GetLifetimeTraffic(out totalRx, out totalTx);
                lblHistTotalDlVal.Text = FormatDataSize(totalRx);
                lblHistTotalDlSub.Text = string.Format(I18n.T("کل دریافت از زمان نصب ({0:N0} بایت)", "Total received since install ({0:N0} bytes)"), totalRx);

                lblHistTotalUlVal.Text = FormatDataSize(totalTx);
                lblHistTotalUlSub.Text = string.Format(I18n.T("کل ارسال از زمان نصب ({0:N0} بایت)", "Total sent since install ({0:N0} bytes)"), totalTx);

                ulong rx30, tx30;
                UsageHistoryDb.Instance.GetLast30DaysTraffic(out rx30, out tx30);
                lblHist30dVal.Text = FormatDataSize(rx30 + tx30);
                lblHist30dSub.Text = string.Format("⬇ {0}  |  ⬆ {1}", FormatDataSize(rx30), FormatDataSize(tx30));

                ulong rx7, tx7;
                UsageHistoryDb.Instance.GetLast7DaysTraffic(out rx7, out tx7);
                lblHist7dVal.Text = FormatDataSize(rx7 + tx7);
                lblHist7dSub.Text = string.Format("⬇ {0}  |  ⬆ {1}", FormatDataSize(rx7), FormatDataSize(tx7));

                ulong rx24, tx24;
                UsageHistoryDb.Instance.GetLast24HoursTraffic(out rx24, out tx24);
                lblHist24hVal.Text = FormatDataSize(rx24 + tx24);
                lblHist24hSub.Text = string.Format("⬇ {0}  |  ⬆ {1}", FormatDataSize(rx24), FormatDataSize(tx24));

                List<AppUsageRecord> apps = UsageHistoryDb.Instance.GetAllApps();
                apps.Sort(delegate(AppUsageRecord a, AppUsageRecord b)
                {
                    return (b.TotalRx + b.TotalTx).CompareTo(a.TotalRx + a.TotalTx);
                });

                ulong allAppsTotal = 0;
                for (int i = 0; i < apps.Count; i++)
                {
                    allAppsTotal += (apps[i].TotalRx + apps[i].TotalTx);
                }

                lblHistAppCount.Text = string.Format(I18n.T("تعداد برنامه‌ها: {0} مورد  |  مجموع ترافیک برنامه‌ها: \u200E{1}\u200E", "Tracked Apps: {0}  |  Combined App Traffic: {1}"), apps.Count, FormatDataSize(allAppsTotal));

                gridHistApps.SuspendLayout();
                gridHistApps.Rows.Clear();

                for (int i = 0; i < apps.Count; i++)
                {
                    AppUsageRecord app = apps[i];
                    ulong total = app.TotalRx + app.TotalTx;
                    double pct = allAppsTotal > 0 ? ((double)total / (double)allAppsTotal) * 100.0 : 0.0;
                    Image icon = ProcessIconManager.GetIcon(app.AppName);

                    int rIdx = gridHistApps.Rows.Add(
                        icon,
                        app.AppName,
                        FormatDataSize(app.TotalRx),
                        FormatDataSize(app.TotalTx),
                        FormatDataSize(total),
                        string.Format("{0:0.0}%", pct),
                        app.FirstSeen.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                        app.LastSeen.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                    );

                    gridHistApps.Rows[rIdx].Cells[2].Style.ForeColor = currentTheme.AccentBlue;
                    gridHistApps.Rows[rIdx].Cells[3].Style.ForeColor = currentTheme.AccentPurple;
                }

                gridHistApps.ResumeLayout();
            }
            catch { }
        }

        private void ShowSingleAppHistoryDialog(string initialAppName = null)
        {
            try
            {
                using (SingleAppHistoryDialog dlg = new SingleAppHistoryDialog(initialAppName, currentTheme))
                {
                    dlg.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("خطا در نمایش تاریخچه برنامه: ", "Failed to open app history: ") + ex.Message, I18n.T("خطا", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowCompareAppsDialog()
        {
            try
            {
                using (CompareAppsDialog dlg = new CompareAppsDialog(currentTheme))
                {
                    dlg.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("خطا در نمایش مقایسه برنامه‌ها: ", "Failed to open app comparison: ") + ex.Message, I18n.T("خطا", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportHistoryToExcel()
        {
            try
            {
                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Title = I18n.T("ذخیره گزارش ترافیک شبکه", "Export Network History Report");
                    sfd.Filter = I18n.T("فایل اکسل (CSV)|*.csv|همه فایل‌ها (*.*)|*.*", "Excel CSV (*.csv)|*.csv|All Files (*.*)|*.*");
                    sfd.FileName = string.Format(CultureInfo.InvariantCulture, "speedthree_Usage_Report_{0:yyyy-MM-dd}.csv", DateTime.Now);
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        UsageHistoryDb.Instance.ExportToExcelCsv(sfd.FileName);
                        DialogResult dr = MessageBox.Show(
                            string.Format(I18n.T("گزارش جامع مصرف شبکه با موفقیت ذخیره شد:\n\n{0}\n\nآیا مایلید هم‌اکنون این فایل در اکسل باز شود؟", "Network usage report saved successfully:\n\n{0}\n\nWould you like to open it now?"), sfd.FileName),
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
                MessageBox.Show(I18n.T("خطا در خروجی اکسل: ", "Export failed: ") + ex.Message, I18n.T("خطای خروجی", "Export Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowDateRangeReportDialog()
        {
            try
            {
                using (DateRangeReportDialog dlg = new DateRangeReportDialog(currentTheme))
                {
                    dlg.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.T("خطا در نمایش گزارش بازه زمانی: ", "Failed to open date range report: ") + ex.Message, I18n.T("خطا", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
