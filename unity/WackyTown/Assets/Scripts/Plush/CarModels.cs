using System;
using System.Collections.Generic;

namespace WackyTown.Plush
{
    // The car models of vehicles.js: buildCarGeometry (a car's body, and its wheels when asked for) and wheelGeometry.
    // IsPorted says which models are in C#. Units are metres in the car's own frame, as in the game: +z is the nose,
    // +y is up, and +x is the car's left. Unity draws the car with x mirrored (PlushMesh.InUnityFrame), so the nose still
    // points along the car's forward direction there.
    public static class CarModels
    {
        public const double WheelR = 0.46;   // vehicles.js WHEEL_R

        public static bool IsPorted(string model)
        {
            switch (model)
            {
                case "jumper":
                case "zippy":
                case "police":
                case "sedan":
                case "van":
                case "bus":
                case "sundae":
                case "hotdog":
                    return true;
                default:
                    return false;
            }
        }

        // vehicles.js CARS[model].color: the colour a car is drawn in when nothing else says.
        public static string DefaultColour(string model)
        {
            switch (model)
            {
                case "jumper": return "#3fb8af";
                case "zippy": return "#e84a5f";
                case "police": return "#ffffff";
                case "sedan": return "#7fc8f0";
                case "van": return "#f2c14e";
                case "bus": return "#f2a541";
                case "sundae": return "#f7a1c4";
                case "hotdog": return "#f2a541";
                default: throw new NotSupportedException("No default colour for the " + model + " model yet.");
            }
        }

        public sealed class Built
        {
            public PlushBuilder Body;
            public double L, W, WheelZ, WheelX, Wr;
        }

        // buildCarGeometry(model, color, { tint, wheels, taxi }). tint: the body takes the car's colour from the instance tint,
        // which PlushMesh.From applies. wheels: draw the four wheels into the body (traffic does this; a player's car does not).
        // taxi: the sedan's roof sign.
        public static Built Build(string model, string color, bool tint, bool wheels, bool taxi = false)
        {
            switch (model)
            {
                case "jumper": return BuildJumper(color, tint, wheels);
                case "zippy": return BuildZippy(color, tint, wheels);
                case "police": return BuildPoliceOrSedan(true, color, tint, wheels, false);
                case "sedan": return BuildPoliceOrSedan(false, color, tint, wheels, taxi);
                case "van": return BuildVan(color, tint, wheels);
                case "bus": return BuildBus(color, tint, wheels);
                case "sundae": return BuildSundae(color, tint, wheels);
                case "hotdog": return BuildHotdog(color, tint, wheels);
                default: throw new NotSupportedException("The plush " + model + " model is not ported yet.");
            }
        }

        // wheelGeometry(): one wheel, with its axis along x.
        public static PlushBuilder Wheel()
        {
            var b = new PlushBuilder();
            AddWheel(b, PlushMath.TRS(0, 0, 0, 0, 0, -Math.PI / 2));
            return b;
        }

        // plushgeo.js style() for the fleece panels: fleece(c, { pat, pp }) and tintFleece({ pat, pp }).
        static PlushStyle Fleece(string c, int pat = PatKind.None, double[] pp = null)
        {
            return PlushStyle.Make(c, FabKind.Fleece, pat, pp, SeamKind.Stitched);
        }

        static PlushStyle TintFleece(int pat = PatKind.None, double[] pp = null)
        {
            return PlushStyle.Make("#ffffff", FabKind.Fleece, pat, pp, SeamKind.Stitched, 1, 1);
        }

        static PlushStyle Felt(string c, int seam = SeamKind.Stitched)
        {
            return PlushStyle.Make(c, FabKind.Felt, seam: seam);
        }

        static PlushStyle WinSide(bool tint, string c, double mx)
        {
            return PlushStyle.Make(c, FabKind.Fleece, PatKind.CarWin, new[] { mx, 0.14, 0.12, 0.22 }, SeamKind.Stitched, 1, tint ? 1 : 0);
        }

        static PlushStyle Lamp(string c, double glow, double night)
        {
            return PlushStyle.Make(c, FabKind.Vinyl, PatKind.Lamp, new[] { glow, night, 0, 0 }, SeamKind.None);
        }

