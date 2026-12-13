using System;
using System.Collections.Generic;

namespace WackyTown.Tracks
{
    // Where a themed stunt park puts its scenery (stuntplace.js): its hills, the props scattered beside the road, the stadium dressing
    // and the tunnels through mountains and buildings. It is plain arithmetic on the track, with no drawing, so the numbers can be checked
    // against the game's (TrackCheck --stunt-place). The order of the random numbers is the game's, so the same track gets the same scenery.
    public static class StuntPlace
    {
        public const double Clear = 14;       // CLEAR: scenery keeps this far beyond a road's edge
        public const double HillCy = -2;      // HILL_CY: the quilted hills sit this low, so their tops show above the mat
        public const double TunnelOut = 26;   // TUNNEL_OUT: a tunnel's roof reaches this far out from the road's centre
        public const double TunnelFoot = 38;  // TUNNEL_FOOT: a rock tunnel's outside reaches this far out, where it meets the mat

        // A list of prop kinds with their weights (THEME_PROPS, ARENA): how many it places, and how far past the road they may stand.
        public sealed class PropList
        {
            public string[] Kinds;
            public double[] Weights;
            public int Count;
            public double Band;
        }

        // A hill of the ring round a track: its middle, its radius, its squash, its height, and whether the road or a tunnel runs into it.
        public sealed class Hill
        {
            public double X, Z, R, Sy, Cy;
            public bool Clash;
        }

        // A tunnel: the samples it runs over (both included), and its kind, "rock" or "building".
        public sealed class Tunnel
        {
            public int I0, I1;
            public string Kind;
        }

        // A prop: its kind, its middle, how far it reaches from its middle, its size and its turn.
        public sealed class Prop
        {
            public string Kind;
            public double X, Z, Foot, S, Ry;
        }

        // THEME_PROPS[theme], or null for a theme with none.
        public static PropList ThemeProps(string theme)
        {
            switch (theme)
            {
                case "town": return Of(120, 170, new[] { "house", "tree", "church" }, new double[] { 4, 4, 1 });
                case "forest": return Of(150, 170, new[] { "pine", "mushroom", "stump", "rock" }, new double[] { 6, 2, 2, 1 });
                case "desert": return Of(90, 170, new[] { "cactus", "rock", "dune" }, new double[] { 5, 3, 1 });
                case "city": return Of(120, 170, new[] { "tower", "block", "lamp" }, new double[] { 5, 3, 3 });
                case "space": return Of(100, 170, new[] { "planet", "asteroid", "star" }, new double[] { 2, 4, 12 });
                case "snow": return Of(110, 170, new[] { "snowpine", "snowman", "iceberg" }, new double[] { 6, 2, 1 });
                case "beach": return Of(100, 170, new[] { "palm", "umbrella", "ball" }, new double[] { 5, 3, 2 });
                case "stadium": return Of(70, 170, new[] { "stand", "floodlight", "flag" }, new double[] { 3, 3, 2 });
                case "canyon": return Of(80, 170, new[] { "mesa", "spire", "cactus", "boulder" }, new double[] { 2, 3, 2, 3 });
                default: return null;
            }
        }

        // ARENA: the stadium dressing every themed park has beyond its own scenery.
        public static PropList Arena()
        {
            return Of(60, 110, new[] { "grandstand", "floodlight", "flag", "glass" }, new double[] { 3, 4, 2, 2 });
        }

        static PropList Of(int count, double band, string[] kinds, double[] weights)
        {
            return new PropList { Count = count, Band = band, Kinds = kinds, Weights = weights };
        }

        // PROP_FOOT: how far each kind of prop reaches from its middle (the road keeps clear of this plus CLEAR).
        public static double PropFoot(string kind)
        {
            switch (kind)
            {
                case "house": return 6;
                case "church": return 6;
                case "tree": return 4;
                case "pine": return 4;
                case "mushroom": return 2.5;
                case "stump": return 2.5;
                case "rock": return 4;
                case "cactus": return 2.5;
                case "dune": return 12;
                case "tower": return 6;
                case "block": return 7;
                case "lamp": return 1.5;
                case "planet": return 12;
                case "asteroid": return 3;
                case "star": return 1.2;
                case "snowpine": return 4;
                case "snowman": return 2.5;
                case "iceberg": return 6;
                case "palm": return 4;
                case "umbrella": return 3.5;
                case "ball": return 3;
                case "stand": return 9;
                case "floodlight": return 6;
                case "flag": return 2.5;
                case "mesa": return 26;
                case "spire": return 4;
                case "boulder": return 4;
                case "grandstand": return 40;
                case "glass": return 12;
                default: return double.NaN;
            }
        }

        // trackCentre(): the middle of a track, the average of its road sampled every 8 m.
        public static void TrackCentre(TrackPath tr, out double cx, out double cz)
        {
            cx = 0;
            cz = 0;
            int m = 0;
            for (int i = 0; i < tr.Count; i += 8)
            {
                cx += tr.P[i * 3];
                cz += tr.P[i * 3 + 2];
                m++;
            }
            cx /= m;
            cz /= m;
        }

