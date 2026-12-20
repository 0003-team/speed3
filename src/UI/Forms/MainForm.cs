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
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SpeedThree
{
    public partial class MainForm : Form
    {
        private ThemePalette currentTheme;

        // Container Panels
        private Panel pnlSidebar;
        private DoubleBufferedPanel pnlMain;
        private DoubleBufferedTableLayout masterLayout;
        private DoubleBufferedPanel pnlViewsContainer;
        private DoubleBufferedPanel myIpView;
        private DoubleBufferedPanel historyView;
        // Firewall View Controls
        private DoubleBufferedPanel firewallView;
        private BentoCard cardFwTop, cardFwList;
        private Label lblFwTitle, lblFwStatus, lblFwSelectPrompt, lblFwListTitle, lblFwBlockedCount;
        private ComboBox cmbFwQuickApp;
        private Button btnFwBlockSelected, btnFwBrowseExe, btnFwUnblockAll, btnFwElevate;
        private DoubleBufferedDataGridView gridFirewall;

        // DNS View Controls
        private DoubleBufferedPanel dnsView;
        private BentoCard cardDnsTop, cardDnsList, cardDnsCustom;
        private Label lblDnsTitle, lblDnsCurrentBadge, lblDnsDohHint, lblDnsAdapterLabel;
        private Label lblDnsListTitle, lblDnsLookupPrompt, lblDnsLookupResult;
        private Label lblDnsCustomTitle, lblCustomDns1, lblCustomDns2;
        private ComboBox cmbDnsAdapters;
        private Button btnDnsElevate, btnDnsResetDhcp, btnDnsFlush, btnDnsBenchmark, btnDnsLookup, btnApplyCustomDns;
        private TextBox txtDnsLookupDomain, txtCustomDns1, txtCustomDns2;
        private DoubleBufferedDataGridView gridDns;

        // Settings View Controls
        private DoubleBufferedPanel settingsView;
        private DoubleBufferedPanel pnlSettingsScroll;
        private BentoCard cardSettingsMain;
        private Label lblSettingsHeaderTitle, lblSettingsHeaderSub;
        private Label lblRow1Title, lblRow1Sub;
        private Label lblRow2Title, lblRow2Sub;
        private Label lblRow3Title, lblRow3Sub;
        private Label lblRow4Title, lblRow4Sub;
        private Label lblRow5Title, lblRow5Sub;
        private Button btnToggleStartup;
        private Button btnLangFa;
        private Button btnLangEn;
        private Button btnClearData;
        private Button btnOpenDataFolder;
        private Button btnCheckUpdates;
        private bool _isCheckingUpdates = false;
        private bool _startupUpdateChecked = false;
        private List<Label> settingsHeaders = new List<Label>();
        private List<Label> settingsSubtitles = new List<Label>();
        private List<Label> settingsIcons = new List<Label>();
        private List<BentoCard> settingsIconBadges = new List<BentoCard>();
        private List<Panel> settingsDividers = new List<Panel>();
        private int currentNavIndex = 0;
        private int _historyRefreshCounter = 0;

        // History View Controls
        private Label lblHistTotalDlVal, lblHistTotalDlSub;
        private Label lblHistTotalUlVal, lblHistTotalUlSub;
        private Label lblHist30dVal, lblHist30dSub;
        private Label lblHist7dVal, lblHist7dSub;
        private Label lblHist24hVal, lblHist24hSub;
        private List<BentoCard> historyBoxes = new List<BentoCard>();
        private List<Label> historyTitleLabels = new List<Label>();
        private List<Label> historyKeyLabels = new List<Label>();
        private List<Label> historyValLabels = new List<Label>();
        private List<Label> historySubLabels = new List<Label>();
        private BentoCard cardHistActions;
        private Button btnSingleApp;
        private Button btnCompareApps;
        private Button btnDateRange;
        private Button btnExportExcel;
        private Label lblHistAppCount;
        private DoubleBufferedDataGridView gridHistApps;

        // My IP View Controls
        private BentoCard cardPublicIp;
        private FlowLayoutPanel pnlMyIpActions;
        private Label lblIpCardHeader;
        private Label lblPublicIpValue;
        private Label lblIpTypeBadge;
        private Label lblIpStatusBadge;
        private Label lblIpDetailLine;
        private Button btnShareIp;
        private Button btnCopyIp;
        private Button btnRefreshIp;

        // 12 Bento Info Boxes (3 rows x 4 columns)
        private Label lblCountryVal, lblCountrySub;
        private Label lblRegionVal, lblRegionSub;
        private Label lblCityVal, lblCitySub;
        private Label lblPostalVal, lblPostalSub;
        private Label lblLatVal, lblLatSub;
        private Label lblLonVal, lblLonSub;
        private Label lblTimezoneVal, lblTimezoneSub;
        private Label lblActiveNicVal, lblActiveNicSub;
        private Label lblIspVal, lblIspSub;
        private Label lblOrgVal, lblOrgSub;
        private Label lblAsVal, lblAsSub;
        private Label lblProxyTypeVal, lblProxyTypeSub;

        // Bottom Diagnostics Summary Card
        private BentoCard cardDiagnosticsSummary;
        private Label lblDiagHeader;
        private Label lblDiagSubHeader;
        private Label lblDiagCol1Title, lblDiagCol1Val, lblDiagCol1Sub;
        private Label lblDiagCol2Title, lblDiagCol2Val, lblDiagCol2Sub;
        private Label lblDiagCol3Title, lblDiagCol3Val, lblDiagCol3Sub;
        private List<Label> myIpDiagTitles = new List<Label>();
        private List<Label> myIpDiagVals = new List<Label>();
        private List<Label> myIpDiagSubs = new List<Label>();

        private List<BentoCard> myIpBoxes = new List<BentoCard>();
        private List<Label> myIpTitleLabels = new List<Label>();
        private List<Label> myIpKeyLabels = new List<Label>();
        private List<Label> myIpValLabels = new List<Label>();
        private List<Label> myIpSubLabels = new List<Label>();

        private ToolStripMenuItem trayItemOpen;
        private ToolStripMenuItem trayItemWidget;
        private ToolStripMenuItem trayItemExit;

        private GeoIpResult lastGeoResult = null;
        private bool isFetchingIp = false;

        // Header Panel
        private Panel topHeaderPanel;
        private Label lblPageBreadcrumb;
        private Label lblPageTitle;
        private FlowLayoutPanel pnlTopRight;

        // Topbar Controls
        private Label lblSearchIcon;
        private TextBox txtSearch;
        private Button btnSpeedtest;
        private Button btnAdmin;
        private Button btnThemeToggle;
        private Button btnToggleWidget;
        private Button btnRefresh;

        private Dictionary<string, TcpConnectionSnapshot> tcpSnapshots = new Dictionary<string, TcpConnectionSnapshot>();

        // Row 1: 3 Bento Metric Cards
        private DoubleBufferedTableLayout rowCards;
        private BentoCard cardDl;
        private BentoCard cardUl;
        private BentoCard cardSys;

        // Card 1: Download
        private Label lblDlTitle;
        private Label lblDlValue;
        private Label lblDlSub;
        private DonutProgress donutDl;

        // Card 2: Upload
        private Label lblUlTitle;
        private Label lblUlValue;
        private Label lblUlSub;
        private Label lblTcpCount;
        private Label lblUdpCount;

        // Card 3: System Hardware
        private Label lblSysTitle;
        private Label lblCpuValue;
        private Label lblRamValue;
        private ModernProgressBar progCpu;
        private ModernProgressBar progRam;
        private Label lblSysSub;

        // Row 2: Bandwidth Chart Card
        private BentoCard chartCard;
        private Label lblChartTitle;
        private Label lblPeakBanner;
        private BentoBarChart barChart;

        // Row 3: Table Card
        private BentoCard tableCard;
        private Label lblCount;
        private CheckBox chkInternetOnly;
        private DoubleBufferedDataGridView gridApps;
        private ContextMenuStrip appGridMenu;
        private ToolStripMenuItem appCtxHeader;
        private ToolStripMenuItem appCtxBlockToggle;
        private ToolStripMenuItem appCtxCloseTcp;
        private ToolStripMenuItem appCtxHistory;
        private ToolStripMenuItem appCtxOpenFolder;
        private ToolStripMenuItem appCtxCopyInfo;
        private NetAppModel _ctxMenuTargetApp = null;
        private bool _isAppContextMenuOpen = false;

        // Sidebar Brand & Bottom Card
        private Panel pnlSidebarDivider;
        private Label lblBrandName;
        private Label lblBrandSub;
        private Label lblBy;
        private Label lblCode0003;
        private Button btnTelegram;
        private Button btnInstagram;
        private Button btnWebsite;
        private Button btnDonate;
        private BentoCard nicCard;
        private Label lblNicDot;
        private Label lblActiveAdapter;
        private Label lblActiveIp;
        private Label lblSessionData;
        private List<Button> navButtons = new List<Button>();

        private System.Windows.Forms.Timer loopTimer;
        private NotifyIcon notifyIcon;
        private TaskbarWidgetForm taskbarWidget;

        private long prevBytesRx = 0;
        private long prevBytesTx = 0;
        private DateTime prevTime = DateTime.MinValue;
        private double totalSessionRxMb = 0.0;
        private double totalSessionTxMb = 0.0;
        private float peakDlKbSec = 0f;
        private float peakUlKbSec = 0f;

        private ulong prevIdle = 0;
        private ulong prevKernel = 0;
        private ulong prevUser = 0;
        private bool isFirstCpu = true;

        private List<NetAppModel> currentAppList = new List<NetAppModel>();
        private readonly bool _startMinimized = false;
        private bool _allowShowForm = true;

        public MainForm() : this(false)
        {
        }

        public MainForm(bool startMinimized)
        {
            _startMinimized = startMinimized;
            _allowShowForm = !startMinimized;

            I18n.LoadPreference();

            bool isDark = false;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\speedthree", false))
                {
                    if (key != null)
                    {
                        object objDark = key.GetValue("ThemeDark");
                        if (objDark != null) isDark = Convert.ToInt32(objDark) == 1;
                    }
                }
            }
            catch { }

            currentTheme = isDark ? ThemePalette.Dark() : ThemePalette.Light();

            InitializeComponent();
            ApplyThemeToAll(currentTheme);
            ApplyLanguageToAll();
            InitializeTray();

            taskbarWidget = new TaskbarWidgetForm(new Action(RestoreFromTray));
            taskbarWidget.ApplyTheme(currentTheme);
            taskbarWidget.ApplyLanguage();
            taskbarWidget.Show();

            loopTimer = new System.Windows.Forms.Timer();
            loopTimer.Interval = 1000;
            loopTimer.Tick += new EventHandler(OnTimerTick);
            loopTimer.Start();

            UpgradeAutoStartArgumentIfNeeded();
            ThreadPool.QueueUserWorkItem(delegate { FirewallManager.Instance.SyncWfpRules(); });
            RefreshAll();
            ScheduleStartupUpdateCheck();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (currentTheme != null)
            {
                NativeMethods.ApplyDarkTitleBar(this.Handle, currentTheme.IsDark);
            }
        }

        protected override void SetVisibleCore(bool value)
        {
            if (_startMinimized && !_allowShowForm)
            {
                if (!this.IsHandleCreated)
                {
                    CreateHandle();
                }
                value = false;
            }
            base.SetVisibleCore(value);
        }

        private void InitializeTray()
        {
            notifyIcon = new NotifyIcon();
            notifyIcon.Visible = true;
            notifyIcon.Text = "speedthree - Monitoring Network";
            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.ico");
                if (File.Exists(iconPath))
                {
                    notifyIcon.Icon = new Icon(iconPath);
                }
                else
                {
                    notifyIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                }
            }
            catch { }

            ContextMenuStrip menu = new ContextMenuStrip();
            trayItemOpen = new ToolStripMenuItem(I18n.T("نمایش داشبورد speedthree", "Open speedthree Dashboard"));
            trayItemOpen.Click += delegate { RestoreFromTray(); };

            trayItemWidget = new ToolStripMenuItem(I18n.T("تغییر وضعیت ویجت تسک‌بار", "Toggle Taskbar Widget"));
            trayItemWidget.Click += delegate {
                if (taskbarWidget.Visible) taskbarWidget.Hide(); else taskbarWidget.Show();
            };

            trayItemExit = new ToolStripMenuItem(I18n.T("خروج از برنامه", "Exit Application"));
            trayItemExit.Click += delegate {
                notifyIcon.Visible = false;
                UsageHistoryDb.Instance.SaveToDisk(true);
                Application.Exit();
            };

            menu.Items.Add(trayItemOpen);
            menu.Items.Add(trayItemWidget);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(trayItemExit);

            notifyIcon.ContextMenuStrip = menu;
            notifyIcon.DoubleClick += delegate { RestoreFromTray(); };

            UpdateTrayIcon(false, false, 0, 0);
        }

        private void UpdateTrayIcon(bool dlActive, bool ulActive, float dlKb, float ulKb)
        {
            try
            {
                using (Bitmap bmp = new Bitmap(16, 16))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);

                    Color dlCol = dlActive ? Color.FromArgb(37, 99, 235) : Color.FromArgb(148, 163, 184);
                    using (SolidBrush brush = new SolidBrush(dlCol))
                    {
                        PointF[] downArrow = new PointF[] {
                            new PointF(2, 2), new PointF(5, 2),
                            new PointF(5, 7), new PointF(7, 7),
                            new PointF(3.5f, 13),
                            new PointF(0, 7), new PointF(2, 7)
                        };
                        g.FillPolygon(brush, downArrow);
                    }

                    Color ulCol = ulActive ? Color.FromArgb(124, 58, 237) : Color.FromArgb(148, 163, 184);
                    using (SolidBrush brush = new SolidBrush(ulCol))
                    {
                        PointF[] upArrow = new PointF[] {
                            new PointF(12.5f, 2),
                            new PointF(16, 8), new PointF(14, 8),
                            new PointF(14, 13), new PointF(11, 13),
                            new PointF(11, 8), new PointF(9, 8)
                        };
                        g.FillPolygon(brush, upArrow);
                    }

                    IntPtr hIcon = bmp.GetHicon();
                    Icon newIcon = Icon.FromHandle(hIcon);
                    Icon oldIcon = notifyIcon.Icon;
                    notifyIcon.Icon = (Icon)newIcon.Clone();
                    NativeMethods.DestroyIcon(hIcon);
                    if (oldIcon != null) oldIcon.Dispose();
                }

                string dlStr = dlKb >= 1024 ? string.Format("{0:0.0} MB/s", dlKb / 1024.0) : string.Format("{0:0} KB/s", dlKb);
                string ulStr = ulKb >= 1024 ? string.Format("{0:0.0} MB/s", ulKb / 1024.0) : string.Format("{0:0} KB/s", ulKb);
                string tip = string.Format("speedthree: ↓ {0} | ↑ {1}", dlStr, ulStr);
                if (tip.Length > 63) tip = tip.Substring(0, 63);
                notifyIcon.Text = tip;
            }
            catch { }
        }

        public void RestoreFromTray()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(RestoreFromTray));
                return;
            }

            _allowShowForm = true;

            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }

            if (!this.Visible)
            {
                this.Show();
            }

            NativeMethods.ShowWindow(this.Handle, NativeMethods.SW_RESTORE);
            UpdateAllResponsiveLayouts();
            this.BringToFront();
            this.Activate();

            bool prevTopMost = this.TopMost;
            if (!prevTopMost)
            {
                this.TopMost = true;
                this.TopMost = false;
            }

            NativeMethods.SetForegroundWindow(this.Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateAllResponsiveLayouts();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
            }
            UpdateAllResponsiveLayouts();
            if (masterLayout != null) masterLayout.Invalidate(true);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (taskbarWidget != null) taskbarWidget.SavePosition();
            UsageHistoryDb.Instance.SaveToDisk(true);
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                notifyIcon.ShowBalloonTip(
                    1200,
                    I18n.T("speedthree فعال است", "speedthree Active"),
                    I18n.T("پایش ترافیک در پس‌زمینه و نوار وظیفه ادامه دارد.", "Monitoring continues directly on your taskbar."),
                    ToolTipIcon.Info);
            }
            else
            {
                if (notifyIcon != null) notifyIcon.Visible = false;
                base.OnFormClosing(e);
            }
        }

        private void InitializeComponent()
        {
            this.Text = "speedthree - Bento Intelligence Dashboard";
            this.Size = new Size(1260, 840);
            this.MinimumSize = new Size(1060, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9f);
            this.DoubleBuffered = true;

            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.ico");
                if (File.Exists(iconPath))
                {
                    this.Icon = new Icon(iconPath);
                }
                else
                {
                    this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                }
            }
            catch
            {
                try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            }

            // ==========================================
            // 1. LEFT SIDEBAR
            // ==========================================
            pnlSidebar = new Panel();
            pnlSidebar.Dock = DockStyle.Left;
            pnlSidebar.Width = 230;
            pnlSidebar.Padding = new Padding(18, 16, 18, 12);

            // Brand Header (Icon + App Name Only)
            Panel brandBox = new Panel();
            brandBox.Dock = DockStyle.Top;
            brandBox.Height = 46;
            brandBox.Padding = new Padding(0, 0, 0, 4);

            PictureBox picLogo = new PictureBox();
            picLogo.Size = new Size(30, 30);
            picLogo.Location = new Point(2, 6);
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.ico");
                if (File.Exists(iconPath))
                {
                    using (Icon ico = new Icon(iconPath, 32, 32))
                    {
                        picLogo.Image = ico.ToBitmap();
                    }
                }
                else
                {
                    using (Icon ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    {
                        if (ico != null) picLogo.Image = ico.ToBitmap();
                    }
                }
            }
            catch { }

            if (picLogo.Image != null)
            {
                brandBox.Controls.Add(picLogo);
            }
            else
            {
                Label lblLogo = new Label();
                lblLogo.Text = "◉";
                lblLogo.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
                lblLogo.ForeColor = Color.FromArgb(37, 99, 235);
                lblLogo.Location = new Point(2, 6);
                lblLogo.Size = new Size(32, 32);
                lblLogo.TextAlign = ContentAlignment.MiddleCenter;
                brandBox.Controls.Add(lblLogo);
            }

            lblBrandName = new Label();
            lblBrandName.Text = "speedthree";
            lblBrandName.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            lblBrandName.Location = new Point(38, 6);
            lblBrandName.AutoSize = true;
            brandBox.Controls.Add(lblBrandName);

            // Subtle divider between brand header and navigation
            pnlSidebarDivider = new Panel();
            pnlSidebarDivider.Dock = DockStyle.Top;
            pnlSidebarDivider.Height = 1;

            // Nav Panel (Directly below brand header)
            Panel navPanel = new Panel();
            navPanel.Dock = DockStyle.Top;
            navPanel.Height = 272;
            navPanel.Padding = new Padding(0, 12, 0, 0);

            AddNavButton(navPanel, "Dashboard", "📊", 12, true);
            AddNavButton(navPanel, "History", "📜", 54, false);
            AddNavButton(navPanel, "My IP", "🌐", 96, false);
            AddNavButton(navPanel, "Firewall", "🛡", 138, false);
            AddNavButton(navPanel, "DNS", "🌍", 180, false);
            AddNavButton(navPanel, "Settings", "⚙", 222, false);

            // Community Links + Support / Donate Footer (Above Active Connection card)
            Panel communityBox = new Panel();
            communityBox.Dock = DockStyle.Bottom;
            communityBox.Height = 84;
            communityBox.Padding = new Padding(0, 4, 0, 6);

            btnTelegram = CreateSocialButton(CreateTelegramLogo(24), "Telegram: @zerozerozerotreebot\nhttps://t.me/zerozerozerotreebot", "https://t.me/zerozerozerotreebot");
            btnTelegram.Location = new Point(26, 2);
            communityBox.Controls.Add(btnTelegram);

            btnInstagram = CreateSocialButton(CreateInstagramLogo(24), "Instagram: @te0003am\nhttps://instagram.com/te0003am", "https://instagram.com/te0003am");
            btnInstagram.Location = new Point(79, 2);
            communityBox.Controls.Add(btnInstagram);

            btnWebsite = CreateSocialButton(CreateWebGlobeLogo(24), "Website: speed.ali0003.ir\nhttps://speed.ali0003.ir", "https://speed.ali0003.ir");
            btnWebsite.Location = new Point(132, 2);
            communityBox.Controls.Add(btnWebsite);

            btnDonate = new Button();
            btnDonate.Text = " " + I18n.T("حمایت مالی", "Support / Donate");
            btnDonate.Font = I18n.UIFont(8.75f, FontStyle.Bold);
            btnDonate.UseCompatibleTextRendering = true;
            btnDonate.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnDonate.ImageAlign = ContentAlignment.MiddleCenter;
            btnDonate.TextAlign = ContentAlignment.MiddleCenter;
            btnDonate.Size = new Size(186, 32);
            btnDonate.Location = new Point(4, 44);
            btnDonate.FlatStyle = FlatStyle.Flat;
            btnDonate.FlatAppearance.BorderSize = 1;
            btnDonate.Cursor = Cursors.Hand;
            btnDonate.Click += delegate {
                OpenBrowserUrl("https://daramet.com/aliziaee1382");
            };
            ToolTip tipDonate = new ToolTip();
            tipDonate.AutoPopDelay = 6000;
            tipDonate.InitialDelay = 250;
            tipDonate.ReshowDelay = 200;
            tipDonate.ShowAlways = true;
            tipDonate.SetToolTip(btnDonate, "https://daramet.com/aliziaee1382");
            communityBox.Controls.Add(btnDonate);

            // Adapter Status Bento Box
            nicCard = new BentoCard();
            nicCard.Dock = DockStyle.Bottom;
            nicCard.Height = 108;
            nicCard.Padding = new Padding(12);

            lblNicDot = new Label();
            lblNicDot.Text = "● ACTIVE CONNECTION";
            lblNicDot.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            lblNicDot.ForeColor = Color.FromArgb(16, 185, 129);
            lblNicDot.Location = new Point(12, 10);
            lblNicDot.AutoSize = true;
            nicCard.Controls.Add(lblNicDot);

            lblActiveAdapter = new Label();
            lblActiveAdapter.Text = "Detecting...";
            lblActiveAdapter.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblActiveAdapter.Location = new Point(10, 31);
            lblActiveAdapter.AutoSize = true;
            lblActiveAdapter.MaximumSize = new Size(176, 20);
            lblActiveAdapter.AutoEllipsis = true;
            nicCard.Controls.Add(lblActiveAdapter);

            lblActiveIp = new Label();
            lblActiveIp.Text = "IP: Scanning";
            lblActiveIp.Font = new Font("Segoe UI", 8f);
            lblActiveIp.Location = new Point(11, 54);
            lblActiveIp.AutoSize = true;
            nicCard.Controls.Add(lblActiveIp);

            lblSessionData = new Label();
            lblSessionData.Text = "Total Session: 0 MB";
            lblSessionData.Font = new Font("Segoe UI", 7.5f);
            lblSessionData.Location = new Point(11, 76);
            lblSessionData.AutoSize = true;
            nicCard.Controls.Add(lblSessionData);

            // Very Bottom Footer: By 0003 & Version
            Panel footerMetaBox = new Panel();
            footerMetaBox.Dock = DockStyle.Bottom;
            footerMetaBox.Height = 52;
            footerMetaBox.Padding = new Padding(0, 6, 0, 0);

            FlowLayoutPanel pnlAuthor = new FlowLayoutPanel();
            pnlAuthor.AutoSize = true;
            pnlAuthor.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            pnlAuthor.FlowDirection = FlowDirection.LeftToRight;
            pnlAuthor.WrapContents = false;
            pnlAuthor.Margin = new Padding(0);
            pnlAuthor.Padding = new Padding(0);

            lblBy = new Label();
            lblBy.Text = "By";
            lblBy.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            lblBy.Margin = new Padding(0, 6, 3, 0);
            lblBy.AutoSize = true;
            pnlAuthor.Controls.Add(lblBy);

            lblCode0003 = new Label();
            lblCode0003.Text = "0003";
            lblCode0003.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            lblCode0003.Margin = new Padding(0, 0, 0, 0);
            lblCode0003.AutoSize = true;
            pnlAuthor.Controls.Add(lblCode0003);

            footerMetaBox.Controls.Add(pnlAuthor);
            footerMetaBox.Resize += delegate {
                pnlAuthor.Location = new Point(Math.Max(0, (footerMetaBox.ClientSize.Width - pnlAuthor.Width) / 2), 6);
            };
            pnlAuthor.Resize += delegate {
                pnlAuthor.Location = new Point(Math.Max(0, (footerMetaBox.ClientSize.Width - pnlAuthor.Width) / 2), 6);
            };

            lblBrandSub = new Label();
            lblBrandSub.Text = "version : " + GetAppVersionString();
            lblBrandSub.Font = new Font("Segoe UI", 7.8f);
            lblBrandSub.Dock = DockStyle.Bottom;
            lblBrandSub.Height = 18;
            lblBrandSub.TextAlign = ContentAlignment.MiddleCenter;
            footerMetaBox.Controls.Add(lblBrandSub);

            // WinForms DockStyle order (highest Z-order docks closest to edge):
            // Top: brandBox (outermost top) -> pnlSidebarDivider -> navPanel (innermost top)
            // Bottom: footerMetaBox (very bottom) -> nicCard -> communityBox
            pnlSidebar.Controls.Add(navPanel);
            pnlSidebar.Controls.Add(pnlSidebarDivider);
            pnlSidebar.Controls.Add(brandBox);
            pnlSidebar.Controls.Add(communityBox);
            pnlSidebar.Controls.Add(nicCard);
            pnlSidebar.Controls.Add(footerMetaBox);
            this.Controls.Add(pnlSidebar);

            // ==========================================
            // 2. MAIN BODY
            // ==========================================
            pnlMain = new DoubleBufferedPanel();
            pnlMain.Dock = DockStyle.Fill;
            pnlMain.Padding = new Padding(24, 14, 24, 16);
            this.Controls.Add(pnlMain);
            pnlMain.BringToFront();

            // Views Container for switching between Dashboard and My IP
            pnlViewsContainer = new DoubleBufferedPanel();
            pnlViewsContainer.Dock = DockStyle.Fill;
            pnlMain.Controls.Add(pnlViewsContainer);

            // Row 0: Pinned Top Header & Action Buttons
            topHeaderPanel = new Panel();
            topHeaderPanel.Dock = DockStyle.Top;
            topHeaderPanel.Height = 52;
            topHeaderPanel.Margin = new Padding(0);
            pnlMain.Controls.Add(topHeaderPanel);
            topHeaderPanel.SendToBack();

            // 3-Row Master Layout for Dashboard
            masterLayout = new DoubleBufferedTableLayout();
            masterLayout.Dock = DockStyle.Fill;
            masterLayout.ColumnCount = 1;
            masterLayout.RowCount = 3;
            masterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            masterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 138f));  // Row 0: 3 Bento Cards
            masterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 145f));  // Row 1: Bandwidth Bar Chart
            masterLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));   // Row 2: Applications Table
            pnlViewsContainer.Controls.Add(masterLayout);

            // Left Side: Breadcrumb & Title
            Panel pnlTopLeft = new Panel();
            pnlTopLeft.Dock = DockStyle.Fill;
            pnlTopLeft.Padding = new Padding(0, 0, 12, 0);

            lblPageBreadcrumb = new Label();
            lblPageBreadcrumb.Text = "Telemetry > Network Traffic";
            lblPageBreadcrumb.Font = new Font("Segoe UI", 7.5f);
            lblPageBreadcrumb.Location = new Point(2, 2);
            lblPageBreadcrumb.AutoSize = true;
            pnlTopLeft.Controls.Add(lblPageBreadcrumb);

            lblPageTitle = new Label();
            lblPageTitle.Text = "Network Summary";
            lblPageTitle.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            lblPageTitle.Location = new Point(0, 16);
            lblPageTitle.AutoSize = true;
            pnlTopLeft.Controls.Add(lblPageTitle);

            // pnlTopLeft will be added after pnlTopRight to preserve DockStyle.Fill

            // Right Side: Action Buttons Flow
            pnlTopRight = new FlowLayoutPanel();
            pnlTopRight.Dock = DockStyle.Right;
            pnlTopRight.AutoSize = true;
            pnlTopRight.FlowDirection = FlowDirection.LeftToRight;
            pnlTopRight.WrapContents = false;
            pnlTopRight.Padding = new Padding(0, 8, 0, 0);

            lblSearchIcon = new Label();
            lblSearchIcon.Text = "🔍";
            lblSearchIcon.Font = new Font("Segoe UI", 9f);
            lblSearchIcon.Margin = new Padding(0, 7, 2, 0);
            lblSearchIcon.AutoSize = true;
            pnlTopRight.Controls.Add(lblSearchIcon);

            txtSearch = new TextBox();
            txtSearch.Size = new Size(145, 26);
            txtSearch.BorderStyle = BorderStyle.FixedSingle;
            txtSearch.Margin = new Padding(0, 5, 8, 0);
            txtSearch.Text = "";
            txtSearch.HandleCreated += delegate { ApplySearchPlaceholder(); };
            txtSearch.TextChanged += delegate { ApplyFilterToGrid(); };
            pnlTopRight.Controls.Add(txtSearch);

            btnSpeedtest = CreatePillButton("⚡ Speedtest", Color.FromArgb(224, 242, 254), Color.FromArgb(3, 105, 161));
            btnSpeedtest.AutoSize = true;
            btnSpeedtest.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnSpeedtest.MinimumSize = new Size(34, 30);
            btnSpeedtest.Height = 30;
            btnSpeedtest.Padding = new Padding(8, 2, 8, 2);
            btnSpeedtest.Margin = new Padding(0, 3, 6, 0);
            btnSpeedtest.Click += delegate { OpenBrowserUrl("https://www.speedtest.net/"); };
            ToolTip tipSpeed = new ToolTip();
            tipSpeed.SetToolTip(btnSpeedtest, "https://www.speedtest.net/");
            pnlTopRight.Controls.Add(btnSpeedtest);

            btnAdmin = CreatePillButton(IsAdmin() ? " Admin" : " Run as Admin", 
                IsAdmin() ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 243, 199), 
                IsAdmin() ? Color.FromArgb(22, 101, 52) : Color.FromArgb(180, 83, 9));
            btnAdmin.UseCompatibleTextRendering = true;
            btnAdmin.Image = UiDraw.CreateShieldIcon(btnAdmin.ForeColor);
            btnAdmin.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnAdmin.ImageAlign = ContentAlignment.MiddleCenter;
            btnAdmin.AutoSize = true;
            btnAdmin.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnAdmin.MinimumSize = new Size(34, 30);
            btnAdmin.Height = 30;
            btnAdmin.Padding = new Padding(8, 3, 8, 3);
            btnAdmin.Margin = new Padding(0, 3, 5, 0);
            if (!IsAdmin())
            {
                btnAdmin.Click += delegate { ElevateToAdmin(); };
            }
            pnlTopRight.Controls.Add(btnAdmin);

            btnThemeToggle = CreatePillButton(currentTheme.IsDark ? "☀️ Light Mode" : "🌙 Dark Mode", Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnThemeToggle.AutoSize = true;
            btnThemeToggle.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnThemeToggle.MinimumSize = new Size(34, 30);
            btnThemeToggle.Height = 30;
            btnThemeToggle.Padding = new Padding(8, 2, 8, 2);
            btnThemeToggle.Margin = new Padding(0, 3, 5, 0);
            btnThemeToggle.Click += delegate { ToggleTheme(); };
            pnlTopRight.Controls.Add(btnThemeToggle);

            btnToggleWidget = CreatePillButton("📌 Taskbar", Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnToggleWidget.AutoSize = true;
            btnToggleWidget.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnToggleWidget.MinimumSize = new Size(34, 30);
            btnToggleWidget.Height = 30;
            btnToggleWidget.Padding = new Padding(8, 2, 8, 2);
            btnToggleWidget.Margin = new Padding(0, 3, 5, 0);
            btnToggleWidget.Click += delegate {
                if (taskbarWidget.Visible) taskbarWidget.Hide(); else taskbarWidget.Show();
            };
            pnlTopRight.Controls.Add(btnToggleWidget);

            btnRefresh = CreatePillButton("🔄 Refresh", Color.FromArgb(37, 99, 235), Color.White);
            btnRefresh.AutoSize = true;
            btnRefresh.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnRefresh.MinimumSize = new Size(34, 30);
            btnRefresh.Height = 30;
            btnRefresh.Padding = new Padding(8, 2, 8, 2);
            btnRefresh.Margin = new Padding(0, 3, 5, 0);
            btnRefresh.Click += delegate {
                if (currentNavIndex == 2)
                {
                    FetchMyIpAsync(true);
                }
                else if (currentNavIndex == 1)
                {
                    RefreshHistoryDashboard();
                }
                else if (currentNavIndex == 3)
                {
                    RefreshFirewallView();
                }
                else if (currentNavIndex == 4)
                {
                    RefreshDnsView();
                }
                else
                {
                    RefreshAll();
                }
            };
            pnlTopRight.Controls.Add(btnRefresh);


            topHeaderPanel.Controls.Add(pnlTopRight);
            topHeaderPanel.Controls.Add(pnlTopLeft);
            pnlTopRight.BringToFront();
            pnlTopLeft.SendToBack();

            // ==========================================
            // ROW 0: 3 BENTO METRIC CARDS
            // ==========================================
            rowCards = new DoubleBufferedTableLayout();
            rowCards.Dock = DockStyle.Fill;
            rowCards.Margin = new Padding(0, 6, 0, 6);
            rowCards.ColumnCount = 3;
            rowCards.RowCount = 1;
            rowCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            rowCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            rowCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));

            // Card 1: Download
            cardDl = new BentoCard();
            cardDl.Dock = DockStyle.Fill;
            cardDl.Margin = new Padding(0, 0, 8, 0);

            lblDlTitle = CreateCardHeader("TOTAL DOWNLOAD", 14, 12);
            cardDl.Controls.Add(lblDlTitle);

            lblDlValue = new Label();
            lblDlValue.Text = "0.0 KB/s";
            lblDlValue.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            lblDlValue.Location = new Point(12, 34);
            lblDlValue.AutoSize = true;
            cardDl.Controls.Add(lblDlValue);

            lblDlSub = new Label();
            lblDlSub.Text = "▲ Peak: 0.0 KB/s";
            lblDlSub.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            lblDlSub.Location = new Point(14, 76);
            lblDlSub.AutoSize = true;
            cardDl.Controls.Add(lblDlSub);

            donutDl = new DonutProgress();
            donutDl.Size = new Size(58, 58);
            donutDl.Location = new Point(190, 26);
            donutDl.Value = 0;
            cardDl.Controls.Add(donutDl);

            rowCards.Controls.Add(cardDl, 0, 0);

            // Card 2: Upload
            cardUl = new BentoCard();
            cardUl.Dock = DockStyle.Fill;
            cardUl.Margin = new Padding(4, 0, 4, 0);

            lblUlTitle = CreateCardHeader("TOTAL UPLOAD", 14, 12);
            cardUl.Controls.Add(lblUlTitle);

            lblUlValue = new Label();
            lblUlValue.Text = "0.0 KB/s";
            lblUlValue.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            lblUlValue.Location = new Point(12, 34);
            lblUlValue.AutoSize = true;
            cardUl.Controls.Add(lblUlValue);

            lblUlSub = new Label();
            lblUlSub.Text = "▲ Peak: 0.0 KB/s";
            lblUlSub.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            lblUlSub.Location = new Point(14, 76);
            lblUlSub.AutoSize = true;
            cardUl.Controls.Add(lblUlSub);

            lblTcpCount = new Label();
            lblTcpCount.Text = "● TCP: 0 sockets";
            lblTcpCount.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            lblTcpCount.Location = new Point(160, 34);
            lblTcpCount.AutoSize = true;
            cardUl.Controls.Add(lblTcpCount);

            lblUdpCount = new Label();
            lblUdpCount.Text = "● UDP: 0 sockets";
            lblUdpCount.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            lblUdpCount.Location = new Point(160, 56);
            lblUdpCount.AutoSize = true;
            cardUl.Controls.Add(lblUdpCount);

            rowCards.Controls.Add(cardUl, 1, 0);

            // Card 3: Hardware
            cardSys = new BentoCard();
            cardSys.Dock = DockStyle.Fill;
            cardSys.Margin = new Padding(8, 0, 0, 0);

            lblSysTitle = CreateCardHeader("SYSTEM HARDWARE LOAD", 14, 12);
            cardSys.Controls.Add(lblSysTitle);

            lblCpuValue = new Label();
            lblCpuValue.Text = "CPU: 0%";
            lblCpuValue.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            lblCpuValue.Location = new Point(14, 34);
            lblCpuValue.AutoSize = true;
            cardSys.Controls.Add(lblCpuValue);

            progCpu = new ModernProgressBar();
            progCpu.Location = new Point(80, 37);
            progCpu.Size = new Size(160, 10);
            cardSys.Controls.Add(progCpu);

            lblRamValue = new Label();
            lblRamValue.Text = "RAM: 0%";
            lblRamValue.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            lblRamValue.Location = new Point(14, 58);
            lblRamValue.AutoSize = true;
            cardSys.Controls.Add(lblRamValue);

            progRam = new ModernProgressBar();
            progRam.Location = new Point(80, 61);
            progRam.Size = new Size(160, 10);
            cardSys.Controls.Add(progRam);

            lblSysSub = new Label();
            lblSysSub.Text = "All cores & memory active";
            lblSysSub.Font = new Font("Segoe UI", 7.5f);
            lblSysSub.Location = new Point(14, 80);
            lblSysSub.AutoSize = true;
            cardSys.Controls.Add(lblSysSub);

            rowCards.Controls.Add(cardSys, 2, 0);
            masterLayout.Controls.Add(rowCards, 0, 0);

            // ==========================================
            // ROW 1: BANDWIDTH FLOW BAR CHART
            // ==========================================
            chartCard = new BentoCard();
            chartCard.Dock = DockStyle.Fill;
            chartCard.Margin = new Padding(0, 6, 0, 6);
            chartCard.Padding = new Padding(14, 10, 14, 8);

            Panel chartHeader = new Panel();
            chartHeader.Dock = DockStyle.Top;
            chartHeader.Height = 24;

            lblChartTitle = new Label();
            lblChartTitle.Text = "BANDWIDTH ACTIVITY (30S FLOW)";
            lblChartTitle.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            lblChartTitle.Location = new Point(0, 2);
            lblChartTitle.AutoSize = true;
            chartHeader.Controls.Add(lblChartTitle);

            lblPeakBanner = new Label();
            lblPeakBanner.Text = "Live Speed: 0 KB/s";
            lblPeakBanner.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            lblPeakBanner.Location = new Point(740, 2);
            lblPeakBanner.AutoSize = true;
            chartHeader.Controls.Add(lblPeakBanner);

            chartCard.Controls.Add(chartHeader);

            barChart = new BentoBarChart();
            barChart.Dock = DockStyle.Fill;
            chartCard.Controls.Add(barChart);
            barChart.BringToFront();

            masterLayout.Controls.Add(chartCard, 0, 1);

            // ==========================================
            // ROW 2: APPLICATIONS TABLE
            // ==========================================
            tableCard = new BentoCard();
            tableCard.Dock = DockStyle.Fill;
            tableCard.Margin = new Padding(0, 6, 0, 0);
            tableCard.Padding = new Padding(14, 10, 14, 10);

            Panel tableToolbar = new Panel();
            tableToolbar.Dock = DockStyle.Top;
            tableToolbar.Height = 30;

            lblCount = new Label();
            lblCount.Text = "Network-Active Applications";
            lblCount.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblCount.Location = new Point(0, 2);
            lblCount.AutoSize = true;
            tableToolbar.Controls.Add(lblCount);

            chkInternetOnly = new CheckBox();
            chkInternetOnly.Text = "Exclude Localhost (Internet Only)";
            chkInternetOnly.Checked = true;
            chkInternetOnly.Location = new Point(660, 2);
            chkInternetOnly.AutoSize = true;
            chkInternetOnly.CheckedChanged += delegate { ApplyFilterToGrid(); };
            tableToolbar.Controls.Add(chkInternetOnly);

            tableCard.Controls.Add(tableToolbar);

            gridApps = new DoubleBufferedDataGridView();
            gridApps.Dock = DockStyle.Fill;
            gridApps.AllowUserToAddRows = false;
            gridApps.AllowUserToDeleteRows = false;
            gridApps.ReadOnly = true;
            gridApps.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridApps.MultiSelect = false;
            gridApps.RowHeadersVisible = false;
            gridApps.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridApps.BorderStyle = BorderStyle.None;
            gridApps.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            gridApps.EnableHeadersVisualStyles = false;
            gridApps.ShowCellToolTips = true;

            DataGridViewImageColumn colIcon = new DataGridViewImageColumn();
            colIcon.Name = "Icon";
            colIcon.HeaderText = "";
            colIcon.Width = 32;
            colIcon.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            colIcon.ImageLayout = DataGridViewImageCellLayout.Zoom;
            gridApps.Columns.Add(colIcon);

            gridApps.Columns.Add("Name", "Application");
            gridApps.Columns.Add("PID", "PID");
            gridApps.Columns.Add("DlSpeed", "DL Speed");
            gridApps.Columns.Add("UlSpeed", "UL Speed");
            gridApps.Columns.Add("Proto", "Protocol");
            gridApps.Columns.Add("Sockets", "Sockets");
            gridApps.Columns.Add("State", "Status");
            gridApps.Columns.Add("Memory", "RAM Usage");
            gridApps.Columns.Add("Remote", "Remote Servers & Endpoints");

            gridApps.Columns["Name"].FillWeight = 18;
            gridApps.Columns["Name"].MinimumWidth = 90;
            gridApps.Columns["PID"].FillWeight = 8;
            gridApps.Columns["PID"].MinimumWidth = 50;
            gridApps.Columns["DlSpeed"].FillWeight = 11;
            gridApps.Columns["DlSpeed"].MinimumWidth = 75;
            gridApps.Columns["UlSpeed"].FillWeight = 11;
            gridApps.Columns["UlSpeed"].MinimumWidth = 75;
            gridApps.Columns["Proto"].FillWeight = 8;
            gridApps.Columns["Proto"].MinimumWidth = 45;
            gridApps.Columns["Sockets"].FillWeight = 9;
            gridApps.Columns["Sockets"].MinimumWidth = 55;
            gridApps.Columns["State"].FillWeight = 10;
            gridApps.Columns["State"].MinimumWidth = 70;
            gridApps.Columns["Memory"].FillWeight = 10;
            gridApps.Columns["Memory"].MinimumWidth = 65;
            gridApps.Columns["Remote"].FillWeight = 24;
            gridApps.Columns["Remote"].MinimumWidth = 110;

            InitializeAppGridContextMenu();

            tableCard.Controls.Add(gridApps);
            gridApps.BringToFront();

            masterLayout.Controls.Add(tableCard, 0, 2);

            // Hook responsive layout handlers
            cardDl.Resize += delegate { UpdateDlCardLayout(); };
            cardUl.Resize += delegate { UpdateUlCardLayout(); };
            cardSys.Resize += delegate { UpdateSysCardLayout(); };
            chartCard.Resize += delegate { UpdatePeakBannerLayout(); };
            tableCard.Resize += delegate { UpdateTableToolbarLayout(); };

            // Initialize dedicated My IP View
            BuildMyIpView();
            pnlViewsContainer.Controls.Add(myIpView);
            myIpView.Visible = false;

            // Initialize dedicated History View
            BuildHistoryView();
            pnlViewsContainer.Controls.Add(historyView);
            historyView.Visible = false;

            // Initialize dedicated Firewall View
            BuildFirewallView();
            pnlViewsContainer.Controls.Add(firewallView);
            firewallView.Visible = false;

            // Initialize dedicated DNS View
            BuildDnsView();
            pnlViewsContainer.Controls.Add(dnsView);
            dnsView.Visible = false;

            // Initialize dedicated Settings View
            BuildSettingsView();
            pnlViewsContainer.Controls.Add(settingsView);
            settingsView.Visible = false;
        }

        private void UpdateAllResponsiveLayouts()
        {
            UpdateDlCardLayout();
            UpdateUlCardLayout();
            UpdateSysCardLayout();
            UpdatePeakBannerLayout();
            UpdateTableToolbarLayout();
            UpdateMyIpHeaderActionsLayout();
        }

        private void UpdateDlCardLayout()
        {
            if (cardDl == null || donutDl == null) return;
            donutDl.Location = new Point(Math.Max(10, cardDl.ClientSize.Width - donutDl.Width - 14), 26);
        }

        private void UpdateUlCardLayout()
        {
            if (cardUl == null || lblTcpCount == null || lblUdpCount == null) return;
            int w = cardUl.ClientSize.Width;
            if (w >= 240)
            {
                lblTcpCount.Location = new Point(w - lblTcpCount.PreferredWidth - 14, 34);
                lblUdpCount.Location = new Point(w - lblUdpCount.PreferredWidth - 14, 56);
            }
            else
            {
                lblTcpCount.Location = new Point(14, 96);
                lblUdpCount.Location = new Point(Math.Min(w - lblUdpCount.PreferredWidth - 10, 14 + lblTcpCount.PreferredWidth + 12), 96);
            }
        }

        private void UpdateSysCardLayout()
        {
            if (cardSys == null || progCpu == null || progRam == null) return;
            int barWidth = Math.Max(30, cardSys.ClientSize.Width - 85 - 16);
            progCpu.Location = new Point(80, 37);
            progCpu.Size = new Size(barWidth, 10);
            progRam.Location = new Point(80, 61);
            progRam.Size = new Size(barWidth, 10);
        }

        private void UpdatePeakBannerLayout()
        {
            if (chartCard == null || lblPeakBanner == null) return;
            int chartHeaderWidth = chartCard.ClientSize.Width - 28;
            lblPeakBanner.Location = new Point(Math.Max(120, chartHeaderWidth - lblPeakBanner.PreferredWidth - 4), 2);
        }

        private void UpdateTableToolbarLayout()
        {
            if (tableCard == null || chkInternetOnly == null) return;
            int tableToolbarWidth = tableCard.ClientSize.Width - 28;
            chkInternetOnly.Location = new Point(Math.Max(120, tableToolbarWidth - chkInternetOnly.PreferredSize.Width - 4), 3);
        }

        private void AddNavButton(Panel parent, string title, string icon, int y, bool isActive)
        {
            int index = navButtons.Count;
            Button btn = new Button();
            btn.Text = "  " + icon + "   " + title;
            btn.Font = new Font("Segoe UI", 9f, isActive ? FontStyle.Bold : FontStyle.Regular);
            btn.TextAlign = ContentAlignment.MiddleLeft;
            btn.Size = new Size(194, 38);
            btn.Location = new Point(0, y);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Cursor = Cursors.Hand;
            btn.Paint += delegate(object s, PaintEventArgs pe)
            {
                if (index == currentNavIndex && currentTheme != null)
                {
                    using (SolidBrush pill = new SolidBrush(currentTheme.AccentBlue))
                    {
                        pe.Graphics.FillRectangle(pill, 0, 7, 3, btn.Height - 14);
                    }
                }
            };
            btn.Click += delegate { SelectNavTab(index); };
            parent.Controls.Add(btn);
            navButtons.Add(btn);
        }

        private void SelectNavTab(int index)
        {
            currentNavIndex = index;

            // Update Nav Buttons styling
            Color navHoverBg = currentTheme.IsDark ? Color.FromArgb(26, 32, 46) : Color.FromArgb(241, 245, 249);
            for (int i = 0; i < navButtons.Count; i++)
            {
                navButtons[i].FlatAppearance.MouseOverBackColor = (i == index) ? currentTheme.ActiveNavBg : navHoverBg;
                if (i == index)
                {
                    navButtons[i].BackColor = currentTheme.ActiveNavBg;
                    navButtons[i].ForeColor = currentTheme.ActiveNavText;
                    navButtons[i].Font = I18n.UIFont(9f, FontStyle.Bold);
                }
                else
                {
                    navButtons[i].BackColor = Color.Transparent;
                    navButtons[i].ForeColor = currentTheme.InactiveNavText;
                    navButtons[i].Font = I18n.UIFont(9f, FontStyle.Regular);
                }
                navButtons[i].Invalidate();
            }

            if (index == 1) // History Tab
            {
                masterLayout.Visible = false;
                myIpView.Visible = false;
                if (firewallView != null) firewallView.Visible = false;
                if (dnsView != null) dnsView.Visible = false;
                if (settingsView != null) settingsView.Visible = false;
                historyView.Visible = true;
                historyView.BringToFront();

                lblPageBreadcrumb.Text = I18n.T("تحلیل داده‌ها > لاگ‌های پایگاه داده", "Analytics > Persistent Network Logs");
                lblPageTitle.Text = I18n.T("تاریخچه مصرف و تحلیل آماری", "Usage History & Analytics");

                txtSearch.Visible = false;
                lblSearchIcon.Visible = false;
                if (btnSpeedtest != null) btnSpeedtest.Visible = false;

                RefreshHistoryDashboard();
            }
            else if (index == 2) // My IP Tab
            {
                masterLayout.Visible = false;
                if (historyView != null) historyView.Visible = false;
                if (firewallView != null) firewallView.Visible = false;
                if (dnsView != null) dnsView.Visible = false;
                if (settingsView != null) settingsView.Visible = false;
                myIpView.Visible = true;
                myIpView.BringToFront();

                lblPageBreadcrumb.Text = I18n.T("عیب‌یابی > هویت عمومی و موقعیت سرور", "Diagnostics > Public Identity & GeoIP");
                lblPageTitle.Text = I18n.T("آدرس عمومی و موقعیت مکانی", "My Public IP & Location");

                txtSearch.Visible = false;
                lblSearchIcon.Visible = false;
                if (btnSpeedtest != null) btnSpeedtest.Visible = false;

                FetchMyIpAsync(false);
            }
            else if (index == 3) // Firewall Tab
            {
                masterLayout.Visible = false;
                if (historyView != null) historyView.Visible = false;
                myIpView.Visible = false;
                if (dnsView != null) dnsView.Visible = false;
                if (settingsView != null) settingsView.Visible = false;
                if (firewallView != null)
                {
                    firewallView.Visible = true;
                    firewallView.BringToFront();
                }

                lblPageBreadcrumb.Text = I18n.T("امنیت > کنترل دسترسی برنامه‌ها", "Security > Application Network Control");
                lblPageTitle.Text = I18n.T("دیوار آتش و مسدودسازی", "Application Firewall & Blocker");

                txtSearch.Visible = false;
                lblSearchIcon.Visible = false;
                if (btnSpeedtest != null) btnSpeedtest.Visible = false;

                RefreshFirewallView();
            }
            else if (index == 4) // DNS Tab
            {
                masterLayout.Visible = false;
                if (historyView != null) historyView.Visible = false;
                myIpView.Visible = false;
                if (firewallView != null) firewallView.Visible = false;
                if (settingsView != null) settingsView.Visible = false;
                if (dnsView != null)
                {
                    dnsView.Visible = true;
                    dnsView.BringToFront();
                }

                lblPageBreadcrumb.Text = I18n.T("شبکه > مدیریت و تست دی‌ان‌اس", "Network > DNS Switcher & Benchmark");
                lblPageTitle.Text = I18n.T("تغییر سریع دی‌ان‌اس", "DNS Switcher & Lookup");

                txtSearch.Visible = false;
                lblSearchIcon.Visible = false;
                if (btnSpeedtest != null) btnSpeedtest.Visible = false;

                RefreshDnsView();
            }
            else if (index == 5) // Settings Tab
            {
                masterLayout.Visible = false;
                if (historyView != null) historyView.Visible = false;
                myIpView.Visible = false;
                if (firewallView != null) firewallView.Visible = false;
                if (dnsView != null) dnsView.Visible = false;
                if (settingsView != null)
                {
                    settingsView.Visible = true;
                    settingsView.BringToFront();
                }

                lblPageBreadcrumb.Text = I18n.T("ترجیحات > پیکربندی برنامه", "Preferences > App Configuration");
                lblPageTitle.Text = I18n.T("تنظیمات و ترجیحات", "Settings & Preferences");

                txtSearch.Visible = false;
                lblSearchIcon.Visible = false;
                if (btnSpeedtest != null) btnSpeedtest.Visible = false;

                UpdateStartupButtonState(IsAutoStartEnabled());
            }
            else // Dashboard Tab
            {
                if (historyView != null) historyView.Visible = false;
                myIpView.Visible = false;
                if (firewallView != null) firewallView.Visible = false;
                if (dnsView != null) dnsView.Visible = false;
                if (settingsView != null) settingsView.Visible = false;
                masterLayout.Visible = true;
                masterLayout.BringToFront();

                lblPageBreadcrumb.Text = I18n.T("تله‌متری > ترافیک شبکه", "Telemetry > Network Traffic");
                lblPageTitle.Text = I18n.T("خلاصه وضعیت شبکه", "Network Summary");

                txtSearch.Visible = true;
                lblSearchIcon.Visible = true;
                if (btnSpeedtest != null) btnSpeedtest.Visible = true;
            }
        }

        private Button CreatePillButton(string text, Color bg, Color fg)
        {
            Button b = new Button();
            b.Text = text;
            b.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            b.BackColor = bg;
            b.ForeColor = fg;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Cursor = Cursors.Hand;
            return b;
        }

        private Button CreateSocialButton(Image iconImg, string tooltipText, string targetUrl)
        {
            Button b = new Button();
            b.Image = iconImg;
            b.ImageAlign = ContentAlignment.MiddleCenter;
            b.Size = new Size(38, 34);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Cursor = Cursors.Hand;
            b.BackColor = currentTheme != null ? currentTheme.ButtonBg : Color.FromArgb(241, 245, 249);

            b.MouseEnter += delegate {
                b.BackColor = currentTheme != null && currentTheme.IsDark ? Color.FromArgb(45, 55, 75) : Color.FromArgb(226, 232, 240);
            };
            b.MouseLeave += delegate {
                b.BackColor = currentTheme != null ? currentTheme.ButtonBg : Color.FromArgb(241, 245, 249);
            };

            b.Click += delegate {
                OpenBrowserUrl(targetUrl);
            };

            ToolTip tip = new ToolTip();
            tip.AutoPopDelay = 6000;
            tip.InitialDelay = 250;
            tip.ReshowDelay = 200;
            tip.ShowAlways = true;
            tip.SetToolTip(b, tooltipText);

            return b;
        }

        public static Bitmap CreateTelegramLogo(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                using (SolidBrush bg = new SolidBrush(Color.FromArgb(42, 171, 238)))
                {
                    g.FillEllipse(bg, 0, 0, size, size);
                }

                float s = size / 32f;
                PointF pNose = new PointF(24.5f * s, 8f * s);
                PointF pLeftWing = new PointF(6.5f * s, 15.5f * s);
                PointF pTail = new PointF(21f * s, 23.5f * s);
                PointF pFold = new PointF(14.5f * s, 19.5f * s);
                PointF pBottom = new PointF(12.5f * s, 23.5f * s);
                PointF pCrease = new PointF(12f * s, 17.5f * s);

                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddPolygon(new PointF[] { pLeftWing, pNose, pTail, pFold });
                    using (SolidBrush brush = new SolidBrush(Color.White))
                    {
                        g.FillPath(brush, path);
                    }
                }

                using (GraphicsPath foldPath = new GraphicsPath())
                {
                    foldPath.AddPolygon(new PointF[] { pFold, pBottom, pCrease });
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(210, 230, 248)))
                    {
                        g.FillPath(brush, foldPath);
                    }
                }

                using (GraphicsPath wingPath = new GraphicsPath())
                {
                    wingPath.AddPolygon(new PointF[] { pCrease, pFold, pNose });
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(235, 245, 255)))
                    {
                        g.FillPath(brush, wingPath);
                    }
                }
            }
            return bmp;
        }

        public static Bitmap CreateInstagramLogo(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                Rectangle rect = new Rectangle(0, 0, size, size);
                int cornerRadius = (int)(size * 0.28f);
                using (GraphicsPath bgPath = UiDraw.GetRoundedRectangle(rect, cornerRadius))
                {
                    using (LinearGradientBrush lgb = new LinearGradientBrush(
                        new Point(0, size), new Point(size, 0),
                        Color.FromArgb(254, 218, 119), Color.FromArgb(131, 58, 180)))
                    {
                        ColorBlend cb = new ColorBlend();
                        cb.Colors = new Color[] {
                            Color.FromArgb(254, 218, 119),
                            Color.FromArgb(245, 96, 64),
                            Color.FromArgb(209, 43, 137),
                            Color.FromArgb(131, 58, 180)
                        };
                        cb.Positions = new float[] { 0.0f, 0.35f, 0.70f, 1.0f };
                        lgb.InterpolationColors = cb;
                        g.FillPath(lgb, bgPath);
                    }
                }

                float s = size / 32f;
                using (Pen pen = new Pen(Color.White, Math.Max(1.5f, 1.8f * s)))
                {
                    pen.LineJoin = LineJoin.Round;
                    int camX = (int)(6.5f * s);
                    int camY = (int)(6.5f * s);
                    int camW = (int)(19f * s);
                    int camH = (int)(19f * s);
                    using (GraphicsPath camPath = UiDraw.GetRoundedRectangle(new Rectangle(camX, camY, camW, camH), (int)(5f * s)))
                    {
                        g.DrawPath(pen, camPath);
                    }

                    g.DrawEllipse(pen, 11.5f * s, 11.5f * s, 9f * s, 9f * s);
                }

                using (SolidBrush dotBrush = new SolidBrush(Color.White))
                {
                    g.FillEllipse(dotBrush, 20.5f * s, 9.5f * s, 2.5f * s, 2.5f * s);
                }
            }
            return bmp;
        }

        public static Bitmap CreateWebGlobeLogo(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                using (LinearGradientBrush lgb = new LinearGradientBrush(
                    new Point(0, 0), new Point(size, size),
                    Color.FromArgb(14, 165, 233), Color.FromArgb(2, 132, 199)))
                {
                    g.FillEllipse(lgb, 1, 1, size - 2, size - 2);
                }

                float s = size / 32f;
                using (Pen p = new Pen(Color.White, Math.Max(1.4f, 1.6f * s)))
                {
                    g.DrawEllipse(p, 1f * s, 1f * s, 30f * s, 30f * s);
                    g.DrawLine(p, 1f * s, 16f * s, 31f * s, 16f * s);
                    g.DrawLine(p, 16f * s, 1f * s, 16f * s, 31f * s);
                    g.DrawArc(p, 3f * s, 7.5f * s, 26f * s, 17f * s, 0, 360);
                    g.DrawEllipse(p, 9f * s, 1f * s, 14f * s, 30f * s);
                }
            }
            return bmp;
        }

        private static void OpenBrowserUrl(string url)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = url;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }

        private Label CreateCardHeader(string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            lbl.Location = new Point(x, y);
            lbl.AutoSize = true;
            return lbl;
        }

        private void ToggleTheme()
        {
            if (currentTheme.IsDark)
            {
                currentTheme = ThemePalette.Light();
                btnThemeToggle.Text = I18n.T("تم تاریک", "Dark Mode");
            }
            else
            {
                currentTheme = ThemePalette.Dark();
                btnThemeToggle.Text = I18n.T("تم روشن", "Light Mode");
            }
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\speedthree"))
                {
                    if (key != null) key.SetValue("ThemeDark", currentTheme.IsDark ? 1 : 0);
                }
            }
            catch { }
            ApplyThemeToAll(currentTheme);
        }

        private void ApplyThemeToAll(ThemePalette t)
        {
            if (this.IsHandleCreated)
            {
                NativeMethods.ApplyDarkTitleBar(this.Handle, t.IsDark);
            }

            this.BackColor = t.WindowBg;
            pnlSidebar.BackColor = t.SidebarBg;
            if (pnlSidebarDivider != null) pnlSidebarDivider.BackColor = t.CardBorder;
            pnlMain.BackColor = t.WindowBg;
            topHeaderPanel.BackColor = t.WindowBg;
            if (masterLayout != null) masterLayout.BackColor = t.WindowBg;
            if (rowCards != null) rowCards.BackColor = t.WindowBg;

            // Brand & By 0003
            lblBrandName.ForeColor = t.PrimaryText;
            lblBrandSub.ForeColor = t.SubtitleText;
            if (lblBy != null) lblBy.ForeColor = t.MutedText;
            if (lblCode0003 != null)
            {
                lblCode0003.ForeColor = t.IsDark ? Color.FromArgb(56, 189, 248) : Color.FromArgb(37, 99, 235);
            }
            if (btnTelegram != null) btnTelegram.BackColor = t.ButtonBg;
            if (btnInstagram != null) btnInstagram.BackColor = t.ButtonBg;
            if (btnWebsite != null) btnWebsite.BackColor = t.ButtonBg;
            if (btnDonate != null)
            {
                btnDonate.BackColor = t.IsDark ? Color.FromArgb(63, 21, 36) : Color.FromArgb(255, 241, 242);
                btnDonate.ForeColor = t.IsDark ? Color.FromArgb(253, 164, 175) : Color.FromArgb(190, 18, 60);
                btnDonate.FlatAppearance.BorderColor = t.IsDark ? Color.FromArgb(136, 19, 55) : Color.FromArgb(254, 205, 211);
                btnDonate.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(88, 28, 49) : Color.FromArgb(255, 228, 230);
                Image oldHeart = btnDonate.Image;
                btnDonate.Image = UiDraw.CreateHeartIcon(btnDonate.ForeColor);
                if (oldHeart != null) oldHeart.Dispose();
            }

            // Nav buttons
            Color navHoverBg = t.IsDark ? Color.FromArgb(26, 32, 46) : Color.FromArgb(241, 245, 249);
            for (int i = 0; i < navButtons.Count; i++)
            {
                navButtons[i].FlatAppearance.MouseOverBackColor = (i == currentNavIndex) ? t.ActiveNavBg : navHoverBg;
                if (i == currentNavIndex)
                {
                    navButtons[i].BackColor = t.ActiveNavBg;
                    navButtons[i].ForeColor = t.ActiveNavText;
                    navButtons[i].Font = I18n.UIFont(9f, FontStyle.Bold);
                }
                else
                {
                    navButtons[i].BackColor = Color.Transparent;
                    navButtons[i].ForeColor = t.InactiveNavText;
                    navButtons[i].Font = I18n.UIFont(9f, FontStyle.Regular);
                }
                navButtons[i].Invalidate();
            }

            // Sidebar bottom card
            nicCard.ApplyTheme(t);
            lblActiveAdapter.ForeColor = t.PrimaryText;
            lblActiveIp.ForeColor = t.MutedText;
            lblSessionData.ForeColor = t.SubtitleText;

            // Topbar
            lblPageBreadcrumb.ForeColor = t.SubtitleText;
            lblPageTitle.ForeColor = t.PrimaryText;
            lblSearchIcon.ForeColor = t.MutedText;
            txtSearch.BackColor = t.IsDark ? Color.FromArgb(28, 33, 46) : Color.FromArgb(255, 255, 255);
            txtSearch.ForeColor = t.PrimaryText;
            btnToggleWidget.BackColor = t.ButtonBg;
            btnToggleWidget.ForeColor = t.PrimaryText;
            btnThemeToggle.BackColor = t.ButtonBg;
            btnThemeToggle.ForeColor = t.PrimaryText;
            if (btnSpeedtest != null)
            {
                btnSpeedtest.BackColor = t.IsDark ? Color.FromArgb(12, 74, 110) : Color.FromArgb(224, 242, 254);
                btnSpeedtest.ForeColor = t.IsDark ? Color.FromArgb(56, 189, 248) : Color.FromArgb(3, 105, 161);
                btnSpeedtest.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(7, 89, 133) : Color.FromArgb(186, 230, 253);
            }
            if (btnAdmin != null)
            {
                if (IsAdmin())
                {
                    btnAdmin.BackColor = t.IsDark ? Color.FromArgb(20, 83, 45) : Color.FromArgb(220, 252, 231);
                    btnAdmin.ForeColor = t.IsDark ? Color.FromArgb(187, 247, 208) : Color.FromArgb(22, 101, 52);
                }
                else
                {
                    btnAdmin.BackColor = t.IsDark ? Color.FromArgb(120, 53, 15) : Color.FromArgb(254, 243, 199);
                    btnAdmin.ForeColor = t.IsDark ? Color.FromArgb(254, 215, 170) : Color.FromArgb(180, 83, 9);
                }
                Image oldShield = btnAdmin.Image;
                btnAdmin.Image = UiDraw.CreateShieldIcon(btnAdmin.ForeColor);
                if (oldShield != null) oldShield.Dispose();
            }

            // Bento Cards
            cardDl.ApplyTheme(t);
            lblDlTitle.ForeColor = t.MutedText;
            lblDlValue.ForeColor = t.PrimaryText;
            lblDlSub.ForeColor = t.AccentGreen;
            donutDl.ApplyTheme(t);

            cardUl.ApplyTheme(t);
            lblUlTitle.ForeColor = t.MutedText;
            lblUlValue.ForeColor = t.PrimaryText;
            lblUlSub.ForeColor = t.AccentPurple;
            lblTcpCount.ForeColor = t.AccentBlue;
            lblUdpCount.ForeColor = t.AccentPurple;

            cardSys.ApplyTheme(t);
            lblSysTitle.ForeColor = t.MutedText;
            lblCpuValue.ForeColor = t.AccentBlue;
            lblRamValue.ForeColor = t.AccentPurple;
            lblSysSub.ForeColor = t.SubtitleText;
            if (progCpu != null)
            {
                progCpu.TrackColor = t.DonutTrack;
                progCpu.BarColor = t.AccentBlue;
            }
            if (progRam != null)
            {
                progRam.TrackColor = t.DonutTrack;
                progRam.BarColor = t.AccentPurple;
            }

            chartCard.ApplyTheme(t);
            lblChartTitle.ForeColor = t.MutedText;
            lblPeakBanner.ForeColor = t.AccentBlue;
            barChart.ApplyTheme(t);

            tableCard.ApplyTheme(t);
            lblCount.ForeColor = t.PrimaryText;
            chkInternetOnly.ForeColor = t.MutedText;

            // DataGrid
            gridApps.BackgroundColor = t.CardBg;
            gridApps.GridColor = t.GridLine;

            DataGridViewCellStyle headerStyle = new DataGridViewCellStyle();
            headerStyle.BackColor = t.IsDark ? Color.FromArgb(28, 33, 46) : Color.FromArgb(248, 250, 252);
            headerStyle.ForeColor = t.IsDark ? Color.FromArgb(203, 213, 225) : Color.FromArgb(71, 85, 105);
            headerStyle.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            headerStyle.Padding = new Padding(6);
            gridApps.ColumnHeadersDefaultCellStyle = headerStyle;
            gridApps.ColumnHeadersHeight = 36;

            DataGridViewCellStyle rowStyle = new DataGridViewCellStyle();
            rowStyle.BackColor = t.CardBg;
            rowStyle.ForeColor = t.PrimaryText;
            rowStyle.SelectionBackColor = t.IsDark ? Color.FromArgb(45, 55, 78) : Color.FromArgb(239, 246, 255);
            rowStyle.SelectionForeColor = t.IsDark ? Color.White : Color.FromArgb(37, 99, 235);
            rowStyle.Font = new Font("Segoe UI", 8.75f);
            rowStyle.Padding = new Padding(3);
            gridApps.DefaultCellStyle = rowStyle;
            gridApps.AlternatingRowsDefaultCellStyle.BackColor = t.GridRowAlt;
            gridApps.RowTemplate.Height = 36;
            if (appGridMenu != null)
            {
                Color menuBg = t.IsDark ? Color.FromArgb(21, 24, 34) : Color.FromArgb(255, 255, 255);
                appGridMenu.BackColor = menuBg;
                appGridMenu.ForeColor = t.PrimaryText;
                foreach (ToolStripItem item in appGridMenu.Items)
                {
                    item.BackColor = menuBg;
                    if (item == appCtxHeader)
                    {
                        item.ForeColor = t.MutedText;
                    }
                    else
                    {
                        item.ForeColor = t.PrimaryText;
                    }
                }
            }
            if (masterLayout != null) masterLayout.Invalidate(true);

            // My IP View Theming
            if (pnlViewsContainer != null) pnlViewsContainer.BackColor = t.WindowBg;
            if (myIpView != null) myIpView.BackColor = t.WindowBg;
            if (cardPublicIp != null) cardPublicIp.ApplyTheme(t);

            if (myIpBoxes != null)
            {
                foreach (var box in myIpBoxes)
                {
                    box.ApplyTheme(t);
                }
            }
            if (myIpKeyLabels != null)
            {
                foreach (var lbl in myIpKeyLabels)
                {
                    lbl.ForeColor = t.MutedText;
                }
            }
            if (myIpValLabels != null)
            {
                foreach (var lbl in myIpValLabels)
                {
                    if (lbl != lblProxyTypeVal)
                    {
                        lbl.ForeColor = t.PrimaryText;
                    }
                }
            }
            if (myIpSubLabels != null)
            {
                foreach (var lbl in myIpSubLabels)
                {
                    lbl.ForeColor = t.SubtitleText;
                }
            }

            if (lblPublicIpValue != null) lblPublicIpValue.ForeColor = t.PrimaryText;
            if (lblIpDetailLine != null) lblIpDetailLine.ForeColor = t.SubtitleText;

            if (btnShareIp != null)
            {
                btnShareIp.BackColor = t.ButtonBg;
                btnShareIp.ForeColor = t.PrimaryText;
            }
            if (btnCopyIp != null)
            {
                btnCopyIp.BackColor = t.ButtonBg;
                btnCopyIp.ForeColor = t.PrimaryText;
            }
            if (btnRefreshIp != null)
            {
                btnRefreshIp.BackColor = Color.FromArgb(37, 99, 235);
                btnRefreshIp.ForeColor = Color.White;
            }
            if (lblIpTypeBadge != null)
            {
                lblIpTypeBadge.BackColor = t.IsDark ? Color.FromArgb(30, 58, 138) : Color.FromArgb(219, 234, 254);
                lblIpTypeBadge.ForeColor = t.IsDark ? Color.FromArgb(147, 197, 253) : Color.FromArgb(29, 78, 216);
            }

            // Diagnostics summary card theming
            if (cardDiagnosticsSummary != null) cardDiagnosticsSummary.ApplyTheme(t);
            if (lblDiagHeader != null) lblDiagHeader.ForeColor = t.PrimaryText;
            if (lblDiagSubHeader != null) lblDiagSubHeader.ForeColor = t.SubtitleText;
            if (myIpDiagTitles != null)
            {
                foreach (var lbl in myIpDiagTitles) lbl.ForeColor = t.MutedText;
            }
            if (myIpDiagVals != null)
            {
                foreach (var lbl in myIpDiagVals)
                {
                    if (lbl != lblDiagCol1Val || (lastGeoResult != null && !lastGeoResult.IsVpnOrHosting))
                        lbl.ForeColor = t.PrimaryText;
                }
            }
            if (myIpDiagSubs != null)
            {
                foreach (var lbl in myIpDiagSubs) lbl.ForeColor = t.SubtitleText;
            }

            // History View Theming
            if (historyView != null) historyView.BackColor = t.WindowBg;
            if (historyBoxes != null)
            {
                foreach (var b in historyBoxes) b.ApplyTheme(t);
            }
            if (historyKeyLabels != null)
            {
                foreach (var l in historyKeyLabels) l.ForeColor = t.MutedText;
            }
            if (historyValLabels != null)
            {
                foreach (var l in historyValLabels) l.ForeColor = t.PrimaryText;
            }
            if (historySubLabels != null)
            {
                foreach (var l in historySubLabels) l.ForeColor = t.SubtitleText;
            }
            if (cardHistActions != null) cardHistActions.ApplyTheme(t);
            if (btnSingleApp != null)
            {
                btnSingleApp.BackColor = t.ButtonBg;
                btnSingleApp.ForeColor = t.PrimaryText;
                btnSingleApp.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }
            if (btnCompareApps != null)
            {
                btnCompareApps.BackColor = t.ButtonBg;
                btnCompareApps.ForeColor = t.PrimaryText;
                btnCompareApps.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }
            if (btnDateRange != null)
            {
                btnDateRange.BackColor = t.ButtonBg;
                btnDateRange.ForeColor = t.PrimaryText;
                btnDateRange.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }
            if (btnExportExcel != null)
            {
                btnExportExcel.BackColor = Color.FromArgb(16, 185, 129);
                btnExportExcel.ForeColor = Color.White;
                btnExportExcel.FlatAppearance.MouseOverBackColor = Color.FromArgb(5, 150, 105);
            }
            if (lblHistAppCount != null) lblHistAppCount.ForeColor = t.MutedText;
            if (gridHistApps != null)
            {
                gridHistApps.BackgroundColor = t.CardBg;
                gridHistApps.GridColor = t.GridLine;
                gridHistApps.DefaultCellStyle.BackColor = t.CardBg;
                gridHistApps.DefaultCellStyle.ForeColor = t.PrimaryText;
                gridHistApps.DefaultCellStyle.SelectionBackColor = t.ActiveNavBg;
                gridHistApps.DefaultCellStyle.SelectionForeColor = t.ActiveNavText;
                gridHistApps.ColumnHeadersDefaultCellStyle.BackColor = t.CardBg;
                gridHistApps.ColumnHeadersDefaultCellStyle.ForeColor = t.MutedText;
            }

            // Firewall View Theming
            if (firewallView != null) firewallView.BackColor = t.WindowBg;
            if (cardFwTop != null) cardFwTop.ApplyTheme(t);
            if (cardFwList != null) cardFwList.ApplyTheme(t);
            if (lblFwTitle != null) lblFwTitle.ForeColor = t.PrimaryText;
            if (lblFwSelectPrompt != null) lblFwSelectPrompt.ForeColor = t.MutedText;
            if (lblFwListTitle != null) lblFwListTitle.ForeColor = t.PrimaryText;
            if (lblFwBlockedCount != null) lblFwBlockedCount.ForeColor = t.MutedText;
            if (cmbFwQuickApp != null)
            {
                cmbFwQuickApp.BackColor = t.InputBg;
                cmbFwQuickApp.ForeColor = t.PrimaryText;
            }
            if (btnFwBrowseExe != null)
            {
                btnFwBrowseExe.BackColor = t.ButtonBg;
                btnFwBrowseExe.ForeColor = t.PrimaryText;
                btnFwBrowseExe.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }
            if (btnFwUnblockAll != null)
            {
                btnFwUnblockAll.BackColor = t.ButtonBg;
                btnFwUnblockAll.ForeColor = t.PrimaryText;
                btnFwUnblockAll.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }
            if (gridFirewall != null)
            {
                gridFirewall.BackgroundColor = t.CardBg;
                gridFirewall.GridColor = t.GridLine;
                gridFirewall.DefaultCellStyle.BackColor = t.CardBg;
                gridFirewall.DefaultCellStyle.ForeColor = t.PrimaryText;
                gridFirewall.DefaultCellStyle.SelectionBackColor = t.ActiveNavBg;
                gridFirewall.DefaultCellStyle.SelectionForeColor = t.ActiveNavText;
                gridFirewall.ColumnHeadersDefaultCellStyle.BackColor = t.CardBg;
                gridFirewall.ColumnHeadersDefaultCellStyle.ForeColor = t.MutedText;
            }

            // DNS View Theming
            if (dnsView != null) dnsView.BackColor = t.WindowBg;
            if (cardDnsTop != null) cardDnsTop.ApplyTheme(t);
            if (cardDnsList != null) cardDnsList.ApplyTheme(t);
            if (cardDnsCustom != null) cardDnsCustom.ApplyTheme(t);
            if (lblDnsTitle != null) lblDnsTitle.ForeColor = t.PrimaryText;
            if (lblDnsAdapterLabel != null) lblDnsAdapterLabel.ForeColor = t.MutedText;
            if (lblDnsDohHint != null) lblDnsDohHint.ForeColor = t.SubtitleText;
            if (lblDnsListTitle != null) lblDnsListTitle.ForeColor = t.PrimaryText;
            if (lblDnsLookupPrompt != null) lblDnsLookupPrompt.ForeColor = t.MutedText;
            if (lblDnsCustomTitle != null) lblDnsCustomTitle.ForeColor = t.PrimaryText;
            if (lblCustomDns1 != null) lblCustomDns1.ForeColor = t.MutedText;
            if (lblCustomDns2 != null) lblCustomDns2.ForeColor = t.MutedText;
            if (cmbDnsAdapters != null)
            {
                cmbDnsAdapters.BackColor = t.InputBg;
                cmbDnsAdapters.ForeColor = t.PrimaryText;
            }
            if (txtDnsLookupDomain != null)
            {
                txtDnsLookupDomain.BackColor = t.InputBg;
                txtDnsLookupDomain.ForeColor = t.PrimaryText;
            }
            if (txtCustomDns1 != null)
            {
                txtCustomDns1.BackColor = t.InputBg;
                txtCustomDns1.ForeColor = t.PrimaryText;
            }
            if (txtCustomDns2 != null)
            {
                txtCustomDns2.BackColor = t.InputBg;
                txtCustomDns2.ForeColor = t.PrimaryText;
            }
            if (btnDnsResetDhcp != null)
            {
                btnDnsResetDhcp.BackColor = t.ButtonBg;
                btnDnsResetDhcp.ForeColor = t.PrimaryText;
                btnDnsResetDhcp.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }
            if (btnDnsFlush != null)
            {
                btnDnsFlush.BackColor = t.ButtonBg;
                btnDnsFlush.ForeColor = t.PrimaryText;
                btnDnsFlush.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }
            if (btnDnsLookup != null)
            {
                btnDnsLookup.BackColor = t.ButtonBg;
                btnDnsLookup.ForeColor = t.PrimaryText;
                btnDnsLookup.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }
            if (gridDns != null)
            {
                gridDns.BackgroundColor = t.CardBg;
                gridDns.GridColor = t.GridLine;
                gridDns.DefaultCellStyle.BackColor = t.CardBg;
                gridDns.DefaultCellStyle.ForeColor = t.PrimaryText;
                gridDns.DefaultCellStyle.SelectionBackColor = t.ActiveNavBg;
                gridDns.DefaultCellStyle.SelectionForeColor = t.ActiveNavText;
                gridDns.ColumnHeadersDefaultCellStyle.BackColor = t.CardBg;
                gridDns.ColumnHeadersDefaultCellStyle.ForeColor = t.MutedText;
            }

            // Settings View Theming
            if (settingsView != null) settingsView.BackColor = t.WindowBg;
            if (pnlSettingsScroll != null) pnlSettingsScroll.BackColor = t.WindowBg;
            if (cardSettingsMain != null) cardSettingsMain.ApplyTheme(t);

            if (settingsHeaders != null)
            {
                foreach (var lbl in settingsHeaders) lbl.ForeColor = t.PrimaryText;
            }
            if (settingsSubtitles != null)
            {
                foreach (var lbl in settingsSubtitles) lbl.ForeColor = t.SubtitleText;
            }
            if (settingsIcons != null)
            {
                foreach (var lbl in settingsIcons) lbl.ForeColor = t.IsDark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(30, 41, 59);
            }
            if (settingsIconBadges != null)
            {
                Color badgeBg = t.IsDark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(241, 245, 249);
                Color badgeBorder = t.IsDark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(226, 232, 240);
                foreach (var b in settingsIconBadges)
                {
                    b.CardBackground = badgeBg;
                    b.BackColor = badgeBg;
                    b.BorderColor = badgeBorder;
                    b.Invalidate();
                }
            }
            if (settingsDividers != null)
            {
                foreach (var pnl in settingsDividers) pnl.BackColor = t.CardBorder;
            }

            if (btnLangFa != null && btnLangEn != null)
            {
                if (I18n.IsFa)
                {
                    btnLangFa.BackColor = t.AccentBlue;
                    btnLangFa.ForeColor = Color.White;
                    btnLangFa.FlatAppearance.BorderColor = t.AccentBlue;
                    btnLangFa.FlatAppearance.MouseOverBackColor = t.AccentBlue;

                    btnLangEn.BackColor = t.ButtonBg;
                    btnLangEn.ForeColor = t.MutedText;
                    btnLangEn.FlatAppearance.BorderColor = t.ButtonBorder;
                    btnLangEn.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
                }
                else
                {
                    btnLangEn.BackColor = t.AccentBlue;
                    btnLangEn.ForeColor = Color.White;
                    btnLangEn.FlatAppearance.BorderColor = t.AccentBlue;
                    btnLangEn.FlatAppearance.MouseOverBackColor = t.AccentBlue;

                    btnLangFa.BackColor = t.ButtonBg;
                    btnLangFa.ForeColor = t.MutedText;
                    btnLangFa.FlatAppearance.BorderColor = t.ButtonBorder;
                    btnLangFa.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
                }
            }

            if (btnOpenDataFolder != null)
            {
                btnOpenDataFolder.BackColor = t.ButtonBg;
                btnOpenDataFolder.ForeColor = t.PrimaryText;
                btnOpenDataFolder.FlatAppearance.BorderColor = t.ButtonBorder;
                btnOpenDataFolder.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(42, 52, 74) : Color.FromArgb(226, 232, 240);
            }

            if (btnCheckUpdates != null)
            {
                btnCheckUpdates.BackColor = t.AccentBlue;
                btnCheckUpdates.ForeColor = Color.White;
                btnCheckUpdates.FlatAppearance.BorderColor = t.AccentBlue;
                btnCheckUpdates.FlatAppearance.MouseOverBackColor = t.IsDark ? Color.FromArgb(14, 165, 233) : Color.FromArgb(29, 78, 216);
            }

            if (btnToggleStartup != null)
            {
                UpdateStartupButtonState(IsAutoStartEnabled());
            }

            if (btnClearData != null)
            {
                btnClearData.BackColor = Color.FromArgb(220, 38, 38);
                btnClearData.ForeColor = Color.White;
                btnClearData.FlatAppearance.MouseOverBackColor = Color.FromArgb(185, 28, 28);
            }

            if (taskbarWidget != null)
            {
                taskbarWidget.ApplyTheme(t);
            }
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            RefreshAll();
        }

        private void RefreshAll()
        {
            UpdateBandwidth();
            UpdateCpuRam();
            ScanNetworkProcesses();

            if (currentNavIndex == 1)
            {
                _historyRefreshCounter++;
                if (_historyRefreshCounter >= 3)
                {
                    _historyRefreshCounter = 0;
                    RefreshHistoryDashboard();
                }
            }
        }

        private string FormatSpeed(double bytesPerSec)
        {
            if (bytesPerSec <= 0) return "0.0 KB/s";
            double kb = bytesPerSec / 1024.0;
            if (kb >= 1024.0)
            {
                return string.Format("{0:0.0} MB/s", kb / 1024.0);
            }
            return string.Format("{0:0.0} KB/s", kb);
        }

        public static bool IsAdmin()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        private void ElevateToAdmin()
        {
            try
            {
                if (taskbarWidget != null) taskbarWidget.SavePosition();
                UsageHistoryDb.Instance.SaveToDisk(true);

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.Arguments = "--elevating";
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                Program.ReleaseSingleInstance();
                Application.Exit();
            }
            catch
            {
                // User dismissed UAC elevation dialog
            }
        }

        public static string FormatDataSize(ulong bytes)
        {
            if (bytes < 1024) return bytes + " B";
            double kb = bytes / 1024.0;
            if (kb < 1024.0) return string.Format("{0:0.0} KB", kb);
            double mb = kb / 1024.0;
            if (mb < 1024.0) return string.Format("{0:0.0} MB", mb);
            double gb = mb / 1024.0;
            if (gb < 1024.0) return string.Format("{0:0.00} GB", gb);
            double tb = gb / 1024.0;
            return string.Format("{0:0.00} TB", tb);
        }

        public void ApplyLanguageToAll()
        {
            // 1. Sidebar Nav Buttons
            if (navButtons != null && navButtons.Count >= 6)
            {
                navButtons[0].Text = "  📊   " + I18n.T("داشبورد", "Dashboard");
                navButtons[1].Text = "  📜   " + I18n.T("تاریخچه", "History");
                navButtons[2].Text = "  🌐   " + I18n.T("آی‌پی من", "My IP");
                navButtons[3].Text = "  🛡   " + I18n.T("فایروال", "Firewall");
                navButtons[4].Text = "  🌍   " + I18n.T("دی‌ان‌اس", "DNS");
                navButtons[5].Text = "  ⚙   " + I18n.T("تنظیمات", "Settings");
                for (int i = 0; i < navButtons.Count; i++)
                {
                    navButtons[i].Font = I18n.UIFont(9f, i == currentNavIndex ? FontStyle.Bold : FontStyle.Regular);
                }
            }
            if (btnDonate != null)
            {
                btnDonate.Font = I18n.UIFont(8.75f, FontStyle.Bold);
                btnDonate.Text = " " + I18n.T("حمایت مالی", "Support / Donate");
            }

            // 2. Active Tab Header
            if (lblPageBreadcrumb != null && lblPageTitle != null)
            {
                if (currentNavIndex == 1)
                {
                    lblPageBreadcrumb.Text = I18n.T("تحلیل داده‌ها > لاگ‌های پایگاه داده", "Analytics > Persistent Network Logs");
                    lblPageTitle.Text = I18n.T("تاریخچه مصرف و تحلیل آماری", "Usage History & Analytics");
                }
                else if (currentNavIndex == 2)
                {
                    lblPageBreadcrumb.Text = I18n.T("عیب‌یابی > هویت عمومی و موقعیت سرور", "Diagnostics > Public Identity & GeoIP");
                    lblPageTitle.Text = I18n.T("آدرس عمومی و موقعیت مکانی", "My Public IP & Location");
                }
                else if (currentNavIndex == 3)
                {
                    lblPageBreadcrumb.Text = I18n.T("امنیت > کنترل دسترسی برنامه‌ها", "Security > Application Network Control");
                    lblPageTitle.Text = I18n.T("دیوار آتش و مسدودسازی", "Application Firewall & Blocker");
                }
                else if (currentNavIndex == 4)
                {
                    lblPageBreadcrumb.Text = I18n.T("شبکه > مدیریت و تست دی‌ان‌اس", "Network > DNS Switcher & Benchmark");
                    lblPageTitle.Text = I18n.T("تغییر سریع دی‌ان‌اس", "DNS Switcher & Lookup");
                }
                else if (currentNavIndex == 5)
                {
                    lblPageBreadcrumb.Text = I18n.T("ترجیحات > پیکربندی برنامه", "Preferences > App Configuration");
                    lblPageTitle.Text = I18n.T("تنظیمات و ترجیحات", "Settings & Preferences");
                }
                else
                {
                    lblPageBreadcrumb.Text = I18n.T("تله‌متری > ترافیک شبکه", "Telemetry > Network Traffic");
                    lblPageTitle.Text = I18n.T("خلاصه وضعیت شبکه", "Network Summary");
                }
            }

            // 3. Topbar Actions
            Font pillFont = I18n.UIFont(8.5f, FontStyle.Bold);
            if (btnSpeedtest != null) { btnSpeedtest.Font = pillFont; btnSpeedtest.Text = I18n.T("⚡ تست سرعت", "⚡ Speedtest"); }
            if (btnAdmin != null) { btnAdmin.Font = pillFont; btnAdmin.Text = IsAdmin() ? I18n.T(" ادمین", " Admin") : I18n.T(" اجرای ادمین", " Run as Admin"); }
            if (btnThemeToggle != null) { btnThemeToggle.Font = pillFont; btnThemeToggle.Text = currentTheme != null && currentTheme.IsDark ? I18n.T("تم روشن", "Light Mode") : I18n.T("تم تاریک", "Dark Mode"); }
            if (btnToggleWidget != null) { btnToggleWidget.Font = pillFont; btnToggleWidget.Text = I18n.T("ویجت", "Widget"); }
            if (btnRefresh != null) { btnRefresh.Font = pillFont; btnRefresh.Text = I18n.T("↻ بروزرسانی", "↻ Refresh"); }

            // 4. Dashboard Controls
            if (lblDlTitle != null) lblDlTitle.Text = I18n.T("کل دانلود", "TOTAL DOWNLOAD");
            if (lblUlTitle != null) lblUlTitle.Text = I18n.T("کل آپلود", "TOTAL UPLOAD");
            if (lblSysTitle != null) lblSysTitle.Text = I18n.T("مصرف سخت‌افزار", "SYSTEM HARDWARE LOAD");
            if (lblChartTitle != null) lblChartTitle.Text = I18n.T("نمودار زنده ترافیک شبکه", "REALTIME NETWORK TELEMETRY");
            if (lblCount != null) lblCount.Text = I18n.T("پایش ترافیک پروسه‌های فعال", "ACTIVE PROCESS NETWORK MONITOR");
            if (chkInternetOnly != null) chkInternetOnly.Text = I18n.T("فقط پروسه‌های اینترنت", "Internet Only");
            if (appCtxHistory != null) appCtxHistory.Text = I18n.T("📜 مشاهده تاریخچه مصرف", "📜 View App Usage History");
            if (appCtxOpenFolder != null) appCtxOpenFolder.Text = I18n.T("📂 باز کردن محل فایل (.exe)", "📂 Open File Location");
            if (appCtxCloseTcp != null) appCtxCloseTcp.Text = I18n.T("× بستن اتصالات فعال (TCP)", "× Close Active TCP Connections");
            if (appCtxCopyInfo != null) appCtxCopyInfo.Text = I18n.T("📋 کپی نام و آی‌پی‌های مقصد", "📋 Copy Process & Endpoints");

            if (gridApps != null && gridApps.Columns.Count >= 10)
            {
                if (gridApps.Columns.Contains("Name")) gridApps.Columns["Name"].HeaderText = I18n.T("نام برنامه", "Application");
                if (gridApps.Columns.Contains("PID")) gridApps.Columns["PID"].HeaderText = I18n.T("شناسه (PID)", "PID");
                if (gridApps.Columns.Contains("DlSpeed")) gridApps.Columns["DlSpeed"].HeaderText = I18n.T("سرعت دریافت", "DL Speed");
                if (gridApps.Columns.Contains("UlSpeed")) gridApps.Columns["UlSpeed"].HeaderText = I18n.T("سرعت ارسال", "UL Speed");
                if (gridApps.Columns.Contains("Proto")) gridApps.Columns["Proto"].HeaderText = I18n.T("پروتکل", "Protocol");
                if (gridApps.Columns.Contains("Sockets")) gridApps.Columns["Sockets"].HeaderText = I18n.T("سوکت‌ها", "Sockets");
                if (gridApps.Columns.Contains("State")) gridApps.Columns["State"].HeaderText = I18n.T("وضعیت", "Status");
                if (gridApps.Columns.Contains("Memory")) gridApps.Columns["Memory"].HeaderText = I18n.T("مصرف رم", "RAM Usage");
                if (gridApps.Columns.Contains("Remote")) gridApps.Columns["Remote"].HeaderText = I18n.T("سرورها و مقاصد اتصال", "Remote Servers & Endpoints");
            }

            // 5. History Controls
            if (historyTitleLabels != null && historyTitleLabels.Count >= 5)
            {
                string[] histTitlesFa = new string[] {
                    "کل دانلود (Lifetime DL)", "کل آپلود (Lifetime UL)",
                    "مصرف ۳۰ روز اخیر (30 Days)", "مصرف ۷ روز اخیر (7 Days)", "مصرف ۲۴ ساعت اخیر (24 Hours)"
                };
                string[] histTitlesEn = new string[] {
                    "LIFETIME DOWNLOAD", "LIFETIME UPLOAD",
                    "LAST 30 DAYS USAGE", "LAST 7 DAYS USAGE", "LAST 24 HOURS USAGE"
                };
                for (int i = 0; i < historyTitleLabels.Count && i < 5; i++)
                {
                    historyTitleLabels[i].Text = I18n.IsFa ? histTitlesFa[i] : histTitlesEn[i];
                }
            }

            if (btnSingleApp != null) btnSingleApp.Text = I18n.T("مشاهده مصرف برنامه خاص", "Single App History");
            if (btnCompareApps != null) btnCompareApps.Text = I18n.T("مقایسه مصرف برنامه‌ها", "Compare Applications");
            if (btnDateRange != null) btnDateRange.Text = I18n.T("گزارش بازه دلخواه", "Custom Date Range");
            if (btnExportExcel != null) { btnExportExcel.Font = I18n.UIFont(9f, FontStyle.Bold); btnExportExcel.Text = I18n.T("خروجی اکسل (CSV)", "Export to Excel (CSV)"); }

            if (gridHistApps != null && gridHistApps.Columns.Count >= 8)
            {
                if (gridHistApps.Columns.Contains("AppCol")) gridHistApps.Columns["AppCol"].HeaderText = I18n.T("برنامه", "Application");
                if (gridHistApps.Columns.Contains("DlCol")) gridHistApps.Columns["DlCol"].HeaderText = I18n.T("کل دانلود", "Total Download");
                if (gridHistApps.Columns.Contains("UlCol")) gridHistApps.Columns["UlCol"].HeaderText = I18n.T("کل آپلود", "Total Upload");
                if (gridHistApps.Columns.Contains("TotalCol")) gridHistApps.Columns["TotalCol"].HeaderText = I18n.T("مجموع کل", "Combined Total");
                if (gridHistApps.Columns.Contains("ShareCol")) gridHistApps.Columns["ShareCol"].HeaderText = I18n.T("سهم مصرف", "Traffic Share");
                if (gridHistApps.Columns.Contains("FirstCol")) gridHistApps.Columns["FirstCol"].HeaderText = I18n.T("اولین فعالیت", "First Seen");
                if (gridHistApps.Columns.Contains("LastCol")) gridHistApps.Columns["LastCol"].HeaderText = I18n.T("آخرین فعالیت", "Last Active");
            }

            // 6. My IP Controls
            if (lblIpCardHeader != null) lblIpCardHeader.Text = I18n.T("هویت عمومی شبکه و مسیر اتصال", "PUBLIC NETWORK IDENTITY & ROUTE");
            if (btnRefreshIp != null) { btnRefreshIp.Font = pillFont; btnRefreshIp.Text = I18n.T("↻ بروزرسانی", "↻ Refresh IP"); }
            if (btnCopyIp != null) { btnCopyIp.Font = pillFont; btnCopyIp.Text = I18n.T("کپی آی‌پی", "Copy IP"); }
            if (btnShareIp != null) { btnShareIp.Font = pillFont; btnShareIp.Text = I18n.T("اشتراک‌گذاری", "Share"); }

            if (myIpTitleLabels != null && myIpTitleLabels.Count >= 12)
            {
                string[] myIpTitlesFa = new string[] {
                    "کشور", "استان / منطقه", "شهر", "کد پستی",
                    "عرض جغرافیایی", "طول جغرافیایی", "منطقه زمانی", "کارت شبکه فعال",
                    "ارائه‌دهنده اینترنت (ISP)", "سازمان و مالک", "شبکه خودگردان (ASN)", "نوع اتصال"
                };
                string[] myIpTitlesEn = new string[] {
                    "COUNTRY", "REGION / STATE", "CITY", "POSTAL CODE",
                    "LATITUDE", "LONGITUDE", "TIMEZONE", "ACTIVE ADAPTER",
                    "INTERNET PROVIDER (ISP)", "ORGANIZATION / HOST", "AUTONOMOUS SYSTEM (ASN)", "CONNECTION SECURITY"
                };
                for (int i = 0; i < myIpTitleLabels.Count && i < 12; i++)
                {
                    myIpTitleLabels[i].Text = I18n.IsFa ? myIpTitlesFa[i] : myIpTitlesEn[i];
                }
            }

            // 7. Settings Controls
            if (lblSettingsHeaderTitle != null) lblSettingsHeaderTitle.Text = I18n.T("تنظیمات و ترجیحات برنامه", "Settings & Preferences");
            if (lblSettingsHeaderSub != null) lblSettingsHeaderSub.Text = I18n.T("پیکربندی اجرای سیستمی، تنظیمات زبان و مدیریت داده‌های ثبت‌شده مصرف شبکه", "System startup configuration, language options, and database storage management");

            if (lblRow1Title != null) lblRow1Title.Text = I18n.T("اجرای خودکار همگام با شروع ویندوز", "Launch on Windows Startup");
            if (lblRow1Sub != null) lblRow1Sub.Text = I18n.T("اجرای بی‌صدا در پس‌زمینه همگام با بالا آمدن ویندوز جهت ثبت مداوم مصرف اینترنت", "Run SpeedThree silently in background on Windows boot for continuous logging");

            if (lblRow2Title != null) lblRow2Title.Text = I18n.T("زبان رابط کاربری", "Interface Language");
            if (lblRow2Sub != null) lblRow2Sub.Text = I18n.T("تغییر زبان منوها، اعلان‌ها و گزارش‌های خروجی نرم‌افزار", "Switch between Persian and English across all views and dialogs");

            if (lblRow3Title != null) lblRow3Title.Text = I18n.T("پاکسازی کامل تاریخچه و اطلاعات", "Reset All History & Database");
            if (lblRow3Sub != null) lblRow3Sub.Text = I18n.T("حذف قطعی کلیه لاگ‌های مصرف ثبت‌شده روی سیستم (نیازمند ۳ مرحله تایید)", "Permanently wipe all offline logs and app statistics (requires 3 confirmations)");
            if (btnClearData != null) btnClearData.Text = I18n.T("پاکسازی کامل اطلاعات", "Reset All Data");

            if (lblRow4Title != null) lblRow4Title.Text = I18n.T("پوشه ذخیره‌سازی داده‌های برنامه", "Application Data Folder");
            if (lblRow4Sub != null) lblRow4Sub.Text = I18n.T("دسترسی مستقیم به فایل‌های دیتابیس و لاگ‌های آفلاین در پوشه AppData", "Direct access to offline database files and logs in AppData folder");
            if (btnOpenDataFolder != null) btnOpenDataFolder.Text = I18n.T("باز کردن پوشه داده‌ها", "Open Data Folder");

            if (lblRow5Title != null) lblRow5Title.Text = I18n.T("بررسی بروزرسانی از گیتهاب", "Software Updates (GitHub)");
            if (lblRow5Sub != null) lblRow5Sub.Text = string.Format(I18n.T("نسخه فعلی: \u200E{0}\u200E — بررسی انتشار نسخه جدید در مخزن رسمی", "Current version: {0} — check GitHub Releases for updates"), GetAppVersionString());
            if (btnCheckUpdates != null && !_isCheckingUpdates) btnCheckUpdates.Text = I18n.T("بررسی بروزرسانی", "Check for Updates");

            if (btnLangFa != null && btnLangEn != null && currentTheme != null)
            {
                if (I18n.IsFa)
                {
                    btnLangFa.BackColor = currentTheme.AccentBlue;
                    btnLangFa.ForeColor = Color.White;
                    btnLangFa.FlatAppearance.BorderColor = currentTheme.AccentBlue;

                    btnLangEn.BackColor = currentTheme.ButtonBg;
                    btnLangEn.ForeColor = currentTheme.MutedText;
                    btnLangEn.FlatAppearance.BorderColor = currentTheme.ButtonBorder;
                }
                else
                {
                    btnLangEn.BackColor = currentTheme.AccentBlue;
                    btnLangEn.ForeColor = Color.White;
                    btnLangEn.FlatAppearance.BorderColor = currentTheme.AccentBlue;

                    btnLangFa.BackColor = currentTheme.ButtonBg;
                    btnLangFa.ForeColor = currentTheme.MutedText;
                    btnLangFa.FlatAppearance.BorderColor = currentTheme.ButtonBorder;
                }
            }

            // Diagnostics Summary
            if (lblDiagHeader != null) { lblDiagHeader.Font = I18n.UIFont(8.5f, FontStyle.Bold); lblDiagHeader.Text = I18n.T("عیب‌یابی سلامت و مسیر اتصال شبکه", "CONNECTION INTEGRITY & ROUTING DIAGNOSTICS"); }
            if (lblDiagSubHeader != null) lblDiagSubHeader.Text = I18n.T("بررسی عمیق کپسوله‌سازی بسته‌ها، تطبیق کارت شبکه محلی و وضعیت اعتبار شبکه خودگردان", "Deep inspection of outbound encapsulation, local adapter bindings, and carrier AS reputation.");
            if (lblDiagCol1Title != null) lblDiagCol1Title.Text = I18n.T("کپسوله‌سازی تونل", "TUNNEL ENCAPSULATION");
            if (lblDiagCol2Title != null) lblDiagCol2Title.Text = I18n.T("ارتباطات زیرساخت و ترانزیت BGP", "CARRIER & BGP TRANSIT");
            if (lblDiagCol3Title != null) lblDiagCol3Title.Text = I18n.T("صحت موقعیت جغرافیایی", "REGIONAL GEO INTEGRITY");

            UpdateStartupButtonState(IsAutoStartEnabled());

            // 8. Tray & Widget
            if (trayItemOpen != null) trayItemOpen.Text = I18n.T("نمایش داشبورد speedthree", "Open speedthree Dashboard");
            if (trayItemWidget != null) trayItemWidget.Text = I18n.T("تغییر وضعیت ویجت تسک‌بار", "Toggle Taskbar Widget");
            if (trayItemExit != null) trayItemExit.Text = I18n.T("خروج از برنامه", "Exit Application");

            if (taskbarWidget != null) taskbarWidget.ApplyLanguage();

            if (lastGeoResult != null) UpdateMyIpDisplay(lastGeoResult);
            if (lblFwTitle != null) { lblFwTitle.Font = I18n.UIFont(10f, FontStyle.Bold); lblFwTitle.Text = I18n.T("فایروال و مسدودسازی برنامه‌ها", "Application Firewall & Blocker"); }
            if (lblFwStatus != null) lblFwStatus.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            if (lblFwSelectPrompt != null) { lblFwSelectPrompt.Font = I18n.UIFont(9f, FontStyle.Bold); lblFwSelectPrompt.Text = I18n.T("انتخاب سریع برنامه:", "Quick Select App:"); }
            if (btnFwBlockSelected != null) { btnFwBlockSelected.Font = pillFont; btnFwBlockSelected.Text = I18n.T("× مسدود کردن", "× Block Internet"); }
            if (btnFwBrowseExe != null) btnFwBrowseExe.Text = I18n.T("انتخاب فایل دستی (.exe)", "Browse .exe File");
            if (btnFwUnblockAll != null) btnFwUnblockAll.Text = I18n.T("رفع انسداد همه", "Unblock All");
            if (btnFwElevate != null) { btnFwElevate.Font = pillFont; btnFwElevate.Text = I18n.T(" اجرای ادمین", " Run as Admin"); }
            if (lblFwListTitle != null) { lblFwListTitle.Font = I18n.UIFont(9.5f, FontStyle.Bold); lblFwListTitle.Text = I18n.T("لیست برنامه‌های مسدودشده در فایروال", "Blocked Applications in Firewall"); }
            if (lblFwBlockedCount != null) lblFwBlockedCount.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            if (gridFirewall != null && gridFirewall.Columns.Count >= 6)
            {
                gridFirewall.Columns["FwAppCol"].HeaderText = I18n.T("برنامه", "Application");
                gridFirewall.Columns["FwPathCol"].HeaderText = I18n.T("مسیر فایل اجرایی", "Executable Path");
                gridFirewall.Columns["FwDateCol"].HeaderText = I18n.T("زمان مسدودسازی", "Blocked At");
                gridFirewall.Columns["FwStatusCol"].HeaderText = I18n.T("وضعیت", "Status");
                gridFirewall.Columns["FwActionCol"].HeaderText = I18n.T("عملیات", "Action");
            }
            if (currentNavIndex == 3) RefreshFirewallView();

            if (lblDnsTitle != null) { lblDnsTitle.Font = I18n.UIFont(10f, FontStyle.Bold); lblDnsTitle.Text = I18n.T("مدیریت دی‌ان‌اس", "DNS Switcher & Response Benchmarker"); }
            if (lblDnsCurrentBadge != null) lblDnsCurrentBadge.Font = I18n.UIFont(8.5f, FontStyle.Bold);
            if (lblDnsAdapterLabel != null) { lblDnsAdapterLabel.Font = I18n.UIFont(9f, FontStyle.Bold); lblDnsAdapterLabel.Text = I18n.T("کارت شبکه:", "Adapter:"); }
            if (btnDnsResetDhcp != null) btnDnsResetDhcp.Text = I18n.T("↻ بازگشت به خودکار (DHCP)", "↻ Auto (DHCP)");
            if (btnDnsFlush != null) btnDnsFlush.Text = I18n.T("پاکسازی کش DNS", "Flush DNS");
            if (btnDnsBenchmark != null) { btnDnsBenchmark.Font = pillFont; if (!isDnsBenchmarking) btnDnsBenchmark.Text = I18n.T("⚡ تست سرعت همه DNSها", "⚡ Benchmark All DNS"); }
            if (btnDnsElevate != null) { btnDnsElevate.Font = pillFont; btnDnsElevate.Text = I18n.T(" اجرای ادمین", " Run as Admin"); }
            if (lblDnsDohHint != null) lblDnsDohHint.Text = I18n.T("نکته: در صورت فعال بودن Secure DNS (DoH) در مرورگر Chrome یا Edge، مرورگر تنظیمات DNS ویندوز را نادیده می‌گیرد.", "Tip: If Secure DNS (DoH) is enabled inside Chrome/Edge, the browser will bypass Windows DNS settings.");
            if (lblDnsListTitle != null) { lblDnsListTitle.Font = I18n.UIFont(9.5f, FontStyle.Bold); lblDnsListTitle.Text = I18n.T("لیست دی‌ان‌اس‌های آماده (جهانی و ضدتحریم)", "Preset DNS Servers (Global & Anti-Sanction)"); }
            if (lblDnsLookupPrompt != null) lblDnsLookupPrompt.Text = I18n.T("تست دامنه:", "Lookup:");
            if (btnDnsLookup != null) { btnDnsLookup.Font = I18n.UIFont(8.25f, FontStyle.Bold); btnDnsLookup.Text = I18n.T("بررسی", "Check"); }
            if (lblDnsCustomTitle != null) { lblDnsCustomTitle.Font = I18n.UIFont(9.5f, FontStyle.Bold); lblDnsCustomTitle.Text = I18n.T("دی‌ان‌اس سفارشی", "Custom DNS Servers"); }
            if (lblCustomDns1 != null) { lblCustomDns1.Font = I18n.UIFont(9f, FontStyle.Bold); lblCustomDns1.Text = I18n.T("DNS اول:", "Primary DNS:"); }
            if (lblCustomDns2 != null) { lblCustomDns2.Font = I18n.UIFont(9f, FontStyle.Bold); lblCustomDns2.Text = I18n.T("DNS دوم (اختیاری):", "Secondary DNS (Optional):"); }
            if (btnApplyCustomDns != null) { btnApplyCustomDns.Font = pillFont; btnApplyCustomDns.Text = I18n.T("▶ اجرا و اعمال DNS سفارشی", "▶ Apply Custom DNS"); }
            if (gridDns != null && gridDns.Columns.Count >= 6)
            {
                gridDns.Columns["DnsNameCol"].HeaderText = I18n.T("نام سرویس", "Service Name");
                gridDns.Columns["DnsCatCol"].HeaderText = I18n.T("دسته‌بندی", "Category");
                gridDns.Columns["DnsPrimaryCol"].HeaderText = I18n.T("DNS اول", "Primary DNS");
                gridDns.Columns["DnsSecondaryCol"].HeaderText = I18n.T("DNS دوم", "Secondary DNS");
                gridDns.Columns["DnsPingCol"].HeaderText = I18n.T("زمان پاسخ", "Latency");
                gridDns.Columns["DnsActionCol"].HeaderText = I18n.T("عملیات", "Action");
            }
            if (currentNavIndex == 4) RefreshDnsView();
            else PopulateDnsPresetsGrid();

            ApplySearchPlaceholder();
            ApplyBiDiTextDirection();
            RefreshHistoryDashboard();
            UpdateAllResponsiveLayouts();
            if (barChart != null) barChart.Invalidate();
        }

        private void ApplySearchPlaceholder()
        {
            if (txtSearch != null && txtSearch.IsHandleCreated)
            {
                NativeMethods.SetCueBanner(txtSearch.Handle, I18n.T("جستجوی برنامه یا IP...", "Search app or IP..."));
            }
        }

        private void ApplyBiDiTextDirection()
        {
            RightToLeft rtl = I18n.IsFa ? RightToLeft.Yes : RightToLeft.No;
            Control[] targets = new Control[] {
                lblPageBreadcrumb, lblPageTitle, lblSessionData,
                lblDlTitle, lblDlSub, lblUlTitle, lblUlSub, lblSysTitle, lblSysSub,
                lblChartTitle, lblPeakBanner, lblCount, chkInternetOnly,
                btnSpeedtest, btnThemeToggle, btnToggleWidget, btnRefresh,
                lblHistTotalDlSub, lblHistTotalUlSub, lblHistAppCount,
                btnSingleApp, btnCompareApps, btnDateRange, btnExportExcel,
                lblIpCardHeader, lblIpStatusBadge, lblIpDetailLine,
                btnShareIp, btnCopyIp, btnRefreshIp,
                lblDiagHeader, lblDiagSubHeader,
                lblSettingsHeaderTitle, lblSettingsHeaderSub,
                btnToggleStartup, btnClearData, btnOpenDataFolder, btnCheckUpdates,
                lblFwTitle, lblFwStatus, lblFwSelectPrompt, btnFwBlockSelected, btnFwBrowseExe, btnFwUnblockAll,
                lblFwListTitle, lblFwBlockedCount,
                lblDnsTitle, lblDnsCurrentBadge, lblDnsAdapterLabel, btnDnsResetDhcp, btnDnsFlush, btnDnsBenchmark,
                lblDnsDohHint, lblDnsListTitle, lblDnsLookupPrompt, btnDnsLookup, lblDnsCustomTitle,
                lblCustomDns1, lblCustomDns2, btnApplyCustomDns
            };
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] != null) targets[i].RightToLeft = rtl;
            }

            if (historyTitleLabels != null)
            {
                for (int i = 0; i < historyTitleLabels.Count; i++) historyTitleLabels[i].RightToLeft = rtl;
            }
            if (myIpTitleLabels != null)
            {
                for (int i = 0; i < myIpTitleLabels.Count; i++) myIpTitleLabels[i].RightToLeft = rtl;
            }
            if (myIpSubLabels != null)
            {
                for (int i = 0; i < myIpSubLabels.Count; i++) myIpSubLabels[i].RightToLeft = rtl;
            }
            if (myIpDiagTitles != null)
            {
                for (int i = 0; i < myIpDiagTitles.Count; i++) myIpDiagTitles[i].RightToLeft = rtl;
            }
            if (myIpDiagSubs != null)
            {
                for (int i = 0; i < myIpDiagSubs.Count; i++) myIpDiagSubs[i].RightToLeft = rtl;
            }
            if (settingsHeaders != null)
            {
                for (int i = 0; i < settingsHeaders.Count; i++) settingsHeaders[i].RightToLeft = rtl;
            }
            if (settingsSubtitles != null)
            {
                for (int i = 0; i < settingsSubtitles.Count; i++) settingsSubtitles[i].RightToLeft = rtl;
            }
        }

        private static string GetAppVersionString()
        {
            try
            {
                object[] attrs = typeof(MainForm).Assembly.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                if (attrs.Length > 0)
                {
                    string infoVer = ((AssemblyInformationalVersionAttribute)attrs[0]).InformationalVersion;
                    if (!string.IsNullOrEmpty(infoVer))
                        return infoVer;
                }
                Version v = typeof(MainForm).Assembly.GetName().Version;
                if (v != null)
                    return string.Format("{0}.{1}.{2}", v.Major, v.Minor, v.Build);
            }
            catch { }
            return Application.ProductVersion;
        }
    }
}
