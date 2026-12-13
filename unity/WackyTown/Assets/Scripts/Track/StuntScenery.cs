using System;
using System.Collections.Generic;
using WackyTown.Plush;
using System.Linq;

namespace WackyTown.Tracks
{
    // The ground a stunt park stands on (stuntPark() and its ground in stuntpark.js). A themed park has its own ground with hills, tunnels,
    // props and an arena of stands; the other parks have the quilted mat with its toys and hills. Their landmarks (StuntLandmarks) keep clear.
    public static class StuntScenery
    {
        const double Radius = 1500; // R: the mat reaches this far from the park's middle in each direction

        // The park's ground as one builder, in the game's frame, around the park's middle (PARK in stunttracks.js).
        public static PlushBuilder Ground(TrackPath tr, TrackData def, ParkData park, string id, List<double[]> decor)
        {
            double px = park.x, pz = park.z;
            ParkLook look = ParkLook.Of(def.theme);
            return look != null
                ? ThemeGround(tr, def, id, look, px, pz, decor)
                : QuiltedMat(tr, px, pz, decor);
        }

        // buildThemeGround(): the mat in the theme's stuff, its hills (a hill that a road or a tunnel runs into is left out), the tunnels,
        // the theme's props and the stadium dressing, which keeps clear of the props.
        static PlushBuilder ThemeGround(TrackPath tr, TrackData def, string id, ParkLook look, double px, double pz, List<double[]> decor)
        {
            var b = new PlushBuilder();
            StuntLook.DrawGround(b, look, px - Radius, pz - Radius, px + Radius, pz + Radius);
            uint seed = StuntPlace.SeedOf(id);
            List<StuntPlace.Tunnel> tunnels = StuntPlace.TunnelRuns(tr, def);
            List<StuntPlace.Hill> hills = StuntPlace.PlaceHills(tr, seed, tunnels);
            foreach (StuntPlace.Hill h in hills)
                if (!h.Clash) StuntLook.DrawHill(b, h, look);
            foreach (StuntPlace.Tunnel t in tunnels)
                StuntLook.DrawTunnel(b, tr, t, look);
            double[] box = { px - Radius + 50, pz - Radius + 50, px + Radius - 50, pz + Radius - 50 };
            List<StuntPlace.Prop> props = StuntPlace.PlaceProps(tr, def.theme, seed + 1u, hills, decor, tunnels, box);
            foreach (StuntPlace.Prop p in props)
                StuntLook.DrawProp(b, p, look);
            List<StuntPlace.Prop> arena = StuntPlace.PlaceArena(tr, seed + 2u, hills, decor, tunnels, box, props);
            foreach (StuntPlace.Prop p in arena)
                StuntLook.DrawProp(b, p, look);
            return b;
        }

        // buildGround(): the quilted mat, its toys (yarn, buttons, reels, pincushions and thimbles, kept off the road), and the quilted hills
        // round the edge.
        static PlushBuilder QuiltedMat(TrackPath tr, double px, double pz, List<double[]> decor)
        {
            var b = new PlushBuilder();
            b.Flat(new FlatOpts
            {
                X0 = px - Radius, Z0 = pz - Radius, X1 = px + Radius, Z1 = pz + Radius, Y = 0, Seg = 100, World = true,
                Style = PlushStyle.Make("#ffffff", FabKind.Weave, PatKind.Patchwork, new[] { 34.0, 0, 0, 0 }, SeamKind.None, 4),
            });

            var rng = new SeededRandom(11);
            // where the road runs (to keep the toys out from under it)
            var pts = new List<double[]>();
            for (int i = 0; i < tr.Count; i += 8)
                pts.Add(new[] { tr.P[i * 3], tr.P[i * 3 + 2] });
            Func<double, double, double, bool> clear = (x, z, r) => pts.All(q => (q[0] - x) * (q[0] - x) + (q[1] - z) * (q[1] - z) > (r + 14) * (r + 14));
            double cx = 0, cz = 0;
            foreach (double[] q in pts)
            {
                cx += q[0];
                cz += q[1];
            }
            cx /= pts.Count;
            cz /= pts.Count;

            string[] colours = { "#e84a5f", "#f2c14e", "#2a9d8f", "#7fc8f0", "#c3aed6", "#f7a1c4", "#90be6d", "#ff8a3d" };
            var toys = new List<double[]>();
            for (int k = 0; k < 140 && toys.Count < 34; k++)
            {
                double a = rng.Range(0, Math.PI * 2), dist = rng.Range(60, 900);
                double x = cx + Math.Cos(a) * dist, z = cz + Math.Sin(a) * dist;
                double r = rng.Range(5, 14);
                if (!clear(x, z, r) || toys.Any(t => (t[0] - x) * (t[0] - x) + (t[1] - z) * (t[1] - z) < (t[2] + r + 6) * (t[2] + r + 6))
                    || decor.Any(t => (t[0] - x) * (t[0] - x) + (t[1] - z) * (t[1] - z) < (t[2] + r + 10) * (t[2] + r + 10)))
                    continue;
                toys.Add(new[] { x, z, r });
                int kind = rng.Int(0, 4);
                string c = rng.Pick(colours);
                ToyAt(b, rng, kind, x, z, r, c);
            }

            // soft quilted hills round the edge
            string[] hillColours = { "#ffffff", "#f4f0e0", "#e8f4dc" };
            for (int k = 0; k < 16; k++)
            {
                double a = (k / 16.0) * Math.PI * 2 + rng.Range(-0.1, 0.1), dist = rng.Range(1050, 1300), r = rng.Range(120, 220);
                double sy = rng.Range(0.2, 0.45);
                string c = rng.Pick(hillColours);
                b.Sphere(new SphereOpts
                {
                    R = r, Sy = sy, W = 18, H = 6, TopOnly = true,
                    Style = PlushStyle.Make(c, FabKind.Weave, PatKind.Patchwork, new[] { 30.0, 0, 0, 0 }, SeamKind.None, 4),
                    M = PlushMath.TRS(cx + Math.Cos(a) * dist, -2, cz + Math.Sin(a) * dist),
                });
            }
            return b;
        }