        // seedOf(): a per-track seed (FNV-1a over the id's characters, in 32-bit arithmetic), so the same track always gets the same scenery.
        public static uint SeedOf(string id)
        {
            int h = unchecked((int)2166136261u);
            foreach (char c in id)
                h = unchecked((h ^ c) * 16777619);
            return ((uint)h) % 1000003u + 17u;
        }

        // hillReach(): how far out from a hill's middle it reaches at height y, plus a margin m; -1 when y is above all of it.
        public static double HillReach(Hill h, double y, double m)
        {
            double up = y - h.Cy, top = h.R * h.Sy;
            if (up > top + m) return -1;
            double q = Math.Min(1, Math.Max(0, up / top));
            return h.R * Math.Sqrt(1 - q * q) + m;
        }

        // placeHills(): sixteen hills in a ring round the track, 640 to 860 m from its middle. A hill that the road, or a tunnel's rock, runs into
        // is marked Clash and left out.
        public static List<Hill> PlaceHills(TrackPath tr, uint seed, List<Tunnel> tunnels)
        {
            TrackCentre(tr, out double cx, out double cz);
            var rng = new SeededRandom(seed);
            var hills = new List<Hill>();
            for (int k = 0; k < 16; k++)
            {
                double a = (k / 16.0) * Math.PI * 2 + rng.Range(-0.1, 0.1);
                double dist = rng.Range(640, 860);
                double r = rng.Range(120, 220);
                double sy = rng.Range(0.3, 0.7);
                hills.Add(new Hill { X = cx + Math.Cos(a) * dist, Z = cz + Math.Sin(a) * dist, R = r, Sy = sy, Cy = HillCy, Clash = false });
            }

            // the samples a tunnel's rock stands round, which need more room than the road does
            var inTunnel = new bool[tr.Count];
            foreach (Tunnel t in tunnels)
                for (int i = t.I0; i <= t.I1; i++)
                    inTunnel[i] = true;
            foreach (Hill h in hills)
            {
                for (int i = 0; i < tr.Count && !h.Clash; i++)
                {
                    double m = inTunnel[i] ? TunnelFoot + Clear : (tr.Flags[i] & TrackFlags.Surf) != 0 ? Clear : -1;
                    if (m < 0) continue;
                    double reach = HillReach(h, tr.P[i * 3 + 1], m);
                    double dx = tr.P[i * 3] - h.X, dz = tr.P[i * 3 + 2] - h.Z;
                    if (reach >= 0 && Math.Sqrt(dx * dx + dz * dz) < reach) h.Clash = true;
                }
            }
            return hills;
        }

        // The piece's tunnel kind, or "" for a piece with none.
        static string TunnelKind(TrackData def, int piece)
        {
            return piece >= 0 && piece < def.pieces.Length ? def.pieces[piece].tunnel ?? "" : "";
        }

        // flagRuns(): the runs of road that a piece's tunnel flag covers; consecutive pieces of the same kind make one run.
        static List<Tunnel> FlagRuns(TrackPath tr, TrackData def)
        {
            var runs = new List<Tunnel>();
            for (int i = 0; i < tr.Count;)
            {
                string kind = TunnelKind(def, tr.Piece[i]);
                if (kind.Length == 0 || (tr.Flags[i] & TrackFlags.Surf) == 0 || (tr.Flags[i] & TrackFlags.Gap) != 0)
                {
                    i++;
                    continue;
                }
                int j = i;
                while (j + 1 < tr.Count && (tr.Flags[j + 1] & TrackFlags.Surf) != 0 && (tr.Flags[j + 1] & TrackFlags.Gap) == 0
                       && TunnelKind(def, tr.Piece[j + 1]) == kind)
                    j++;
                runs.Add(new Tunnel { I0 = i, I1 = j, Kind = kind });
                i = j + 1;
            }
            return runs;
        }

        // tunnelRuns(): every tunnel of a track. Runs that meet, or come within 10 samples of each other, are merged into one.
        public static List<Tunnel> TunnelRuns(TrackPath tr, TrackData def)
        {
            var outRuns = new List<Tunnel>();
            foreach (Tunnel r in FlagRuns(tr, def))
            {
                Tunnel last = outRuns.Count > 0 ? outRuns[outRuns.Count - 1] : null;
                if (last != null && r.I0 <= last.I1 + 10) last.I1 = Math.Max(last.I1, r.I1);
                else outRuns.Add(new Tunnel { I0 = r.I0, I1 = r.I1, Kind = r.Kind });
            }
            return outRuns;
        }

