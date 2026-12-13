using System;
using System.Collections.Generic;
using System.Globalization;

namespace WackyTown.Town
{
    // Paints the base picture into pixels for the minimap's texture. minimap.js's canvas antialiases its edges, and this does not: a
    // pixel is painted when its centre is inside a shape, and each shape is laid over the ones before it, as the canvas lays them. The
    // rows come out bottom first, which is the order Texture2D.LoadRawTextureData reads them in. Nothing here touches Unity.
    public static class MinimapRaster
    {
        public static byte[] Paint(IList<BaseShape> shapes, int size)
        {
            return Paint(shapes, size, size);
        }

        // A picture of w by h pixels, as a stunt track's is (the town's is square).
        public static byte[] Paint(IList<BaseShape> shapes, int w, int h)
        {
            var pix = new float[w * h * 4];
            foreach (BaseShape s in shapes)
            {
                float r, g, b, a;
                Colour(s.Colour, out r, out g, out b, out a);
                double half = s.LineWidth / 2;
                double x0, y0, x1, y1;
                Box(s, half, out x0, out y0, out x1, out y1);
                int i0 = Math.Max(0, (int)Math.Floor(x0)), i1 = Math.Min(w - 1, (int)Math.Ceiling(x1));
                int j0 = Math.Max(0, (int)Math.Floor(y0)), j1 = Math.Min(h - 1, (int)Math.Ceiling(y1));
                for (int j = j0; j <= j1; j++)
                {
                    for (int i = i0; i <= i1; i++)
                    {
                        if (!Inside(s, i + 0.5, j + 0.5, half)) continue;
                        int k = (j * w + i) * 4;
                        float inv = 1 - a;
                        pix[k] = r * a + pix[k] * inv;
                        pix[k + 1] = g * a + pix[k + 1] * inv;
                        pix[k + 2] = b * a + pix[k + 2] * inv;
                        pix[k + 3] = a + pix[k + 3] * inv;
                    }
                }
            }

            var bytes = new byte[w * h * 4];
            for (int j = 0; j < h; j++)
            {
                for (int i = 0; i < w; i++)
                {
                    int src = (j * w + i) * 4;
                    int dst = ((h - 1 - j) * w + i) * 4;
                    for (int c = 0; c < 4; c++)
                    {
                        float v = Math.Max(0f, Math.Min(1f, pix[src + c]));
                        bytes[dst + c] = (byte)(v * 255f + 0.5f);
                    }
                }
            }
            return bytes;
        }

        // The box that might hold the shape's paint: the shape itself, grown by half the line width where it is stroked.
        static void Box(BaseShape s, double half, out double x0, out double y0, out double x1, out double y1)
        {
            switch (s.Kind)
            {
                case BaseKind.Rect:
                case BaseKind.Round:
                    x0 = s.X;
                    y0 = s.Y;
                    x1 = s.X + s.W;
                    y1 = s.Y + s.H;
                    return;
                case BaseKind.Outline:
                    x0 = s.X - half;
                    y0 = s.Y - half;
                    x1 = s.X + s.W + half;
                    y1 = s.Y + s.H + half;
                    return;
                default:
                    x0 = Math.Min(s.X, s.X1) - half;
                    y0 = Math.Min(s.Y, s.Y1) - half;
                    x1 = Math.Max(s.X, s.X1) + half;
                    y1 = Math.Max(s.Y, s.Y1) + half;
                    return;
            }
        }

        static bool Inside(BaseShape s, double px, double py, double half)
        {
            switch (s.Kind)
            {
                case BaseKind.Rect:
                    return px >= s.X && px < s.X + s.W && py >= s.Y && py < s.Y + s.H;
                case BaseKind.Round:
                    return RoundInside(s, px, py);
                case BaseKind.Outline:
                    {
                        bool outer = px >= s.X - half && px <= s.X + s.W + half && py >= s.Y - half && py <= s.Y + s.H + half;
                        bool inner = px > s.X + half && px < s.X + s.W - half && py > s.Y + half && py < s.Y + s.H - half;
                        return outer && !inner;
                    }
                default:
                    return LineInside(s, px, py, half);
            }
        }

        // A rectangle with corners of radius r: the pixel is inside when the nearest point of the rectangle shrunk by r is within r.
        static bool RoundInside(BaseShape s, double px, double py)
        {
            if (!(px >= s.X && px < s.X + s.W && py >= s.Y && py < s.Y + s.H)) return false;
            double r = s.Radius;
            double cx = px < s.X + r ? s.X + r : (px > s.X + s.W - r ? s.X + s.W - r : px);
            double cy = py < s.Y + r ? s.Y + r : (py > s.Y + s.H - r ? s.Y + s.H - r : py);
            double dx = px - cx, dy = py - cy;
            return dx * dx + dy * dy <= r * r;
        }

        // A line with square ends: inside when it is within half the width of the line, and the line's ends are grown by half the width.
        // A dashed line has dashes of length Dash and gaps of the same length, starting at its first point.
        static bool LineInside(BaseShape s, double px, double py, double half)
        {
            double dx = s.X1 - s.X, dy = s.Y1 - s.Y;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len == 0) return false;
            double ux = dx / len, uy = dy / len;
            double rx = px - s.X, ry = py - s.Y;
            double along = rx * ux + ry * uy;
            double across = -rx * uy + ry * ux;
            if (along < -half || along > len + half) return false;
            if (Math.Abs(across) > half) return false;
            if (s.Dash <= 0) return true;
            double period = 2 * s.Dash;
            double m = along % period;
            if (m < 0) m += period;
            return m < s.Dash;
        }

        // "#rrggbb" or "rgba(r,g,b,a)", as minimap.js writes its colours
        static void Colour(string s, out float r, out float g, out float b, out float a)
        {
            if (s.StartsWith("#", StringComparison.Ordinal))
            {
                r = Hex(s, 1) / 255f;
                g = Hex(s, 3) / 255f;
                b = Hex(s, 5) / 255f;
                a = 1f;
                return;
            }
            string[] p = s.Substring(5, s.Length - 6).Split(',');
            r = float.Parse(p[0], CultureInfo.InvariantCulture) / 255f;
            g = float.Parse(p[1], CultureInfo.InvariantCulture) / 255f;
            b = float.Parse(p[2], CultureInfo.InvariantCulture) / 255f;
            a = float.Parse(p[3], CultureInfo.InvariantCulture);
        }

        static float Hex(string s, int at)
        {
            return Convert.ToInt32(s.Substring(at, 2), 16);
        }
    }
}