        // The stripes on the zippy's top: pp = [0.32, the stripe colour in linear rgb], as vehicles.js sets them.
        static double[] Stripes(string c)
        {
            double[] lin = PlushMath.LinearFromHex(c);
            return new[] { 0.32, lin[0], lin[1], lin[2] };
        }

        static void Cabin(PlushBuilder b, double w, double h, double d, double y, double z, bool tint, string c)
        {
            var faces = new Dictionary<string, PlushStyle>
            {
                { "py", tint ? TintFleece() : Fleece(c) },
            };
            b.Box(new BoxOpts
            {
                W = w, H = h, D = d,
                R = Math.Min(0.4, h * 0.45),
                Puff = 0.08,
                Seg = 0.8,
                Style = WinSide(tint, c, 0.24),
                Faces = faces,
                M = PlushMath.TRS(0, y, z),
            });
        }

        static void LightsAndBumpers(PlushBuilder b, double L, double W, double y)
        {
            foreach (int sx in new[] { -1, 1 })
            {
                b.Sphere(new SphereOpts
                {
                    R = 0.23, Sz = 0.62, W = 12, H = 8,
                    Style = Lamp("#fff8dc", 0.35, 2.5),
                    M = PlushMath.TRS(sx * (W / 2 - 0.45), y + 0.12, L / 2 + 0.03),
                });
                b.Geometry(PlushBuilder.Torus(0.235, 0.055, 6, 18),
                    PlushStyle.Make("#cfd2dc", FabKind.Vinyl, seam: SeamKind.None),
                    PlushMath.TRS(sx * (W / 2 - 0.45), y + 0.12, L / 2 + 0.03), 1);
                b.Sphere(new SphereOpts
                {
                    R = 0.15, Sz = 0.6, W = 8, H = 6,
                    Style = Lamp("#ff4a3a", 0.6, 1.2),
                    M = PlushMath.TRS(sx * (W / 2 - 0.35), y + 0.12, -L / 2 + 0.05),
                });
            }
            PlushStyle bump = PlushStyle.Make("#f4efe6", FabKind.Cord, seam: SeamKind.Crease);
            foreach (int sz in new[] { -1, 1 })
            {
                b.Cyl(new CylOpts
                {
                    R = 0.2, H = W - 0.2, RR = 0.1, N = 8,
                    Style = bump, CapBottom = bump,
                    M = PlushMath.TRS(0, y - 0.22, sz * (L / 2 + 0.02), 0, 0, Math.PI / 2),
                });
            }
        }

        static void AddWheel(PlushBuilder b, double[] m, double r = WheelR)
        {
            // a corduroy tyre with a big sewn button for a hubcap; the local axis is Y (outward)
            b.Cyl(new CylOpts
            {
                R = r, H = 0.4, RR = 0.14, N = 14,
                Style = PlushStyle.Make("#2f3040", FabKind.Cord, seam: SeamKind.Crease, scale: 0.35),
                Cap = PlushStyle.Make("#f2c14e", FabKind.Vinyl, PatKind.Button, new[] { 0.1, 0.055, r - 0.14, 0 }, SeamKind.None),
                CapBottom = PlushStyle.Make("#2f3040", FabKind.Cord, seam: SeamKind.None),
                M = m,
            });
        }

        // Adds the four wheels when asked for (vehicles.js does this last, in this order) and returns the model's measures.
        static Built Finish(PlushBuilder b, bool wheels, double L, double W, double wheelZ, double wheelX, double wr)
        {
            if (wheels)
            {
                int[,] corners = { { 1, 1 }, { -1, 1 }, { 1, -1 }, { -1, -1 } };
                for (int k = 0; k < 4; k++)
                {
                    int sx = corners[k, 0], sz = corners[k, 1];
                    AddWheel(b, PlushMath.TRS(sx * wheelX, wr, sz * wheelZ, 0, 0, sx * Math.PI / 2), wr);
                }
            }
            return new Built { Body = b, L = L, W = W, WheelZ = wheelZ, WheelX = wheelX, Wr = wr };
        }

