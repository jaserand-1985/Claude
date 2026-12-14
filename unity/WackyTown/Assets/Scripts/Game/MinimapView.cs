using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using WackyTown.Driving;
using WackyTown.Town;

namespace WackyTown.Game
{
    // The joyride's minimap in uGUI, as minimap.js draws it: a round felt map that turns with the car. The base picture comes from
    // Town/Minimap.cs, painted by MinimapRaster.cs, and it turns under a circular mask about the car's point. Each frame places the marks
    // from the same numbers the check compares (Minimap.Frame), with the arrow and the stitched rim fixed on top. The picture is not
    // antialiased; the sprites are (four by four samples a pixel), and a thin ink edge round the disc hides the mask's hard edge. The stars
    // and the arrow are sprites with a larger copy behind them for the outline, so the map is close to the canvas, not pixel-identical to it.
    public sealed class MinimapView
    {
        public const float Width = 300f;   // the map's width on screen, in reference pixels
        const float Margin = 40f;          // from the bottom left corner of the screen

        sealed class DotPair
        {
            public Image Back, Front;
        }

        readonly Minimap map;
        readonly GameObject root;
        readonly RawImage picture;
        Texture2D townTexture;   // the town's picture, made once; it is kept, since UseTown shows it again
        Texture2D shown;         // the texture on the picture now (a stunt track's is made when its race begins, and freed when it ends)
        readonly RectTransform marks;
        readonly List<DotPair> dots = new List<DotPair>();
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();   // the textures and sprites this view made, freed with it
        readonly Sprite discSprite, maskSprite, starSprite, arrowSprite, rimSprite, edgeSprite;
        const float ArrowSize = 23f;       // the car's arrow across, in reference pixels (minimap.js's is 16; larger reads at a glance)

        public MinimapView(Transform parent, TownLayout layout, IList<TownLandmark> landmarks)
        {
            map = new Minimap(layout, landmarks);
            float r = Width / 2f;

            // the sprites: a disc and a star, both of radius one unit; the arrow in the minimap's units (16 px across); the rim's dashes
            discSprite = MakeSprite(64, 2.0 / 64.0, (x, y) => x * x + y * y <= 1.0);
            maskSprite = MakeSprite(256, 2.0 / 256.0, (x, y) => x * x + y * y <= 1.0);   // the map's own disc, finer than the dots'
            edgeSprite = MakeSprite(512, Width / 512.0, (x, y) =>
            {
                double d = Math.Sqrt(x * x + y * y);
                return d <= r && d >= r - 4;                  // a thin ink edge, four units wide, on the disc's edge
            });
            double[] star = Minimap.StarPoints(0, 0, 1);
            starSprite = MakeSprite(64, 1.0 / 32.0, (x, y) => InsidePolygon(star, x, y));
            double[] arrow = { 0, -8, 6, 6, 0, 3, -6, 6 };
            arrowSprite = MakeSprite(64, 16.0 / 64.0, (x, y) => InsidePolygon(arrow, x, y));
            double ringR = r - 5;
            rimSprite = MakeSprite(256, 2 * ringR / 256.0, (x, y) =>
            {
                double d = Math.Sqrt(x * x + y * y);
                if (Math.Abs(d - ringR) > 1) return false;    // the rim is two units wide
                double along = Math.Atan2(y, x) * ringR;      // distance round the rim, for the dashes
                double m = along % 8;
                if (m < 0) m += 8;
                return m < 4;                                 // dashes of four, with gaps of four
            });

            root = new GameObject("Minimap", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0f, 0f);
            rootRect.anchoredPosition = new Vector2(Margin, Margin);
            rootRect.sizeDelta = new Vector2(Width, Width);

            // the felt, which is also the mask: children show only inside the disc
            Image felt = root.AddComponent<Image>();
            felt.sprite = maskSprite;
            felt.color = Parse("#7cbf6c");
            felt.raycastTarget = false;
            root.AddComponent<Mask>().showMaskGraphic = true;

            // the base picture: its car point sits at (0, -0.22 r) from the centre, and its size is the base picture's, times 1.25
            var pictureGo = new GameObject("Picture", typeof(RectTransform));
            pictureGo.transform.SetParent(root.transform, false);
            picture = pictureGo.AddComponent<RawImage>();
            townTexture = shown = BaseTexture(map.Current);
            picture.texture = shown;
            picture.raycastTarget = false;
            RectTransform pictureRect = picture.rectTransform;
            pictureRect.anchorMin = pictureRect.anchorMax = new Vector2(0.5f, 0.5f);
            pictureRect.anchoredPosition = new Vector2(0f, -0.22f * r);
            SizePicture(map.Current);

            // the marks go over the picture, and the arrow and the rim over the marks
            var marksGo = new GameObject("Marks", typeof(RectTransform));
            marksGo.transform.SetParent(root.transform, false);
            marks = (RectTransform)marksGo.transform;
            marks.anchorMin = marks.anchorMax = new Vector2(0.5f, 0.5f);
            marks.anchoredPosition = Vector2.zero;

            Image arrowBack = MakeImage("Arrow outline", root.transform, arrowSprite, Parse("#2a2d43"), new Vector2(ArrowSize + 4f, ArrowSize + 4f),
                                        new Vector2(0f, -0.22f * r));
            Image arrowFront = MakeImage("Arrow", root.transform, arrowSprite, Parse("#fff6e0"), new Vector2(ArrowSize, ArrowSize),
                                         new Vector2(0f, -0.22f * r));
            Image rim = MakeImage("Rim", root.transform, rimSprite, Parse("rgba(255,246,224,0.9)"), new Vector2((float)(2 * ringR), (float)(2 * ringR)),
                                  Vector2.zero);
            Image edge = MakeImage("Edge", root.transform, edgeSprite, Parse("rgba(42,45,67,0.85)"), new Vector2(Width, Width), Vector2.zero);
        }

