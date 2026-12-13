using System;
using System.Collections.Generic;
using WackyTown.Tracks;

namespace WackyTown.Town
{
    // A thing the town puts on the ground, as town.js's props: a lamp post, a bin, a news stand, a hydrant, a fence post, a
    // mailbox, a bench, a flower, a rail or a cone. Type is the prop's name in the game.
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

    // The town's placing, as town.js's build does it. Each block draws its random numbers from its own seed, so a block can be
    // placed on its own, in the order the build visits the blocks. Only the placed data is here so far (the props); the shapes
    // and the colours come with the geometry.
    public sealed class TownBuilder
    {
        readonly int seed;
        public readonly List<TownProp> Props = new List<TownProp>();

        public TownBuilder(int seed = 7)
        {
            this.seed = seed;
        }

        // the random numbers of one block: new RNG(seed * 977 + bi * 31 + bj * 7) in buildCell
        public SeededRandom CellRandom(TownCell c)
        {
            return new SeededRandom((uint)(seed * 977 + c.Bi * 31 + c.Bj * 7));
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
    }
}
