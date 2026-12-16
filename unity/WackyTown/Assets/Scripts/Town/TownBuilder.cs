using System;
using System.Collections.Generic;
using WackyTown.Plush;
using WackyTown.Driving;
using WackyTown.Tracks;

namespace WackyTown.Town
{
    // A thing the town puts on the ground, as town.js's props: a lamp post, a bin, a news stand, a hydrant, a fence post, a
    // mailbox, a bench, a flower, a planter, a cone or a rail. Type is the prop's name in the game.
    public sealed class TownProp
    {
        public readonly string Type;
        public readonly double X, Z, Rot;

        public TownProp(string type, double x, double z, double rot)
        {
            Type = type;
            X = x;
            Z = z;
            Rot = rot;
        }
    }

    // A box or a circle that the placing puts in the solid world (addBox and addCircle in town.js). A box has its two corners;
    // a circle has its centre and radius. Top is the height the solid reaches, and Kind says what it is ('building', 'tree',
    // 'pole', 'fountain', 'tent', 'fair', 'steps', 'hedge' or 'rail').
    public sealed class TownSolid
    {
        public bool Circle;
        public double MinX, MinZ, MaxX, MaxZ;
        public double X, Z, R;
        public double Top;
        public string Kind;
    }

    // A footprint for the baked contact shadows (the ao list in town.js): a box from (X0, Z0) to (X1, Z1) of height H, or a
    // circle at (Cx, Cz) of radius R.
    public sealed class TownAo
    {
        public bool Box;
        public double X0, Z0, X1, Z1, H;
        public double Cx, Cz, R;
    }

    // A named place on the map and for the races: the park, the river, the fountain.
    public sealed class TownLandmark
    {
        public string Name;
        public double X, Z;
    }

    // A thing that moves or turns: the fountain's water, the ducks on the pond, the ferris wheel. R is NaN where it has no radius.
    public sealed class TownAnim
    {
        public string Type;
        public double X, Y, Z;
        public double R = double.NaN;
    }

    // Where the police car starts, as the police station's block sets it.
    public sealed class TownSpawn
    {
        public double X, Z, H;
    }

    // The town's placing, as town.js's build does it: the bridges' rails, every block (its sidewalks, its plots and the
    // buildings, trees and benches on them), the river's rails and landmark, the verge's trees and hedges, the traffic lights'
    // poles and the ramps' landmark. Each block draws its random numbers from its own seed, and the verge from another, so each
    // part can be checked on its own. Only what the game keeps as data is placed here: the solids, the shadows, the props, the
    // landmarks, the moving things and the police spawn. The shapes and the colours go to the geometry, which is not ported yet,
    // so the colours are only drawn for their random numbers.
    public sealed class TownBuilder
    {
        const double HR = TownLayout.HR, WALK = TownLayout.WALK, CURB = TownLayout.CURB;
        const double HALF = TownLayout.HALF, EDGE = TownLayout.EDGE;

        readonly TownLayout layout;
        readonly int seed;

        public readonly List<TownSolid> Solids = new List<TownSolid>();
        // The same solids in a hash by their boxes (town.js's solid: a util.js SpatialHash of 16 m cells), so the cars find what they bump.
        public readonly SpatialHash<TownSolid> Solid = new SpatialHash<TownSolid>(16);
        public readonly List<TownAo> Ao = new List<TownAo>();
        public readonly List<TownProp> Props = new List<TownProp>();
        public readonly List<TownLandmark> Landmarks = new List<TownLandmark>();
        public readonly List<TownAnim> Anim = new List<TownAnim>();
        public TownSpawn PoliceSpawn;

        // The chunks the geometry is sewn into (town.js's get), in the order they are first asked for.
        public readonly TownChunks Chunks = new TownChunks();

        // The countryside beyond the hedges (town.js's farGeo): patchwork quilt sheets and hills, one mesh of its own, drawn by
        // BuildCountryside. It touches no chunk.
        public readonly PlushBuilder Countryside = new PlushBuilder();

        // The fair's ferris wheels (buildAnimated), made from the moving things the town placed (Anim).
        public readonly List<TownWheel> Wheels = new List<TownWheel>();

        public TownBuilder(TownLayout layout, int seed = 7)
        {
            this.layout = layout;
            this.seed = seed;
        }

        // build(): the roads, every block, the river, the verge, the countryside, the traffic lights, the ramps and the ferris
        // wheels. The features (the bridges, the park's pond and jump hill, the ramps) come from the layout, in the order town.js
        // adds them.
        public void Build()
        {
            layout.AddGroundFeatures();
            BuildRoads();
            for (int bi = 0; bi < TownLayout.N; bi++)
            {
                for (int bj = 0; bj < TownLayout.N; bj++) BuildCell(layout.Cell(bi, bj));
            }
            BuildRiver();
            BuildOutskirts();
            BuildCountryside();
            BuildSignals();
            BuildRamps();
            BuildAnimated();
        }

        // One stage of build(), by name: roads, cells, river, outskirts, countryside, signals, ramps or wheels. Build() runs them
        // in that order. The geometry check runs them one at a time.
        public void RunStage(string stage)
        {
            switch (stage)
            {
                case "roads":
                    BuildRoads();
                    break;
                case "cells":
                    for (int bi = 0; bi < TownLayout.N; bi++)
                    {
                        for (int bj = 0; bj < TownLayout.N; bj++) BuildCell(layout.Cell(bi, bj));
                    }
                    break;
                case "river":
                    BuildRiver();
                    break;
                case "outskirts":
                    BuildOutskirts();
                    break;
                case "countryside":
                    BuildCountryside();
                    break;
                case "signals":
                    BuildSignals();
                    break;
                case "ramps":
                    BuildRamps();
                    break;
                case "wheels":
                    BuildAnimated();
                    break;
                default:
                    throw new ArgumentException("No town stage called " + stage + ".");
            }
        }

        // the random numbers of one block: new RNG(seed * 977 + bi * 31 + bj * 7) in buildCell
        public SeededRandom CellRandom(TownCell c)
        {
            return new SeededRandom((uint)(seed * 977 + c.Bi * 31 + c.Bj * 7));
        }

        // ---------------------------------------------------------------- roads

