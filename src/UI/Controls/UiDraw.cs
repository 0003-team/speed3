using System.Drawing;
using System.Drawing.Drawing2D;

namespace SpeedThree
{
    // ==========================================
    // UI Helpers: Rounded Rectangles
    // ==========================================
    public static class UiDraw
    {
        public static GraphicsPath GetRoundedRectangle(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            int diameter = radius * 2;
            Rectangle arc = new Rectangle(bounds.Location, new Size(diameter, diameter));

            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Bitmap CreateShieldIcon(Color fillColor)
        {
            Bitmap bmp = new Bitmap(14, 14);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                PointF[] pts = new PointF[] {
                    new PointF(7f, 1.2f),
                    new PointF(12.2f, 3.2f),
                    new PointF(11.8f, 7.6f),
                    new PointF(7f, 12.8f),
                    new PointF(2.2f, 7.6f),
                    new PointF(1.8f, 3.2f)
                };
                using (SolidBrush br = new SolidBrush(fillColor))
                {
                    g.FillPolygon(br, pts);
                }
            }
            return bmp;
        }

        public static Bitmap CreateHeartIcon(Color fillColor)
        {
            Bitmap bmp = new Bitmap(14, 14);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddBezier(7f, 12.2f, 2.2f, 8.8f, 1.0f, 5.2f, 3.2f, 3.0f);
                    path.AddBezier(3.2f, 3.0f, 4.8f, 1.5f, 6.6f, 2.3f, 7.0f, 4.0f);
                    path.AddBezier(7.0f, 4.0f, 7.4f, 2.3f, 9.2f, 1.5f, 10.8f, 3.0f);
                    path.AddBezier(10.8f, 3.0f, 13.0f, 5.2f, 11.8f, 8.8f, 7.0f, 12.2f);
                    path.CloseFigure();
                    using (SolidBrush br = new SolidBrush(fillColor))
                    {
                        g.FillPath(br, path);
                    }
                }
            }
            return bmp;
        }
    }
}
