using System;

namespace WackyTown.Game
{
    // The felt look's shapes, drawn in code as alpha masks: one byte a pixel, row 0 at the bottom, as Texture2D keeps its pixels. UiKit makes
    // them into white sprites, which the menus tint. They use only System's maths, so the tests can draw them without Unity.
    //
    // Each shape is a signed distance (negative inside, positive outside, in pixels), and a pixel's alpha is how much of it is inside,
    // so the edges are smooth at any size.
    public static class FeltShapes
    {
        // A rounded square filling the image, with corners of the given radius: the plate under buttons and cards (nine-sliced).
        public static byte[] Plate(int size, float radius)
        {
            var alpha = new byte[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    alpha[y * size + x] = Cover(0.5f - RoundRect(x + 0.5f - half, y + 0.5f - half, half - 0.5f, half - 0.5f, radius));
            return alpha;
        }

        // The image size of a stitched edge whose corners have the given radius: its border holds the corners, and the 16 pixels between
        // the borders hold one dash and one gap, which tile along the sides.
        public static int StitchBorder(float radius) { return (int)Math.Ceiling(radius + 4.5f); }
        public static int StitchSize(float radius) { return 2 * StitchBorder(radius) + 16; }

        // A stitched edge round the image: a thread about 3 pixels thick, 2.5 pixels in from the edge, solid round the corners and in
        // dashes 8 pixels long with gaps of 8 along the sides. Its corners have the given radius, so they follow a plate's.
        public static byte[] Stitch(float radius)
        {
            int border = StitchBorder(radius), size = StitchSize(radius);
            var alpha = new byte[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundRect(x + 0.5f - half, y + 0.5f - half, half - 2.5f, half - 2.5f, radius);
                    float a = Clamp01(1.6f - Math.Abs(d));
                    bool sideX = x < border || x >= size - border;
                    bool sideY = y < border || y >= size - border;
                    if (!(sideX && sideY))
                    {
                        int along = sideX ? y : x; // the left and right sides run up, the top and bottom across
                        if (((along - border) & 15) >= 8) a = 0f;
                    }
                    alpha[y * size + x] = (byte)(a * 255f + 0.5f);
                }
            }
            return alpha;
        }

        // A fade, one pixel wide: full at the bottom and gone at the top, eased, for the shade behind the title's cards.
        public static byte[] Fade(int height)
        {
            var alpha = new byte[height];
            for (int y = 0; y < height; y++)
            {
                float t = 1f - y / (float)(height - 1);
                alpha[y] = (byte)(t * t * (3f - 2f * t) * 255f + 0.5f);
            }
            return alpha;
        }

        // The icons' names: star (Joyride), flag (Checkpoint Race), clock (Beat the Clock), gear (Settings), left and right (arrows and
        // Back), cross (Quit), and pause and camera (the HUD's buttons).
        public static readonly string[] IconNames = { "star", "flag", "clock", "gear", "left", "right", "cross", "pause", "camera" };

