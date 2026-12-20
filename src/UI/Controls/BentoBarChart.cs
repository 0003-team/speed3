using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SpeedThree
{
    // ==========================================
    // Bento Dual-Line Bandwidth Chart (DL Blue + UL Purple)
    // Monotone Cubic Bezier (zero negative-dip overshoot)
    // ==========================================
    public class BentoBarChart : Control
    {
        private int barCount = 32;
        private List<float> dataPoints = new List<float>();
        private List<float> ulPoints = new List<float>();
        private float maxSpeed = 24f;
        private string startAxisLabel = "30s ago";
        private string midAxisLabel = "15s ago";
        private string endAxisLabel = "Now";

        public Color InactiveBarColor { get; set; }
        public Color ActiveBarColor { get; set; }
        public Color UploadLineColor { get; set; }
        public Color ChartBg { get; set; }
        public Color AxisTextColor { get; set; }
        public Color GuideLineColor { get; set; }

        public BentoBarChart()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            Height = 105;
            InactiveBarColor = Color.FromArgb(226, 232, 240);
            ActiveBarColor = Color.FromArgb(37, 99, 235);
            UploadLineColor = Color.FromArgb(124, 58, 237);
            ChartBg = Color.FromArgb(255, 255, 255);
            BackColor = Color.FromArgb(255, 255, 255);
            AxisTextColor = Color.FromArgb(148, 163, 184);
            GuideLineColor = Color.FromArgb(226, 232, 240);

            for (int i = 0; i < barCount; i++)
            {
                dataPoints.Add(0f);
                ulPoints.Add(0f);
            }
        }

        public void ConfigureTimeline(int samplesCount, string startLabel, string midLabel, string endLabel)
        {
            if (samplesCount < 10) samplesCount = 10;
            barCount = samplesCount;
            startAxisLabel = startLabel ?? "40s ago";
            midAxisLabel = midLabel ?? "20s ago";
            endAxisLabel = endLabel ?? "Now";
            dataPoints.Clear();
            ulPoints.Clear();
            for (int i = 0; i < barCount; i++)
            {
                dataPoints.Add(0f);
                ulPoints.Add(0f);
            }
            maxSpeed = 24f;
            Invalidate();
        }

        public void ApplyTheme(ThemePalette t)
        {
            InactiveBarColor = t.ChartBarInactive;
            ActiveBarColor = t.AccentBlue;
            UploadLineColor = t.AccentPurple;
            ChartBg = t.CardBg;
            BackColor = t.CardBg;
            AxisTextColor = t.MutedText;
            GuideLineColor = t.CardBorder;
            Invalidate();
        }

        public void AddSample(float dlKb, float ulKb)
        {
            if (dlKb < 0f || float.IsNaN(dlKb) || float.IsInfinity(dlKb)) dlKb = 0f;
            if (ulKb < 0f || float.IsNaN(ulKb) || float.IsInfinity(ulKb)) ulKb = 0f;

            while (dataPoints.Count >= barCount) dataPoints.RemoveAt(0);
            while (ulPoints.Count >= barCount) ulPoints.RemoveAt(0);
            dataPoints.Add(dlKb);
            ulPoints.Add(ulKb);

            float highest = 0f;
            for (int i = 0; i < dataPoints.Count; i++)
            {
                if (dataPoints[i] > highest) highest = dataPoints[i];
                if (i < ulPoints.Count && ulPoints[i] > highest) highest = ulPoints[i];
            }
            maxSpeed = ComputeNiceCeiling(highest);

            Invalidate();
        }

        private static float ComputeNiceCeiling(float peakKb)
        {
            float target = Math.Max(24f, peakKb * 1.18f);
            float[] niceSteps = new float[] {
                24f, 50f, 100f, 200f, 300f, 500f,
                1024f, 2048f, 3072f, 5120f, 10240f,
                20480f, 51200f, 102400f, 204800f, 512000f, 1048576f
            };
            for (int i = 0; i < niceSteps.Length; i++)
            {
                if (target <= niceSteps[i]) return niceSteps[i];
            }
            return (float)(Math.Ceiling(target / 102400f) * 102400f);
        }

        private static string FormatScaleRate(float kbSec)
        {
            if (kbSec >= 1024f)
            {
                double mb = kbSec / 1024.0;
                return mb >= 10.0 ? string.Format("{0:0} MB/s", mb) : string.Format("{0:0.0} MB/s", mb);
            }
            return string.Format("{0:0} KB/s", kbSec);
        }

        // Fritsch-Carlson monotone cubic Bezier path: smooth curves with zero overshoot/undershoot
        private static GraphicsPath BuildMonotoneLinePath(PointF[] pts)
        {
            GraphicsPath path = new GraphicsPath();
            int n = pts.Length;
            if (n < 2) return path;

            float[] d = new float[n - 1];
            float[] m = new float[n];

            for (int i = 0; i < n - 1; i++)
            {
                float dx = pts[i + 1].X - pts[i].X;
                d[i] = dx > 0.0001f ? (pts[i + 1].Y - pts[i].Y) / dx : 0f;
            }

            m[0] = d[0];
            m[n - 1] = d[n - 2];
            for (int i = 1; i < n - 1; i++)
            {
                if (d[i - 1] * d[i] <= 0f)
                {
                    m[i] = 0f;
                }
                else
                {
                    m[i] = (d[i - 1] + d[i]) * 0.5f;
                }
            }

            for (int i = 0; i < n - 1; i++)
            {
                if (Math.Abs(d[i]) < 0.00001f)
                {
                    m[i] = 0f;
                    m[i + 1] = 0f;
                }
                else
                {
                    float alpha = m[i] / d[i];
                    float beta = m[i + 1] / d[i];
                    float sq = (alpha * alpha) + (beta * beta);
                    if (sq > 9f)
                    {
                        float tau = 3f / (float)Math.Sqrt(sq);
                        m[i] = tau * alpha * d[i];
                        m[i + 1] = tau * beta * d[i];
                    }
                }
            }

            for (int i = 0; i < n - 1; i++)
            {
                float dx3 = (pts[i + 1].X - pts[i].X) / 3f;
                PointF cp1 = new PointF(pts[i].X + dx3, pts[i].Y + (m[i] * dx3));
                PointF cp2 = new PointF(pts[i + 1].X - dx3, pts[i + 1].Y - (m[i + 1] * dx3));
                path.AddBezier(pts[i], cp1, cp2, pts[i + 1]);
            }

            return path;
        }

        private static void DrawSeries(
            Graphics g,
            PointF[] pts,
            int plotTop,
            int baselineY,
            Color lineColor,
            float lineWidth,
            int fillTopAlpha,
            int fillBottomAlpha)
        {
            int count = pts.Length;
            if (count < 2) return;

            using (GraphicsPath linePath = BuildMonotoneLinePath(pts))
            {
                using (GraphicsPath areaPath = (GraphicsPath)linePath.Clone())
                {
                    areaPath.AddLine(pts[count - 1].X, pts[count - 1].Y, pts[count - 1].X, baselineY);
                    areaPath.AddLine(pts[count - 1].X, baselineY, pts[0].X, baselineY);
                    areaPath.CloseFigure();

                    using (LinearGradientBrush areaBrush = new LinearGradientBrush(
                        new Point(0, plotTop),
                        new Point(0, baselineY),
                        Color.FromArgb(fillTopAlpha, lineColor),
                        Color.FromArgb(fillBottomAlpha, lineColor)))
                    {
                        g.FillPath(areaBrush, areaPath);
                    }
                }

                using (Pen pen = new Pen(lineColor, lineWidth))
                {
                    pen.LineJoin = LineJoin.Round;
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawPath(pen, linePath);
                }
            }

            // Live endpoint dot with soft halo
            PointF last = pts[count - 1];
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(72, lineColor)))
            using (SolidBrush dot = new SolidBrush(lineColor))
            {
                g.FillEllipse(halo, last.X - 4.5f, last.Y - 4.5f, 9f, 9f);
                g.FillEllipse(dot, last.X - 2.5f, last.Y - 2.5f, 5f, 5f);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (SolidBrush bg = new SolidBrush(ChartBg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            int plotLeft = 56;
            int plotRight = Width - 12;
            int plotTop = 22;
            int bottomMargin = 18;
            int baselineY = Height - bottomMargin;
            int plotWidth = plotRight - plotLeft;
            int usableHeight = baselineY - plotTop;
            int count = dataPoints.Count;

            if (count < 2 || usableHeight <= 8 || plotWidth <= 24) return;

            int midY = plotTop + (usableHeight / 2);

            // Subtle horizontal grid lines (100%, 50%, 0%)
            using (Pen gridPen = new Pen(Color.FromArgb(95, GuideLineColor), 1f))
            {
                gridPen.DashStyle = DashStyle.Dot;
                g.DrawLine(gridPen, plotLeft, plotTop, plotRight, plotTop);
                g.DrawLine(gridPen, plotLeft, midY, plotRight, midY);
            }
            using (Pen basePen = new Pen(Color.FromArgb(140, GuideLineColor), 1f))
            {
                g.DrawLine(basePen, plotLeft, baselineY, plotRight, baselineY);
            }

            // Y-Axis Scale Labels (left gutter)
            using (Font yFont = new Font("Segoe UI", 7f))
            using (SolidBrush yBrush = new SolidBrush(AxisTextColor))
            using (StringFormat rightFmt = new StringFormat())
            {
                rightFmt.Alignment = StringAlignment.Far;
                rightFmt.LineAlignment = StringAlignment.Center;
                g.DrawString(FormatScaleRate(maxSpeed), yFont, yBrush, new RectangleF(0, plotTop - 7, plotLeft - 6, 14), rightFmt);
                g.DrawString(FormatScaleRate(maxSpeed * 0.5f), yFont, yBrush, new RectangleF(0, midY - 7, plotLeft - 6, 14), rightFmt);
                g.DrawString("0", yFont, yBrush, new RectangleF(0, baselineY - 7, plotLeft - 6, 14), rightFmt);
            }

            // Build DL & UL point arrays
            PointF[] dlPts = new PointF[count];
            PointF[] ulPts = new PointF[count];
            float stepX = (float)plotWidth / (count - 1);

            for (int i = 0; i < count; i++)
            {
                float x = plotLeft + (i * stepX);

                float dlVal = dataPoints[i];
                float dlNorm = Math.Min(1f, Math.Max(0f, dlVal / maxSpeed));
                float dlY = baselineY - (dlNorm * usableHeight);
                dlPts[i] = new PointF(x, dlY);

                float ulVal = (i < ulPoints.Count) ? ulPoints[i] : 0f;
                float ulNorm = Math.Min(1f, Math.Max(0f, ulVal / maxSpeed));
                float ulY = baselineY - (ulNorm * usableHeight);
                ulPts[i] = new PointF(x, ulY);
            }

            // Clip curves tightly to plot bounds (with room for live dots)
            GraphicsState savedState = g.Save();
            g.SetClip(new Rectangle(plotLeft - 2, plotTop - 5, plotWidth + 8, usableHeight + 10));

            // Draw Download (Blue) first with soft area fill, then Upload (Purple) with lighter fill
            DrawSeries(g, dlPts, plotTop, baselineY, ActiveBarColor, 2.0f, 48, 4);
            DrawSeries(g, ulPts, plotTop, baselineY, UploadLineColor, 1.8f, 24, 2);

            g.Restore(savedState);

            // Compact top-left legend aligned with plotLeft
            using (Font legendFont = new Font("Segoe UI", 7.25f, FontStyle.Bold))
            using (SolidBrush dlBrush = new SolidBrush(ActiveBarColor))
            using (SolidBrush ulBrush = new SolidBrush(UploadLineColor))
            using (SolidBrush textBrush = new SolidBrush(AxisTextColor))
            {
                string dlLegend = I18n.T("دانلود", "DL");
                string ulLegend = I18n.T("آپلود", "UL");

                g.FillEllipse(dlBrush, plotLeft, 5, 7, 7);
                g.DrawString(dlLegend, legendFont, textBrush, plotLeft + 10, 2);
                float dlW = g.MeasureString(dlLegend, legendFont).Width;

                float ulX = plotLeft + 18f + dlW;
                g.FillEllipse(ulBrush, ulX, 5, 7, 7);
                g.DrawString(ulLegend, legendFont, textBrush, ulX + 10f, 2);
            }

            // Time axis labels aligned with plot area
            using (Font axisFont = new Font("Segoe UI", 7.25f))
            using (SolidBrush axisBrush = new SolidBrush(AxisTextColor))
            {
                g.DrawString(startAxisLabel, axisFont, axisBrush, plotLeft, Height - 15);
                SizeF midSz = g.MeasureString(midAxisLabel, axisFont);
                g.DrawString(midAxisLabel, axisFont, axisBrush, plotLeft + ((plotWidth - midSz.Width) / 2f), Height - 15);
                SizeF endSz = g.MeasureString(endAxisLabel, axisFont);
                g.DrawString(endAxisLabel, axisFont, axisBrush, plotRight - endSz.Width, Height - 15);
            }
        }
    }
}