        // buildRoads: each junction is a flat pad (with a manhole in the busier ones), each road is a flat strip between two
        // junctions, and each bridge is built by BuildBridge. The junctions come first, as in town.js.
        void BuildRoads()
        {
            foreach (TownNode n in layout.Nodes)
            {
                DualBuilder pad = Chunks.Get(n.X, n.Z).Ground;
                pad.Flat(new FlatOpts
                {
                    X0 = n.X - HR, Z0 = n.Z - HR, X1 = n.X + HR, Z1 = n.Z + HR, Y = 0, Seg = 12,
                    Style = PlushStyle.Make("#5e5b66", FabKind.Cord, PatKind.None, null, SeamKind.None, 1.4),
                });
                // a big felt button "manhole" in busy junctions
                if (n.Deg == 4 && (n.I + n.J) % 3 == 0)
                {
                    pad.Cyl(new CylOpts
                    {
                        R = 1.1, H = 0.06, RR = 0.03, N = 14,
                        Style = PlushStyle.Make("#6e7184", FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                        Cap = PlushStyle.Make("#6e7184", FabKind.Vinyl, PatKind.Dots, new double[] { 0.7, 0.12, 0, 0 }, SeamKind.None),
                        M = PlushMath.TRS(n.X, 0.0, n.Z),
                    });
                }
            }
            foreach (TownSegment s in layout.Segments)
            {
                TownNode a = s.A, b2 = s.B;
                double cwA = a.Deg >= 3 ? 1 : 0, cwB = b2.Deg >= 3 ? 1 : 0;
                double[] pp = { cwA, cwB, 1, a.Deg >= 3 || b2.Deg >= 3 ? 1 : 0 };
                if (s.Bridge)
                {
                    BuildBridge(s);
                    continue;
                }
                DualBuilder road = Chunks.Get((a.X + b2.X) / 2, (a.Z + b2.Z) / 2).Ground;
                if (s.Axis == "x")
                {
                    road.Flat(new FlatOpts { X0 = a.X + HR, Z0 = a.Z - HR, X1 = b2.X - HR, Z1 = a.Z + HR, Y = 0, Seg = 16, AlongZ = false, FlipAcross = true, Style = AsphaltStyle(pp) });
                }
                else
                {
                    road.Flat(new FlatOpts { X0 = a.X - HR, Z0 = a.Z + HR, X1 = a.X + HR, Z1 = b2.Z - HR, Y = 0, Seg = 16, AlongZ = true, FlipAcross = true, Style = AsphaltStyle(pp) });
                }
            }
        }

        // town.js's asphalt(pp): the road's cord, with the parameters of its markings
        static PlushStyle AsphaltStyle(double[] pp)
        {
            return PlushStyle.Make("#5e5b66", FabKind.Cord, PatKind.Road, pp, SeamKind.None, 1.4);
        }

        // buildBridge: the deck's road is a strip of 12 quads along the bridge, its markings running with it. Then the deck, a rail
        // along each side and two piers in the water. The rails are also colliders, placed here as town.js places them.
        void BuildBridge(TownSegment s)
        {
            const int segN = 12;
            double x = s.A.X, z0 = s.A.Z + HR, z1 = s.B.Z - HR, L = z1 - z0, H = 2.6;
            TownChunk chunk = Chunks.Get(x, (z0 + z1) / 2);
            DualBuilder B = chunk.Ground;
            DualBuilder S = chunk.Solid;
            PlushStyle road = PlushStyle.Make("#5e5b66", FabKind.Cord, PatKind.Road, new double[] { 0, 0, 2, 0 }, SeamKind.None, 1.4);
            PlushStyle deck = PlushStyle.Make("#c98b5e", FabKind.Cord, PatKind.None, null, SeamKind.Stitched);
            PlushStyle rail = PlushStyle.Make("#f2c14e", FabKind.Felt, PatKind.None, null, SeamKind.Stitched);
            for (int k = 0; k < segN; k++)
            {
                double za = z0 + (L * k) / segN, zb = z0 + (L * (k + 1)) / segN;
                double ha = BridgeHeight(z0, L, H, za), hb = BridgeHeight(z0, L, H, zb);
                B.Quad(new QuadOpts
                {
                    Pts = new double[][]
                    {
                        new double[] { x + HR, ha + 0.02, za }, new double[] { x - HR, ha + 0.02, za },
                        new double[] { x - HR, hb + 0.02, zb }, new double[] { x + HR, hb + 0.02, zb },
                    },
                    St = new double[][]
                    {
                        new double[] { za - z0, 0 }, new double[] { za - z0, TownLayout.ROAD },
                        new double[] { zb - z0, TownLayout.ROAD }, new double[] { zb - z0, 0 },
                    },
                    Panel = new double[] { L, TownLayout.ROAD }, Style = road, N = new double[] { 0, 1, 0 },
                });
                double zm = (za + zb) / 2, hm = (ha + hb) / 2, pitch = JsMath.Atan2(hb - ha, zb - za);
                S.Box(new BoxOpts
                {
                    W = TownLayout.ROAD + 1.4, H = 0.9, D = (zb - za) + 0.25, R = 0.3, Puff = 0, Seg = 4, Style = deck,
                    M = PlushMath.TRS(x, hm - 0.57, zm, 0, -pitch), Bottom = true,
                });
                foreach (int sx in new[] { -1, 1 })
                {
                    S.Box(new BoxOpts
                    {
                        W = 0.55, H = 1.0, D = (zb - za) + 0.1, R = 0.22, Puff = 0.08, Seg = 3, Style = rail,
                        M = PlushMath.TRS(x + sx * (HR + 0.4), hm + 0.5, zm, 0, -pitch),
                    });
                }
            }
            foreach (double zz in new[] { z0 + L * 0.3, z0 + L * 0.7 })
            {
                S.Cyl(new CylOpts
                {
                    R = 1.6, H = 5, RR = 0.5, N = 14,
                    Style = PlushStyle.Make("#9aa4c6", FabKind.Knit, PatKind.None, null, SeamKind.Crease),
                    M = PlushMath.TRS(x, TownLayout.WaterY + 1.2, zz),
                });
            }
            foreach (int sx in new[] { -1, 1 })
            {
                AddBox(x + sx * (HR + 0.4) - 0.35, z0, x + sx * (HR + 0.4) + 0.35, z1, 4, "rail");
            }
        }

        // buildBridge's deck height at z: a hump of 2.6 m, sin(pi * t) for t in 0..1 along the bridge
        static double BridgeHeight(double z0, double L, double H, double z)
        {
            double t = (z - z0) / L;
            t = t < 0 ? 0 : (t > 1 ? 1 : t);
            return H * JsMath.Sin(Math.PI * t);
        }

        // ---------------------------------------------------------------- blocks

        // buildCell: the river row is built with the river, and a park's first block builds the whole park. Every other block
        // has its sidewalks, then what its type stands on.
        void BuildCell(TownCell c)
        {
            if (c.Type == "river") return;
            double x0 = TownLayout.LX(c.Bi), z0 = TownLayout.LX(c.Bj), x1 = TownLayout.LX(c.Bi + 1), z1 = TownLayout.LX(c.Bj + 1);
            double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            TownChunk C = Chunks.Get(cx, cz);
            SeededRandom rng = CellRandom(c);
            if (c.Type == "park")
            {
                BuildParkPiece(c, rng);
                return;
            }
            double sx0 = x0 + HR, sz0 = z0 + HR, sx1 = x1 - HR, sz1 = z1 - HR;     // the slab, to the sidewalks' outer edge
            double lx0 = sx0 + WALK, lz0 = sz0 + WALK, lx1 = sx1 - WALK, lz1 = sz1 - WALK; // the lot inside the sidewalks
            string walkColour = c.Type == "sub" ? "#e3d9c8" : c.Type == "down" ? "#d2cbc4" : "#ddd3c6";
            C.Ground.Box(new BoxOpts
            {
                W = sx1 - sx0, H = 0.5, D = sz1 - sz0, R = 0.24, Puff = 0.05, Seg = 12,
                Style = PlushStyle.Make(walkColour, FabKind.Felt, PatKind.None, null, SeamKind.Stitched, 1.3),
                M = PlushMath.TRS(cx, TownLayout.CURB - 0.25, cz),
            });
            SidewalkProps(c, sx0, sz0, sx1, sz1, rng);
            var lot = new Plot(lx0, lz0, lx1, lz1);
            var plots = new[]
            {
                new Plot(lx0, lz0, cx, cz), new Plot(cx, lz0, lx1, cz), new Plot(lx0, cz, cx, lz1), new Plot(cx, cz, lx1, lz1),
            };
            switch (c.Type)
            {
                case "plaza":
                    BuildPlaza(C, cx, cz, lx0, lz0, lx1, lz1, rng);
                    break;
                case "hall":
                    BuildHall(C, cx, cz, rng);
                    break;
                case "fair":
                    BuildFair(C, cx, cz, lx0, lz0, lx1, lz1, rng);
                    break;
                case "watertower":
                    BuildWaterTower(C, cx - 6, cz - 6);
                    for (int k = 1; k <= 3; k++) BuildHousePlot(C, plots[k], FrontOf(rng, lot, plots[k]), rng);
                    break;
                case "police":
                case "fire":
                case "school":
                {
                    BuildCivic(C, cx, cz, lx1 - lx0 - 4, lz1 - lz0 - 10, c.Type, rng);
                    if (c.Type == "police") PoliceSpawn = new TownSpawn { X = cx, Z = z1, H = 0 };
                    break;
                }
                case "down":
                    if (rng.Chance(0.3))
                    {
                        double big = rng.Range(26, 32);
                        BuildTower(C, cx, cz, big, big, FrontOf(rng, lot, lot), rng, rng.Int(7, 11));
                    }
                    else
                    {
                        foreach (Plot p in plots)
                        {
                            BuildTower(C, p.CenterX, p.CenterZ, rng.Range(14, 18), rng.Range(14, 18), FrontOf(rng, lot, p), rng, rng.Int(4, 9));
                        }
                    }
                    break;
                case "mid":
                    foreach (Plot p in plots)
                    {
                        if (rng.Chance(0.12))
                        {
                            BuildMiniPark(C, p, rng);
                            continue;
                        }
                        BuildShop(C, p.CenterX, p.CenterZ, rng.Range(13, 17.5), rng.Range(12, 17), FrontOf(rng, lot, p), rng, rng.Int(2, 4));
                    }
                    break;
                default:
                    foreach (Plot p in plots) BuildHousePlot(C, p, FrontOf(rng, lot, p), rng);
                    break;
            }
        }

        // sidewalkProps: a lamp post every 17 m or so along each kerb, a bin or a news stand between them (not in the suburbs),
        // and now and then a hydrant. It is the first thing a block's build draws on, after the slab.
        public void SidewalkProps(TownCell c, double sx0, double sz0, double sx1, double sz1, SeededRandom rng)
        {
            const double inset = 1.0;
            var edges = new (double ax, double az, double bx, double bz, double rot)[]
            {
                (sx0 + 6, sz0 + inset, sx1 - 6, sz0 + inset, 0),
                (sx0 + 6, sz1 - inset, sx1 - 6, sz1 - inset, Math.PI),
                (sx0 + inset, sz0 + 6, sx0 + inset, sz1 - 6, Math.PI / 2),
                (sx1 - inset, sz0 + 6, sx1 - inset, sz1 - 6, -Math.PI / 2),
            };
            foreach (var e in edges)
            {
                double len = Math.Sqrt((e.bx - e.ax) * (e.bx - e.ax) + (e.bz - e.az) * (e.bz - e.az));
                int n = Math.Max(1, (int)Math.Floor(len / 17 + 0.5)); // Math.round: halves go up
                for (int k = 0; k <= n; k++)
                {
                    double t = (double)k / n;
                    double x = e.ax + (e.bx - e.ax) * t, z = e.az + (e.bz - e.az) * t;
                    if (k % 2 == 0) Props.Add(new TownProp("lamp", x, z, e.rot));
                    else if (c.Type != "sub" && rng.Chance(0.35)) Props.Add(new TownProp(rng.Chance(0.5) ? "bin" : "news", x, z, e.rot));
                }
                if (rng.Chance(0.5))
                {
                    double t = rng.Range(0.2, 0.8);
                    double x = e.ax + (e.bx - e.ax) * t + (rng.Chance(0.5) ? 0.8 : -0.8);
                    Props.Add(new TownProp("hydrant", x, e.az + (e.bz - e.az) * t, e.rot));
                }
            }
        }

        // frontOf: the way a plot faces, towards the nearest street, the longer frontage first. The four sides are sorted by
        // their gap (a stable sort, as Array.sort gives in the game), then one number picks the nearest or the next.
        double FrontOf(SeededRandom rng, Plot lot, Plot p)
        {
            double[] gap = { p.Z0 - lot.Z0, lot.Z1 - p.Z1, p.X0 - lot.X0, lot.X1 - p.X1 };
            double[] rot = { Math.PI, 0, -Math.PI / 2, Math.PI / 2 };
            for (int i = 1; i < 4; i++)
            {
                for (int j = i; j > 0 && gap[j - 1] > gap[j]; j--)
                {
                    (gap[j - 1], gap[j]) = (gap[j], gap[j - 1]);
                    (rot[j - 1], rot[j]) = (rot[j], rot[j - 1]);
                }
            }
            return rng.Chance(0.75) ? rot[0] : rot[1];
        }

        // ---------------------------------------------------------------- houses, shops and towers

        // buildHousePlot: a lawn, a house set back from the street with a roof and a chimney, a fence along the street, a mailbox and
        // two trees in the yard
        void BuildHousePlot(TownChunk C, Plot p, double rot, SeededRandom rng)
        {
            DualBuilder S = C.Solid;
            double cx = p.CenterX, cz = p.CenterZ;
            // the lawn: its green is drawn, then the lawn is a box on the ground
            string lawn = rng.Pick(new[] { "#7cc46e", "#86c96a", "#6fbf73" });
            C.Ground.Box(new BoxOpts
            {
                W = p.X1 - p.X0 - 0.6, H = 0.16, D = p.Z1 - p.Z0 - 0.6, R = 0.08, Puff = 0.06, Seg = 8,
                Style = PlushStyle.Make(lawn, FabKind.Terry, PatKind.None, null, SeamKind.Stitched, 1.2),
                M = PlushMath.TRS(cx, TownLayout.CURB - 0.05, cz),
            });
            double w = rng.Range(8.5, 11), d = rng.Range(7.5, 9.5);
            double fx = JsMath.Sin(rot), fz = JsMath.Cos(rot);
            double hx = cx - fx * 1.5, hz = cz - fz * 1.5;                 // set back from the street
            int floors = rng.Chance(0.4) ? 2 : 1;
            double fh = 3.0, H = floors * fh;
            string wallC = rng.Pick(Walls());                              // the walls' colour
            string roofC = rng.Pick(Roofs());                              // the roof's colour
            PlushStyle walls = WallStyle(rng, wallC, 2.7, fh, 0.42, 0.48);
            S.Box(new BoxOpts
            {
                W = w, H = H, D = d, R = 0.35, Puff = 0.2, Seg = 6, Style = walls,
                Faces = new Dictionary<string, PlushStyle> { { "py", PlushStyle.SkipFace() } },
                M = PlushMath.TRS(hx, TownLayout.CURB + H / 2, hz, rot),
            });
            bool along = w >= d;
            double roofH = rng.Range(2.4, 3.4);
            bool feltRoof = rng.Chance(0.5);
            S.Roof(new RoofOpts
            {
                W = along ? w : d, D = along ? d : w, H = roofH, T = 0.45, Over = 0.55,
                Style = PlushStyle.Make(roofC, feltRoof ? FabKind.Felt : FabKind.Knit, PatKind.Shingles, new double[] { 0.9, 0.55, 0.22, 0 }, SeamKind.Crease),
                Gable = PlushStyle.Make(wallC, FabKind.Felt, PatKind.None, null, SeamKind.None),
                Ridge = PlushStyle.Make(roofC, FabKind.Knit, PatKind.None, null, SeamKind.None),
                M = PlushMath.TRS(hx, TownLayout.CURB + H, hz, rot + (along ? 0 : Math.PI / 2)),
            });
            // the door and its knob, on the street side (local +z)
            double[] door = PlushMath.Mul(PlushMath.TRS(hx, TownLayout.CURB, hz, rot), PlushMath.TRS(0, 1.1, d / 2 + 0.05));
            string doorC = rng.Pick(new[] { "#8e44ad", "#2a9d8f", "#c0392b", "#3d5a80", "#6d4c41" });
            S.Box(new BoxOpts
            {
                W = 1.3, H = 2.2, D = 0.3, R = 0.05, Puff = 0, Seg = 4,
                Style = PlushStyle.Make(doorC, FabKind.Cord, PatKind.None, null, SeamKind.Stitched),
                M = door,
            });
            S.Sphere(new SphereOpts
            {
                R = 0.1, W = 4, H = 3, Style = PlushStyle.Make("#f2c14e", FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                M = PlushMath.Mul(door, PlushMath.TRS(0.4, 0, 0.18)),
            });
            // a chimney, or not
            if (rng.Chance(0.6))
            {
                S.Box(new BoxOpts
                {
                    W = 0.9, H = 2.4, D = 0.9, R = 0.05, Puff = 0, Seg = 4,
                    Style = PlushStyle.Make("#c96a4a", FabKind.Felt, PatKind.Bricks, new double[] { 0.5, 0.25, 0.2, 0 }, SeamKind.None),
                    M = PlushMath.Mul(PlushMath.TRS(hx, TownLayout.CURB + H, hz, rot), PlushMath.TRS(w * 0.25, 1.9, -d * 0.15)),
                });
            }
            Footprint(hx, hz, w, d, rot, H + 3);
            // the yard: the fence's posts along the street, the mailbox, and up to two trees
            double ox = cx + fx * (Math.Abs(fx) > 0.5 ? (p.X1 - p.X0) / 2 - 0.8 : 0);
            double oz = cz + fz * (Math.Abs(fz) > 0.5 ? (p.Z1 - p.Z0) / 2 - 0.8 : 0);
            double rx = JsMath.Cos(rot), rz = -JsMath.Sin(rot);
            double span = Math.Abs(fx) > 0.5 ? p.Z1 - p.Z0 : p.X1 - p.X0;
            for (double s = -span / 2 + 1.2; s < span / 2 - 1; s += 2.0)
            {
                if (Math.Abs(s) < 1.6) continue;
                Props.Add(new TownProp("fence", ox + rx * s, oz + rz * s, rot));
            }
            Props.Add(new TownProp("mailbox", ox + rx * 2.4 - fx * 0.2, oz + rz * 2.4 - fz * 0.2, rot));
            for (int k = 0; k < 2; k++)
            {
                int side = k == 0 ? -1 : 1;
                if (rng.Chance(0.75))
                {
                    double tx = ox + rx * side * rng.Range(4.5, 7) - fx * rng.Range(2.2, 3.4);
                    double tz = oz + rz * side * rng.Range(4.5, 7) - fz * rng.Range(2.2, 3.4);
                    Tree(S, tx, tz, rng, null);
                }
            }
        }

        // buildShop: a ground floor with a shop window, floors above it, a parapet, an awning and a sign, and sometimes an air
        // conditioner on the roof
        void BuildShop(TownChunk C, double x, double z, double w, double d, double rot, SeededRandom rng, int floors)
        {
            DualBuilder S = C.Solid;
            double gh = 3.8, uh = (floors - 1) * 3.3, H = gh + uh;
            string wallC = rng.Pick(Walls());                                 // the walls' colour
            string groundC = rng.Pick(new[] { "#fff3dc", "#3d5a80", "#2a2d43", "#ffffff" }); // the ground floor's colour
            S.Box(new BoxOpts
            {
                W = w + 0.3, H = gh, D = d + 0.3, R = 0.35, Puff = 0.15, Seg = 4,
                Style = PlushStyle.Make(groundC, FabKind.Weave, PatKind.Windows, new double[] { 4.4, gh, 0.74, 0.6 }, SeamKind.Stitched),
                Faces = new Dictionary<string, PlushStyle> { { "py", PlushStyle.SkipFace() } },
                M = PlushMath.TRS(x, TownLayout.CURB + gh / 2, z, rot),
            });
            PlushStyle walls = WallStyle(rng, wallC, 3.0, 3.3, 0.5, 0.55);
            S.Box(new BoxOpts
            {
                W = w, H = uh, D = d, R = 0.45, Puff = 0.22, Seg = 4, Style = walls,
                Faces = new Dictionary<string, PlushStyle> { { "py", PlushStyle.Make(wallC, FabKind.Felt, PatKind.None, null, SeamKind.Stitched) } },
                M = PlushMath.TRS(x, TownLayout.CURB + gh + uh / 2, z, rot),
            });
            // the parapet rim
            string trim = rng.Pick(Trims());
            S.Box(new BoxOpts
            {
                W = w + 0.5, H = 0.55, D = d + 0.5, R = 0.22, Puff = 0.1, Seg = 4,
                Style = PlushStyle.Make(trim, FabKind.Knit, PatKind.None, null, SeamKind.Stitched),
                Faces = new Dictionary<string, PlushStyle> { { "py", PlushStyle.Make("#a7a9b8", FabKind.Felt, PatKind.None, null, SeamKind.None) } },
                M = PlushMath.TRS(x, TownLayout.CURB + H + 0.2, z, rot),
            });
            int signIdx = rng.Int(0, 31);
            AwningAndSign(S, x, z, rot, w, d, gh, rng, signIdx);
            if (rng.Chance(0.6))
            {
                double[] grey = PlushMath.LinearFromHex("#9a9eb0");
                double ux = rng.Range(-w / 4, w / 4), uz = rng.Range(-d / 4, 0);
                S.Box(new BoxOpts
                {
                    W = 2.2, H = 1.4, D = 1.6, R = 0.25, Puff = 0.1, Seg = 2,
                    Style = PlushStyle.Make("#b8bccb", FabKind.Vinyl, PatKind.Stripes, new double[] { 0.25, grey[0], grey[1], grey[2] }, SeamKind.Crease),
                    M = PlushMath.Mul(PlushMath.TRS(x, TownLayout.CURB + H + 0.4, z, rot), PlushMath.TRS(ux, 0.7, uz)),
                });
            }
            Footprint(x, z, w + 0.3, d + 0.3, rot, H + 1);
        }

        // buildTower: a base, one or two sections of floors (each with a trim band), an awning and a sign, and a crown
        void BuildTower(TownChunk C, double x, double z, double w, double d, double rot, SeededRandom rng, int floors)
        {
            DualBuilder S = C.Solid;
            double gh = 4.2, fh = 3.4;
            string wallC = rng.Pick(Walls());                                 // the first section's colour
            string wall2 = rng.Pick(Walls());                                 // the second section's colour
            string baseC = rng.Pick(new[] { "#fff3dc", "#3d5a80", "#2a2d43", "#ffffff" }); // the base's colour
            S.Box(new BoxOpts
            {
                W = w + 0.4, H = gh, D = d + 0.4, R = 0.4, Puff = 0.15, Seg = 5,
                Style = PlushStyle.Make(baseC, FabKind.Weave, PatKind.Windows, new double[] { 4.6, gh, 0.76, 0.62 }, SeamKind.Stitched),
                Faces = new Dictionary<string, PlushStyle> { { "py", PlushStyle.SkipFace() } },
                M = PlushMath.TRS(x, TownLayout.CURB + gh / 2, z, rot),
            });
            double y = TownLayout.CURB + gh;
            int sections = floors > 6 ? 2 : 1;
            double cw = w, cd = d;
            int fl = floors - 1;
            for (int s = 0; s < sections; s++)
            {
                int n = s == sections - 1 ? fl : (int)Math.Ceiling(fl * 0.6);
                fl -= n;
                double h = n * fh;
                string sectionC = s == 0 ? wallC : wall2;
                bool quilt = rng.Chance(0.2);
                PlushStyle st;
                if (quilt)
                {
                    st = PlushStyle.Make(sectionC, FabKind.Fleece, PatKind.Quilt, new double[] { 2.2, 0, 0, 0 }, SeamKind.Stitched);
                }
                else
                {
                    int fab = FabByName(rng.Pick(WallFabs()));
                    double windowW = rng.Range(0.45, 0.62), windowH = rng.Range(0.5, 0.62);
                    st = PlushStyle.Make(sectionC, fab, PatKind.Windows, new double[] { 3.0, fh, windowW, windowH }, SeamKind.Stitched);
                }
                S.Box(new BoxOpts
                {
                    W = cw, H = h, D = cd, R = 0.55, Puff = 0.3, Seg = 5, Style = st,
                    Faces = new Dictionary<string, PlushStyle> { { "py", PlushStyle.Make("#a7a9b8", FabKind.Felt, PatKind.None, null, SeamKind.Stitched) } },
                    M = PlushMath.TRS(x, y + h / 2, z, rot),
                });
                y += h;
                S.Box(new BoxOpts
                {
                    W = cw + 0.6, H = 0.6, D = cd + 0.6, R = 0.25, Puff = 0.12, Seg = 5,
                    Style = PlushStyle.Make(rng.Pick(Trims()), FabKind.Knit, PatKind.None, null, SeamKind.Stitched),
                    M = PlushMath.TRS(x, y + 0.1, z, rot),
                });
                cw -= rng.Range(2, 4);
                cd -= rng.Range(2, 4);
            }
            int signIdx = rng.Int(0, 31);
            AwningAndSign(S, x, z, rot, w, d, gh, rng, signIdx);
            // the crown: a water tank or an antenna with a pompom
            double[] top = PlushMath.TRS(x, y + 0.4, z, rot);
            if (rng.Chance(0.5))
            {
                foreach (var (a, b) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                {
                    S.Cyl(new CylOpts
                    {
                        R = 0.12, H = 2, RR = 0.04, N = 6,
                        Style = PlushStyle.Make("#6d4c41", FabKind.Cord, PatKind.None, null, SeamKind.None),
                        M = PlushMath.Mul(top, PlushMath.TRS(a * 1.1, 1, b * 1.1)),
                    });
                }
                S.Cyl(new CylOpts
                {
                    R = 1.7, H = 2.4, RR = 0.4, N = 14,
                    Style = PlushStyle.Make("#c98b5e", FabKind.Cord, PatKind.None, null, SeamKind.Crease),
                    M = PlushMath.Mul(top, PlushMath.TRS(0, 3.1, 0)),
                });
                S.Sphere(new SphereOpts
                {
                    R = 1.8, Sy = 0.55, W = 12, H = 6, TopOnly = true,
                    Style = PlushStyle.Make("#8e5a3c", FabKind.Knit, PatKind.None, null, SeamKind.None),
                    M = PlushMath.Mul(top, PlushMath.TRS(0, 4.25, 0)),
                });
            }
            else
            {
                S.Cyl(new CylOpts
                {
                    R = 0.14, H = 6, RR = 0.05, N = 6,
                    Style = PlushStyle.Make("#d0d3de", FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                    M = PlushMath.Mul(top, PlushMath.TRS(0, 3, 0)),
                });
                S.Sphere(new SphereOpts
                {
                    R = 0.55, W = 10, H = 7, Style = PlushStyle.Make("#e84a5f", FabKind.Terry, PatKind.None, null, SeamKind.None),
                    M = PlushMath.Mul(top, PlushMath.TRS(0, 6.2, 0)),
                });
            }
            Footprint(x, z, w + 0.4, d + 0.4, rot, y + 2);
        }

        // buildCivic: the police, fire and school buildings, with a sign and two trees at the front. The sign, the flags and the
        // lamp are geometry.
        void BuildCivic(TownChunk C, double x, double z, double w, double d, string kind, SeededRandom rng)
        {
            DualBuilder S = C.Solid;
            const double H = 9;
            string name = kind == "police" ? "POLICE" : kind == "fire" ? "FIRE STATION" : "SCHOOL";
            string colour = kind == "police" ? "#3d5a80" : kind == "fire" ? "#d64545" : "#f2c14e";
            S.Box(new BoxOpts
            {
                W = w, H = H, D = d, R = 0.5, Puff = 0.25, Seg = 5,
                Style = PlushStyle.Make(colour, FabKind.Felt, PatKind.Windows, new double[] { 3.6, 4.2, 0.55, 0.5 }, SeamKind.Stitched),
                Faces = new Dictionary<string, PlushStyle> { { "py", PlushStyle.Make("#a7a9b8", FabKind.Felt, PatKind.None, null, SeamKind.Stitched) } },
                M = PlushMath.TRS(x, TownLayout.CURB + H / 2, z, 0),
            });
            S.Box(new BoxOpts
            {
                W = w + 0.6, H = 0.7, D = d + 0.6, R = 0.3, Puff = 0.12, Seg = 5,
                Style = PlushStyle.Make("#fff3dc", FabKind.Knit, PatKind.None, null, SeamKind.Stitched),
                M = PlushMath.TRS(x, TownLayout.CURB + H + 0.15, z, 0),
            });
            int idx = Array.IndexOf(ShopNames(), name);
            double sw = Math.Min(w - 4, 14);
            S.Box(new BoxOpts
            {
                W = sw, H = 2.0, D = 0.4, R = 0.2, Puff = 0.08, Seg = 2,
                Style = PlushStyle.Make("#2a2d43", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                Faces = new Dictionary<string, PlushStyle> { { "pz", PlushStyle.Make("#2a2d43", FabKind.Felt, PatKind.Sign, new double[] { idx, 0, 0, 0 }, SeamKind.None) } },
                M = PlushMath.TRS(x, TownLayout.CURB + H - 1.4, z + d / 2 + 0.2, 0),
            });
            if (name == "FIRE STATION")
            {
                double[] chrome = PlushMath.LinearFromHex("#cfd3dc");
                foreach (int ox in new[] { -5, 0, 5 })
                {
                    S.Box(new BoxOpts
                    {
                        W = 4, H = 4.2, D = 0.3, R = 0.15, Puff = 0.05, Seg = 2,
                        Style = PlushStyle.Make("#f0f0f0", FabKind.Weave, PatKind.Stripes, new double[] { 0.35, chrome[0], chrome[1], chrome[2] }, SeamKind.Stitched),
                        M = PlushMath.TRS(x + ox, TownLayout.CURB + 2.1, z + d / 2 + 0.1, 0, 0, Math.PI / 2),
                    });
                }
            }
            if (name == "SCHOOL")
            {
                S.Box(new BoxOpts
                {
                    W = 3, H = 4, D = 3, R = 0.3, Puff = 0.12, Seg = 2,
                    Style = PlushStyle.Make("#e84a5f", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                    M = PlushMath.TRS(x, TownLayout.CURB + H + 2.4, z, 0),
                });
                S.Roof(new RoofOpts
                {
                    W = 3.6, D = 3.6, H = 2, T = 0.35, Over = 0.3,
                    Style = PlushStyle.Make("#3d5a80", FabKind.Felt, PatKind.Shingles, new double[] { 0.6, 0.4, 0.2, 0 }, SeamKind.Crease),
                    Gable = PlushStyle.Make("#e84a5f", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                    NoRidge = true,
                    M = PlushMath.TRS(x, TownLayout.CURB + H + 4.4, z, 0),
                });
            }
            if (name == "POLICE")
            {
                // a lighthouse-style blue lamp on the roof
                S.Cyl(new CylOpts
                {
                    R = 0.9, H = 1.6, RR = 0.3, N = 12,
                    Style = PlushStyle.Make("#4a7fe0", FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                    M = PlushMath.TRS(x, TownLayout.CURB + H + 1.3, z, 0),
                });
            }
            Footprint(x, z, w, d, 0, H + 1);
            foreach (int sx in new[] { -1, 1 }) Tree(S, x + sx * (w / 2 - 1), z + d / 2 + 3.2, rng, "pom");
        }

        // buildMiniPark: a little lawn with three trees and a bench
        void BuildMiniPark(TownChunk C, Plot p, SeededRandom rng)
        {
            double cx = p.CenterX, cz = p.CenterZ;
            C.Ground.Box(new BoxOpts
            {
                W = p.X1 - p.X0 - 1, H = 0.18, D = p.Z1 - p.Z0 - 1, R = 0.08, Puff = 0.08, Seg = 8,
                Style = PlushStyle.Make("#79c26c", FabKind.Terry, PatKind.None, null, SeamKind.Stitched, 1.2),
                M = PlushMath.TRS(cx, TownLayout.CURB + 0.03, cz),
            });
            for (int k = 0; k < 3; k++)
            {
                double tx = cx + rng.Range(-5, 5);
                double tz = cz + rng.Range(-5, 5);
                Tree(C.Solid, tx, tz, rng, null);
            }
            Props.Add(new TownProp("bench", cx, cz + 3, 0));
        }

        // buildPlaza: the Big Button fountain, with four trees and benches at its corners and planters round it
        void BuildPlaza(TownChunk C, double cx, double cz, double lx0, double lz0, double lx1, double lz1, SeededRandom rng)
        {
            C.Ground.Box(new BoxOpts
            {
                W = lx1 - lx0 + 0.2, H = 0.12, D = lz1 - lz0 + 0.2, R = 0.05, Puff = 0.03, Seg = 10,
                Style = PlushStyle.Make("#e9b8a0", FabKind.Felt, PatKind.Cobble, new double[] { 1.3, 0, 0, 0 }, SeamKind.Stitched),
                M = PlushMath.TRS(cx, TownLayout.CURB + 0.01, cz),
            });
            DualBuilder S = C.Solid;
            // the Big Button fountain: its basin, its bowl, four rims, and two bars across the bowl
            S.Cyl(new CylOpts
            {
                R = 7.5, H = 1.0, RR = 0.45, N = 28,
                Style = PlushStyle.Make("#8fd6e8", FabKind.Fleece, PatKind.None, null, SeamKind.Stitched),
                Cap = PlushStyle.Make("#7cc8e0", FabKind.Vinyl, PatKind.Water, null, SeamKind.None),
                M = PlushMath.TRS(cx, TownLayout.CURB + 0.5, cz),
            });
            S.Cyl(new CylOpts
            {
                R = 4.2, H = 1.0, RR = 0.4, N = 24,
                Style = PlushStyle.Make("#e84a5f", FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                Cap = PlushStyle.Make("#e84a5f", FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                M = PlushMath.TRS(cx, TownLayout.CURB + 1.5, cz),
            });
            foreach (var (a, b) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            {
                S.Cyl(new CylOpts
                {
                    R = 0.55, H = 0.1, RR = 0.03, N = 10,
                    Style = PlushStyle.Make("#7a1f2d", FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                    M = PlushMath.TRS(cx + a * 1.3, TownLayout.CURB + 2.02, cz + b * 1.3),
                });
            }
            foreach (int s in new[] { 1, -1 })
            {
                S.Box(new BoxOpts
                {
                    W = 3.7, H = 0.22, D = 0.3, R = 0.1, Puff = 0, Seg = 2,
                    Style = PlushStyle.Make("#fff3dc", FabKind.Knit, PatKind.None, null, SeamKind.None),
                    M = PlushMath.TRS(cx, TownLayout.CURB + 2.12, cz, s * Math.PI / 4),
                });
            }
            AddCircle(cx, cz, 7.6, 2.2, "fountain");
            Ao.Add(new TownAo { Box = false, Cx = cx, Cz = cz, R = 8 });
            Anim.Add(new TownAnim { Type = "fountain", X = cx, Z = cz, Y = TownLayout.CURB + 2.2 });
            Landmarks.Add(new TownLandmark { Name = "Big Button Fountain", X = cx, Z = cz });
            foreach (var (a, b) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            {
                Tree(S, cx + a * 15, cz + b * 15, rng, "pom");
                Props.Add(new TownProp("bench", cx + a * 11, cz + b * 11, JsMath.Atan2(-a, -b)));
            }
            for (int k = 0; k < 8; k++)
            {
                double ang = (k / 8.0) * Math.PI * 2 + 0.4;
                Props.Add(new TownProp("planter", cx + JsMath.Cos(ang) * 10, cz + JsMath.Sin(ang) * 10, 0));
            }
        }

        // buildHall: Fluffington Hall, a big civic building with a clock tower. Its steps are a solid, and two trees stand at its sides.
        void BuildHall(TownChunk C, double cx, double cz, SeededRandom rng)
        {
            DualBuilder S = C.Solid;
            const double w = 30, d = 18, H = 11, th = 13;
            double z = cz - 4;
            S.Box(new BoxOpts
            {
                W = w, H = H, D = d, R = 0.6, Puff = 0.3, Seg = 5,
                Style = PlushStyle.Make("#fff1d6", FabKind.Felt, PatKind.Windows, new double[] { 3.4, 5.2, 0.42, 0.55 }, SeamKind.Stitched),
                Faces = new Dictionary<string, PlushStyle> { { "py", PlushStyle.Make("#c9b9a6", FabKind.Felt, PatKind.None, null, SeamKind.Stitched) } },
                M = PlushMath.TRS(cx, TownLayout.CURB + H / 2, z),
            });
            // columns and steps
            for (int k = 0; k < 6; k++)
            {
                S.Cyl(new CylOpts
                {
                    R = 0.75, H = H - 1, RR = 0.25, N = 12,
                    Style = PlushStyle.Make("#fffaf0", FabKind.Cord, PatKind.None, null, SeamKind.Crease),
                    M = PlushMath.TRS(cx - 11 + k * 4.4, TownLayout.CURB + (H - 1) / 2 + 0.5, z + d / 2 + 2.4),
                });
            }
            S.Box(new BoxOpts
            {
                W = 26, H = 0.9, D = 4.6, R = 0.3, Puff = 0.12, Seg = 4,
                Style = PlushStyle.Make("#e8dccb", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                M = PlushMath.TRS(cx, TownLayout.CURB + 0.45, z + d / 2 + 2.4),
            });
            S.Box(new BoxOpts
            {
                W = 27, H = 1, D = 5.4, R = 0.3, Puff = 0.12, Seg = 4,
                Style = PlushStyle.Make("#f2c14e", FabKind.Knit, PatKind.None, null, SeamKind.Stitched),
                M = PlushMath.TRS(cx, TownLayout.CURB + H + 0.1, z + d / 2 + 2.4),
            });
            S.Roof(new RoofOpts
            {
                W = 27, D = 5.4, H = 2.6, T = 0.4, Over = 0.1,
                Style = PlushStyle.Make("#3d5a80", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                Gable = PlushStyle.Make("#fff1d6", FabKind.Felt, PatKind.None, null, SeamKind.None),
                NoRidge = true,
                M = PlushMath.TRS(cx, TownLayout.CURB + H + 0.6, z + d / 2 + 2.4, 0),
            });
            int idx = Array.IndexOf(ShopNames(), "FLUFFINGTON HALL");
            S.Box(new BoxOpts
            {
                W = 14, H = 1.8, D = 0.4, R = 0.2, Puff = 0.06, Seg = 2,
                Style = PlushStyle.Make("#6a4c93", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                Faces = new Dictionary<string, PlushStyle> { { "pz", PlushStyle.Make("#6a4c93", FabKind.Felt, PatKind.Sign, new double[] { idx, 0, 0, 0 }, SeamKind.None) } },
                M = PlushMath.TRS(cx, TownLayout.CURB + H - 1.8, z + d / 2 + 0.25),
            });
            // the clock tower, with four working clocks and a dome
            double tx = cx, tz = z - 1;
            S.Box(new BoxOpts
            {
                W = 7, H = th, D = 7, R = 0.45, Puff = 0.2, Seg = 4,
                Style = PlushStyle.Make("#e8735a", FabKind.Felt, PatKind.Bricks, new double[] { 1.1, 0.55, 0.2, 0 }, SeamKind.Stitched),
                M = PlushMath.TRS(tx, TownLayout.CURB + H + th / 2, tz),
            });
            PlushStyle clock = PlushStyle.Make("#6a4c93", FabKind.Felt, PatKind.Clock, null, SeamKind.Stitched);
            S.Box(new BoxOpts
            {
                W = 8, H = 6.5, D = 8, R = 0.5, Puff = 0.15, Seg = 3, Style = clock,
                Faces = new Dictionary<string, PlushStyle> { { "py", PlushStyle.Make("#6a4c93", FabKind.Felt, PatKind.None, null, SeamKind.Stitched) } },
                M = PlushMath.TRS(tx, TownLayout.CURB + H + th + 3.2, tz),
            });
            S.Sphere(new SphereOpts
            {
                R = 4.6, Sy = 0.9, W = 16, H = 8, TopOnly = true, Gores = 8,
                Style = PlushStyle.Make("#2a9d8f", FabKind.Fleece, PatKind.None, null, SeamKind.Stitched),
                M = PlushMath.TRS(tx, TownLayout.CURB + H + th + 6.4, tz),
            });
            S.Sphere(new SphereOpts
            {
                R = 0.8, W = 10, H = 7, Style = PlushStyle.Make("#f2c14e", FabKind.Terry, PatKind.None, null, SeamKind.None),
                M = PlushMath.TRS(tx, TownLayout.CURB + H + th + 11, tz),
            });
            Footprint(cx, z, w, d, 0, H + th + 8);
            AddBox(cx - 13, z + d / 2, cx + 13, z + d / 2 + 4.8, 2, "steps");
            Ao.Add(new TownAo { Box = true, X0 = cx - 13, Z0 = z + d / 2, X1 = cx + 13, Z1 = z + d / 2 + 4.8, H = 3 });
            Landmarks.Add(new TownLandmark { Name = "Town Hall", X = cx, Z = z });
            foreach (int sx in new[] { -1, 1 }) Tree(S, cx + sx * 18, cz + 14, rng, "pom");
        }

        // buildWaterTower: four legs and a tank, with four poles at the corners of the legs
        void BuildWaterTower(TownChunk C, double x, double z)
        {
            DualBuilder S = C.Solid;
            foreach (var (a, b) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            {
                S.Cyl(new CylOpts
                {
                    R = 0.4, H = 14, RR = 0.12, N = 8,
                    Style = PlushStyle.Make("#c98b5e", FabKind.Cord, PatKind.None, null, SeamKind.Crease),
                    M = PlushMath.TRS(x + a * 3.2, TownLayout.CURB + 7, z + b * 3.2),
                });
            }
            S.Cyl(new CylOpts
            {
                R = 5.4, H = 6.5, RR = 1.2, N = 24, SeamAround = true,
                Style = PlushStyle.Make("#7fc8f0", FabKind.Knit, PatKind.None, null, SeamKind.Stitched, 1.4),
                M = PlushMath.TRS(x, TownLayout.CURB + 17, z),
            });
            S.Sphere(new SphereOpts
            {
                R = 5.6, Sy = 0.55, W = 20, H = 7, TopOnly = true, Gores = 8,
                Style = PlushStyle.Make("#e84a5f", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                M = PlushMath.TRS(x, TownLayout.CURB + 20.2, z),
            });
            S.Sphere(new SphereOpts
            {
                R = 0.7, W = 10, H = 7, Style = PlushStyle.Make("#f2c14e", FabKind.Terry, PatKind.None, null, SeamKind.None),
                M = PlushMath.TRS(x, TownLayout.CURB + 23.5, z),
            });
            foreach (var (a, b) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            {
                AddCircle(x + a * 3.2, z + b * 3.2, 0.5, 14, "pole");
            }
            Ao.Add(new TownAo { Box = false, Cx = x, Cz = z, R = 5 });
            Landmarks.Add(new TownLandmark { Name = "Water Tower", X = x, Z = z });
        }

        // buildFair: the ferris wheel, three striped tents and six cones in the fairground. The wheel turns (buildAnimated).
        void BuildFair(TownChunk C, double cx, double cz, double lx0, double lz0, double lx1, double lz1, SeededRandom rng)
        {
            C.Ground.Box(new BoxOpts
            {
                W = lx1 - lx0, H = 0.14, D = lz1 - lz0, R = 0.06, Puff = 0.05, Seg = 10,
                Style = PlushStyle.Make("#f4d6a0", FabKind.Burlap, PatKind.None, null, SeamKind.Stitched),
                M = PlushMath.TRS(cx, TownLayout.CURB + 0.01, cz),
            });
            DualBuilder S = C.Solid;
            // the ferris wheel's frame (the wheel itself turns; see buildAnimated)
            double wx = cx + 6, wz = cz + 4, hub = 17;
            foreach (int sz in new[] { -1, 1 })
            {
                foreach (int sx in new[] { -1, 1 })
                {
                    S.Cyl(new CylOpts
                    {
                        R = 0.45, H = hub + 1.5, RR = 0.15, N = 8,
                        Style = PlushStyle.Make("#f2f2f2", FabKind.Cord, PatKind.None, null, SeamKind.Crease),
                        M = PlushMath.TRS(wx + sx * 4.5, TownLayout.CURB + hub / 2, wz + sz * 2.6, 0, 0, sx * 0.26),
                    });
                }
            }
            S.Cyl(new CylOpts
            {
                R = 0.9, H = 6.4, RR = 0.3, N = 12,
                Style = PlushStyle.Make("#f2c14e", FabKind.Vinyl, PatKind.None, null, SeamKind.None),
                M = PlushMath.TRS(wx, TownLayout.CURB + hub, wz, 0, Math.PI / 2),
            });
            AddBox(wx - 6, wz - 3.4, wx + 6, wz + 3.4, 30, "fair");
            Ao.Add(new TownAo { Box = true, X0 = wx - 6, Z0 = wz - 3, X1 = wx + 6, Z1 = wz + 3, H = 6 });
            Anim.Add(new TownAnim { Type = "wheel", X = wx, Y = TownLayout.CURB + hub, Z = wz, R = 13 });
            Landmarks.Add(new TownLandmark { Name = "Ferris Wheel", X = wx, Z = wz });
            // three striped tents: a cylinder of canvas, a striped dome, and a pompom on the top
            foreach (var (tx, tz, tentC) in new[] { (cx - 12, cz - 10, "#e84a5f"), (cx - 12, cz + 8, "#2a9d8f"), (cx + 10, cz - 12, "#6a4c93") })
            {
                S.Cyl(new CylOpts
                {
                    R = 4, H = 3, RR = 0.4, N = 16, SeamAround = true, NoCap = true,
                    Style = PlushStyle.Make("#fff3dc", FabKind.Weave, PatKind.None, null, SeamKind.Stitched),
                    M = PlushMath.TRS(tx, TownLayout.CURB + 1.5, tz),
                });
                S.Sphere(new SphereOpts
                {
                    R = 4.6, Sy = 0.75, W = 16, H = 6, TopOnly = true, Gores = 8,
                    Style = PlushStyle.Make(tentC, FabKind.Weave, PatKind.None, null, SeamKind.Stitched),
                    M = PlushMath.TRS(tx, TownLayout.CURB + 3, tz),
                });
                S.Sphere(new SphereOpts
                {
                    R = 0.45, W = 8, H = 5, Style = PlushStyle.Make("#f2c14e", FabKind.Terry, PatKind.None, null, SeamKind.None),
                    M = PlushMath.TRS(tx, TownLayout.CURB + 6.6, tz),
                });
                AddCircle(tx, tz, 4.1, 6, "tent");
                Ao.Add(new TownAo { Box = false, Cx = tx, Cz = tz, R = 4.5 });
            }
            for (int k = 0; k < 6; k++)
            {
                double x = cx + rng.Range(-16, 16);
                double z = cz + rng.Range(10, 17);
                Props.Add(new TownProp("cone", x, z, rng.Range(0, 6)));
            }
        }

        // ---------------------------------------------------------------- the park's first block

        // buildParkPiece: the park's lawn is geometry in every park block; the first block places the rest. That is the
        // pond and the jump hill (features, in the layout), the ducks, the gazebo's poles, the trees, the benches and the flowers.
        void BuildParkPiece(TownCell c, SeededRandom rng)
        {
            double x0 = TownLayout.LX(c.Bi), z0 = TownLayout.LX(c.Bj), x1 = TownLayout.LX(c.Bi + 1), z1 = TownLayout.LX(c.Bj + 1);
            double pkX0 = TownLayout.LX(6) + HR, pkZ0 = TownLayout.LX(2) + HR, pkX1 = TownLayout.LX(8) - HR, pkZ1 = TownLayout.LX(4) - HR;
            double pcx = (pkX0 + pkX1) / 2, pcz = (pkZ0 + pkZ1) / 2;
            // this cell's quarter of the park, clipped to the park bounds: every park block lays its own lawn
            double qx0 = Math.Max(x0, pkX0), qz0 = Math.Max(z0, pkZ0), qx1 = Math.Min(x1, pkX1), qz1 = Math.Min(z1, pkZ1);
            Chunks.Get((qx0 + qx1) / 2, (qz0 + qz1) / 2).Ground.Box(new BoxOpts
            {
                W = qx1 - qx0, H = 0.5, D = qz1 - qz0, R = 0.24, Puff = 0.06, Seg = 12,
                Style = PlushStyle.Make("#78c46a", FabKind.Terry, PatKind.None, null, SeamKind.None, 1.3),
                M = PlushMath.TRS((qx0 + qx1) / 2, TownLayout.CURB - 0.25, (qz0 + qz1) / 2),
            });
            if (c.Bi != 6 || c.Bj != 2) return; // the rest is placed once
            TownChunk Cc = Chunks.Get(pcx, pcz);
            DualBuilder S = Cc.Solid;
            // felt paths: a cross through the middle, and a ring round the pond
            PlushStyle path = PlushStyle.Make("#f0d9a8", FabKind.Felt, PatKind.None, null, SeamKind.Stitched);
            Cc.Ground.Box(new BoxOpts
            {
                W = pkX1 - pkX0 - 2, H = 0.12, D = 7, R = 0.05, Puff = 0.04, Seg = 10, Style = path,
                M = PlushMath.TRS(pcx, TownLayout.CURB + 0.02, pcz),
            });
            Cc.Ground.Box(new BoxOpts
            {
                W = 7, H = 0.12, D = pkZ1 - pkZ0 - 2, R = 0.05, Puff = 0.04, Seg = 10, Style = path,
                M = PlushMath.TRS(pcx, TownLayout.CURB + 0.021, pcz),
            });
            // the pond (shallow: you can splash through it)
            double pr = 15, px = pcx + 24, pz = pcz + 24;
            Cc.Ground.Cyl(new CylOpts
            {
                R = pr + 1.2, H = 0.5, RR = 0.25, N = 32,
                Style = PlushStyle.Make("#d9c8a8", FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                Cap = PlushStyle.Make("#4fa3d8", FabKind.Satin, PatKind.Water, null, SeamKind.None),
                M = PlushMath.TRS(px, TownLayout.CURB - 0.05, pz),
            });
            Anim.Add(new TownAnim { Type = "ducks", X = px, Z = pz, R = pr * 0.6, Y = TownLayout.CURB + 0.25 });
            // the jump hill
            double hx = pcx - 26, hz = pcz - 24, hr = 13, hh = 3.6;
            S.Sphere(new SphereOpts
            {
                R = hr, Sy = hh / hr, W = 24, H = 8, TopOnly = true,
                Style = PlushStyle.Make("#86cc6e", FabKind.Terry, PatKind.Quilt, new double[] { 3, 0, 0, 0 }, SeamKind.None),
                M = PlushMath.TRS(hx, TownLayout.CURB - 0.02, hz),
            });
            // the gazebo: six posts round its base, and a striped roof
            double gx = pcx + 26, gz = pcz - 26;
            double[] cream = PlushMath.LinearFromHex("#fff3dc");
            for (int k = 0; k < 6; k++)
            {
                double a = (k / 6.0) * Math.PI * 2;
                S.Cyl(new CylOpts
                {
                    R = 0.3, H = 3.6, RR = 0.1, N = 8,
                    Style = PlushStyle.Make("#fff3dc", FabKind.Cord, PatKind.None, null, SeamKind.None),
                    M = PlushMath.TRS(gx + JsMath.Cos(a) * 4, TownLayout.CURB + 2, gz + JsMath.Sin(a) * 4),
                });
                AddCircle(gx + JsMath.Cos(a) * 4, gz + JsMath.Sin(a) * 4, 0.35, 4, "pole");
            }
            S.Cyl(new CylOpts
            {
                R = 5, H = 0.6, RR = 0.25, N = 18,
                Style = PlushStyle.Make("#c98b5e", FabKind.Cord, PatKind.None, null, SeamKind.Stitched),
                M = PlushMath.TRS(gx, TownLayout.CURB + 0.3, gz),
            });
            S.Sphere(new SphereOpts
            {
                R = 5.6, Sy = 0.6, W = 18, H = 6, TopOnly = true, Gores = 6,
                Style = PlushStyle.Make("#e84a5f", FabKind.Weave, PatKind.Stripes, new double[] { 0.9, cream[0], cream[1], cream[2] }, SeamKind.Stitched),
                M = PlushMath.TRS(gx, TownLayout.CURB + 3.8, gz),
            });
            Landmarks.Add(new TownLandmark { Name = "Park", X = pcx, Z = pcz });
            // the trees, placed where they are not in the way of the pond, the hill or the gazebo
            for (int k = 0; k < 34; k++)
            {
                double x = rng.Range(pkX0 + 4, pkX1 - 4), z = rng.Range(pkZ0 + 4, pkZ1 - 4);
                if (Math.Abs(x - pcx) < 6 || Math.Abs(z - pcz) < 6) continue;
                if (Math.Pow(x - px, 2) + Math.Pow(z - pz, 2) < Math.Pow(pr + 4, 2)
                    || Math.Pow(x - hx, 2) + Math.Pow(z - hz, 2) < Math.Pow(hr + 3, 2)
                    || Math.Pow(x - gx, 2) + Math.Pow(z - gz, 2) < 64) continue;
                Tree(S, x, z, rng, null);
            }
            Props.Add(new TownProp("bench", pcx + 6, pcz - 14, Math.PI / 2));
            Props.Add(new TownProp("bench", pcx - 6, pcz + 14, -Math.PI / 2));
            Props.Add(new TownProp("bench", pcx - 14, pcz + 6, 0));
            Props.Add(new TownProp("bench", pcx + 14, pcz - 6, Math.PI));
            for (int k = 0; k < 10; k++)
            {
                double x = rng.Range(pkX0 + 6, pkX1 - 6), z = rng.Range(pkZ0 + 6, pkZ1 - 6);
                Props.Add(new TownProp("flower", x, z, 0));
            }
            // the park's outer sidewalk ring
            PlushStyle walk = PlushStyle.Make("#ddd3c6", FabKind.Felt, PatKind.None, null, SeamKind.Stitched, 1.3);
            double ringW = TownLayout.WALK;
            Cc.Ground.Box(new BoxOpts { W = pkX1 - pkX0, H = 0.1, D = ringW, R = 0.04, Puff = 0.02, Seg = 12, Style = walk, M = PlushMath.TRS(pcx, TownLayout.CURB + 0.01, pkZ0 + ringW / 2) });
            Cc.Ground.Box(new BoxOpts { W = pkX1 - pkX0, H = 0.1, D = ringW, R = 0.04, Puff = 0.02, Seg = 12, Style = walk, M = PlushMath.TRS(pcx, TownLayout.CURB + 0.01, pkZ1 - ringW / 2) });
            Cc.Ground.Box(new BoxOpts { W = ringW, H = 0.1, D = pkZ1 - pkZ0, R = 0.04, Puff = 0.02, Seg = 12, Style = walk, M = PlushMath.TRS(pkX0 + ringW / 2, TownLayout.CURB + 0.011, pcz) });
            Cc.Ground.Box(new BoxOpts { W = ringW, H = 0.1, D = pkZ1 - pkZ0, R = 0.04, Puff = 0.02, Seg = 12, Style = walk, M = PlushMath.TRS(pkX1 - ringW / 2, TownLayout.CURB + 0.011, pcz) });
        }

        // ---------------------------------------------------------------- the river, the verge and the lights

        // buildRiver: the water in 60 m strips, and along each bank its wall and its promenade (grass outside the town). Then the
        // rails along both banks, except at the bridges and the jump, and the river's landmark.
        void BuildRiver()
        {
            double z0 = TownLayout.RiverZ0, z1 = TownLayout.RiverZ1;
            PlushStyle water = PlushStyle.Make("#2f7aa6", FabKind.Satin, PatKind.Water, null, SeamKind.None);
            PlushStyle bank = PlushStyle.Make("#9aa4c6", FabKind.Felt, PatKind.Bricks, new double[] { 1.4, 0.7, 0.18, 0 }, SeamKind.None);
            PlushStyle prom = PlushStyle.Make("#d9cfc0", FabKind.Felt, PatKind.None, null, SeamKind.Stitched, 1.3);
            PlushStyle grass = PlushStyle.Make("#78c46a", FabKind.Terry, PatKind.None, null, SeamKind.None);
            for (double x = -HALF - 60; x < HALF + 60; x += 60)
            {
                DualBuilder ground = Chunks.Get(x + 30, (z0 + z1) / 2).Ground;
                ground.Flat(new FlatOpts { X0 = x, Z0 = z0, X1 = x + 60, Z1 = z1, Y = TownLayout.WaterY, Seg = 15, World = true, Style = water });
                bool inTown = x >= -HALF && x + 60 <= HALF;
                for (int side = 0; side < 2; side++)
                {
                    double zb = side == 0 ? z0 : z1;
                    int dir = side == 0 ? 1 : -1;
                    ground.Box(new BoxOpts
                    {
                        W = 60, H = 3.2, D = 0.8, R = 0.3, Puff = 0.1, Seg = 10, Style = bank,
                        M = PlushMath.TRS(x + 30, TownLayout.WaterY + 0.15, zb - dir * 0.4),
                    });
                    if(inTown && layout.EastGround!=null)
                    {
                        // Keep bridge approaches and promenade paths free. Plant along the river wall.
                        for (int j=0;j<4;j++)
                        {
                            double px=x+13+j*11;
                            for (int n=-2;n<=2;n++)
                            {
                                double q=px+n*.55, pz=zb+dir*.23;
                                ground.Lod0.Sphere(new SphereOpts { R=.61,Sy=.91,Sz=.85,W=8,H=5,
                                    Style=PlushStyle.Make(n%2==0?"#32805d":"#78ac4b",FabKind.Felt,seam:SeamKind.None),
                                    M=PlushMath.TRS(q,.26,pz) });
                                ground.Lod0.Sphere(new SphereOpts { R=.23,W=6,H=4,
                                    Style=PlushStyle.Make(j%2==0?"#ff7369":"#ffcc38",FabKind.Felt,seam:SeamKind.None),
                                    M=PlushMath.TRS(q,.68,pz+dir*.27) });
                                ground.Lod0.Sphere(new SphereOpts { R=.4,Sy=.16,W=7,H=4,
                                    Style=PlushStyle.Make("#519451",FabKind.Felt,seam:SeamKind.None),
                                    M=PlushMath.TRS(q,TownLayout.WaterY+.015,pz+dir*(1.25+.55*Math.Sin(q))) });
                            }
                        }
                    }
                    // the promenade between the road and the river (outside the town it is a grassy bank)
                    double pz0 = dir > 0 ? z0 - TownLayout.WALK : z1, pz1 = dir > 0 ? z0 : z1 + TownLayout.WALK;
                    ground.Box(new BoxOpts
                    {
                        W = 60, H = 0.5, D = pz1 - pz0, R = 0.2, Puff = 0.04, Seg = 10, Style = inTown ? prom : grass,
                        M = PlushMath.TRS(x + 30, TownLayout.CURB - 0.25, (pz0 + pz1) / 2),
                    });
                }
            }
            for (double x = -HALF + 2; x < HALF; x += 2.2)
            {
                bool nearBridge = false;
                foreach (int i in new[] { 2, 5, 8 })
                {
                    if (Math.Abs(x - TownLayout.LX(i)) < HR + 1.5) nearBridge = true;
                }
                if (nearBridge) continue;
                if (Math.Abs(x - TownLayout.LX(4)) < 6) continue;
                Props.Add(new TownProp("rail", x, TownLayout.RiverZ0 - 0.6, 0));
                Props.Add(new TownProp("rail", x, TownLayout.RiverZ1 + 0.6, Math.PI));
            }
            Landmarks.Add(new TownLandmark { Name = "River", X = 0, Z = (TownLayout.RiverZ0 + TownLayout.RiverZ1) / 2 });
        }

        // buildOutskirts: the green verge outside the outer roads, in 60 m patches (where the river passes under the verge, its
        // channel is left open), the trees along the verge, the hedge walls all round, and the hedges' solid walls. The
        // countryside beyond is BuildCountryside's mesh (town.js's farGeo), not chunk geometry.
        void BuildOutskirts()
        {
            double o0 = HALF + HR, o1 = EDGE;
            PlushStyle grass = PlushStyle.Make("#7cc46e", FabKind.Terry, PatKind.None, null, SeamKind.None, 1.4);
            double[][] strips =
            {
                new double[] { -o1, -o1, o1, -o0 }, new double[] { -o1, o0, o1, o1 },
                new double[] { -o1, -o0, -o0, o0 }, new double[] { o0, -o0, o1, o0 },
            };
            foreach (double[] strip in strips)
            {
                double x1 = strip[2], z1 = strip[3];
                for (double x = strip[0]; x < x1 - 0.1; x += 60)
                {
                    for (double z = strip[1]; z < z1 - 0.1; z += 60)
                    {
                        double xa = x, xb = Math.Min(x + 60, x1), za = z, zb = Math.Min(z + 60, z1);
                        if (layout.HighGround!=null && zb<=-o0 && xb>-HR && xa<HR)
                        {
                            if(xa<-HR)
                            {
                                if(xb>HR) Chunks.Get((HR+xb)/2,(za+zb)/2).Ground.Box(new BoxOpts
                                {
                                    W=xb-HR,H=.5,D=zb-za,R=.2,Puff=.05,Seg=12,Style=grass,
                                    M=PlushMath.TRS((HR+xb)/2,TownLayout.CURB-.25,(za+zb)/2)
                                });
                                xb=-HR;
                            }
                            else xa=HR;
                        }
                        if (((layout.EastGround != null && xa >= o0) || (layout.WestGround != null && xb <= -o0)) &&
                            za < HR && zb > -HR)
                        {
                            if (za < -HR) zb = -HR;
                            else za = HR;
                        }
                        if (za < TownLayout.RiverZ1 + 10 && zb > TownLayout.RiverZ0 - 10 && (xa < -HALF || xb > HALF))
                        {
                            // the river passes under the verge: leave the water channel open
                            double[][] parts =
                            {
                                new double[] { za, TownLayout.RiverZ0 - TownLayout.WALK },
                                new double[] { TownLayout.RiverZ1 + TownLayout.WALK, zb },
                            };
                            foreach (double[] part in parts)
                            {
                                double p0 = part[0], p1 = part[1];
                                if (p1 - p0 > 0.5 && p0 >= za - 0.1 && p1 <= zb + 0.1)
                                {
                                    Chunks.Get((xa + xb) / 2, (p0 + p1) / 2).Ground.Box(new BoxOpts
                                    {
                                        W = xb - xa, H = 0.5, D = p1 - p0, R = 0.2, Puff = 0.05, Seg = 12, Style = grass,
                                        M = PlushMath.TRS((xa + xb) / 2, TownLayout.CURB - 0.25, (p0 + p1) / 2),
                                    });
                                }
                            }
                            continue;
                        }
                        Chunks.Get((xa + xb) / 2, (za + zb) / 2).Ground.Box(new BoxOpts
                        {
                            W = xb - xa, H = 0.5, D = zb - za, R = 0.2, Puff = 0.05, Seg = 12, Style = grass,
                            M = PlushMath.TRS((xa + xb) / 2, TownLayout.CURB - 0.25, (za + zb) / 2),
                        });
                    }
                }
            }

            // the trees along the verge, from town.js's own seed
            var rng = new SeededRandom((uint)(seed + 99));
            for (int k = 0; k < 120; k++)
            {
                int side = k % 4;
                double t = rng.Range(-EDGE + 8, EDGE - 8), off = rng.Range(o0 + 8, o1 - 9);
                double x = side == 0 ? t : side == 1 ? t : side == 2 ? -off : off;
                double z = side == 0 ? -off : side == 1 ? off : t;
                if (z > TownLayout.RiverZ0 - 12 && z < TownLayout.RiverZ1 + 12) continue;
                // Relocate instead of skipping, preserving the town's random stream.
                if(layout.HighGround!=null && z < -o0 && Math.Abs(x)<13) x+=x<0?-16:16;
                if (((layout.EastGround != null && x > o0) || (layout.WestGround != null && x < -o0)) && Math.Abs(z) < 12) z += z < 0 ? -15 : 15;
                Tree(Chunks.Get(x, z).Solid, x, z, rng, null);
            }

            // the hedge wall: chunky plush hedges all round. The north and south rows first, then the east and west rows, which
            // leave a gap for the river's felt culvert.
            PlushStyle hedge = PlushStyle.Make("#4e9a52", FabKind.Terry, PatKind.Quilt, new double[] { 2.4, 0, 0, 0 }, SeamKind.None, 0.9);
            foreach (int s in new[] { -1, 1 })
            {
                for (double t = -EDGE; t < EDGE; t += 24)
                {
                    double len = Math.Min(24, EDGE - t);
                    double start=t, span=len;
                    if(layout.HighGround!=null && s<0 && t<12 && t+len>-12)
                    {
                        if(t < -12) span=-12-t;
                        else {start=12;span=Math.Max(0,t+len-12);}
                    }
                    if(span>0)
                    Chunks.Get(start + span / 2, s * (EDGE + 3)).Solid.Box(new BoxOpts
                    {
                        W = span + 0.5, H = 5, D = 6, R = 1.6, Puff = 0.6, Seg = 5, Style = hedge,
                        M = PlushMath.TRS(start + span / 2, TownLayout.CURB + 2.2, s * (EDGE + 3)),
                    });
                    double zc = t + len / 2;
                    if (s>0 ? layout.EastGround!=null : layout.WestGround!=null)
                    {
                        if (t < 11 && t + len > -11)
                        {
                            if (t < -11) len = -11 - t;
                            else if (t + len > 11)
                            {
                                len = t + len - 11;
                                zc = 11 + len / 2;
                            }
                            else continue;
                            if (t < -11) zc = t + len / 2;
                        }
                    }
                    if (zc > TownLayout.RiverZ0 - 6 && zc < TownLayout.RiverZ1 + 6) continue;
                    Chunks.Get(s * (EDGE + 3), zc).Solid.Box(new BoxOpts
                    {
                        W = 6, H = 5, D = len + 0.5, R = 1.6, Puff = 0.6, Seg = 5, Style = hedge,
                        M = PlushMath.TRS(s * (EDGE + 3), TownLayout.CURB + 2.2, zc),
                    });
                }
            }

            // the hedges stop cars even in mid-air: at 180 mph a jump could otherwise clear them and leave town
            foreach (int s in new[] { -1, 1 })
            {
                if(s<0 && layout.HighGround!=null)
                {
                    AddBox(-EDGE-6,-EDGE-6,-12,-EDGE,60,"hedge");
                    AddBox(12,-EDGE-6,EDGE+6,-EDGE,60,"hedge");
                }
                else if(s>0 && layout.HighGround!=null)
                {
                    // Split the long south hedge so collider triangles remain below PhysX's 500 m advisory.
                    AddBox(-EDGE-6,EDGE,0,EDGE+6,60,"hedge");
                    AddBox(0,EDGE,EDGE+6,EDGE+6,60,"hedge");
                }
                else AddBox(-EDGE - 6, s > 0 ? EDGE : -EDGE - 6, EDGE + 6, s > 0 ? EDGE + 6 : -EDGE, 60, "hedge");
                if (s < 0 && layout.WestGround != null)
                {
                    AddBox(-EDGE-6,-EDGE-6,-EDGE,-11,60,"hedge");
                    AddBox(-EDGE-6,11,-EDGE,EDGE+6,60,"hedge");
                }
                else if (s > 0 && layout.EastGround != null)
                {
                    AddBox(EDGE, -EDGE - 6, EDGE + 6, -11, 60, "hedge");
                    AddBox(EDGE, 11, EDGE + 6, EDGE + 6, 60, "hedge");
                }
                else AddBox(s > 0 ? EDGE : -EDGE - 6, -EDGE - 6, s > 0 ? EDGE + 6 : -EDGE, EDGE + 6, 60, "hedge");
            }
        }

        // buildOutskirts' far mesh (town.js's farGeo): the countryside beyond the hedges, patchwork quilt. Four sheets of ground run
        // from the hedges out to 1100 m, and 26 hills stand beyond the hedges. The hills are only scenery, so none may reach over
        // the hedge onto the roads. The hills' random numbers come from seed 5, not from the town's seed, as in town.js.
        void BuildCountryside()
        {
            const double R0 = EDGE + 6, R1 = 1100;
            PlushStyle pw = PlushStyle.Make("#ffffff", FabKind.Weave, PatKind.Patchwork, new double[] { 34, 0, 0, 0 }, SeamKind.None, 4);
            double[][] sheets =
            {
                new double[] { -R1, -R1, R1, -R0 }, new double[] { -R1, R0, R1, R1 },
                new double[] { -R1, -R0, -R0, R0 }, new double[] { R0, -R0, R1, R0 },
            };
            foreach (double[] s in sheets)
            {
                if (layout.WestGround!=null && s[2]==-R0) continue;
                if (layout.EastGround != null && s[0] == R0)
                {
                    Countryside.Flat(new FlatOpts { X0 = R0, X1 = 856, Z0 = -R0, Z1 = -256, Y = -.05, Seg = 110, World = true, Style = pw });
                    Countryside.Flat(new FlatOpts { X0 = R0, X1 = 856, Z0 = 256, Z1 = R0, Y = -.05, Seg = 110, World = true, Style = pw });
                    continue; // the coast terrain fills the east beyond x=856
                }
                Countryside.Flat(new FlatOpts { X0 = s[0], Z0 = s[1], X1 = s[2], Z1 = s[3], Y = -0.05, Seg = 110, World = true, Style = pw });
            }

            var hr = new SeededRandom(5);
            const double clearOf = EDGE + 26;
            for (int k = 0; k < 26; k++)
            {
                double a = (k / 26.0) * Math.PI * 2 + hr.Range(-0.1, 0.1);
                double d0 = hr.Range(480, 760), r = hr.Range(70, 150);
                double dist = d0;
                double ca = Math.Abs(JsMath.Cos(a)), sa = Math.Abs(JsMath.Sin(a));
                for (;;)
                {
                    double ex = Math.Max(0, ca * dist - clearOf), ez = Math.Max(0, sa * dist - clearOf);
                    if (Math.Sqrt(ex * ex + ez * ez) >= r) break;
                    dist += 5;
                }
                double sy = hr.Range(0.18, 0.4);
                string colour = hr.Pick(new[] { "#ffffff", "#f4f0e0", "#e8f4dc" });
                // North is negative Z. The absolute sine above is only for distance
                // from the town square. Keep whole hill footprints off the north tile.
                double hillZ = JsMath.Sin(a) * dist;
                if (layout.HighGround != null && hillZ - r <= -EDGE && ca * dist - r <= EDGE) continue;
                if (layout.WestGround!=null && JsMath.Cos(a)*dist-r < -EDGE && sa*dist-r<512) continue;
                if (layout.EastGround != null && JsMath.Cos(a) * dist + r > EDGE && sa * dist - r < 256) continue;
                Countryside.Sphere(new SphereOpts
                {
                    R = r, Sy = sy, W = 18, H = 6, TopOnly = true,
                    Style = PlushStyle.Make(colour, FabKind.Weave, PatKind.Patchwork, new double[] { 30, 0, 0, 0 }, SeamKind.None, 4),
                    M = PlushMath.TRS(JsMath.Cos(a) * dist, -2, hillZ),
                });
            }
        }

        // buildAnimated: each ferris wheel's near and far shapes and its gondola model, built once from the wheels the town placed
        // (Anim). The wheels are in no chunk: town.js turns them every frame, so they are drawn as meshes and instances of their own.
        public void BuildAnimated()
        {
            Wheels.Clear();
            foreach (TownAnim a in Anim)
            {
                if (a.Type != "wheel") continue;
                Wheels.Add(new TownWheel
                {
                    X = a.X, Y = a.Y, Z = a.Z, R = a.R,
                    Near = TownAnimated.SewWheel(a.R, false),
                    Far = TownAnimated.SewWheel(a.R, true),
                    Gondola = TownAnimated.Gondola(),
                });
            }
        }

        // buildSignals: a traffic light at each junction that has three or more roads. Its far detail is geometry in the chunk: the
        // pole, the head, and the bulbs as flat squares on each face. The near lights are instanced pieces, not ported yet. Each
        // light's pole is a solid for the cars, as town.js.
        void BuildSignals()
        {
            PlushStyle pole = PlushStyle.Make("#3a3f55", FabKind.Cord, PatKind.None, null, SeamKind.None);
            PlushStyle head = PlushStyle.Make("#f2c14e", FabKind.Felt, PatKind.None, null, SeamKind.Stitched);
            foreach (TownNode n in layout.Nodes)
            {
                if (n.Deg < 3) continue;
                double px = n.X + HR + 1.4, pz = n.Z + HR + 1.4;
                TownChunk C = Chunks.Get(n.X, n.Z);
                PlushBuilder far = C.Solid.Lod1;
                TownPieces.Signal(C.Pieces, px, pz, n.Phase);   // the near copy, instanced; its far detail is sewn below
                far.Cyl(new CylOpts { R = 0.18, H = 4.6, RR = 0.06, N = 8, Style = pole, M = PlushMath.TRS(px, TownLayout.CURB + 2.3, pz) });
                far.Box(new BoxOpts { W = 1, H = 2.4, D = 1, R = 0.25, Puff = 0.08, Seg = 2, Style = head, M = PlushMath.TRS(px, TownLayout.CURB + 5.4, pz) });
                // the bulbs: east-west traffic looks at the +x and -x faces, north-south at +z and -z
                foreach (int[] face in new[] { new[] { 1, 0, 0 }, new[] { -1, 0, 0 }, new[] { 0, 1, 1 }, new[] { 0, -1, 1 } })
                {
                    int fx = face[0], fz = face[1], axis = face[2];
                    for (int k = 0; k < 3; k++)
                    {
                        double y = TownLayout.CURB + 6.15 - k * 0.72, r = 0.26;
                        double cx = px + fx * 0.58, cz = pz + fz * 0.58;
                        double ux = fz * r, uz = -fx * r; // across the face, counter-clockwise seen from the front
                        far.Quad(new QuadOpts
                        {
                            Pts = new double[][]
                            {
                                new double[] { cx - ux, y - r, cz - uz }, new double[] { cx + ux, y - r, cz + uz },
                                new double[] { cx + ux, y + r, cz + uz }, new double[] { cx - ux, y + r, cz - uz },
                            },
                            N = new double[] { fx, 0, fz },
                            Panel = new double[] { 2 * r, 2 * r },
                            Style = PlushStyle.Make("#ffffff", FabKind.Vinyl, PatKind.Signal, new double[] { axis, k, n.Phase, 0 }, SeamKind.None),
                        });
                    }
                }
                AddCircle(px, pz, 0.35, 6, "pole");
            }
        }

        // buildRamps: each ramp is a wedge, its sloped top a striped quad with two side walls and a lip at its top end. The ramps'
        // features are in the layout; the river jump is the landmark.
        void BuildRamps()
        {
            double[] ink = PlushMath.LinearFromHex("#2a2d43");
            PlushStyle stripes = PlushStyle.Make("#f2c14e", FabKind.Felt, PatKind.Stripes, new double[] { 0.8, ink[0], ink[1], ink[2] }, SeamKind.Stitched);
            PlushStyle felt = PlushStyle.Make("#2a2d43", FabKind.Felt, PatKind.None, null, SeamKind.Stitched);
            foreach (RampSpec r in RampSpecs())
            {
                DualBuilder solid = Chunks.Get(r.X, r.Z0).Solid;
                double z0 = r.Z0, z1 = r.Z0 + r.Len * r.Dir;
                double hyp = Math.Sqrt(r.Len * r.Len + r.H * r.H);
                double[][] top =
                {
                    new double[] { r.X - r.W / 2, 0.05, z0 }, new double[] { r.X + r.W / 2, 0.05, z0 },
                    new double[] { r.X + r.W / 2, r.H, z1 }, new double[] { r.X - r.W / 2, r.H, z1 },
                };
                if (r.Dir < 0) Array.Reverse(top);
                solid.Quad(new QuadOpts
                {
                    Pts = r.Dir > 0 ? new double[][] { top[1], top[0], top[3], top[2] } : top,
                    Panel = new double[] { r.W, hyp },
                    St = new double[][] { new double[] { r.W, 0 }, new double[] { 0, 0 }, new double[] { 0, hyp }, new double[] { r.W, hyp } },
                    Style = stripes,
                });
                foreach (int sx in new[] { -1, 1 })
                {
                    solid.Box(new BoxOpts
                    {
                        W = 0.6, H = r.H, D = r.Len, R = 0.25, Puff = 0.08, Seg = 3, Style = felt,
                        M = PlushMath.TRS(r.X + sx * r.W / 2, r.H / 2 - 0.4, (z0 + z1) / 2, 0, -JsMath.Atan2(r.H, r.Len) * r.Dir * 0.0),
                    });
                }
                solid.Box(new BoxOpts
                {
                    W = r.W + 0.6, H = r.H + 0.05, D = 0.7, R = 0.25, Puff = 0.08, Seg = 3, Style = felt,
                    M = PlushMath.TRS(r.X, (r.H + 0.05) / 2, z1 + r.Dir * 0.3),
                });
            }
            Landmarks.Add(new TownLandmark { Name = "River Jump", X = TownLayout.LX(4), Z = TownLayout.LX(TownLayout.RiverRow) + HR + 3 });
        }

        // one stunt ramp: its foot at (X, Z0), its length along the road, the way it runs (Dir), its height and its width
        sealed class RampSpec
        {
            public readonly double X, Z0, Len, H, W;
            public readonly int Dir;

            public RampSpec(double x, double z0, double len, double h, double w, int dir)
            {
                X = x; Z0 = z0; Len = len; H = h; W = w; Dir = dir;
            }
        }

        // the three ramps: the river jump, and the two ramps at the ends of the streets beside the river
        static RampSpec[] RampSpecs()
        {
            return new[]
            {
                new RampSpec(TownLayout.LX(4), TownLayout.LX(TownLayout.RiverRow) + TownLayout.HR - 0.5, 7, 2.8, 9, 1),
                new RampSpec(TownLayout.LX(0) - 3, TownLayout.LX(2) + TownLayout.HR + 14, 8, 2.2, 5, 1),
                new RampSpec(TownLayout.LX(10) + 3, TownLayout.LX(8) - TownLayout.HR - 14, 8, 2.2, 5, -1),
            };
        }

        // ---------------------------------------------------------------- shared pieces

        // footprint: a box of the building's size, turned by rot, and its shadow
        void Footprint(double x, double z, double w, double d, double rot, double h)
        {
            bool sw = Math.Abs(JsMath.Sin(rot)) > 0.5;
            double hw = (sw ? d : w) / 2, hd = (sw ? w : d) / 2;
            AddBox(x - hw, z - hd, x + hw, z + hd, h, "building");
            Ao.Add(new TownAo { Box = true, X0 = x - hw, Z0 = z - hd, X1 = x + hw, Z1 = z + hd, H = h });
        }

        // wallStyle: the wall's fabric and whether it is bricks or windows (two numbers)
        PlushStyle WallStyle(SeededRandom rng, string colour, double bay, double fh, double wf, double hf)
        {
            int fab = FabByName(rng.Pick(WallFabs()));
            bool bricks = rng.Chance(0.18);
            return PlushStyle.Make(colour, bricks ? FabKind.Felt : fab, PatKind.Windows, new double[] { bay, fh, wf, hf }, SeamKind.Stitched);
        }

        // WALL_FABS by name, for the fabric of a wall
        static int FabByName(string name)
        {
            switch (name)
            {
                case "FLEECE": return FabKind.Fleece;
                case "WEAVE": return FabKind.Weave;
                case "KNIT": return FabKind.Knit;
                case "TWILL": return FabKind.Twill;
                case "CORD": return FabKind.Cord;
                default: return FabKind.Felt;
            }
        }

        // SHOP_NAMES (fabric.js): the signs' names. A sign's pattern is its index in this list.
        static string[] ShopNames()
        {
            return new[]
            {
                "BUTTON BAKERY", "YARN BARN", "SEW & SEW", "FLUFF CAFE", "PINS PIZZA", "THIMBLE TOYS", "BOBBIN BOOKS", "STITCH DINER",
                "COTTON CANDY", "FELT GOOD GYM", "KNIT WITS", "PURL PETS", "ZIPPER MOTORS", "PATCH PHARMACY", "TASSEL TACOS", "PLUSH BANK",
                "HEMLINE HATS", "DARN GOOD DONUTS", "SPOOL SHOES", "NEEDLE NEWS", "QUILT & CO", "POMPOM PARLOR", "TWEED TAILOR", "LINT LAUNDRY",
                "FRINGE FLOWERS", "BOBBLE BURGERS", "VELVET VIDEO", "CROCHET CORNER", "LACE LIBRARY", "GINGHAM GROCER", "SNUGGLE SUITES", "MITTEN MARKET",
                "FLUFFINGTON HALL", "POLICE", "FIRE STATION", "SCHOOL", "MUSEUM", "POST OFFICE", "TOWN BANK", "CINEMA",
                "CHECKPOINT", "FINISH", "START",
            };
        }

        // awningAndSign: a striped awning with a row of pompoms, and a sign. Both are geometry; they draw their colours.
        void AwningAndSign(DualBuilder S, double x, double z, double rot, double w, double d, double h0, SeededRandom rng, int signIdx)
        {
            double[] baseM = PlushMath.TRS(x, TownLayout.CURB, z, rot);
            string awningC = rng.Pick(new[] { "#e84a5f", "#2a9d8f", "#3d5a80", "#f2a541", "#6a4c93", "#43aa8b" });
            double aw = Math.Min(w - 2, 11);
            double[] cream = PlushMath.LinearFromHex("#fff3dc");
            S.Box(new BoxOpts
            {
                W = aw, H = 0.32, D = 2.4, R = 0.14, Puff = 0.12, Seg = 2,
                Style = PlushStyle.Make(awningC, FabKind.Weave, PatKind.Stripes, new double[] { 0.55, cream[0], cream[1], cream[2] }, SeamKind.Crease),
                M = PlushMath.Mul(baseM, PlushMath.TRS(0, h0 - 0.15, d / 2 + 1.05, 0, 0.33)),
            });
            // the scalloped valance: a row of felt pompoms
            for (int k = 0; k < Math.Floor(aw / 1.1); k++)
            {
                S.Sphere(new SphereOpts
                {
                    R = 0.24, W = 5, H = 3,
                    Style = PlushStyle.Make(awningC, FabKind.Felt, PatKind.None, null, SeamKind.None),
                    M = PlushMath.Mul(baseM, PlushMath.TRS(-aw / 2 + 0.55 + k * 1.1, h0 - 0.65, d / 2 + 2.25)),
                });
            }
            double signW = Math.Min(w - 3, 9);
            string signC = rng.Pick(SignColours());
            string signFaceC = rng.Pick(SignColours());
            S.Box(new BoxOpts
            {
                W = signW, H = 1.4, D = 0.36, R = 0.15, Puff = 0.06, Seg = 2,
                Style = PlushStyle.Make(signC, FabKind.Felt, PatKind.None, null, SeamKind.Stitched),
                Faces = new Dictionary<string, PlushStyle> { { "pz", PlushStyle.Make(signFaceC, FabKind.Felt, PatKind.Sign, new double[] { signIdx, 0, 0, 0 }, SeamKind.None) } },
                M = PlushMath.Mul(baseM, PlushMath.TRS(0, h0 + 0.95, d / 2 + 0.2)),
            });
        }

        // tree: a pine (kind 'pine') or a pompom tree (kind 'pom'). With no kind given, one number chooses. The trunk's circle
        // is a solid and the crown's circle is a shadow. Its far detail is geometry in S, the chunk's solid builder. The near
        // copies and the apples are instanced pieces, not ported yet; their numbers are still drawn, in town.js's order.
        void Tree(DualBuilder S, double x, double z, SeededRandom rng, string kind)
        {
            TownChunk C = Chunks.OwnerOf(S);   // town.js's S.chunk, which keeps the instanced copies
            // Small near-LOD plantings use the same tree footprint and leave the traffic RNG untouched.
            if (layout.EastGround != null && Math.Abs(x)<HALF && Math.Abs(z)<HALF)
            {
                double phase=x*.71+z*.35;
                for(int j=0;j<3;j++)
                {
                    double a=phase+j*2.09;
                    double px=x+Math.Cos(a)*.61,pz=z+Math.Sin(a)*.61;
                    S.Lod0.Sphere(new SphereOpts { R=.56,Sy=.72,Sz=.86,W=7,H=4,
                        Style=PlushStyle.Make(j==0?"#498648":j==1?"#3f7950":"#83b83c",FabKind.Felt,seam:SeamKind.None),
                        M=PlushMath.TRS(px,TownLayout.CURB+.19,pz,a) });
                    if(j==0 || Math.Cos(phase)<0) continue;
                    S.Lod0.Sphere(new SphereOpts { R=.18,W=6,H=4,
                        Style=PlushStyle.Make(j==1?"#ffbf47":"#ffe3cf",FabKind.Felt,seam:SeamKind.None),
                        M=PlushMath.TRS(px,TownLayout.CURB+.57,pz) });
                }
            }
            if (kind == null) kind = rng.Chance(0.25) ? "pine" : "pom";
            if (kind == "pine")
            {
                double ph = rng.Range(6, 8.5);
                string pineColour = rng.Pick(new[] { "#3f8f5a", "#4c9a63", "#2f7d55" });
                double[] yaws = { rng.Range(0, 6), rng.Range(0, 6), rng.Range(0, 6) };
                Pine(S.Lod1, x, z, pineColour, yaws);
                TownPieces.Pine(C.Pieces, x, z, pineColour, yaws);
                AddCircle(x, z, 0.6, ph, "tree");
                Ao.Add(new TownAo { Box = false, Cx = x, Cz = z, R = 2.2 });
                return;
            }
            double h = rng.Range(3.2, 4.6);
            string colour = rng.Pick(new[] { "#5fb85a", "#6cc25e", "#4ea84a", "#88c057", "#7cc46e" });
            double R = rng.Range(2.0, 2.8);
            double[] top = null;
            if (rng.Chance(0.6))
            {
                double tx = x + rng.Range(-1.2, 1.2);
                top = new double[] { tx, z + rng.Range(-1.2, 1.2) };
            }
            // the felt apples or blossoms, when the tree has any: they are instanced, not sewn
            var apples = new List<TownApple>();
            if (rng.Chance(0.3))
            {
                for (int k = 0; k < 4; k++)
                {
                    double a = rng.Range(0, 6.28), e = rng.Range(-0.3, 0.9);
                    string c = rng.Pick(new[] { "#e84a5f", "#ffd166", "#f7a1c4" });
                    apples.Add(new TownApple
                    {
                        X = x + JsMath.Cos(a) * JsMath.Cos(e) * R,
                        Y = TownLayout.CURB + h + R * 0.6 + JsMath.Sin(e) * R,
                        Z = z + JsMath.Sin(a) * JsMath.Cos(e) * R,
                        Colour = c,
                    });
                }
            }
            Pompom(S.Lod1, x, z, h, colour, R, top);
            TownPieces.Pom(C.Pieces, x, z, h, colour, R, top, apples);
            AddCircle(x, z, 0.7, h + R, "tree");
            Ao.Add(new TownAo { Box = false, Cx = x, Cz = z, R = R * 0.9 });
        }

        // plushchunks.js's trunk style
        static PlushStyle Trunk()
        {
            return PlushStyle.Make("#8a5a3c", FabKind.Cord, PatKind.None, null, SeamKind.Crease);
        }

        // pom's far detail: the trunk, the crown's ball, and the top's ball when there is one
        static void Pompom(PlushBuilder far, double x, double z, double h, string colour, double R, double[] top)
        {
            far.Cyl(new CylOpts { R = 0.38, H = h, RR = 0.12, N = 7, Style = Trunk(), M = PlushMath.TRS(x, TownLayout.CURB + h / 2, z) });
            PlushStyle leaf = PlushStyle.Make(colour, FabKind.Terry, PatKind.None, null, SeamKind.None, 0.75);
            far.Sphere(new SphereOpts { R = R, W = 11, H = 7, Style = leaf, M = PlushMath.TRS(x, TownLayout.CURB + h + R * 0.6, z) });
            if (top != null)
            {
                far.Sphere(new SphereOpts { R = R * 0.65, W = 8, H = 5, Style = leaf, M = PlushMath.TRS(top[0], TownLayout.CURB + h + R * 1.3, top[1]) });
            }
        }

        // pine's far detail: the trunk, then three layers of balls, each turned by its yaw
        static void Pine(PlushBuilder far, double x, double z, string colour, double[] yaws)
        {
            far.Cyl(new CylOpts { R = 0.35, H = 1.6, RR = 0.1, N = 8, Style = Trunk(), M = PlushMath.TRS(x, TownLayout.CURB + 0.8, z) });
            PlushStyle leaf = PlushStyle.Make(colour, FabKind.Knit, PatKind.None, null, SeamKind.None, 0.7);
            for (int k = 0; k < 3; k++)
            {
                double r = (1 - k * 0.26) * 2.4, y = TownLayout.CURB + 1.5 + k * 1.5;
                far.Sphere(new SphereOpts { R = r, Sy = 0.75, W = 9, H = 5, Style = leaf, M = PlushMath.TRS(x, y + r * 0.4, z, yaws[k]) });
            }
        }

        internal void AddBox(double minX, double minZ, double maxX, double maxZ, double top, string kind)
        {
            var s = new TownSolid { Circle = false, MinX = minX, MinZ = minZ, MaxX = maxX, MaxZ = maxZ, Top = top, Kind = kind };
            Solids.Add(s);
            Solid.Insert(s, minX, minZ, maxX, maxZ);
        }

        internal void AddCircle(double x, double z, double r, double top, string kind)
        {
            var s = new TownSolid { Circle = true, X = x, Z = z, R = r, Top = top, Kind = kind };
            Solids.Add(s);
            Solid.Insert(s, x - r, z - r, x + r, z + r);
        }

        static string[] Walls()
        {
            return new[]
            {
                "#e8735a", "#f2c14e", "#7fc8f0", "#b39ddb", "#8fd6b4", "#ffb38a", "#e84a5f", "#fff1d6", "#6fb98f",
                "#f7a1c4", "#9ad0ec", "#ffd6a5", "#c3aed6", "#f4978e", "#84c5be", "#ffe08a", "#f6bd60", "#90be6d",
            };
        }

        static string[] Roofs()
        {
            return new[] { "#c0392b", "#3d5a80", "#6a4c93", "#2a9d8f", "#e76f51", "#355070", "#8e44ad", "#d35400", "#b5446e" };
        }

        static string[] Trims()
        {
            return new[] { "#fff3dc", "#3d5a80", "#2a2d43", "#ffffff", "#f2c14e", "#e84a5f" };
        }

        // the wall fabrics, as the game's names for them (they become fabrics with the geometry)
        static string[] WallFabs()
        {
            return new[] { "FELT", "FELT", "FLEECE", "WEAVE", "KNIT", "TWILL", "CORD" };
        }

        static string[] SignColours()
        {
            return new[] { "#3d5a80", "#2a2d43", "#6a4c93", "#264653", "#8e2a40" };
        }

        // a plot of land, from (X0, Z0) to (X1, Z1)
        struct Plot
        {
            public readonly double X0, Z0, X1, Z1;

            public Plot(double x0, double z0, double x1, double z1)
            {
                X0 = x0;
                Z0 = z0;
                X1 = x1;
                Z1 = z1;
            }

            public double CenterX { get { return (X0 + X1) / 2; } }
            public double CenterZ { get { return (Z0 + Z1) / 2; } }
        }
    }
}
