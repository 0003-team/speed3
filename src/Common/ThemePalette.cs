using System.Drawing;

namespace SpeedThree
{
    // ==========================================
    // Theme Palette Definitions
    // ==========================================
    public class ThemePalette
    {
        public bool IsDark;
        public Color WindowBg;
        public Color SidebarBg;
        public Color CardBg;
        public Color CardBorder;
        public Color PrimaryText;
        public Color MutedText;
        public Color SubtitleText;
        public Color ActiveNavBg;
        public Color ActiveNavText;
        public Color InactiveNavText;
        public Color AccentBlue;
        public Color AccentPurple;
        public Color AccentGreen;
        public Color GridRowAlt;
        public Color GridLine;
        public Color ChartBarInactive;
        public Color DonutTrack;
        public Color ButtonBg;
        public Color ButtonBorder;
        public Color InputBg;

        public static ThemePalette Light()
        {
            ThemePalette t = new ThemePalette();
            t.IsDark = false;
            t.WindowBg = Color.FromArgb(243, 244, 246);        // #F3F4F6
            t.SidebarBg = Color.FromArgb(255, 255, 255);       // #FFFFFF
            t.CardBg = Color.FromArgb(255, 255, 255);          // #FFFFFF
            t.CardBorder = Color.FromArgb(226, 232, 240);      // #E2E8F0
            t.PrimaryText = Color.FromArgb(15, 23, 42);         // #0F172A
            t.MutedText = Color.FromArgb(100, 116, 139);       // #64748B
            t.SubtitleText = Color.FromArgb(148, 163, 184);    // #94A3B8
            t.ActiveNavBg = Color.FromArgb(239, 246, 255);     // #EFF6FF
            t.ActiveNavText = Color.FromArgb(37, 99, 235);     // #2563EB
            t.InactiveNavText = Color.FromArgb(71, 85, 105);   // #475569
            t.AccentBlue = Color.FromArgb(37, 99, 235);        // #2563EB
            t.AccentPurple = Color.FromArgb(124, 58, 237);     // #7C3AED
            t.AccentGreen = Color.FromArgb(16, 185, 129);      // #10B981
            t.GridRowAlt = Color.FromArgb(248, 250, 252);      // #F8FAFC
            t.GridLine = Color.FromArgb(241, 245, 249);        // #F1F5F9
            t.ChartBarInactive = Color.FromArgb(226, 232, 240);// #E2E8F0
            t.DonutTrack = Color.FromArgb(241, 245, 249);      // #F1F5F9
            t.ButtonBg = Color.FromArgb(241, 245, 249);        // #F1F5F9
            t.ButtonBorder = Color.FromArgb(226, 232, 240);    // #E2E8F0
            t.InputBg = Color.FromArgb(255, 255, 255);
            return t;
        }

        public static ThemePalette Dark()
        {
            ThemePalette t = new ThemePalette();
            t.IsDark = true;
            t.WindowBg = Color.FromArgb(13, 15, 20);          // #0D0F14
            t.SidebarBg = Color.FromArgb(18, 21, 30);         // #12151E
            t.CardBg = Color.FromArgb(21, 24, 34);            // #151822
            t.CardBorder = Color.FromArgb(34, 40, 56);        // #222838
            t.PrimaryText = Color.FromArgb(255, 255, 255);
            t.MutedText = Color.FromArgb(148, 163, 184);
            t.SubtitleText = Color.FromArgb(100, 116, 139);
            t.ActiveNavBg = Color.FromArgb(32, 40, 58);
            t.ActiveNavText = Color.FromArgb(56, 189, 248);
            t.InactiveNavText = Color.FromArgb(148, 163, 184);
            t.AccentBlue = Color.FromArgb(56, 189, 248);
            t.AccentPurple = Color.FromArgb(192, 132, 252);
            t.AccentGreen = Color.FromArgb(74, 222, 128);
            t.GridRowAlt = Color.FromArgb(24, 28, 40);
            t.GridLine = Color.FromArgb(32, 38, 54);
            t.ChartBarInactive = Color.FromArgb(35, 43, 62);
            t.DonutTrack = Color.FromArgb(32, 38, 54);
            t.ButtonBg = Color.FromArgb(28, 35, 50);
            t.ButtonBorder = Color.FromArgb(38, 48, 70);
            t.InputBg = Color.FromArgb(28, 33, 46);
            return t;
        }
    }
}
