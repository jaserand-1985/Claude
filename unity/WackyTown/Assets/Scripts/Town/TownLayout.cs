using System;
using System.Collections.Generic;
using WackyTown.Driving;
using WackyTown.Tracks;

namespace WackyTown.Town
{
    // One block of the town grid, with its type as town.js lays it out: down town, midtown, the suburbs ('sub'), the river,
    // the park, or one of the landmarks.
    public sealed class TownCell
    {
        public int Bi, Bj;
        public string Type;
    }

    // A road junction: where roads meet. It has a traffic-light phase, and the roads that run from it.
    public sealed class TownNode
    {
        public int K, I, J;
        public double X, Z, Phase;
        public int Deg;
        public int Idx;   // its place in the list of junctions that Nav keeps
        public readonly List<TownNode> Adj = new List<TownNode>();
        public readonly List<TownSegment> Segs = new List<TownSegment>();
    }

    // A stretch of road between two neighbouring junctions. Axis is 'x' for a road along x and 'z' for one along z. Bridge
    // marks the stretches that cross the river.
    public sealed class TownSegment
    {
        public TownNode A, B;
        public string Axis;
        public double Len;
        public bool Bridge;
    }

    // What lies under a point: the height of the surface, and its type (road, walk, grass or water, or one of the features:
    // bridge, ramp, pond or hill).
    public struct TownGround
    {
        public readonly double H;
        public readonly string Type;

        public TownGround(double h, string type)
        {
            H = h;
            Type = type;
        }
    }

    // A feature that stands on the ground: a bridge, a ramp, the pond or the jump hill. Its height is a function of the point,
    // as the closures in town.js are, and it counts only for points inside its box (edges included). Type is the name the
    // ground takes there: "bridge", "ramp", "pond" or "hill".
    public sealed class TownFeature
    {
        public readonly string Type;
        public readonly double MinX, MaxX, MinZ, MaxZ;
        readonly Func<double, double, double> height;

        public TownFeature(string type, double minX, double maxX, double minZ, double maxZ, Func<double, double, double> height)
        {
            Type = type;
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
            this.height = height;
        }

        // the height of the feature's surface at a point, or -1e9 where it has none (outside the pond or the hill)
        public double Height(double x, double z)
        {
            return height(x, z);
        }
    }

    // The town's grid, roads and ground: the layout and the queries of town.js (layout, groundAt, roadAlongZ, roadAlongX,
    // segBetween, nearestNode and signal). The town is a 10 by 10 grid of blocks, 60 m apart, with roads 12 m wide, a river
    // along row 6 and bridges in columns 2, 5 and 8. Nothing here touches Unity.
    //
    // The features that stand on the ground (the three bridges, the pond and jump hill in the park, and the three ramps) are
    // added by AddGroundFeatures, in the order town.js's build adds them. A new layout has none until then, as a new Town in
    // town.js has none until its build. Not yet ported: the buildings and the rest of the build step (the geometry).
    public sealed class TownLayout
    {
        public const int N = 10;
        public const double P = 60, ROAD = 12, HR = 6, WALK = 4, CURB = 0.25;
        public const double HALF = (N / 2) * P; // 300: the outer road centre lines
        public const double EDGE = HALF + 44;   // the hedge boundary
        public const int RiverRow = 6;
        public const double WaterY = -1.5;
        public const double RiverZ0 = 70, RiverZ1 = 110; // LX(RiverRow) + HR + WALK, and LX(RiverRow + 1) - HR - WALK

        readonly TownCell[,] cells = new TownCell[N, N];
        readonly Dictionary<int, TownNode> nodeByKey = new Dictionary<int, TownNode>();
        readonly List<TownNode> nodes = new List<TownNode>();          // in the order the game creates them
        readonly List<TownSegment> segments = new List<TownSegment>();
        readonly List<TownFeature> features = new List<TownFeature>();
        bool groundFeaturesAdded;

        public TownLayout()
        {
            BuildCells();
            BuildRoads();
        }

        public IReadOnlyList<TownNode> Nodes { get { return nodes; } }
        public IReadOnlyList<TownSegment> Segments { get { return segments; } }
        public IReadOnlyList<TownFeature> Features { get { return features; } }

        public TownCell Cell(int bi, int bj)
        {
            return cells[bi, bj];
        }