        // The props of one list, scattered beside the road (on either side, out to its band past the clearance), clear of the road, the
        // tunnels, the hills, the landmarks (decor: [x, z, r] each), the props in avoid and each other, and inside the box [x0, z0, x1, z1].
        static List<Prop> Scatter(TrackPath tr, PropList cfg, uint seed, List<Hill> hills, List<double[]> decor, List<Tunnel> tunnels,
                                  double[] box, List<Prop> avoid)
        {
            var rng = new SeededRandom(seed);
            var road = new List<int>();
            var inside = new List<int>();
            for (int i = 0; i < tr.Count; i += 3)
                if ((tr.Flags[i] & TrackFlags.Surf) != 0) road.Add(i);
            foreach (Tunnel t in tunnels)
                for (int i = t.I0; i <= t.I1; i += 3)
                    inside.Add(i);
            var live = new List<Hill>();
            foreach (Hill h in hills)
                if (!h.Clash) live.Add(h);
            double total = 0;
            foreach (double w in cfg.Weights) total += w;

            var props = new List<Prop>();
            for (int tries = 0; props.Count < cfg.Count && tries < 6000; tries++)
            {
                string kind = PickKind(rng, cfg, total);
                double foot = PropFoot(kind);
                int i = road[(int)Math.Floor(rng.Next() * road.Count)];
                double side = rng.Next() < 0.5 ? -1 : 1;
                // towers stand further back than the rest
                double offset = tr.Hw[i] + Clear + foot + rng.Range(0, kind == "glass" ? cfg.Band * 2 : cfg.Band);
                double hx = -tr.T[i * 3 + 2], hz = tr.T[i * 3];
                double hl = Math.Sqrt(hx * hx + hz * hz);
                if (hl == 0 || double.IsNaN(hl)) hl = 1;
                double x = tr.P[i * 3] + (side * offset * hx) / hl;
                double z = tr.P[i * 3 + 2] + (side * offset * hz) / hl;
                if (x < box[0] || x > box[2] || z < box[1] || z > box[3]) continue;

                bool ok = true;
                foreach (int j in road)
                {
                    double reach = foot + tr.Hw[j] + Clear;
                    if ((tr.P[j * 3] - x) * (tr.P[j * 3] - x) + (tr.P[j * 3 + 2] - z) * (tr.P[j * 3 + 2] - z) < reach * reach) { ok = false; break; }
                }
                if (ok)
                    foreach (int j in inside)
                    {
                        double reach = foot + TunnelFoot + Clear;
                        if ((tr.P[j * 3] - x) * (tr.P[j * 3] - x) + (tr.P[j * 3 + 2] - z) * (tr.P[j * 3 + 2] - z) < reach * reach) { ok = false; break; }
                    }
                if (ok)
                    foreach (Hill h in live)
                        if (Dist(h.X, h.Z, x, z) < h.R + foot + 4) { ok = false; break; }
                if (ok)
                    foreach (double[] d in decor)
                        if (Dist(d[0], d[1], x, z) < d[2] + foot + 8) { ok = false; break; }
                if (ok)
                    foreach (Prop p in props)
                        if (Dist(p.X, p.Z, x, z) < p.Foot + foot + 3) { ok = false; break; }
                if (ok)
                    foreach (Prop p in avoid)
                        if (Dist(p.X, p.Z, x, z) < p.Foot + foot + 3) { ok = false; break; }
                if (!ok) continue;

                // a grandstand turns to face the road it stands beside; anything else turns at random
                double s = rng.Range(0.85, 1.2);
                double turn = rng.Range(0, Math.PI * 2);
                double ry = kind == "grandstand" ? Math.Atan2(-side * hx / hl, -side * hz / hl) : turn;
                props.Add(new Prop { Kind = kind, X = x, Z = z, Foot = foot, S = s, Ry = ry });
            }
            return props;
        }

        static double Dist(double ax, double az, double bx, double bz)
        {
            double dx = ax - bx, dz = az - bz;
            return Math.Sqrt(dx * dx + dz * dz);
        }

        // The kind of prop a draw picks: the weights' share of one number.
        static string PickKind(SeededRandom rng, PropList cfg, double total)
        {
            double r = rng.Range(0, total);
            for (int k = 0; k < cfg.Kinds.Length; k++)
            {
                r -= cfg.Weights[k];
                if (r < 0) return cfg.Kinds[k];
            }
            return cfg.Kinds[cfg.Kinds.Length - 1];
        }

        // placeProps(): a themed park's own scenery, from its theme's list; none for a theme with no list.
        public static List<Prop> PlaceProps(TrackPath tr, string theme, uint seed, List<Hill> hills, List<double[]> decor, List<Tunnel> tunnels,
                                            double[] box)
        {
            PropList cfg = ThemeProps(theme);
            return cfg != null ? Scatter(tr, cfg, seed, hills, decor, tunnels, box, new List<Prop>()) : new List<Prop>();
        }

        // placeArena(): the stadium dressing, kept clear of the theme's own props (avoid).
        public static List<Prop> PlaceArena(TrackPath tr, uint seed, List<Hill> hills, List<double[]> decor, List<Tunnel> tunnels, double[] box,
                                            List<Prop> avoid)
        {
            return Scatter(tr, Arena(), seed, hills, decor, tunnels, box, avoid);
        }
    }
}