        // One toy of the mat, of its kind: 0 a ball of yarn, 1 a sewing button lying flat, 2 a cotton reel, 3 a pincushion, otherwise a thimble.
        static void ToyAt(PlushBuilder b, SeededRandom rng, int kind, double x, double z, double r, string c)
        {
            if (kind == 0)
            {
                // a ball of yarn: its two turns are drawn as the ball is placed
                double ry = rng.Range(0, 6), rx = rng.Range(-0.4, 0.4);
                b.Sphere(new SphereOpts
                {
                    R = r, W = 14, H = 9, Style = PlushStyle.Make(c, FabKind.Knit, PatKind.None, null, SeamKind.None, 2.5),
                    M = PlushMath.TRS(x, r * 0.85, z, ry, rx),
                });
            }
            else if (kind == 1)
            {
                // a sewing button lying flat
                PlushStyle face = PlushStyle.Make(c, FabKind.Vinyl, PatKind.Button, new[] { r * 0.2, r * 0.1, r, 0 }, SeamKind.None);
                b.Cyl(new CylOpts
                {
                    R = r, H = r * 0.22, RR = r * 0.08, N = 24, Style = PlushStyle.Make(c, FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                    Cap = face, M = PlushMath.TRS(x, r * 0.11, z),
                });
            }
            else if (kind == 2)
            {
                // a cotton reel
                double h = r * 1.8;
                b.Cyl(new CylOpts
                {
                    R = r * 0.55, H = h, RR = 0.2, N = 18, Style = PlushStyle.Make(c, FabKind.Knit, PatKind.None, null, SeamKind.None, 1.5),
                    NoCap = true, M = PlushMath.TRS(x, h / 2, z),
                });
                foreach (double y in new[] { 0.4, h - 0.4 })
                    b.Cyl(new CylOpts
                    {
                        R = r * 0.85, H = 0.8, RR = 0.3, N = 20, Style = PlushStyle.Make("#d9b48f", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                        CapBottom = PlushStyle.Make("#d9b48f", FabKind.Felt), M = PlushMath.TRS(x, y, z),
                    });
            }
            else if (kind == 3)
            {
                // a pincushion: a squashed ball with pins standing up out of it
                b.Sphere(new SphereOpts
                {
                    R = r, Sy = 0.7, W = 16, H = 9, Gores = 8,
                    Style = PlushStyle.Make("#e84a5f", FabKind.Satin, PatKind.None, null, SeamKind.Stitched),
                    M = PlushMath.TRS(x, r * 0.45, z),
                });
                for (int q = 0; q < 6; q++)
                {
                    double pa = rng.Range(0, Math.PI * 2), pr = rng.Range(0, r * 0.6);
                    string head = rng.Pick(new[] { "#f2c14e", "#7fc8f0", "#fff6e0" });
                    b.Sphere(new SphereOpts
                    {
                        R = r * 0.09, W = 8, H = 6, Style = PlushStyle.Make(head, FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                        M = PlushMath.TRS(x + Math.Cos(pa) * pr, r * 1.1 + rng.Range(0, r * 0.3), z + Math.Sin(pa) * pr),
                    });
                }
            }
            else
            {
                // a thimble
                b.Cyl(new CylOpts
                {
                    R = r * 0.6, H = r * 1.1, RR = r * 0.25, N = 18,
                    Style = PlushStyle.Make("#cfd2dc", FabKind.Vinyl, PatKind.Dots, new[] { r * 0.12, r * 0.03, 0, 0 }, SeamKind.None),
                    M = PlushMath.TRS(x, r * 0.55, z),
                });
            }
        }
    }
}
