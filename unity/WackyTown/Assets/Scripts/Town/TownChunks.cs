using System;
using System.Collections.Generic;
using WackyTown.Plush;

namespace WackyTown.Town
{
    // One chunk of the town: the ground and the solid shapes sewn into it, each as a DualBuilder (the full chunk and its
    // far-detail copy). The chunk record of town.js's build.
    public sealed class TownChunk
    {
        public int Key;
        public readonly DualBuilder Ground = new DualBuilder();
        public readonly DualBuilder Solid = new DualBuilder(TownLayout.CURB);
    }

    // town.js's get(x, z): the chunk that holds a point, made the first time anything asks for it. The chunks are kept in the
    // order they are made, as town.js's Map keeps them.
    public sealed class TownChunks
    {
        public const double Size = 120;   // CHUNK in town.js

        readonly Dictionary<int, TownChunk> byKey = new Dictionary<int, TownChunk>();
        readonly List<TownChunk> all = new List<TownChunk>();

        public IReadOnlyList<TownChunk> All { get { return all; } }

        public TownChunk Get(double x, double z)
        {
            int cx = (int)Math.Floor((x + TownLayout.EDGE + 60) / Size);
            int cz = (int)Math.Floor((z + TownLayout.EDGE + 60) / Size);
            int k = cx * 100 + cz;
            TownChunk c;
            if (!byKey.TryGetValue(k, out c))
            {
                c = new TownChunk { Key = k };
                byKey.Add(k, c);
                all.Add(c);
            }
            return c;
        }
    }
}
