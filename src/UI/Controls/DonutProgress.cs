using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SpeedThree
{
    // ==========================================
    // Donut Circular Progress Ring
    // ==========================================
    public class DonutProgress : Control
    {
        private int _value = 0;
        public Color RingColor { get; set; }
        public Color TrackColor { get; set; }
        public Color TextColor { get; set; }
        public string CenterLabel { get; set; }

        public DonutProgress()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(58, 58);
            RingColor = Color.FromArgb(37, 99, 235);
            TrackColor = Color.FromArgb(241, 245, 249);
            TextColor = Color.FromArgb(15, 23, 42);
            CenterLabel = "0%";
            BackColor = Color.FromArgb(255, 255, 255);
            DoubleBuffered = true;
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(0, Math.Min(100, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    CenterLabel = _value + "%";
                    Invalidate();
                }
            }
        }

        public void ApplyTheme(ThemePalette t)
        {
            RingColor = t.AccentBlue;
            TrackColor = t.DonutTrack;
            TextColor = t.PrimaryText;
            BackColor = t.CardBg;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = Parent != null ? Parent.BackColor : BackColor;
            using (SolidBrush bgBrush = new SolidBrush(bg))
            {
                g.FillRectangle(bgBrush, ClientRectangle);
            }

            int pad = 5;
            int size = Math.Min(Width, Height) - (pad * 2);
            Rectangle rect = new Rectangle(pad, pad, size, size);
            float stroke = 5.5f;

            using (Pen trackPen = new Pen(TrackColor, stroke))
            {
                g.DrawEllipse(trackPen, rect);
            }

            if (_value > 0)
            {
                using (Pen arcPen = new Pen(RingColor, stroke))
                {
                    arcPen.StartCap = LineCap.Round;
                    arcPen.EndCap = LineCap.Round;
                    float sweep = (_value / 100.0f) * 360f;
                    g.DrawArc(arcPen, rect, -90, sweep);
                }
            }

            using (Font font = new Font("Segoe UI", 8.25f, FontStyle.Bold))
            using (SolidBrush textBrush = new SolidBrush(TextColor))
            {
                SizeF sz = g.MeasureString(CenterLabel, font);
                g.DrawString(CenterLabel, font, textBrush, (Width - sz.Width) / 2f, (Height - sz.Height) / 2f);
            }
        }
    }
}
