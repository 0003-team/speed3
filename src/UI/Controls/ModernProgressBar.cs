using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SpeedThree
{
    // ==========================================
    // Modern Rounded Pill Progress Bar
    // ==========================================
    public class ModernProgressBar : Control
    {
        private int _minimum = 0;
        private int _maximum = 100;
        private int _value = 0;
        private Color _trackColor = Color.FromArgb(226, 232, 240);
        private Color _barColor = Color.FromArgb(37, 99, 235);
        private Color _warningColor = Color.FromArgb(245, 158, 11);
        private Color _dangerColor = Color.FromArgb(239, 68, 68);
        private bool _enableLoadColoring = true;

        public int Minimum
        {
            get { return _minimum; }
            set
            {
                if (_minimum != value)
                {
                    _minimum = value;
                    if (_maximum < _minimum) _maximum = _minimum;
                    if (_value < _minimum) _value = _minimum;
                    Invalidate();
                }
            }
        }

        public int Maximum
        {
            get { return _maximum; }
            set
            {
                if (_maximum != value)
                {
                    _maximum = Math.Max(_minimum, value);
                    if (_value > _maximum) _value = _maximum;
                    Invalidate();
                }
            }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(_minimum, Math.Min(_maximum, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    Invalidate();
                }
            }
        }

        public Color TrackColor
        {
            get { return _trackColor; }
            set
            {
                if (_trackColor != value)
                {
                    _trackColor = value;
                    Invalidate();
                }
            }
        }

        public Color BarColor
        {
            get { return _barColor; }
            set
            {
                if (_barColor != value)
                {
                    _barColor = value;
                    Invalidate();
                }
            }
        }

        public bool EnableLoadColoring
        {
            get { return _enableLoadColoring; }
            set
            {
                if (_enableLoadColoring != value)
                {
                    _enableLoadColoring = value;
                    Invalidate();
                }
            }
        }

        public ModernProgressBar()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;
            Size = new Size(160, 10);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 2 || h <= 2) return;

            int radius = Math.Max(2, h / 2);
            Rectangle trackRect = new Rectangle(0, 0, w - 1, h - 1);

            using (GraphicsPath trackPath = UiDraw.GetRoundedRectangle(trackRect, radius))
            using (SolidBrush trackBrush = new SolidBrush(_trackColor))
            {
                g.FillPath(trackBrush, trackPath);
            }

            int span = _maximum - _minimum;
            if (span <= 0) return;

            double ratio = (double)(_value - _minimum) / span;
            if (ratio <= 0.001) return;

            int fillW = (int)Math.Round(ratio * (w - 1));
            if (fillW < h && fillW > 0) fillW = Math.Min(w - 1, Math.Max(4, fillW));
            if (fillW <= 1) return;

            Color activeColor = _barColor;
            if (_enableLoadColoring)
            {
                if (ratio >= 0.90) activeColor = _dangerColor;
                else if (ratio >= 0.78) activeColor = _warningColor;
            }

            Rectangle fillRect = new Rectangle(0, 0, fillW, h - 1);
            int fillRadius = Math.Min(radius, fillW / 2);
            if (fillRadius < 1) fillRadius = 1;

            using (GraphicsPath fillPath = UiDraw.GetRoundedRectangle(fillRect, fillRadius))
            using (SolidBrush fillBrush = new SolidBrush(activeColor))
            {
                g.FillPath(fillBrush, fillPath);
            }
        }
    }
}
