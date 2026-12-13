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

        // town.js's chunk box (c.box): the bounds of the chunk's sewn geometry, grown to take in every instanced copy's position,
        // then grown by 4 m on each side. town.js takes the geometry's bounds from its 16-bit packed positions, which lie within
        // 2 mm of these, so a distance can differ from town.js only when it falls within 2 mm of a threshold. A chunk with nothing
        // in it has the empty box that three.js's Box3 starts with: min at +infinity, max at -infinity.
        public double[] Bounds()
        {
            var box = new double[]
            {
                double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity,
                double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity,
            };
            TownSewn sewn = Sew();
            if (sewn.End == 0) return box;
            PlushMesh m = PlushMesh.From(sewn.All);
            for (int v = 0; v < m.VertexCount; v++)
            {
                for (int a = 0; a < 3; a++)
                {
                    double p = m.Pos[v * 3 + a];
                    if (p < box[a]) box[a] = p;
                    if (p > box[a + 3]) box[a + 3] = p;
                }
            }
            foreach (TownPiece piece in Pieces)
            {
                for (int a = 0; a < 3; a++)
                {
                    double p = piece.M[12 + a];
                    if (p < box[a]) box[a] = p;
                    if (p > box[a + 3]) box[a + 3] = p;
                }
            }
            for (int a = 0; a < 3; a++)
            {
                box[a] -= 4;
                box[a + 3] += 4;
            }
            return box;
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
