using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Plush;
using WackyTown.Town;

namespace WackyTown.Game
{
    // A town chunk as one Unity mesh, sewn as town.js's build sews it (TownSewn). Its three submeshes are the index runs the draw
    // passes use: Lod0 is the ground and the solids at full detail, Lod1 is the far-detail solids and ground, and Shadow is the
    // far-detail solids that cast shadows. The runs share one vertex buffer, so a chunk's renderer draws whichever run its level
    // of detail needs, as town.js's onBeforeRender and onBeforeShadow set the draw range.
    public static class TownChunkMesh
    {
        public const int Lod0 = 0, Lod1 = 1, Shadow = 2;

        // The mesh for a sewn chunk, named for the chunk. A chunk with nothing in it has no mesh, as in town.js, so this gives null.
        // The town is in the game's frame, so z is mirrored into Unity's as TrackView.ToUnity mirrors the road (see PlushMesh.MirrorZ).
        // The three runs do not overlap: LOD0 is [0, S0), LOD1 is [S0, End), and the shadow casters are a copy of their indices after
        // the end, [End, End + S1 - S0). Unity warns about overlapping runs, so the copy is what lets the shadow run share the vertices.
        public static Mesh Build(TownSewn sewn, string name)
        {
            if (sewn.End == 0) return null;
            PlushMesh m = PlushMesh.From(sewn.All).MirrorZ(false);
            int casters = sewn.S1 - sewn.S0;
            var indices = new int[sewn.End + casters];
            System.Array.Copy(m.Idx, 0, indices, 0, sewn.End);
            System.Array.Copy(m.Idx, sewn.S0, indices, sewn.End, casters);
            m.Idx = indices;

            Mesh mesh = PlushCar.ToMesh(m, name);
            mesh.subMeshCount = 3;
            mesh.SetSubMesh(Lod0, new SubMeshDescriptor(0, sewn.S0));
            mesh.SetSubMesh(Lod1, new SubMeshDescriptor(sewn.S0, sewn.End - sewn.S0));
            mesh.SetSubMesh(Shadow, new SubMeshDescriptor(sewn.End, casters));
            return mesh;
        }
    }
}