        // LX(i): the x or z of grid line i. The town's courses give their checkpoints on the half lines too, so i is a double (whole numbers
        // give the same as before).
        public static double LX(double i)
        {
            return (i - N / 2) * P;
        }

        // nodeKey(i, j)
        public static int Key(int i, int j)
        {
            return i * 64 + j;
        }

        // the bridges cross the river in these columns
        public static bool IsBridgeColumn(int i)
        {
            return i == 2 || i == 5 || i == 8;
        }

        // ---------------------------------------------------------------- layout

        void BuildCells()
        {
            for (int bi = 0; bi < N; bi++)
            {
                for (int bj = 0; bj < N; bj++)
                {
                    double d = Math.Max(Math.Abs(bi - 4.5), Math.Abs(bj - 4.5));
                    string type = d <= 1.5 ? "down" : d <= 2.5 ? "mid" : "sub";
                    cells[bi, bj] = new TownCell { Bi = bi, Bj = bj, Type = type };
                }
            }
            for (int bi = 0; bi < N; bi++) SetCell(bi, RiverRow, "river");
            SetCell(6, 2, "park"); SetCell(7, 2, "park"); SetCell(6, 3, "park"); SetCell(7, 3, "park");
            SetCell(4, 4, "plaza"); SetCell(5, 4, "hall"); SetCell(3, 3, "police"); SetCell(2, 4, "fire");
            SetCell(8, 7, "fair"); SetCell(1, 8, "watertower"); SetCell(6, 8, "school");
            SetCell(0, 6, "river");
        }

        void SetCell(int bi, int bj, string type)
        {
            cells[bi, bj].Type = type;
        }

        void BuildRoads()
        {
            // the roads that are not there: the park's inside, and the river's banks except at the bridges
            var removed = new HashSet<string>();
            Remove(removed, 7, 2, 7, 3);
            Remove(removed, 7, 3, 7, 4);
            Remove(removed, 6, 3, 7, 3);
            Remove(removed, 7, 3, 8, 3);
            for (int i = 0; i <= N; i++)
            {
                if (!IsBridgeColumn(i)) Remove(removed, i, RiverRow, i, RiverRow + 1);
            }

            for (int j = 0; j <= N; j++)
            {
                for (int i = 0; i < N; i++) AddSegment(removed, i, j, i + 1, j);
            }
            for (int i = 0; i <= N; i++)
            {
                for (int j = 0; j < N; j++) AddSegment(removed, i, j, i, j + 1);
            }
            foreach (TownNode n in nodes) n.Deg = n.Adj.Count;
        }

        static void Remove(HashSet<string> removed, int i0, int j0, int i1, int j1)
        {
            removed.Add(Key(i0, j0) + ":" + Key(i1, j1));
        }

        void AddSegment(HashSet<string> removed, int i0, int j0, int i1, int j1)
        {
            if (removed.Contains(Key(i0, j0) + ":" + Key(i1, j1))) return;
            TownNode a = Node(i0, j0), b = Node(i1, j1);
            var s = new TownSegment
            {
                A = a,
                B = b,
                Axis = i0 == i1 ? "z" : "x",
                Len = P,
                Bridge = i0 == i1 && j0 == RiverRow && IsBridgeColumn(i0)
            };
            segments.Add(s);
            a.Adj.Add(b);
            b.Adj.Add(a);
            a.Segs.Add(s);
            b.Segs.Add(s);
        }

        // the junction at grid point (i, j), made the first time a road reaches it
        TownNode Node(int i, int j)
        {
            int k = Key(i, j);
            TownNode n;
            if (nodeByKey.TryGetValue(k, out n)) return n;
            n = new TownNode
            {
                K = k,
                I = i,
                J = j,
                X = LX(i),
                Z = LX(j),
                Phase = SeededRandom.Hash2(i * 3 + 1, j * 5 + 2) * 18
            };
            nodeByKey[k] = n;
            nodes.Add(n);
            return n;
        }

        // ---------------------------------------------------------------- ground features

        // Adds the features that stand on the ground, in the order town.js's build adds them: the bridges (with the roads), the
        // park's pond and jump hill (with the park's first block), and then the three ramps. A second call does nothing.
        public void AddGroundFeatures()
        {
            if (groundFeaturesAdded) return;
            groundFeaturesAdded = true;
            foreach (TownSegment s in segments)
            {
                if (s.Bridge) AddBridge(s);
            }
            AddPark();
            AddRamp(LX(4), LX(RiverRow) + HR - 0.5, 7, 2.8, 9, 1);
            AddRamp(LX(0) - 3, LX(2) + HR + 14, 8, 2.2, 5, 1);
            AddRamp(LX(10) + 3, LX(8) - HR - 14, 8, 2.2, 5, -1);
        }

