using System;

namespace WackyTown.Plush
{
    // The car models of vehicles.js: buildCarGeometry (a car's body, and its wheels when asked for) and wheelGeometry. One
    // model is ported at a time, and IsPorted says which. Units are metres in the car's own frame, as in the game: +z is
    // the nose, +y is up, and +x is the car's left. Unity draws the car with x mirrored (PlushMesh.InUnityFrame), so the
    // nose still points along the car's forward direction there.
    public static class CarModels
    {
        public const double WheelR = 0.46;   // vehicles.js WHEEL_R

        public static bool IsPorted(string model)
        {
            return model == "jumper";
        }

        // vehicles.js CARS[model].color: the colour a car is drawn in when nothing else says.
        public static string DefaultColour(string model)
        {
            if (model == "jumper") return "#3fb8af";
            throw new NotSupportedException("No default colour for the " + model + " model yet.");
        }

        public sealed class Built
        {
            public PlushBuilder Body;
            public double L, W, WheelZ, WheelX, Wr;
        }

        // buildCarGeometry(model, color, { tint, wheels }). tint: the body takes the car's colour from the instance tint,
        // which PlushMesh.From applies. wheels: draw the four wheels into the body (traffic does this; a player's car does not).
        public static Built Build(string model, string color, bool tint, bool wheels)
        {
            if (model == "jumper") return BuildJumper(color, tint, wheels);
            throw new NotSupportedException("The plush " + model + " model is not ported yet.");
        }

        // wheelGeometry(): one wheel, with its axis along x.
        public static PlushBuilder Wheel()
        {
            var b = new PlushBuilder();
            AddWheel(b, PlushMath.TRS(0, 0, 0, 0, 0, -Math.PI / 2));
            return b;
        }

        static PlushStyle Fleece(string c)
        {
            return PlushStyle.Make(c, FabKind.Fleece, seam: SeamKind.Stitched);
        }

        static PlushStyle TintFleece()
        {
            return PlushStyle.Make("#ffffff", FabKind.Fleece, seam: SeamKind.Stitched, tint: 1);
        }

        static PlushStyle WinSide(bool tint, string c, double mx)
        {
            return PlushStyle.Make(c, FabKind.Fleece, PatKind.CarWin, new[] { mx, 0.14, 0.12, 0.22 }, SeamKind.Stitched, 1, tint ? 1 : 0);
        }

        static PlushStyle Lamp(string c, double glow, double night)
        {
            return PlushStyle.Make(c, FabKind.Vinyl, PatKind.Lamp, new[] { glow, night, 0, 0 }, SeamKind.None);
        }

        static void Cabin(PlushBuilder b, double w, double h, double d, double y, double z, bool tint, string c)
        {
            var faces = new System.Collections.Generic.Dictionary<string, PlushStyle>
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

            if (wheels)
            {
                // the same order as vehicles.js: [1, 1], [-1, 1], [1, -1], [-1, -1]
                int[,] corners = { { 1, 1 }, { -1, 1 }, { 1, -1 }, { -1, -1 } };
                for (int k = 0; k < 4; k++)
                {
                    int sx = corners[k, 0], sz = corners[k, 1];
                    AddWheel(b, PlushMath.TRS(sx * wheelX, wr, sz * wheelZ, 0, 0, sx * Math.PI / 2), wr);
                }
            }

            return new Built { Body = b, L = L, W = W, WheelZ = wheelZ, WheelX = wheelX, Wr = wr };
        }
    }
}