        // An icon, size by size pixels, in a puffy plush style: round ends and soft corners. Null for a name it does not know.
        public static byte[] Icon(string name, int size)
        {
            Func<float, float, float> shape = IconShape(name);
            if (shape == null) return null;
            var alpha = new byte[size * size];
            float pixel = 2f / size; // the shapes are drawn in a square from -1 to 1
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) * pixel - 1f, py = (y + 0.5f) * pixel - 1f;
                    alpha[y * size + x] = Cover(0.5f - shape(px, py) / pixel);
                }
            }
            return alpha;
        }

        // Each icon's distance, in the square from -1 to 1, y up.
        static Func<float, float, float> IconShape(string name)
        {
            switch (name)
            {
                case "star":
                    return (x, y) => Star5(x, y + 0.06f, 0.9f, 0.48f) - 0.07f;
                case "flag":
                    return Flag;
                case "clock":
                    return Clock;
                case "gear":
                    return Gear;
                case "left":
                    return (x, y) => Math.Min(Segment(x, y, 0.22f, 0.55f, -0.3f, 0f), Segment(x, y, -0.3f, 0f, 0.22f, -0.55f)) - 0.14f;
                case "right":
                    return (x, y) => Math.Min(Segment(x, y, -0.22f, 0.55f, 0.3f, 0f), Segment(x, y, 0.3f, 0f, -0.22f, -0.55f)) - 0.14f;
                case "pause":
                    return (x, y) => Math.Min(RoundRect(x + 0.25f, y, 0.14f, 0.5f, 0.1f), RoundRect(x - 0.25f, y, 0.14f, 0.5f, 0.1f));
                case "camera":
                    return Camera;
                case "cross":
                    return (x, y) => Math.Min(Segment(x, y, -0.5f, -0.5f, 0.5f, 0.5f), Segment(x, y, -0.5f, 0.5f, 0.5f, -0.5f)) - 0.13f;
                default:
                    return null;
            }
        }

        // A chequered flag on a pole: the cloth waves, its chequers alternate full and empty, and an edge runs round it.
        static float Flag(float x, float y)
        {
            float pole = Segment(x, y, -0.66f, -0.86f, -0.66f, 0.78f) - 0.075f;
            float wave = y - 0.07f * (float)Math.Sin((x + 0.58f) * 4.2f);
            float cloth = RoundRect(x - 0.1f, wave - 0.36f, 0.68f, 0.38f, 0.06f);
            float shape = cloth;
            if (cloth < -0.07f)
            {
                // inside the edge: the chequers that are empty are cut out
                int cx = (int)Math.Floor((x + 0.58f) / 0.27f), cy = (int)Math.Floor((wave + 0.02f) / 0.25f);
                if (((cx + cy) & 1) == 1) shape = Math.Max(cloth, -(cloth + 0.07f));
            }
            return Math.Min(pole, shape);
        }

        // A stopwatch: a thick ring, the button on its top, a hand and the pin in the middle.
        static float Clock(float x, float y)
        {
            const float cy = -0.1f;
            float ring = Math.Abs(Length(x, y - cy) - 0.66f) - 0.085f;
            float button = RoundRect(x, y - 0.8f, 0.17f, 0.08f, 0.05f);
            float stem = RoundRect(x, y - 0.66f, 0.06f, 0.08f, 0.02f);
            float hand = Segment(x, y, 0f, cy, 0.25f, cy + 0.33f) - 0.07f;
            float pin = Length(x, y - cy) - 0.12f;
            return Math.Min(Math.Min(Math.Min(ring, button), Math.Min(stem, hand)), pin);
        }

        // A camera: a rounded body with a lens cut into it and the viewfinder's bump on top.
        static float Camera(float x, float y)
        {
            float body = RoundRect(x, y + 0.1f, 0.74f, 0.46f, 0.16f);
            float bump = RoundRect(x + 0.26f, y - 0.42f, 0.22f, 0.12f, 0.06f);
            float lens = Length(x, y + 0.1f);
            float shape = Math.Max(body, -(lens - 0.3f));   // the ring round the lens is cut out
            return Math.Min(Math.Min(shape, lens - 0.16f), bump);
        }

        // A cog with eight rounded teeth and a hole.
        static float Gear(float x, float y)
        {
            float r = Length(x, y);
            float angle = (float)Math.Atan2(y, x);
            float teeth = Clamp((float)Math.Cos(angle * 8f) * 2.4f, -1f, 1f);
            float outer = r - (0.68f + 0.14f * teeth);
            return Math.Max(outer * 0.8f, 0.27f - r);
        }

        // ---- distances

        public static float RoundRect(float px, float py, float hx, float hy, float r)
        {
            float qx = Math.Abs(px) - (hx - r), qy = Math.Abs(py) - (hy - r);
            float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
            return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - r;
        }

        static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax, pay = py - ay, bax = bx - ax, bay = by - ay;
            float h = Clamp((pax * bax + pay * bay) / (bax * bax + bay * bay), 0f, 1f);
            return Length(pax - bax * h, pay - bay * h);
        }

        // A five-pointed star, point up (Inigo Quilez's sdStar5): r is its outer radius, rf how deep the dips between the points are.
        static float Star5(float px, float py, float r, float rf)
        {
            const float k1x = 0.809016994375f, k1y = -0.587785252292f;
            const float k2x = -k1x, k2y = k1y;
            px = Math.Abs(px);
            float d1 = Math.Max(k1x * px + k1y * py, 0f);
            px -= 2f * d1 * k1x;
            py -= 2f * d1 * k1y;
            float d2 = Math.Max(k2x * px + k2y * py, 0f);
            px -= 2f * d2 * k2x;
            py -= 2f * d2 * k2y;
            px = Math.Abs(px);
            py -= r;
            float bax = -rf * k1y, bay = rf * k1x - 1f;
            float h = Clamp((px * bax + py * bay) / (bax * bax + bay * bay), 0f, r);
            float side = py * bax - px * bay;
            return Length(px - bax * h, py - bay * h) * (side < 0f ? -1f : 1f);
        }

        static float Length(float x, float y) { return (float)Math.Sqrt(x * x + y * y); }
        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
        static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        static byte Cover(float inside) { return (byte)(Clamp01(inside) * 255f + 0.5f); }
    }
}