        // vehicles.js buildCarGeometry, jumper case: the body is a box with a cabin, an antenna with a flag ball, and the
        // lights and bumpers.
        static Built BuildJumper(string color, bool tint, bool wheels)
        {
            var b = new PlushBuilder();
            PlushStyle body = tint ? TintFleece() : Fleece(color);
            const double L = 4.2, W = 2.1, wheelZ = 1.35, wheelX = 0.98, wr = WheelR;

            b.Box(new BoxOpts
            {
                W = W, H = 0.78, D = L, R = 0.36, Puff = 0.14, Seg = 0.8,
                Style = body,
                M = PlushMath.TRS(0, 0.82, 0),
            });
            Cabin(b, 1.84, 0.86, 2.3, 1.62, -0.25, tint, color);
            b.Cyl(new CylOpts
            {
                R = 0.035, H = 1.1, RR = 0, N = 5,
                Style = PlushStyle.Make("#2a2d43", FabKind.Vinyl, seam: SeamKind.None),
                M = PlushMath.TRS(-0.6, 2.4, -1.1),
            });
            b.Sphere(new SphereOpts
            {
                R = 0.22, W = 8, H = 6,
                Style = PlushStyle.Make("#f2c14e", FabKind.Terry, seam: SeamKind.None),
                M = PlushMath.TRS(-0.6, 2.98, -1.1),
            });
            LightsAndBumpers(b, L, W, 0.82);
            return Finish(b, wheels, L, W, wheelZ, wheelX, wr);
        }

        // vehicles.js buildCarGeometry, zippy case: a low body with a striped top, a small cabin and a spoiler on two posts.
        static Built BuildZippy(string color, bool tint, bool wheels)
        {
            var b = new PlushBuilder();
            PlushStyle body = tint ? TintFleece() : Fleece(color);
            const double L = 4.4, W = 2.2, wheelZ = 1.42, wheelX = 1.02, wr = 0.48;
            double[] stripes = Stripes("#fff6e0");

            b.Box(new BoxOpts
            {
                W = W, H = 0.62, D = L, R = 0.3, Puff = 0.1, Seg = 0.8,
                Style = body,
                Faces = new Dictionary<string, PlushStyle>
                {
                    { "py", tint ? TintFleece(PatKind.Stripes, stripes) : Fleece(color, PatKind.Stripes, stripes) },
                },
                M = PlushMath.TRS(0, 0.72, 0),
            });
            Cabin(b, 1.7, 0.62, 1.7, 1.33, -0.35, tint, color);
            b.Box(new BoxOpts
            {
                W = 2.1, H = 0.14, D = 0.55, R = 0.06, Puff = 0.03, Seg = 1,
                Style = Felt("#2a2d43", SeamKind.Stitched),
                M = PlushMath.TRS(0, 1.55, -2.0),
            });
            foreach (double sx in new[] { -0.6, 0.6 })
            {
                b.Box(new BoxOpts
                {
                    W = 0.12, H = 0.5, D = 0.2, R = 0.05, Puff = 0, Seg = 1,
                    Style = Felt("#2a2d43", SeamKind.None),
                    M = PlushMath.TRS(sx, 1.25, -2.0),
                });
            }
            LightsAndBumpers(b, L, W, 0.72);
            return Finish(b, wheels, L, W, wheelZ, wheelX, wr);
        }