        // buildBridge: the deck arches over the river, 2.6 m high in the middle and level with the road at each end
        void AddBridge(TownSegment s)
        {
            double x = s.A.X, z0 = s.A.Z + HR, z1 = s.B.Z - HR, L = z1 - z0, H = 2.6;
            Func<double, double> hAt = (z) => H * JsMath.Sin(Math.PI * Clamp((z - z0) / L, 0, 1));
            AddFeature(new TownFeature("bridge", minX: x - HR, maxX: x + HR, minZ: z0, maxZ: z1,
                height: (px, pz) => hAt(pz)));
        }

        // buildParkPiece, for the park's first block: the pond and the jump hill. The paths, the trees and the gazebo belong to
        // the build step.
        void AddPark()
        {
            double pkX0 = LX(6) + HR, pkZ0 = LX(2) + HR, pkX1 = LX(8) - HR, pkZ1 = LX(4) - HR;
            double pcx = (pkX0 + pkX1) / 2, pcz = (pkZ0 + pkZ1) / 2;

            double pr = 15, px = pcx + 24, pz = pcz + 24;
            AddFeature(new TownFeature("pond", minX: px - pr, maxX: px + pr, minZ: pz - pr, maxZ: pz + pr,
                height: (x, z) => (Math.Pow(x - px, 2) + Math.Pow(z - pz, 2) < pr * pr ? CURB + 0.15 : -1e9)));

            double hx = pcx - 26, hz = pcz - 24, hr = 13, hh = 3.6;
            AddFeature(new TownFeature("hill", minX: hx - hr, maxX: hx + hr, minZ: hz - hr, maxZ: hz + hr,
                height: (x, z) =>
                {
                    double d2 = (Math.Pow(x - hx, 2) + Math.Pow(z - hz, 2)) / (hr * hr);
                    return d2 < 1 ? CURB + hh * Math.Sqrt(1 - d2) : -1e9;
                }));
        }

        // buildRamps: a stunt ramp, w metres wide, that starts at z0, runs len metres in direction dir (1 or -1) and rises to h
        void AddRamp(double x, double z0, double len, double h, double w, int dir)
        {
            double z1 = z0 + len * dir;
            AddFeature(new TownFeature("ramp", minX: x - w / 2, maxX: x + w / 2, minZ: Math.Min(z0, z1), maxZ: Math.Max(z0, z1),
                height: (px, pz) => 0.05 + Clamp((pz - z0) / (z1 - z0), 0, 1) * h));
        }

        void AddFeature(TownFeature f)
        {
            features.Add(f);
        }

        // ---------------------------------------------------------------- queries

        // groundAt(x, z): the height of the drivable surface at a point, and what it is. A feature comes first, then the roads
        // and the rest of the grid.
        // Optional extension so offline tools and town-only layouts retain their original bounds.
        public Func<double, double, TownGround> EastGround, WestGround, HighGround;
        public Func<float,float> EastRoad, EastRiver;
        public float EastEnd;