        // minimap.js draw(car, marks, t): the picture turned to the car, then its marks, drawn in the order the frame gives them
        // The map is hidden on a stunt track, which has its own (not ported) map, and shown again for the town.
        public void SetShown(bool on)
        {
            root.SetActive(on);
        }

        public void Draw(Car car, IList<MinimapMark> placed, double t)
        {
            float r = Width / 2f;
            MinimapFrame f = map.Frame(car.Pos.X, car.Pos.Z, car.Heading, placed, t, Width);

            // the car's pixel stays under the arrow: the picture's pivot is that pixel, and it turns by minus the heading turn
            RectTransform pictureRect = picture.rectTransform;
            MinimapPicture pic = map.Current;
            pictureRect.pivot = new Vector2((float)(-f.DrawX / pic.W), (float)(1 - (-f.DrawY) / pic.H));
            pictureRect.localRotation = Quaternion.Euler(0f, 0f, (float)(-f.Rot * Mathf.Rad2Deg));

            int used = 0;
            foreach (MinimapDot d in f.Dots)
            {
                if (used == dots.Count) dots.Add(MakeDotPair());
                DotPair pair = dots[used++];
                float lw = (float)d.StrokeWidth, rad = (float)d.Radius;
                Sprite shape = d.Star ? starSprite : discSprite;
                var at = new Vector2((float)(d.X - r), (float)(-(d.Y - r)));
                SetDot(pair.Back, shape, Parse("#2a2d43"), 2f * (rad + lw / 2f), at);
                SetDot(pair.Front, shape, Parse(d.Fill), 2f * Mathf.Max(0.5f, rad - lw / 2f), at);
            }
            for (int i = used; i < dots.Count; i++)
            {
                dots[i].Back.gameObject.SetActive(false);
                dots[i].Front.gameObject.SetActive(false);
            }
        }