        // vehicles.js buildCarGeometry, police and sedan cases. The police car is white with a navy lower body, a light bar,
        // two sirens and a star on each door. The sedan has a roof sign when it is a taxi.
        static Built BuildPoliceOrSedan(bool police, string color, bool tint, bool wheels, bool taxi)
        {
            var b = new PlushBuilder();
            PlushStyle body = tint ? TintFleece() : Fleece(color);
            double L = police ? 4.5 : 4.4, W = 2.15;
            const double wheelZ = 1.35, wheelX = 0.98, wr = WheelR;

            var lowerFaces = new Dictionary<string, PlushStyle>();
            if (police)
            {
                lowerFaces["px"] = Fleece("#2a2d43");
                lowerFaces["nx"] = Fleece("#2a2d43");
            }
            b.Box(new BoxOpts
            {
                W = W, H = 0.8, D = L, R = 0.34, Puff = 0.12, Seg = 0.8,
                Style = police ? Fleece("#ffffff") : body,
                Faces = police ? lowerFaces : null,
                M = PlushMath.TRS(0, 0.82, 0),
            });
            Cabin(b, 1.86, 0.8, 2.2, 1.62, -0.2, police ? false : tint, police ? "#ffffff" : color);
            if (police)
            {
                b.Box(new BoxOpts
                {
                    W = 1.5, H = 0.3, D = 0.5, R = 0.12, Puff = 0.05, Seg = 1,
                    Style = Felt("#2a2d43", SeamKind.None),
                    M = PlushMath.TRS(0, 2.15, -0.2),
                });
                b.Sphere(new SphereOpts
                {
                    R = 0.28, W = 8, H = 6,
                    Style = PlushStyle.Make("#ff3020", FabKind.Vinyl, PatKind.Siren, new[] { 0.0, 1, 0, 0 }, SeamKind.None),
                    M = PlushMath.TRS(-0.45, 2.4, -0.2),
                });
                b.Sphere(new SphereOpts
                {
                    R = 0.28, W = 8, H = 6,
                    Style = PlushStyle.Make("#3050ff", FabKind.Vinyl, PatKind.Siren, new[] { 1.0, 1, 0, 0 }, SeamKind.None),
                    M = PlushMath.TRS(0.45, 2.4, -0.2),
                });
                // a felt star badge on each door
                foreach (int sx in new[] { -1, 1 })
                {
                    b.Cyl(new CylOpts
                    {
                        R = 0.34, H = 0.06, RR = 0, N = 5,
                        Style = PlushStyle.Make("#f2c14e", FabKind.Felt, seam: SeamKind.StitchOnly),
                        M = PlushMath.TRS(sx * (W / 2 + 0.02), 0.95, 0.2, 0, 0, sx * Math.PI / 2),
                    });
                }
            }
            if (!police && taxi)
            {
                b.Box(new BoxOpts
                {
                    W = 0.9, H = 0.38, D = 0.5, R = 0.12, Puff = 0.04, Seg = 1,
                    Style = Lamp("#fff1a0", 0.4, 1.5),
                    M = PlushMath.TRS(0, 2.2, -0.2),
                });
            }
            LightsAndBumpers(b, L, W, 0.82);
            return Finish(b, wheels, L, W, wheelZ, wheelX, wr);
        }

        // vehicles.js buildCarGeometry, van case: a tall box with side windows and a windscreen panel at the nose.
        static Built BuildVan(string color, bool tint, bool wheels)
        {
            var b = new PlushBuilder();
            PlushStyle body = tint ? TintFleece() : Fleece(color);
            const double L = 4.8, W = 2.2, wheelZ = 1.6, wheelX = 0.98, wr = WheelR;

            b.Box(new BoxOpts
            {
                W = W, H = 1.9, D = L, R = 0.45, Puff = 0.14, Seg = 0.9,
                Style = body,
                Faces = new Dictionary<string, PlushStyle>
                {
                    { "px", WinSide(tint, color, 0.3) },
                    { "nx", WinSide(tint, color, 0.3) },
                },
                M = PlushMath.TRS(0, 1.45, 0),
            });
            b.Box(new BoxOpts
            {
                W = W - 0.1, H = 0.9, D = 0.5, R = 0.2, Puff = 0.05, Seg = 1,
                Style = WinSide(tint, color, 0.15),
                M = PlushMath.TRS(0, 1.9, L / 2 - 0.2),
            });
            LightsAndBumpers(b, L, W, 0.82);
            return Finish(b, wheels, L, W, wheelZ, wheelX, wr);
        }

