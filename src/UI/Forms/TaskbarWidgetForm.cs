using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SpeedThree
{
    // ==========================================
    // Native Taskbar Docked Widget Form
    // ==========================================
    public class TaskbarWidgetForm : Form
    {
        private Label lblDl;
        private Label lblUl;
        private Action onOpenMainAction;
        public bool IsLocked { get; set; }
        private ToolStripMenuItem itemLock;
        private ToolStripMenuItem itemAutoHideFullscreen;
        private ToolStripMenuItem mSnapLeft;
        private ToolStripMenuItem mSnapCenter;
        private ToolStripMenuItem mSnapRight;
        private ToolStripMenuItem mOpen;
        private ToolStripMenuItem mHide;
        private System.Windows.Forms.Timer watchdogTimer;
        private System.Windows.Forms.Timer menuOutsideClickTimer;
        private ContextMenuStrip widgetMenu;
        private bool waitForMenuButtonRelease = false;
        private Point? customPosition = null;
        private bool isCustomPosition = false;
        private ThemePalette currentTheme = ThemePalette.Light();
        private float lastDlKb = 0;
        private float lastUlKb = 0;
        private bool autoHideFullscreen = true;
        private bool hiddenByUser = false;
        private bool hiddenByFullscreen = false;
        private readonly System.Text.StringBuilder fgClassBuffer = new System.Text.StringBuilder(64);

        public bool IsUserVisible { get { return !hiddenByUser; } }

        public void ShowByUser()
        {
            hiddenByUser = false;
            hiddenByFullscreen = false;
            if (!this.Visible) this.Show();
            if (IsLocked) ReassertPosition();
        }

        public void HideByUser()
        {
            hiddenByUser = true;
            hiddenByFullscreen = false;
            if (this.Visible) this.Hide();
        }

        public void ToggleByUser()
        {
            if (hiddenByUser) ShowByUser();
            else HideByUser();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TOPMOST | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        public void ApplyTheme(ThemePalette t)
        {
            if (t == null) return;
            currentTheme = t;
            this.BackColor = t.IsDark ? Color.FromArgb(17, 24, 39) : Color.FromArgb(255, 255, 255);
            UpdateSpeedColors();

            if (this.ContextMenuStrip != null)
            {
                Color menuBg = t.IsDark ? Color.FromArgb(21, 24, 34) : Color.FromArgb(255, 255, 255);
                this.ContextMenuStrip.BackColor = menuBg;
                this.ContextMenuStrip.ForeColor = t.PrimaryText;
                foreach (ToolStripItem item in this.ContextMenuStrip.Items)
                {
                    item.BackColor = menuBg;
                    item.ForeColor = t.PrimaryText;
                }
            }

            this.Invalidate();
        }

        private void UpdateSpeedColors()
        {
            Color dlActiveColor = currentTheme.IsDark ? Color.FromArgb(56, 189, 248) : Color.FromArgb(2, 132, 199);
            Color ulActiveColor = currentTheme.IsDark ? Color.FromArgb(192, 132, 252) : Color.FromArgb(124, 58, 237);
            Color idleColor = currentTheme.IsDark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);

            if (lblDl != null) lblDl.ForeColor = lastDlKb > 2.0f ? dlActiveColor : idleColor;
            if (lblUl != null) lblUl.ForeColor = lastUlKb > 2.0f ? ulActiveColor : idleColor;
        }

        public TaskbarWidgetForm(Action onOpenMain)
        {
            onOpenMainAction = onOpenMain;
            IsLocked = true;

            this.FormBorderStyle = FormBorderStyle.None;
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(188, 34);
            this.BackColor = Color.FromArgb(255, 255, 255);
            this.DoubleBuffered = true;

            lblDl = new Label();
            lblDl.Text = "↓ 0 KB/s";
            lblDl.Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            lblDl.ForeColor = Color.FromArgb(100, 116, 139);
            lblDl.Location = new Point(8, 7);
            lblDl.AutoSize = true;
            lblDl.BackColor = Color.Transparent;
            this.Controls.Add(lblDl);

            lblUl = new Label();
            lblUl.Text = "↑ 0 KB/s";
            lblUl.Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            lblUl.ForeColor = Color.FromArgb(100, 116, 139);
            lblUl.Location = new Point(98, 7);
            lblUl.AutoSize = true;
            lblUl.BackColor = Color.Transparent;
            this.Controls.Add(lblUl);

            this.MouseDown += new MouseEventHandler(OnMouseDown);
            lblDl.MouseDown += new MouseEventHandler(OnMouseDown);
            lblUl.MouseDown += new MouseEventHandler(OnMouseDown);

            this.DoubleClick += delegate { if (onOpenMainAction != null) onOpenMainAction(); };
            lblDl.DoubleClick += delegate { if (onOpenMainAction != null) onOpenMainAction(); };
            lblUl.DoubleClick += delegate { if (onOpenMainAction != null) onOpenMainAction(); };

            ContextMenuStrip menu = new ContextMenuStrip();
            itemLock = new ToolStripMenuItem(IsLocked ? I18n.T("✓ قفل موقعیت", "✓ Lock Position") : I18n.T("قفل موقعیت", "Lock Position"));
            itemLock.Click += delegate { ToggleLock(); };

            itemAutoHideFullscreen = new ToolStripMenuItem(GetAutoHideMenuText());
            itemAutoHideFullscreen.Click += delegate { ToggleAutoHideFullscreen(); };

            mSnapLeft = new ToolStripMenuItem(I18n.T("چسباندن: سمت چپ تسک‌بار (استارت)", "Snap: Taskbar Left (Start / Search)"));
            mSnapLeft.Click += delegate { SnapToTaskbarLeft(); };

            mSnapCenter = new ToolStripMenuItem(I18n.T("چسباندن: وسط تسک‌بار", "Snap: Taskbar Center"));
            mSnapCenter.Click += delegate { SnapToTaskbarCenter(); };

            mSnapRight = new ToolStripMenuItem(I18n.T("چسباندن: سمت راست تسک‌بار (کنار ساعت)", "Snap: Taskbar Right (Next to Tray)"));
            mSnapRight.Click += delegate { SnapToTaskbarRight(); };

            mOpen = new ToolStripMenuItem(I18n.T("نمایش داشبورد speedthree", "Open speedthree Dashboard"));
            mOpen.Click += delegate { if (onOpenMainAction != null) onOpenMainAction(); };

            mHide = new ToolStripMenuItem(I18n.T("مخفی کردن ویجت تسک‌بار", "Hide Taskbar Widget"));
            mHide.Click += delegate { HideByUser(); };

            menu.Items.Add(itemLock);
            menu.Items.Add(itemAutoHideFullscreen);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(mSnapLeft);
            menu.Items.Add(mSnapCenter);
            menu.Items.Add(mSnapRight);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(mOpen);
            menu.Items.Add(mHide);

            widgetMenu = menu;
            this.ContextMenuStrip = widgetMenu;

            menuOutsideClickTimer = new System.Windows.Forms.Timer();
            menuOutsideClickTimer.Interval = 40;
            menuOutsideClickTimer.Tick += new EventHandler(OnMenuOutsideClickTimerTick);

            widgetMenu.Opened += delegate {
                try
                {
                    if (widgetMenu.IsHandleCreated)
                    {
                        NativeMethods.SetForegroundWindow(widgetMenu.Handle);
                    }
                }
                catch { }
                waitForMenuButtonRelease = true;
                if (menuOutsideClickTimer != null) menuOutsideClickTimer.Start();
            };

            widgetMenu.Closed += delegate {
                if (menuOutsideClickTimer != null) menuOutsideClickTimer.Stop();
            };

            this.Deactivate += delegate {
                if (widgetMenu != null && widgetMenu.Visible)
                {
                    widgetMenu.Close(ToolStripDropDownCloseReason.AppFocusChange);
                }
            };

            watchdogTimer = new System.Windows.Forms.Timer();
            watchdogTimer.Interval = 500;
            watchdogTimer.Tick += delegate {
                UpdateFullscreenAutoHide();
                if (IsLocked && this.Visible && !hiddenByFullscreen && !hiddenByUser && (widgetMenu == null || !widgetMenu.Visible))
                {
                    ReassertPosition();
                }
            };
            watchdogTimer.Start();

            LoadPosition();
            ReassertPosition();
        }

        public void LoadPosition()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\speedthree", false))
                {
                    if (key != null)
                    {
                        object objCustom = key.GetValue("WidgetCustom");
                        object objX = key.GetValue("WidgetX");
                        object objY = key.GetValue("WidgetY");
                        object objLocked = key.GetValue("WidgetLocked");
                        object objAutoHide = key.GetValue("WidgetAutoHideFullscreen");

                        if (objAutoHide != null)
                        {
                            autoHideFullscreen = Convert.ToInt32(objAutoHide) == 1;
                            if (itemAutoHideFullscreen != null) itemAutoHideFullscreen.Text = GetAutoHideMenuText();
                        }

                        if (objLocked != null)
                        {
                            IsLocked = Convert.ToInt32(objLocked) == 1;
                            if (itemLock != null) itemLock.Text = IsLocked ? I18n.T("✓ قفل موقعیت", "✓ Lock Position") : I18n.T("قفل موقعیت", "Lock Position");
                            this.Cursor = IsLocked ? Cursors.Default : Cursors.SizeAll;
                            if (lblDl != null) lblDl.Cursor = this.Cursor;
                            if (lblUl != null) lblUl.Cursor = this.Cursor;
                        }

                        if (objCustom != null && Convert.ToInt32(objCustom) == 1 && objX != null && objY != null)
                        {
                            int x = Convert.ToInt32(objX);
                            int y = Convert.ToInt32(objY);
                            if (x >= 0 && y >= 0)
                            {
                                customPosition = new Point(x, y);
                                isCustomPosition = true;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        public void SavePosition()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\speedthree"))
                {
                    if (key != null)
                    {
                        key.SetValue("WidgetCustom", isCustomPosition ? 1 : 0);
                        key.SetValue("WidgetLocked", IsLocked ? 1 : 0);
                        key.SetValue("WidgetAutoHideFullscreen", autoHideFullscreen ? 1 : 0);
                        if (isCustomPosition && customPosition.HasValue)
                        {
                            key.SetValue("WidgetX", customPosition.Value.X);
                            key.SetValue("WidgetY", customPosition.Value.Y);
                        }
                    }
                }
            }
            catch { }
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            if (!IsLocked)
            {
                customPosition = this.Location;
                isCustomPosition = true;
            }
        }

        private string GetAutoHideMenuText()
        {
            return autoHideFullscreen
                ? I18n.T("✓ مخفی خودکار در تمام‌صفحه", "✓ Auto-Hide in Fullscreen")
                : I18n.T("مخفی خودکار در تمام‌صفحه", "Auto-Hide in Fullscreen");
        }

        private void ToggleAutoHideFullscreen()
        {
            autoHideFullscreen = !autoHideFullscreen;
            if (itemAutoHideFullscreen != null) itemAutoHideFullscreen.Text = GetAutoHideMenuText();
            if (!autoHideFullscreen && hiddenByFullscreen)
            {
                hiddenByFullscreen = false;
                if (!hiddenByUser)
                {
                    if (!this.Visible) this.Show();
                    if (IsLocked) ReassertPosition();
                }
            }
            SavePosition();
        }

        private void UpdateFullscreenAutoHide()
        {
            if (hiddenByUser) return;
            if (widgetMenu != null && widgetMenu.Visible) return;

            if (!autoHideFullscreen)
            {
                if (hiddenByFullscreen)
                {
                    hiddenByFullscreen = false;
                    if (!this.Visible) this.Show();
                    if (IsLocked) ReassertPosition();
                }
                return;
            }

            if (!this.IsHandleCreated) return;
            Screen targetScreen = Screen.FromHandle(this.Handle);
            bool isFs = NativeMethods.IsFullscreenActiveOnScreen(targetScreen, this.Handle, fgClassBuffer);

            if (isFs && !hiddenByFullscreen)
            {
                hiddenByFullscreen = true;
                if (this.Visible) this.Hide();
            }
            else if (!isFs && hiddenByFullscreen)
            {
                hiddenByFullscreen = false;
                if (!this.Visible) this.Show();
                if (IsLocked) ReassertPosition();
            }
        }

        private void ToggleLock()
        {
            IsLocked = !IsLocked;
            itemLock.Text = IsLocked ? I18n.T("✓ قفل موقعیت", "✓ Lock Position") : I18n.T("قفل موقعیت", "Lock Position");
            this.Cursor = IsLocked ? Cursors.Default : Cursors.SizeAll;
            lblDl.Cursor = this.Cursor;
            lblUl.Cursor = this.Cursor;
            if (IsLocked)
            {
                customPosition = this.Location;
                isCustomPosition = true;
                ReassertPosition();
            }
            SavePosition();
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            if (!IsLocked && e.Button == MouseButtons.Left)
            {
                NativeMethods.ReleaseCapture();
                NativeMethods.SendMessage(this.Handle, NativeMethods.WM_NCLBUTTONDOWN, NativeMethods.HT_CAPTION, 0);
                customPosition = this.Location;
                isCustomPosition = true;
                SavePosition();
            }
        }

        public void SnapToTaskbarLeft()
        {
            try
            {
                IntPtr tb = NativeMethods.FindWindow("Shell_TrayWnd", null);
                if (tb != IntPtr.Zero)
                {
                    NativeMethods.RECT tbRect;
                    NativeMethods.GetWindowRect(tb, out tbRect);
                    int tbHeight = tbRect.Bottom - tbRect.Top;
                    int targetX = tbRect.Left + 16;
                    int targetY = tbRect.Top + (tbHeight - this.Height) / 2;
                    customPosition = new Point(targetX, targetY);
                    isCustomPosition = true;
                    SavePosition();
                    NativeMethods.SetWindowPos(this.Handle, NativeMethods.HWND_TOPMOST, targetX, targetY, this.Width, this.Height, NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOACTIVATE);
                    return;
                }
            }
            catch { }
        }

        public void SnapToTaskbarCenter()
        {
            try
            {
                IntPtr tb = NativeMethods.FindWindow("Shell_TrayWnd", null);
                if (tb != IntPtr.Zero)
                {
                    NativeMethods.RECT tbRect;
                    NativeMethods.GetWindowRect(tb, out tbRect);
                    int tbHeight = tbRect.Bottom - tbRect.Top;
                    int targetX = tbRect.Left + ((tbRect.Right - tbRect.Left) - this.Width) / 2;
                    int targetY = tbRect.Top + (tbHeight - this.Height) / 2;
                    customPosition = new Point(targetX, targetY);
                    isCustomPosition = true;
                    SavePosition();
                    NativeMethods.SetWindowPos(this.Handle, NativeMethods.HWND_TOPMOST, targetX, targetY, this.Width, this.Height, NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOACTIVATE);
                    return;
                }
            }
            catch { }
        }

        public void SnapToTaskbarRight()
        {
            isCustomPosition = false;
            customPosition = null;
            SavePosition();
            ReassertPosition();
        }

        public void SnapToTaskbar()
        {
            ReassertPosition();
        }

        public void ReassertPosition()
        {
            try
            {
                IntPtr tb = NativeMethods.FindWindow("Shell_TrayWnd", null);
                if (tb != IntPtr.Zero)
                {
                    NativeMethods.RECT tbRect;
                    NativeMethods.GetWindowRect(tb, out tbRect);
                    int tbHeight = tbRect.Bottom - tbRect.Top;

                    if (isCustomPosition && customPosition.HasValue)
                    {
                        int posX = customPosition.Value.X;
                        int posY = customPosition.Value.Y;
                        if (posY >= tbRect.Top - 15 && posY <= tbRect.Bottom + 15)
                        {
                            posY = tbRect.Top + (tbHeight - this.Height) / 2;
                        }
                        NativeMethods.SetWindowPos(this.Handle, NativeMethods.HWND_TOPMOST, posX, posY, this.Width, this.Height, NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOACTIVATE);
                        return;
                    }

                    IntPtr tray = NativeMethods.FindWindowEx(tb, IntPtr.Zero, "TrayNotifyWnd", null);
                    NativeMethods.RECT trayRect;
                    if (tray != IntPtr.Zero && NativeMethods.GetWindowRect(tray, out trayRect) && trayRect.Left > 0)
                    {
                        int targetX = trayRect.Left - this.Width - 12;
                        int targetY = tbRect.Top + (tbHeight - this.Height) / 2;
                        NativeMethods.SetWindowPos(this.Handle, NativeMethods.HWND_TOPMOST, targetX, targetY, this.Width, this.Height, NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOACTIVATE);
                        return;
                    }

                    int fallbackX = tbRect.Right - this.Width - 320;
                    int fallbackY = tbRect.Top + (tbHeight - this.Height) / 2;
                    NativeMethods.SetWindowPos(this.Handle, NativeMethods.HWND_TOPMOST, fallbackX, fallbackY, this.Width, this.Height, NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOACTIVATE);
                    return;
                }
            }
            catch { }

            if (isCustomPosition && customPosition.HasValue)
            {
                NativeMethods.SetWindowPos(this.Handle, NativeMethods.HWND_TOPMOST, customPosition.Value.X, customPosition.Value.Y, this.Width, this.Height, NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOACTIVATE);
                return;
            }

            Rectangle screen = Screen.PrimaryScreen.Bounds;
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            int taskbarH = screen.Bottom - work.Bottom;
            int defX = screen.Right - this.Width - 320;
            int defY = taskbarH > 0 ? work.Bottom + (taskbarH - this.Height) / 2 : work.Bottom - this.Height - 6;
            NativeMethods.SetWindowPos(this.Handle, NativeMethods.HWND_TOPMOST, defX, defY, this.Width, this.Height, NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOACTIVATE);
        }

        public void UpdateSpeeds(float dlKb, float ulKb)
        {
            lastDlKb = dlKb;
            lastUlKb = ulKb;

            string dlStr = dlKb >= 1024 
                ? string.Format("↓ {0:0.0} MB/s", dlKb / 1024.0) 
                : (dlKb >= 100 ? string.Format("↓ {0:0} KB/s", dlKb) : string.Format("↓ {0:0.#} KB/s", dlKb));

            string ulStr = ulKb >= 1024 
                ? string.Format("↑ {0:0.0} MB/s", ulKb / 1024.0) 
                : (ulKb >= 100 ? string.Format("↑ {0:0} KB/s", ulKb) : string.Format("↑ {0:0.#} KB/s", ulKb));

            lblDl.Text = dlStr;
            lblUl.Text = ulStr;

            UpdateSpeedColors();

            if (IsLocked && this.Visible && !hiddenByFullscreen && !hiddenByUser && (widgetMenu == null || !widgetMenu.Visible))
            {
                ReassertPosition();
            }
        }

        private void OnMenuOutsideClickTimerTick(object sender, EventArgs e)
        {
            if (widgetMenu == null || !widgetMenu.Visible)
            {
                if (menuOutsideClickTimer != null) menuOutsideClickTimer.Stop();
                return;
            }

            bool leftDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
            bool rightDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0;
            bool midDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_MBUTTON) & 0x8000) != 0;
            bool anyDown = leftDown || rightDown || midDown;

            if (waitForMenuButtonRelease)
            {
                if (!anyDown)
                {
                    waitForMenuButtonRelease = false;
                }
                return;
            }

            if (anyDown && !widgetMenu.Bounds.Contains(Cursor.Position))
            {
                widgetMenu.Close(ToolStripDropDownCloseReason.AppFocusChange);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (watchdogTimer != null) { watchdogTimer.Stop(); watchdogTimer.Dispose(); watchdogTimer = null; }
                if (menuOutsideClickTimer != null) { menuOutsideClickTimer.Stop(); menuOutsideClickTimer.Dispose(); menuOutsideClickTimer = null; }
            }
            base.Dispose(disposing);
        }

        public void ApplyLanguage()
        {
            if (itemLock != null) itemLock.Text = IsLocked ? I18n.T("✓ قفل موقعیت", "✓ Lock Position") : I18n.T("قفل موقعیت", "Lock Position");
            if (itemAutoHideFullscreen != null) itemAutoHideFullscreen.Text = GetAutoHideMenuText();
            if (mSnapLeft != null) mSnapLeft.Text = I18n.T("چسباندن: سمت چپ تسک‌بار (استارت)", "Snap: Taskbar Left (Start / Search)");
            if (mSnapCenter != null) mSnapCenter.Text = I18n.T("چسباندن: وسط تسک‌بار", "Snap: Taskbar Center");
            if (mSnapRight != null) mSnapRight.Text = I18n.T("چسباندن: سمت راست تسک‌بار (کنار ساعت)", "Snap: Taskbar Right (Next to Tray)");
            if (mOpen != null) mOpen.Text = I18n.T("نمایش داشبورد speedthree", "Open speedthree Dashboard");
            if (mHide != null) mHide.Text = I18n.T("مخفی کردن ویجت تسک‌بار", "Hide Taskbar Widget");
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bgColor = currentTheme.IsDark ? Color.FromArgb(17, 24, 39) : Color.FromArgb(255, 255, 255);
            Color borderColor = currentTheme.IsDark ? Color.FromArgb(55, 65, 81) : Color.FromArgb(226, 232, 240);
            Color sepColor = currentTheme.IsDark ? Color.FromArgb(45, 55, 72) : Color.FromArgb(226, 232, 240);

            using (GraphicsPath path = UiDraw.GetRoundedRectangle(new Rectangle(0, 0, Width - 1, Height - 1), 6))
            {
                using (SolidBrush bgBrush = new SolidBrush(bgColor))
                {
                    g.FillPath(bgBrush, path);
                }
                using (Pen p = new Pen(borderColor, 1f))
                {
                    g.DrawPath(p, path);
                }
            }

            using (Pen sep = new Pen(sepColor, 1))
            {
                g.DrawLine(sep, 92, 6, 92, Height - 6);
            }
        }
    }
}
