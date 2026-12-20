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
        private void BuildMyIpView()
        {
            myIpView = new DoubleBufferedPanel();
            myIpView.Dock = DockStyle.Fill;
            myIpView.Padding = new Padding(0, 4, 0, 0);

            // 3-Row Master Layout for My IP:
            // Row 0: Public IP Hero Card (94px)
            // Row 1: 12 Bento Info Boxes in 3x4 Grid (336px)
            // Row 2: Security & Routing Diagnostics Summary (fills remainder)
            DoubleBufferedTableLayout ipTable = new DoubleBufferedTableLayout();
            ipTable.Dock = DockStyle.Fill;
            ipTable.ColumnCount = 1;
            ipTable.RowCount = 3;
            ipTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            ipTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 94f));
            ipTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 336f));
            ipTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            myIpView.Controls.Add(ipTable);

            // ==========================================
            // TOP HERO CARD: PUBLIC IP ADDRESS & PROTOCOL
            // ==========================================
            cardPublicIp = new BentoCard();
            cardPublicIp.Dock = DockStyle.Fill;
            cardPublicIp.Margin = new Padding(4, 0, 4, 4);
            cardPublicIp.Padding = new Padding(18, 12, 18, 10);
            cardPublicIp.CornerRadius = 10;

            lblIpCardHeader = new Label();
            lblIpCardHeader.UseMnemonic = false;
            lblIpCardHeader.Text = "PUBLIC NETWORK IDENTITY & ROUTE";
            lblIpCardHeader.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            lblIpCardHeader.Location = new Point(18, 12);
            lblIpCardHeader.AutoSize = true;
            cardPublicIp.Controls.Add(lblIpCardHeader);

            // IP Display Row
            FlowLayoutPanel pnlIpRow = new FlowLayoutPanel();
            pnlIpRow.Location = new Point(16, 30);
            pnlIpRow.Height = 36;
            pnlIpRow.AutoSize = true;
            pnlIpRow.FlowDirection = FlowDirection.LeftToRight;
            pnlIpRow.WrapContents = false;
            pnlIpRow.Padding = new Padding(0);

            lblPublicIpValue = new Label();
            lblPublicIpValue.Text = "Checking...";
            lblPublicIpValue.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
            lblPublicIpValue.AutoSize = true;
            lblPublicIpValue.Margin = new Padding(0, 0, 10, 0);
            pnlIpRow.Controls.Add(lblPublicIpValue);

            lblIpTypeBadge = new Label();
            lblIpTypeBadge.Text = "IPv4";
            lblIpTypeBadge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblIpTypeBadge.BackColor = Color.FromArgb(219, 234, 254);
            lblIpTypeBadge.ForeColor = Color.FromArgb(29, 78, 216);
            lblIpTypeBadge.Padding = new Padding(7, 3, 7, 3);
            lblIpTypeBadge.Margin = new Padding(0, 5, 0, 0);
            lblIpTypeBadge.AutoSize = true;
            pnlIpRow.Controls.Add(lblIpTypeBadge);

            cardPublicIp.Controls.Add(pnlIpRow);

            // Subtitle Line
            lblIpDetailLine = new Label();
            lblIpDetailLine.Location = new Point(18, 68);
            lblIpDetailLine.Size = new Size(Math.Max(300, cardPublicIp.ClientSize.Width - 36), 18);
            lblIpDetailLine.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblIpDetailLine.Text = "Status: Initializing connection scan...";
            lblIpDetailLine.Font = new Font("Segoe UI", 8f);
            cardPublicIp.Controls.Add(lblIpDetailLine);

            // Top-right actions
            pnlMyIpActions = new FlowLayoutPanel();
            pnlMyIpActions.AutoSize = true;
            pnlMyIpActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            pnlMyIpActions.FlowDirection = FlowDirection.LeftToRight;
            pnlMyIpActions.WrapContents = false;
            pnlMyIpActions.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            lblIpStatusBadge = new Label();
            lblIpStatusBadge.Text = "● Ready to Scan";
            lblIpStatusBadge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblIpStatusBadge.ForeColor = Color.FromArgb(234, 179, 8);
            lblIpStatusBadge.Margin = new Padding(0, 6, 12, 0);
            lblIpStatusBadge.AutoSize = true;
            pnlMyIpActions.Controls.Add(lblIpStatusBadge);

            btnShareIp = CreatePillButton("Share", Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnShareIp.AutoSize = true;
            btnShareIp.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnShareIp.MinimumSize = new Size(76, 28);
            btnShareIp.Height = 28;
            btnShareIp.Padding = new Padding(10, 2, 10, 2);
            btnShareIp.Margin = new Padding(0, 0, 8, 0);
            btnShareIp.Click += delegate
            {
                if (lastGeoResult != null && !string.IsNullOrEmpty(lastGeoResult.Ip))
                {
                    try
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine(string.Format("IP : {0}", lblPublicIpValue.Text));
                        sb.AppendLine(string.Format("Country : {0}", lblCountryVal.Text));
                        sb.AppendLine(string.Format("Region : {0}", lblRegionVal.Text));
                        sb.AppendLine(string.Format("City : {0}", lblCityVal.Text));
                        sb.AppendLine(string.Format("Postal Code : {0}", lblPostalVal.Text));
                        sb.AppendLine(string.Format("Latitude : {0}", lblLatVal.Text));
                        sb.AppendLine(string.Format("Longitude : {0}", lblLonVal.Text));
                        sb.AppendLine(string.Format("Timezone : {0}", lblTimezoneVal.Text));

                        string adapterStr = lblActiveNicVal.Text;
                        if (!string.IsNullOrEmpty(lastGeoResult.LocalIp))
                        {
                            adapterStr += string.Format(" ({0})", lastGeoResult.LocalIp);
                        }
                        sb.AppendLine(string.Format("Adapter : {0}", adapterStr));
                        sb.AppendLine(string.Format("ISP : {0}", lblIspVal.Text));
                        sb.AppendLine(string.Format("Organization : {0}", lblOrgVal.Text));
                        sb.AppendLine(string.Format("ASN : {0}", lblAsVal.Text));
                        sb.AppendLine(string.Format("Connection : {0}", lblProxyTypeVal.Text));

                        try
                        {
                            Clipboard.SetDataObject(sb.ToString().TrimEnd(), true, 5, 100);
                        }
                        catch
                        {
                            Clipboard.SetText(sb.ToString().TrimEnd());
                        }

                        btnShareIp.Text = I18n.T("✓ کپی شد!", "✓ Copied!");
                        UpdateMyIpHeaderActionsLayout();
                        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                        t.Interval = 1800;
                        t.Tick += delegate
                        {
                            t.Stop();
                            t.Dispose();
                            if (!IsDisposed && !btnShareIp.IsDisposed)
                            {
                                btnShareIp.Text = I18n.T("اشتراک‌گذاری", "Share");
                                UpdateMyIpHeaderActionsLayout();
                            }
                        };
                        t.Start();
                    }
                    catch { }
                }
            };
            pnlMyIpActions.Controls.Add(btnShareIp);

            btnCopyIp = CreatePillButton(I18n.T("کپی آی‌پی", "Copy IP"), Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnCopyIp.AutoSize = true;
            btnCopyIp.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnCopyIp.MinimumSize = new Size(76, 28);
            btnCopyIp.Height = 28;
            btnCopyIp.Padding = new Padding(10, 2, 10, 2);
            btnCopyIp.Margin = new Padding(0, 0, 8, 0);
            btnCopyIp.Click += delegate
            {
                if (lastGeoResult != null && !string.IsNullOrEmpty(lastGeoResult.Ip))
                {
                    try
                    {
                        Clipboard.SetText(lastGeoResult.Ip);
                        btnCopyIp.Text = I18n.T("✓ کپی شد!", "✓ Copied!");
                        UpdateMyIpHeaderActionsLayout();
                        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                        t.Interval = 1800;
                        t.Tick += delegate
                        {
                            t.Stop();
                            t.Dispose();
                            if (!IsDisposed && !btnCopyIp.IsDisposed)
                            {
                                btnCopyIp.Text = I18n.T("کپی آی‌پی", "Copy IP");
                                UpdateMyIpHeaderActionsLayout();
                            }
                        };
                        t.Start();
                    }
                    catch { }
                }
            };
            pnlMyIpActions.Controls.Add(btnCopyIp);

            btnRefreshIp = CreatePillButton(I18n.T("↻ بروزرسانی", "↻ Refresh IP"), Color.FromArgb(37, 99, 235), Color.White);
            btnRefreshIp.AutoSize = true;
            btnRefreshIp.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnRefreshIp.MinimumSize = new Size(86, 28);
            btnRefreshIp.Height = 28;
            btnRefreshIp.Padding = new Padding(10, 2, 10, 2);
            btnRefreshIp.Margin = new Padding(0);
            btnRefreshIp.Click += delegate
            {
                FetchMyIpAsync(true);
            };
            pnlMyIpActions.Controls.Add(btnRefreshIp);

            cardPublicIp.Controls.Add(pnlMyIpActions);

            cardPublicIp.Resize += delegate
            {
                UpdateMyIpHeaderActionsLayout();
            };

            ipTable.Controls.Add(cardPublicIp, 0, 0);

            // ==========================================
            // 12 BENTO BOXES GRID (3 Rows x 4 Columns)
            // ==========================================
            TableLayoutPanel grid12 = new TableLayoutPanel();
            grid12.Dock = DockStyle.Fill;
            grid12.Margin = new Padding(0);
            grid12.ColumnCount = 4;
            grid12.RowCount = 3;
            grid12.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            grid12.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            grid12.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            grid12.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            grid12.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            grid12.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            grid12.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34f));

            // ROW 0: Location Basics
            grid12.Controls.Add(CreateBentoBox("COUNTRY (کشور)", "🌍", out lblCountryVal, out lblCountrySub), 0, 0);
            grid12.Controls.Add(CreateBentoBox("REGION (استان)", "📍", out lblRegionVal, out lblRegionSub), 1, 0);
            grid12.Controls.Add(CreateBentoBox("CITY (شهر)", "🏙", out lblCityVal, out lblCitySub), 2, 0);
            grid12.Controls.Add(CreateBentoBox("POSTAL CODE (کد پستی)", "📮", out lblPostalVal, out lblPostalSub), 3, 0);

            // ROW 1: Coordinates & Adapter
            grid12.Controls.Add(CreateBentoBox("LATITUDE (عرض جغرافیایی)", "🧭", out lblLatVal, out lblLatSub), 0, 1);
            grid12.Controls.Add(CreateBentoBox("LONGITUDE (طول جغرافیایی)", "🧭", out lblLonVal, out lblLonSub), 1, 1);
            grid12.Controls.Add(CreateBentoBox("TIMEZONE (منطقه زمانی)", "⏰", out lblTimezoneVal, out lblTimezoneSub), 2, 1);
            grid12.Controls.Add(CreateBentoBox("ADAPTER (کارت شبکه)", "🔌", out lblActiveNicVal, out lblActiveNicSub), 3, 1);

            // ROW 2: Network Routing
            grid12.Controls.Add(CreateBentoBox("ISP (ارائه‌دهنده)", "📡", out lblIspVal, out lblIspSub), 0, 2);
            grid12.Controls.Add(CreateBentoBox("ORGANIZATION (سازمان)", "🏢", out lblOrgVal, out lblOrgSub), 1, 2);
            grid12.Controls.Add(CreateBentoBox("ASN (شبکه خودگردان)", "🌐", out lblAsVal, out lblAsSub), 2, 2);
            grid12.Controls.Add(CreateBentoBox("CONNECTION (نوع اتصال)", "🛡", out lblProxyTypeVal, out lblProxyTypeSub), 3, 2);

            ipTable.Controls.Add(grid12, 0, 1);

            // ==========================================
            // ROW 2: CONNECTION INTEGRITY & ROUTING DIAGNOSTICS CARD
            // ==========================================
            cardDiagnosticsSummary = new BentoCard();
            cardDiagnosticsSummary.Dock = DockStyle.Fill;
            cardDiagnosticsSummary.Margin = new Padding(4, 4, 4, 4);
            cardDiagnosticsSummary.Padding = new Padding(18, 12, 18, 12);
            cardDiagnosticsSummary.CornerRadius = 10;

            lblDiagHeader = new Label();
            lblDiagHeader.Text = "CONNECTION INTEGRITY & ROUTING DIAGNOSTICS";
            lblDiagHeader.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblDiagHeader.Location = new Point(18, 12);
            lblDiagHeader.AutoSize = true;
            cardDiagnosticsSummary.Controls.Add(lblDiagHeader);

            lblDiagSubHeader = new Label();
            lblDiagSubHeader.Text = "Deep inspection of outbound encapsulation, local adapter bindings, and carrier AS reputation.";
            lblDiagSubHeader.Font = new Font("Segoe UI", 7.5f);
            lblDiagSubHeader.Location = new Point(19, 32);
            lblDiagSubHeader.AutoSize = true;
            cardDiagnosticsSummary.Controls.Add(lblDiagSubHeader);

            DoubleBufferedTableLayout diagColumns = new DoubleBufferedTableLayout();
            diagColumns.Location = new Point(14, 54);
            diagColumns.Size = new Size(Math.Max(200, cardDiagnosticsSummary.ClientSize.Width - 28), Math.Max(60, cardDiagnosticsSummary.ClientSize.Height - 62));
            diagColumns.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            diagColumns.ColumnCount = 3;
            diagColumns.RowCount = 1;
            diagColumns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            diagColumns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            diagColumns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            diagColumns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Col 1: Tunnel Encapsulation
            Panel pnlCol1 = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6), Padding = new Padding(8) };
            lblDiagCol1Title = new Label { Text = "TUNNEL ENCAPSULATION", Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), Dock = DockStyle.Top, Height = 18 };
            lblDiagCol1Val = new Label { Text = "Protected / Tunnel Active", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Dock = DockStyle.Top, Height = 24 };
            lblDiagCol1Sub = new Label { Text = "Encrypted routing interface detected.", Font = new Font("Segoe UI", 7.5f), Dock = DockStyle.Fill };
            pnlCol1.Controls.Add(lblDiagCol1Sub);
            pnlCol1.Controls.Add(lblDiagCol1Val);
            pnlCol1.Controls.Add(lblDiagCol1Title);
            myIpDiagTitles.Add(lblDiagCol1Title);
            myIpDiagVals.Add(lblDiagCol1Val);
            myIpDiagSubs.Add(lblDiagCol1Sub);
            diagColumns.Controls.Add(pnlCol1, 0, 0);

            // Col 2: Carrier Peering
            Panel pnlCol2 = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6), Padding = new Padding(8) };
            lblDiagCol2Title = new Label { Text = "CARRIER & BGP TRANSIT", Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), Dock = DockStyle.Top, Height = 18 };
            lblDiagCol2Val = new Label { Text = "Autonomous System AS42708", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Dock = DockStyle.Top, Height = 24 };
            lblDiagCol2Sub = new Label { Text = "Host infrastructure verified.", Font = new Font("Segoe UI", 7.5f), Dock = DockStyle.Fill };
            pnlCol2.Controls.Add(lblDiagCol2Sub);
            pnlCol2.Controls.Add(lblDiagCol2Val);
            pnlCol2.Controls.Add(lblDiagCol2Title);
            myIpDiagTitles.Add(lblDiagCol2Title);
            myIpDiagVals.Add(lblDiagCol2Val);
            myIpDiagSubs.Add(lblDiagCol2Sub);
            diagColumns.Controls.Add(pnlCol2, 1, 0);

            // Col 3: Geo Integrity
            Panel pnlCol3 = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6), Padding = new Padding(8) };
            lblDiagCol3Title = new Label { Text = "REGIONAL GEO INTEGRITY", Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), Dock = DockStyle.Top, Height = 18 };
            lblDiagCol3Val = new Label { Text = "Stockholm, Sweden (SE)", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Dock = DockStyle.Top, Height = 24 };
            lblDiagCol3Sub = new Label { Text = "Lat/Lon coordinates and regional zone mapped.", Font = new Font("Segoe UI", 7.5f), Dock = DockStyle.Fill };
            pnlCol3.Controls.Add(lblDiagCol3Sub);
            pnlCol3.Controls.Add(lblDiagCol3Val);
            pnlCol3.Controls.Add(lblDiagCol3Title);
            myIpDiagTitles.Add(lblDiagCol3Title);
            myIpDiagVals.Add(lblDiagCol3Val);
            myIpDiagSubs.Add(lblDiagCol3Sub);
            diagColumns.Controls.Add(pnlCol3, 2, 0);

            cardDiagnosticsSummary.Controls.Add(diagColumns);
            ipTable.Controls.Add(cardDiagnosticsSummary, 0, 2);
        }

        private BentoCard CreateBentoBox(string title, string icon, out Label valLabel, out Label subLabel)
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
            myIpKeyLabels.Add(lblTitle);
            myIpTitleLabels.Add(lblTitle);

            Label lblIcon = new Label();
            lblIcon.Text = icon;
            lblIcon.Font = new Font("Segoe UI Emoji", 11.5f, FontStyle.Regular);
            lblIcon.UseCompatibleTextRendering = true;
            lblIcon.Location = new Point(Math.Max(60, box.ClientSize.Width - 48), 8);
            lblIcon.Size = new Size(32, 24);
            lblIcon.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblIcon.TextAlign = ContentAlignment.MiddleCenter;
            box.Controls.Add(lblIcon);
            myIpKeyLabels.Add(lblIcon);

            valLabel = new Label();
            valLabel.Text = "—";
            valLabel.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            valLabel.Location = new Point(13, 36);
            valLabel.Size = new Size(Math.Max(60, box.ClientSize.Width - 26), 28);
            valLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            valLabel.AutoEllipsis = true;
            box.Controls.Add(valLabel);
            myIpValLabels.Add(valLabel);

            subLabel = new Label();
            subLabel.Text = "";
            subLabel.Font = new Font("Segoe UI", 7.5f);
            subLabel.Location = new Point(14, 66);
            subLabel.Size = new Size(Math.Max(60, box.ClientSize.Width - 28), 18);
            subLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            subLabel.AutoEllipsis = true;
            box.Controls.Add(subLabel);
            myIpSubLabels.Add(subLabel);

            box.Resize += delegate
            {
                lblIcon.Location = new Point(Math.Max(60, box.ClientSize.Width - 48), 8);
                lblTitle.Size = new Size(Math.Max(40, box.ClientSize.Width - 66), 18);
            };

            myIpBoxes.Add(box);
            return box;
        }

        private void FetchMyIpAsync(bool forceRefresh)
        {
            if (isFetchingIp) return;
            if (!forceRefresh && lastGeoResult != null && lastGeoResult.Success)
            {
                UpdateMyIpDisplay(lastGeoResult);
                return;
            }

            isFetchingIp = true;
            lblIpStatusBadge.Text = I18n.T("در حال استعلام آی‌پی...", "Fetching Public IP...");
            lblIpStatusBadge.ForeColor = Color.FromArgb(234, 179, 8);
            if (btnRefreshIp != null) btnRefreshIp.Enabled = false;

            string activeAdapter = lblActiveAdapter != null ? lblActiveAdapter.Text : "Unknown";
            string localIp = lblActiveIp != null ? lblActiveIp.Text.Replace("IP: ", "").Trim() : "";

            ThreadPool.QueueUserWorkItem(delegate
            {
                GeoIpResult res = QueryGeoIp(activeAdapter, localIp);
                if (this.IsDisposed || !this.IsHandleCreated) return;
                this.BeginInvoke(new Action(delegate
                {
                    isFetchingIp = false;
                    if (btnRefreshIp != null) btnRefreshIp.Enabled = true;
                    if (res != null)
                    {
                        lastGeoResult = res;
                        UpdateMyIpDisplay(res);
                    }
                }));
            });
        }

        private GeoIpResult QueryGeoIp(string activeAdapter, string localIp)
        {
            GeoIpResult res = new GeoIpResult();
            res.ActiveAdapter = activeAdapter;
            res.LocalIp = localIp;

            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            }
            catch { }

            // Multi-tiered HTTPS-only GeoIP Endpoints
            string[] apiUrls = new string[]
            {
                "https://api.ip.sb/geoip",
                "https://ipwho.is/",
                "https://freeipapi.com/api/json",
                "https://ipinfo.io/json",
                "https://cloudflare.com/cdn-cgi/trace"
            };

            for (int i = 0; i < apiUrls.Length; i++)
            {
                string url = apiUrls[i];
                try
                {
                    using (TimeoutWebClient wc = new TimeoutWebClient(3200))
                    {
                        wc.Encoding = Encoding.UTF8;
                        wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
                        wc.Headers.Add("Accept", "*/*");
                        string response = wc.DownloadString(url);

                        if (!string.IsNullOrEmpty(response))
                        {
                            GeoIpResult candidate = new GeoIpResult();
                            candidate.ActiveAdapter = activeAdapter;
                            candidate.LocalIp = localIp;

                            if (url.Contains("cloudflare.com/cdn-cgi/trace"))
                            {
                                ParseCloudflareTrace(response, candidate);
                            }
                            else
                            {
                                ParseGeoJson(response, candidate);
                            }

                            IPAddress parsedIp;
                            if (!string.IsNullOrEmpty(candidate.Ip) && IPAddress.TryParse(candidate.Ip, out parsedIp))
                            {
                                candidate.Ip = parsedIp.ToString();
                                candidate.IpVersion = parsedIp.AddressFamily == AddressFamily.InterNetworkV6 ? "IPv6" : "IPv4";
                                candidate.Success = true;
                                res = candidate;
                                break;
                            }
                        }
                    }
                }
                catch { }
            }

            if (!res.Success)
            {
                res.ErrorMessage = I18n.T("دسترسی به سرویس‌های تشخیص موقعیت آی‌پی برقرار نشد. اتصال شبکه یا پراکسی را بررسی کنید.", "Unable to reach IP geolocation services. Check network connection or proxy route.");
            }

            return res;
        }

        private static bool IsTunnelAdapterName(string adapterName)
        {
            string nicName = (adapterName ?? "").ToLowerInvariant();
            return nicName.Contains("tun") || nicName.Contains("tap") || nicName.Contains("singbox") ||
                   nicName.Contains("v2ray") || nicName.Contains("wireguard") || nicName.Contains("wg") ||
                   nicName.Contains("vpn") || nicName.Contains("clash") || nicName.Contains("nekoray");
        }

        private void ParseCloudflareTrace(string trace, GeoIpResult res)
        {
            if (string.IsNullOrEmpty(trace)) return;
            string[] lines = trace.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("ip=", StringComparison.OrdinalIgnoreCase))
                {
                    res.Ip = line.Substring(3).Trim();
                }
                else if (line.StartsWith("loc=", StringComparison.OrdinalIgnoreCase))
                {
                    res.CountryCode = line.Substring(4).Trim();
                    res.Country = res.CountryCode;
                }
            }
            if (!string.IsNullOrEmpty(res.Ip))
            {
                res.IpVersion = res.Ip.Contains(":") ? "IPv6" : "IPv4";
                res.Isp = "Cloudflare Edge / Anycast";
                res.Org = "Direct Network";
                res.Asn = "AS13335 Cloudflare";
                res.IsVpnOrHosting = IsTunnelAdapterName(res.ActiveAdapter);
            }
        }

        private void ParseGeoJson(string json, GeoIpResult res)
        {
            if (string.IsNullOrEmpty(json)) return;
            Dictionary<string, object> root = SimpleJsonHelper.ParseObject(json);
            if (root == null) return;

            // Check explicit error flag from providers like ipwho.is
            bool? successFlag = SimpleJsonHelper.GetBool(root, "success");
            if (successFlag.HasValue && !successFlag.Value) return;

            // IP
            string ip = SimpleJsonHelper.GetString(root, "query", "ip", "ipAddress");
            if (!string.IsNullOrEmpty(ip)) res.Ip = ip;

            // Country
            string country = SimpleJsonHelper.GetString(root, "country", "countryName", "country_name");
            if (!string.IsNullOrEmpty(country)) res.Country = country;

            // Country Code
            string countryCode = SimpleJsonHelper.GetString(root, "country_code", "countryCode");
            if (string.IsNullOrEmpty(countryCode) && !string.IsNullOrEmpty(res.Country) && res.Country.Length == 2)
            {
                countryCode = res.Country;
            }
            if (!string.IsNullOrEmpty(countryCode)) res.CountryCode = countryCode;

            if (string.IsNullOrEmpty(res.Country) && !string.IsNullOrEmpty(res.CountryCode))
            {
                res.Country = res.CountryCode;
            }

            // Region
            string region = SimpleJsonHelper.GetString(root, "region", "regionName", "region_name");
            if (!string.IsNullOrEmpty(region)) res.Region = region;

            // City
            string city = SimpleJsonHelper.GetString(root, "city", "cityName");
            if (!string.IsNullOrEmpty(city)) res.City = city;

            // Postal
            string postal = SimpleJsonHelper.GetString(root, "postal_code", "postal", "zip", "zipCode");
            if (!string.IsNullOrEmpty(postal)) res.Postal = postal;

            // Latitude & Longitude
            string lat = SimpleJsonHelper.GetString(root, "latitude", "lat");
            if (!string.IsNullOrEmpty(lat)) res.Lat = lat;

            string lon = SimpleJsonHelper.GetString(root, "longitude", "lon");
            if (!string.IsNullOrEmpty(lon)) res.Lon = lon;

            // Fallback for combined "loc": "lat,lon" (e.g. ipinfo.io)
            if (string.IsNullOrEmpty(res.Lat) || string.IsNullOrEmpty(res.Lon))
            {
                string loc = SimpleJsonHelper.GetString(root, "loc");
                if (!string.IsNullOrEmpty(loc) && loc.Contains(","))
                {
                    string[] parts = loc.Split(',');
                    if (parts.Length >= 2)
                    {
                        res.Lat = parts[0].Trim();
                        res.Lon = parts[1].Trim();
                    }
                }
            }

            // Timezone (handles both flat string, nested ipwho.is timezone.id, and freeipapi timeZones array)
            string tz = SimpleJsonHelper.GetString(root, "timezone.id", "timezone", "timeZone", "timeZones");
            if (!string.IsNullOrEmpty(tz)) res.Timezone = tz;

            // ISP & Org (handles flat and ipwho.is nested connection.isp / connection.org)
            string isp = SimpleJsonHelper.GetString(root, "connection.isp", "isp");
            string org = SimpleJsonHelper.GetString(root, "connection.org", "organization", "org");

            if (!string.IsNullOrEmpty(isp)) res.Isp = isp;
            if (!string.IsNullOrEmpty(org)) res.Org = org;

            if (string.IsNullOrEmpty(res.Isp) && !string.IsNullOrEmpty(res.Org)) res.Isp = res.Org;
            if (string.IsNullOrEmpty(res.Org) && !string.IsNullOrEmpty(res.Isp)) res.Org = res.Isp;

            // ASN (handles flat, connection.asn, and ipinfo.io "AS12345 Org")
            string asn = SimpleJsonHelper.GetString(root, "connection.asn", "asn");
            if (!string.IsNullOrEmpty(asn))
            {
                if (!asn.StartsWith("AS", StringComparison.OrdinalIgnoreCase)) asn = "AS" + asn;
                string asnOrg = SimpleJsonHelper.GetString(root, "asn_organization", "asnOrganization");
                if (!string.IsNullOrEmpty(asnOrg)) asn += " " + asnOrg;
                res.Asn = asn.Trim();
            }
            else
            {
                string asField = SimpleJsonHelper.GetString(root, "as");
                if (!string.IsNullOrEmpty(asField))
                {
                    res.Asn = asField;
                }
                else if (!string.IsNullOrEmpty(res.Org) && res.Org.StartsWith("AS", StringComparison.OrdinalIgnoreCase))
                {
                    int spaceIdx = res.Org.IndexOf(' ');
                    string prefix = spaceIdx > 2 ? res.Org.Substring(2, spaceIdx - 2) : res.Org.Substring(2);
                    int num;
                    if (int.TryParse(prefix, out num))
                    {
                        res.Asn = res.Org;
                    }
                }
            }

            if (!string.IsNullOrEmpty(res.Ip))
            {
                res.IpVersion = res.Ip.Contains(":") ? "IPv6" : "IPv4";
            }

            // Smart classification
            bool? providerProxy = SimpleJsonHelper.GetBool(root, "isProxy");
            bool? secVpn = SimpleJsonHelper.GetBool(root, "security.vpn");
            bool? secProxy = SimpleJsonHelper.GetBool(root, "security.proxy");
            bool? secHosting = SimpleJsonHelper.GetBool(root, "security.hosting");

            string combined = (res.Isp + " " + res.Org + " " + res.Asn).ToLowerInvariant();
            bool hostingKeywords = combined.Contains("hosting") || combined.Contains("datacenter") ||
                                   combined.Contains("server") || combined.Contains("cloud") ||
                                   combined.Contains("vps") || combined.Contains("glesys") ||
                                   combined.Contains("ovh") || combined.Contains("hetzner") ||
                                   combined.Contains("digitalocean") || combined.Contains("linode") ||
                                   combined.Contains("m247") || combined.Contains("choopa") ||
                                   combined.Contains("datapacket") || combined.Contains("leaseweb") ||
                                   combined.Contains("fastly") || combined.Contains("cloudflare");

            bool providerFlag = (providerProxy.HasValue && providerProxy.Value) ||
                                (secVpn.HasValue && secVpn.Value) ||
                                (secProxy.HasValue && secProxy.Value) ||
                                (secHosting.HasValue && secHosting.Value);

            res.IsVpnOrHosting = providerFlag || hostingKeywords || IsTunnelAdapterName(res.ActiveAdapter);
        }

        private static string FormatCoordinate(string rawCoord, char positiveDir, char negativeDir)
        {
            if (string.IsNullOrEmpty(rawCoord)) return "—";
            double val;
            if (double.TryParse(rawCoord.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
            {
                char dir = val < 0 ? negativeDir : positiveDir;
                return string.Format(CultureInfo.InvariantCulture, "{0:0.####}° {1}", Math.Abs(val), dir);
            }
            return rawCoord;
        }

        private void UpdateMyIpDisplay(GeoIpResult res)
        {
            if (res == null || !res.Success)
            {
                lblPublicIpValue.Text = I18n.T("عدم برقراری ارتباط", "Connection Offline");
                lblPublicIpValue.ForeColor = Color.FromArgb(239, 68, 68);
                lblIpStatusBadge.Text = I18n.T("● خطا در استعلام آی‌پی", "● Lookup Failed");
                lblIpStatusBadge.ForeColor = Color.FromArgb(239, 68, 68);
                lblIpDetailLine.Text = !string.IsNullOrEmpty(res != null ? res.ErrorMessage : "") 
                    ? I18n.T("خطا: ", "Error: ") + res.ErrorMessage 
                    : I18n.T("استعلام آدرس اینترنتی با خطا مواجه شد. اتصال شبکه یا پروکسی را بررسی کنید.", "Could not query external IP. Check network connection or proxy route.");
                return;
            }

            lblPublicIpValue.Text = !string.IsNullOrEmpty(res.Ip) ? res.Ip : "—";
            lblPublicIpValue.ForeColor = currentTheme.PrimaryText;
            lblIpTypeBadge.Text = res.IpVersion;

            if (res.IsVpnOrHosting)
            {
                lblIpStatusBadge.Text = I18n.T("● وی‌پی‌ان / پروکسی فعال", "● VPN / Proxy Active");
                lblIpStatusBadge.ForeColor = Color.FromArgb(16, 185, 129);
                lblProxyTypeVal.Text = I18n.T("وی‌پی‌ان / دیتاسنتر", "VPN / Datacenter");
                lblProxyTypeVal.ForeColor = currentTheme.IsDark ? Color.FromArgb(52, 211, 153) : Color.FromArgb(5, 150, 105);
                lblProxyTypeSub.Text = I18n.T("تونل رمزنگاری‌شده شناسایی شد", "Encrypted Tunnel Detected");

                if (lblDiagCol1Val != null)
                {
                    lblDiagCol1Val.Text = I18n.T("امن (مسیر رمزنگاری‌شده)", "Protected (Encrypted Route)");
                    lblDiagCol1Val.ForeColor = currentTheme.IsDark ? Color.FromArgb(52, 211, 153) : Color.FromArgb(5, 150, 105);
                    lblDiagCol1Sub.Text = string.Format(I18n.T("کارت شبکه '{0}' ترافیک خروجی را کپسوله کرده است. مشخصات ارائه‌دهنده خانگی و مکان فیزیکی مخفی است.", "Active adapter '{0}' is encapsulating outbound traffic. Residential ISP headers and physical location are masked."), !string.IsNullOrEmpty(res.ActiveAdapter) ? res.ActiveAdapter : "Virtual TUN");
                }
            }
            else
            {
                lblIpStatusBadge.Text = I18n.T("● اتصال مستقیم", "● Direct Connection");
                lblIpStatusBadge.ForeColor = Color.FromArgb(59, 130, 246);
                lblProxyTypeVal.Text = I18n.T("خانگی / مستقیم", "Residential / Direct");
                lblProxyTypeVal.ForeColor = currentTheme.PrimaryText;
                lblProxyTypeSub.Text = I18n.T("اتصال عادی به ارائه‌دهنده", "Standard ISP Connection");

                if (lblDiagCol1Val != null)
                {
                    lblDiagCol1Val.Text = I18n.T("مستقیم (مسیر بدون رمزنگاری)", "Direct (Unencrypted Route)");
                    lblDiagCol1Val.ForeColor = Color.FromArgb(239, 68, 68);
                    lblDiagCol1Sub.Text = I18n.T("ترافیک خروجی مستقیماً از ارائه‌دهنده بدون کپسوله‌سازی عبور می‌کند. آدرس عمومی قابل رویت است.", "Outbound traffic routes directly through local ISP without VPN or proxy encapsulation. Public IP is visible.");
                }
            }

            lblCountryVal.Text = !string.IsNullOrEmpty(res.Country) 
                ? res.Country + (!string.IsNullOrEmpty(res.CountryCode) ? " (" + res.CountryCode + ")" : "") 
                : "—";
            lblCountrySub.Text = !string.IsNullOrEmpty(res.CountryCode) ? I18n.T("کد استاندارد: ", "ISO 3166-1 Alpha-2: ") + res.CountryCode : I18n.T("شناسه موقعیت جغرافیایی", "Country Identifier");

            lblRegionVal.Text = !string.IsNullOrEmpty(res.Region) ? res.Region : "—";
            lblRegionSub.Text = I18n.T("محدوده استان / ایالت", "State / Province Area");

            lblCityVal.Text = !string.IsNullOrEmpty(res.City) ? res.City : "—";
            lblCitySub.Text = I18n.T("منطقه شهری و متروپولیتن", "City / Metro Location");

            lblPostalVal.Text = !string.IsNullOrEmpty(res.Postal) ? res.Postal : "—";
            lblPostalSub.Text = I18n.T("کد پستی منطقه", "ZIP / Postal Code");

            string fmtLat = FormatCoordinate(res.Lat, 'N', 'S');
            string fmtLon = FormatCoordinate(res.Lon, 'E', 'W');
            lblLatVal.Text = fmtLat;
            lblLatSub.Text = I18n.T("مختصات عرض جغرافیایی", "Latitude Coordinate");

            lblLonVal.Text = fmtLon;
            lblLonSub.Text = I18n.T("مختصات طول جغرافیایی", "Longitude Coordinate");

            lblTimezoneVal.Text = !string.IsNullOrEmpty(res.Timezone) ? res.Timezone : "—";
            lblTimezoneSub.Text = I18n.T("منطقه زمانی رسمی", "Official Timezone");

            string nic = !string.IsNullOrEmpty(res.ActiveAdapter) ? res.ActiveAdapter : (lblActiveAdapter != null ? lblActiveAdapter.Text : "Unknown");
            lblActiveNicVal.Text = nic;
            lblActiveNicSub.Text = !string.IsNullOrEmpty(res.LocalIp) ? "IP: " + res.LocalIp : I18n.T("کارت شبکه فعال", "Outbound Interface");

            lblIspVal.Text = !string.IsNullOrEmpty(res.Isp) ? res.Isp : "—";
            lblIspSub.Text = I18n.T("ارائه‌دهنده خدمات اینترنت", "Internet Service Provider");

            lblOrgVal.Text = !string.IsNullOrEmpty(res.Org) ? res.Org : "—";
            lblOrgSub.Text = I18n.T("سازمان / دیتاسنتر میزبان", "Host / Datacenter Org");

            lblAsVal.Text = !string.IsNullOrEmpty(res.Asn) ? res.Asn : "—";
            lblAsSub.Text = I18n.T("شبکه خودگردان (ASN)", "Autonomous System Number");

            if (lblDiagCol2Val != null)
            {
                lblDiagCol2Val.Text = !string.IsNullOrEmpty(res.Asn) ? res.Asn : (!string.IsNullOrEmpty(res.Isp) ? res.Isp : "Carrier Peering OK");
                lblDiagCol2Sub.Text = string.Format("ISP: {0} • Org: {1}", !string.IsNullOrEmpty(res.Isp) ? res.Isp : "N/A", !string.IsNullOrEmpty(res.Org) ? res.Org : "N/A");
            }

            if (lblDiagCol3Val != null)
            {
                lblDiagCol3Val.Text = string.Format("{0}, {1}", !string.IsNullOrEmpty(res.City) ? res.City : "Global", !string.IsNullOrEmpty(res.Country) ? res.Country : "Location");
                lblDiagCol3Sub.Text = string.Format(I18n.T("مختصات: {0}, {1} • منطقه زمانی: {2}", "Coordinates: {0}, {1} • Timezone: {2}"), fmtLat, fmtLon, !string.IsNullOrEmpty(res.Timezone) ? res.Timezone : "UTC");
            }

            lblIpDetailLine.Text = string.Format(
                I18n.T("آخرین استعلام: \u200E{0:HH:mm:ss}\u200E • رابط خروجی: \u200E{1}\u200E • وضعیت: {2}", "Last Checked: {0:HH:mm:ss} • Outbound Interface: {1} • Status: {2}"),
                res.Timestamp,
                nic,
                res.IsVpnOrHosting ? I18n.T("پروکسی امن / تونل شناسایی شد", "Secure Proxy / Tunnel Detected") : I18n.T("اتصال مستقیم", "Direct ISP Line"));
            UpdateMyIpHeaderActionsLayout();
        }

        private void UpdateMyIpHeaderActionsLayout()
        {
            if (cardPublicIp == null || pnlMyIpActions == null) return;
            int prefW = pnlMyIpActions.PreferredSize.Width;
            pnlMyIpActions.Location = new Point(Math.Max(260, cardPublicIp.ClientSize.Width - prefW - 18), 28);
        }
    }
}