        // vehicles.js buildCarGeometry, bus case: a long box with windows down both sides and along the back.
        static Built BuildBus(string color, bool tint, bool wheels)
        {
            var b = new PlushBuilder();
            PlushStyle body = tint ? TintFleece() : Fleece(color);
            const double L = 8.4, W = 2.5, wheelZ = 2.9, wheelX = 1.15, wr = WheelR;
            PlushStyle side = PlushStyle.Make("#ffffff", FabKind.Fleece, PatKind.Windows, new[] { 1.6, 1.3, 0.72, 0.6 },
                SeamKind.Stitched, 1, tint ? 1 : 0);

            b.Box(new BoxOpts
            {
                W = W, H = 2.6, D = L, R = 0.5, Puff = 0.18, Seg = 1.2,
                Style = body,
                Faces = new Dictionary<string, PlushStyle>
                {
                    { "px", side },
                    { "nx", side },
                    { "pz", WinSide(tint, color, 0.2) },
                },
                M = PlushMath.TRS(0, 1.8, 0),
            });
            LightsAndBumpers(b, L, W, 0.82);
            return Finish(b, wheels, L, W, wheelZ, wheelX, wr);
        }

        // vehicles.js buildCarGeometry, sundae case: an ice-cream truck, with a knit cone on the roof and three scoops and a cherry.
        static Built BuildSundae(string color, bool tint, bool wheels)
        {
            var b = new PlushBuilder();
            const double L = 5.4, W = 2.4, wheelZ = 1.8, wheelX = 1.1, wr = WheelR;
            int t = tint ? 1 : 0;

            b.Box(new BoxOpts
            {
                W = W, H = 0.8, D = L, R = 0.34, Puff = 0.12, Seg = 0.9,
                Style = Fleece("#fff3dc"),
                M = PlushMath.TRS(0, 0.82, 0),
            });
            Cabin(b, 2.2, 1.0, 1.5, 1.7, 1.6, false, "#fff3dc");
            b.Box(new BoxOpts
            {
                W = W, H = 2.0, D = 3.4, R = 0.4, Puff = 0.15, Seg = 0.9,
                Style = PlushStyle.Make(color, FabKind.Fleece, PatKind.Dots, new[] { 0.7, 0.12, 0, 0 }, SeamKind.Stitched, 1, t),
                Faces = new Dictionary<string, PlushStyle>
                {
                    { "px", PlushStyle.Make(color, FabKind.Fleece, PatKind.CarWin, new[] { 0.5, 0.4, 0.5, 0.2 }, SeamKind.Stitched, 1, t) },
                },
                M = PlushMath.TRS(0, 2.1, -0.8),
            });
            // the giant cone on the roof: a knit waffle cone, scaled to the body and tip down
            b.Geometry(ConeSides(0.75, 1.9, 12, 1),
                PlushStyle.Make("#d9a066", FabKind.Knit, seam: SeamKind.None, scale: 0.5),
                PlushMath.TRS(0, 3.75, -0.8, 0, Math.PI), 1.5);
            b.Sphere(new SphereOpts
            {
                R = 0.72, W = 10, H = 7,
                Style = PlushStyle.Make("#f7a1c4", FabKind.Terry, seam: SeamKind.None, scale: 0.5),
                M = PlushMath.TRS(0, 4.85, -0.8),
            });
            b.Sphere(new SphereOpts
            {
                R = 0.6, W = 10, H = 7,
                Style = PlushStyle.Make("#a8e6cf", FabKind.Terry, seam: SeamKind.None, scale: 0.5),
                M = PlushMath.TRS(0, 5.6, -0.8),
            });
            b.Sphere(new SphereOpts
            {
                R = 0.48, W = 10, H = 7,
                Style = PlushStyle.Make("#8a5a3c", FabKind.Terry, seam: SeamKind.None, scale: 0.5),
                M = PlushMath.TRS(0, 6.22, -0.8),
            });
            b.Sphere(new SphereOpts
            {
                R = 0.2, W = 8, H = 6,
                Style = PlushStyle.Make("#e0202f", FabKind.Vinyl, seam: SeamKind.None),
                M = PlushMath.TRS(0, 6.75, -0.8),
            });
            LightsAndBumpers(b, L, W, 0.82);
            return Finish(b, wheels, L, W, wheelZ, wheelX, wr);
        }

