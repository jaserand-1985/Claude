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

        // The instanced copies that stand in this chunk (town.js's chunk.pieces), in the order they were placed.
        public readonly List<TownPiece> Pieces = new List<TownPiece>();

        // The four parts sewn into one builder, as town.js's build sews them: ground LOD0, solid LOD0, solid LOD1 (the shadow
        // casters) and ground LOD1. The index runs are in the TownSewn it returns.
        public TownSewn Sew()
        {
            var all = new PlushBuilder();
            all.Append(Ground.Lod0);
            all.Append(Solid.Lod0);
            int s0 = all.Idx.Count;
            all.Append(Solid.Lod1);
            int s1 = all.Idx.Count;
            all.Append(Ground.Lod1);
            return new TownSewn { All = all, S0 = s0, S1 = s1, End = all.Idx.Count };
        }
    }

    // A chunk sewn into one builder. Its index runs are LOD0 [0, S0), LOD1 [S0, End) and the shadow casters [S0, S1), which
    // is the solid LOD1. A chunk with nothing in it has End 0 and gets no mesh.
    public sealed class TownSewn
    {
        public PlushBuilder All;
        public int S0, S1, End;
        public bool CastsShadow { get { return S1 > S0; } }
    }

    // town.js's get(x, z): the chunk that holds a point, made the first time anything asks for it. The chunks are kept in the
    // order they are made, as town.js's Map keeps them.
    public sealed class TownChunks
    {
        public const double Size = 120;   // CHUNK in town.js

        readonly Dictionary<int, TownChunk> byKey = new Dictionary<int, TownChunk>();
        readonly Dictionary<DualBuilder, TownChunk> owners = new Dictionary<DualBuilder, TownChunk>();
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
                owners.Add(c.Ground, c);
                owners.Add(c.Solid, c);
            }
            return c;
        }

        // The chunk a builder of the town was made in: town.js's S.chunk.
        public TownChunk OwnerOf(DualBuilder b)
        {
            return owners[b];
        }
    }
}
