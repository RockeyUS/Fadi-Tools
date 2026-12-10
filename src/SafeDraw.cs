using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace FileConverter
{
    /// Lines and frames that stay safe when they are far bigger than the screen (a deep zoom).
    /// GDI+ builds every dash of a dashed line before it clips it, so a dashed line hundreds of thousands of
    /// pixels long fails with "Out of memory". These cut the line to the part that can be seen first, and shift
    /// the dashes by the length cut off, so they stay exactly where they were.
    public static class SafeDraw
    {
        const float Margin = 16;

        static bool Bad(float v) { return float.IsNaN(v) || float.IsInfinity(v); }

        /// Like g.DrawLine; a line that fits the visible area is drawn by g.DrawLine itself, unchanged.
        public static void Line(Graphics g, Pen pen, PointF a, PointF b) { LineAt(g, pen, a, b, 0); }

        /// Like g.DrawRectangle; a frame that fits the visible area is drawn by g.DrawRectangle itself, unchanged.
        public static void Rect(Graphics g, Pen pen, RectangleF r)
        {
            if (Bad(r.X) || Bad(r.Y) || Bad(r.Width) || Bad(r.Height)) return;
            RectangleF c = Visible(g);
            if (c.Contains(r)) { g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height); return; }
            // the four sides one after the other, the dashes running on round the corners as DrawRectangle does
            PointF tl = new PointF(r.Left, r.Top), tr = new PointF(r.Right, r.Top), br = new PointF(r.Right, r.Bottom), bl = new PointF(r.Left, r.Bottom);
            LineAt(g, pen, tl, tr, 0);
            LineAt(g, pen, tr, br, r.Width);
            LineAt(g, pen, br, bl, r.Width + r.Height);
            LineAt(g, pen, bl, tl, r.Width * 2 + r.Height);
        }

        /// True when a shape this size is so much bigger than the visible area that it should be drawn with these.
        public static bool Huge(Graphics g, RectangleF r)
        {
            RectangleF c = Visible(g);
            return Bad(r.Width) || Bad(r.Height) || r.Width + r.Height > 8 * (c.Width + c.Height);
        }

        static RectangleF Visible(Graphics g)
        {
            RectangleF c = g.VisibleClipBounds;
            c.Inflate(Margin, Margin);
            return c;
        }

        /// along = how far into the dash pattern the line starts (in pixels), for lines that carry on from another.
        static void LineAt(Graphics g, Pen pen, PointF a, PointF b, double along)
        {
            if (Bad(a.X) || Bad(a.Y) || Bad(b.X) || Bad(b.Y)) return;
            RectangleF c = Visible(g);
            double dx = b.X - a.X, dy = b.Y - a.Y, t0 = 0, t1 = 1;
            if (c.Contains(a) && c.Contains(b)) { if (along == 0) { g.DrawLine(pen, a, b); return; } }
            else if (!Cut(-dx, a.X - c.Left, ref t0, ref t1) || !Cut(dx, c.Right - a.X, ref t0, ref t1) ||
                     !Cut(-dy, a.Y - c.Top, ref t0, ref t1) || !Cut(dy, c.Bottom - a.Y, ref t0, ref t1)) return;
            PointF a2 = t0 > 0 ? new PointF((float)(a.X + t0 * dx), (float)(a.Y + t0 * dy)) : a;
            PointF b2 = t1 < 1 ? new PointF((float)(a.X + t1 * dx), (float)(a.Y + t1 * dy)) : b;
            double skip = along + t0 * Math.Sqrt(dx * dx + dy * dy);
            if (skip <= 0 || pen.DashStyle == DashStyle.Solid || pen.Width <= 0) { g.DrawLine(pen, a2, b2); return; }
            // dash lengths and the offset are counted in pen widths
            double period = 0;
            foreach (float d in pen.DashPattern) period += d;
            float old = pen.DashOffset;
            if (period > 0) pen.DashOffset = (float)((old + skip / pen.Width) % period);
            try { g.DrawLine(pen, a2, b2); }
            finally { pen.DashOffset = old; }
        }

        /// One edge of the Liang-Barsky clip: narrows t0..t1 to the inside of that edge; false when nothing is left.
        static bool Cut(double p, double q, ref double t0, ref double t1)
        {
            if (p == 0) return q >= 0;
            double t = q / p;
            if (p < 0) { if (t > t1) return false; if (t > t0) t0 = t; }
            else { if (t < t0) return false; if (t < t1) t1 = t; }
            return true;
        }
    }
}