        // Frees the textures and sprites this view made. The HUD's root takes the objects with it.
        public void Release()
        {
            foreach (UnityEngine.Object o in made)
            {
                if (o == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(o);
                else UnityEngine.Object.DestroyImmediate(o);
            }
            made.Clear();
        }

        DotPair MakeDotPair()
        {
            return new DotPair
            {
                Back = MakeImage("Mark outline", marks, discSprite, Color.white, Vector2.zero, Vector2.zero),
                Front = MakeImage("Mark", marks, discSprite, Color.white, Vector2.zero, Vector2.zero),
            };
        }

        static void SetDot(Image image, Sprite sprite, Color colour, float diameter, Vector2 at)
        {
            image.gameObject.SetActive(true);
            image.sprite = sprite;
            image.color = colour;
            RectTransform rect = image.rectTransform;
            rect.sizeDelta = new Vector2(diameter, diameter);
            rect.anchoredPosition = at;
        }

        // minimap.js's setBase and useTown: the picture is a stunt track's, or the town's again.
        public void SetBase(MinimapPicture picture)
        {
            map.SetBase(picture);
            ShowPicture(picture);
        }

        public void UseTown()
        {
            map.UseTown();
            ShowPicture(map.Current);
        }

        // Puts a picture's texture on the minimap and sizes it. The texture it had before is freed, unless it is the town's.
        void ShowPicture(MinimapPicture p)
        {
            Texture2D previous = shown;
            shown = p == map.TownPicture ? townTexture : BaseTexture(p);
            picture.texture = shown;
            SizePicture(p);
            if (previous != null && previous != townTexture)
            {
                made.Remove(previous);
                UnityEngine.Object.Destroy(previous);
            }
        }

        // The picture is its base picture's size, times 1.25 and the zoom, as minimap.js draws it.
        void SizePicture(MinimapPicture p)
        {
            RectTransform pictureRect = picture.rectTransform;
            pictureRect.sizeDelta = new Vector2((float)(p.W * 1.25 * Minimap.Zoom), (float)(p.H * 1.25 * Minimap.Zoom));
        }

        // The base picture, painted once from its shapes: the texture's rows come bottom first, as Unity reads them.
        Texture2D BaseTexture(MinimapPicture p)
        {
            byte[] bytes = MinimapRaster.Paint(p.Shapes, p.W, p.H);
            var tex = new Texture2D(p.W, p.H, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(bytes);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            made.Add(tex);
            return tex;
        }

        // A white sprite with the shape filled in: the image's colour tints it. unitsPerPixel is how many of the shape's units a texel spans,
        // with y pointing down as the canvas does.
        // A white sprite whose alpha is the share of each pixel inside the shape, from four by four samples, so its edges are smooth.
        Sprite MakeSprite(int size, double unitsPerPixel, Func<double, double, bool> inside)
        {
            const int Samples = 4;
            var bytes = new byte[size * size * 4];
            for (int j = 0; j < size; j++)
            {
                for (int i = 0; i < size; i++)
                {
                    int hits = 0;
                    for (int sj = 0; sj < Samples; sj++)
                    {
                        double up = (j + (sj + 0.5) / Samples - size / 2.0) * unitsPerPixel;
                        for (int si = 0; si < Samples; si++)
                        {
                            double x = (i + (si + 0.5) / Samples - size / 2.0) * unitsPerPixel;
                            if (inside(x, -up)) hits++;
                        }
                    }
                    int k = (j * size + i) * 4;
                    bytes[k] = 255;
                    bytes[k + 1] = 255;
                    bytes[k + 2] = 255;
                    bytes[k + 3] = (byte)((hits * 255 + Samples * Samples / 2) / (Samples * Samples));
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(bytes);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            made.Add(tex);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            made.Add(sprite);
            return sprite;
        }

        // A plain image, centred on its position, with the sprite and colour given.
        static Image MakeImage(string name, Transform parent, Sprite sprite, Color colour, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        // Whether a point is inside a polygon given as x, y pairs (even-odd rule).
        static bool InsidePolygon(double[] p, double x, double y)
        {
            bool inside = false;
            int n = p.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                double xi = p[2 * i], yi = p[2 * i + 1], xj = p[2 * j], yj = p[2 * j + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        // "#rrggbb" or "rgba(r,g,b,a)", as minimap.js writes its colours
        static Color Parse(string s)
        {
            if (s.StartsWith("#", StringComparison.Ordinal))
            {
                return new Color(Hex(s, 1) / 255f, Hex(s, 3) / 255f, Hex(s, 5) / 255f, 1f);
            }
            string[] p = s.Substring(5, s.Length - 6).Split(',');
            return new Color(float.Parse(p[0], CultureInfo.InvariantCulture) / 255f, float.Parse(p[1], CultureInfo.InvariantCulture) / 255f,
                             float.Parse(p[2], CultureInfo.InvariantCulture) / 255f, float.Parse(p[3], CultureInfo.InvariantCulture));
        }

        static float Hex(string s, int at)
        {
            return Convert.ToInt32(s.Substring(at, 2), 16);
        }
    }
}