        // vehicles.js buildCarGeometry, hotdog case: two bun halves, a sausage, a mustard zigzag and a small cabin.
        static Built BuildHotdog(string color, bool tint, bool wheels)
        {
            var b = new PlushBuilder();
            const double L = 4.8, W = 2.1, wheelZ = 1.55, wheelX = 0.98, wr = WheelR;

            foreach (int sx in new[] { -1, 1 })
            {
                b.Box(new BoxOpts
                {
                    W = 0.95, H = 0.95, D = L, R = 0.44, Puff = 0.12, Seg = 0.9,
                    Style = PlushStyle.Make("#e8b673", FabKind.Fleece, seam: SeamKind.Stitched),
                    M = PlushMath.TRS(sx * 0.55, 0.9, 0),
                });
            }
            b.Sphere(new SphereOpts
            {
                R = 0.62, Sz = 4.0, W = 12, H = 8,
                Style = PlushStyle.Make(color, FabKind.Fleece, seam: SeamKind.Stitched, tint: tint ? 1 : 0),
                M = PlushMath.TRS(0, 1.35, 0),
            });
            for (int k = 0; k < 7; k++)
            {
                b.Box(new BoxOpts
                {
                    W = 0.7, H = 0.1, D = 0.12, R = 0.04, Puff = 0, Seg = 1,
                    Style = PlushStyle.Make("#ffd23f", FabKind.Knit, seam: SeamKind.None),
                    M = PlushMath.TRS(0, 1.94, -1.6 + k * 0.53, k % 2 == 1 ? 0.6 : -0.6),
                });
            }
            Cabin(b, 1.4, 0.6, 0.9, 1.85, -1.35, false, "#fff3dc");
            LightsAndBumpers(b, L, W, 0.82);
            return Finish(b, wheels, L, W, wheelZ, wheelX, wr);
        }

        // three.js ConeGeometry(radius, height, radialSegments, heightSegments, openEnded: true), which is a CylinderGeometry
        // with a zero top radius and no caps. The rows run from the tip (top) down to the base, as three.js lays them out.
        static IndexedGeometry ConeSides(double radius, double height, int radialSegments, int heightSegments)
        {
            double radiusTop = 0, radiusBottom = radius;
            int rs = radialSegments, hs = heightSegments;
            double halfHeight = height / 2;
            double slope = (radiusBottom - radiusTop) / height;
            int per = rs + 1;
            int count = (hs + 1) * per;
            var g = new IndexedGeometry
            {
                Pos = new double[count * 3],
                Nrm = new double[count * 3],
                Uv = new double[count * 2],
            };

            int k = 0;
            for (int y = 0; y <= hs; y++)
            {
                double v = (double)y / hs;
                double rad = v * (radiusBottom - radiusTop) + radiusTop;
                for (int x = 0; x <= rs; x++)
                {
                    double u = (double)x / rs;
                    double theta = u * (Math.PI * 2);
                    double sinT = Math.Sin(theta), cosT = Math.Cos(theta);
                    g.Pos[k * 3] = rad * sinT;
                    g.Pos[k * 3 + 1] = -v * height + halfHeight;
                    g.Pos[k * 3 + 2] = rad * cosT;
                    double nl = Math.Sqrt(sinT * sinT + slope * slope + cosT * cosT);
                    g.Nrm[k * 3] = sinT / nl;
                    g.Nrm[k * 3 + 1] = slope / nl;
                    g.Nrm[k * 3 + 2] = cosT / nl;
                    g.Uv[k * 2] = u;
                    g.Uv[k * 2 + 1] = 1 - v;
                    k++;
                }
            }

            var idx = new List<int>();
            for (int x = 0; x < rs; x++)
                for (int y = 0; y < hs; y++)
                {
                    int a = y * per + x, b = (y + 1) * per + x, c = (y + 1) * per + x + 1, d = y * per + x + 1;
                    if (radiusTop > 0 || y != 0) { idx.Add(a); idx.Add(b); idx.Add(d); }
                    if (radiusBottom > 0 || y != hs - 1) { idx.Add(b); idx.Add(c); idx.Add(d); }
                }
            g.Indices = idx.ToArray();
            return g;
        }
    }
}