        public TownGround GroundAt(double x, double z)
        {
            if (HighGround!=null && z<=-HALF-HR && Math.Abs(x)<=EDGE && (z<=-EDGE || Math.Abs(x)<=HR))
                return HighGround(x,z);
            if (WestGround != null && x <= -HALF-HR && (x <= -EDGE || Math.Abs(z)<10))
                return WestGround(x,z);
            if (EastGround != null && x >= HALF + HR && (x >= EDGE || Math.Abs(z) < 10))
                return EastGround(x, z);
            TownFeature best = null;
            double bh = -1e9;
            foreach (TownFeature f in features)
            {
                if (x < f.MinX || x > f.MaxX || z < f.MinZ || z > f.MaxZ) continue;
                double h = f.Height(x, z);
                if (h > bh)
                {
                    bh = h;
                    best = f;
                }
            }
            if (best != null) return new TownGround(bh, best.Type);

            if (Math.Abs(x) > EDGE || Math.Abs(z) > EDGE) return new TownGround(CURB, "grass");

            // on a road strip? The junction squares count as roads.
            double fx = x / P + N / 2.0, fz = z / P + N / 2.0;
            int ri = JsRound(fx), rj = JsRound(fz);
            double dx = Math.Abs(x - LX(ri)), dz = Math.Abs(z - LX(rj));
            bool inTown = fx > -0.1 && fx < N + 0.1 && fz > -0.1 && fz < N + 0.1;
            bool alongZ = dx < HR && ri >= 0 && ri <= N && RoadAlongZ(ri, z);
            bool alongX = dz < HR && rj >= 0 && rj <= N && RoadAlongX(rj, x);
            if (inTown && (alongZ || alongX)) return new TownGround(0, "road");

            // the river, all the way out under the verge to the hedge
            if (z > RiverZ0 && z < RiverZ1) return new TownGround(WaterY - 2, "water");

            // the park is grass, between its paths
            int bi = (int)Math.Floor(fx), bj = (int)Math.Floor(fz);
            if (bi >= 0 && bi < N && bj >= 0 && bj < N && cells[bi, bj].Type == "park") return new TownGround(CURB, "grass");

            return new TownGround(CURB, inTown ? "walk" : "grass");
        }

        // is there road along the z line of grid column ri at this z? A junction square counts as road.
        public bool RoadAlongZ(int ri, double z)
        {
            double fz = z / P + N / 2.0;
            if (fz < -0.1 || fz > N + 0.1) return false;
            int j0 = (int)Clamp(Math.Floor(fz), 0, N - 1);
            if (Math.Abs(z - LX(JsRound(fz))) < HR) return nodeByKey.ContainsKey(Key(ri, JsRound(fz)));
            return SegBetween(ri, j0, ri, j0 + 1) != null;
        }

        // is there road along the x line of grid row rj at this x? A junction square counts as road.
        public bool RoadAlongX(int rj, double x)
        {
            double fx = x / P + N / 2.0;
            if (fx < -0.1 || fx > N + 0.1) return false;
            int i0 = (int)Clamp(Math.Floor(fx), 0, N - 1);
            if (Math.Abs(x - LX(JsRound(fx))) < HR) return nodeByKey.ContainsKey(Key(JsRound(fx), rj));
            return SegBetween(i0, rj, i0 + 1, rj) != null;
        }

        // the junction at grid point (i, j), or null when no road reaches it
        public TownNode NodeAt(int i, int j)
        {
            TownNode n;
            return nodeByKey.TryGetValue(Key(i, j), out n) ? n : null;
        }

        // the road between two neighbouring junctions, or null when there is none
        public TownSegment SegBetween(int i0, int j0, int i1, int j1)
        {
            TownNode a;
            if (!nodeByKey.TryGetValue(Key(i0, j0), out a)) return null;
            int bk = Key(i1, j1);
            foreach (TownSegment s in a.Segs)
            {
                if (s.A.K == bk || s.B.K == bk) return s;
            }
            return null;
        }

        // the junction nearest to a point (the first one made, when two are the same distance away)
        public TownNode NearestNode(double x, double z)
        {
            TownNode best = null;
            double bd = 1e18;
            foreach (TownNode n in nodes)
            {
                double d = Math.Pow(n.X - x, 2) + Math.Pow(n.Z - z, 2);
                if (d < bd)
                {
                    bd = d;
                    best = n;
                }
            }
            return best;
        }

        // The traffic light for traffic moving along an axis through a junction at time t: "g", "a" (amber) or "r". A road
        // that is not a junction (fewer than three roads meet) is always green.
        // Shared by the driver simulation and the near/far traffic light shader.
        public const double HalfCycle=9, GreenEnd=6, AmberEnd=8;
        public static string Signal(TownNode n, string axis, double t)
        {
            if (n.Deg < 3) return "g";
            double ph = (t + n.Phase + (axis=="z"?HalfCycle:0)) % (2*HalfCycle);
            return ph < GreenEnd ? "g" : ph < AmberEnd ? "a" : "r";
        }

        // Math.round in JavaScript: halves round up, so 2.5 gives 3 and -2.5 gives -2. C#'s Math.Round rounds halves to even,
        // so it is not used.
        public static int JsRound(double v)
        {
            return (int)Math.Floor(v + 0.5);
        }

        static double Clamp(double v, double lo, double hi)
        {
            return v < lo ? lo : v > hi ? hi : v;
        }
    }
}
