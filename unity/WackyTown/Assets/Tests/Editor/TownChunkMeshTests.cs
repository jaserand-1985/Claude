using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Game;
using WackyTown.Plush;
using WackyTown.Town;

namespace WackyTown.Tests
{
    // Checks each town chunk's Unity mesh against the sewn geometry it is made from: the vertices (positions, normals, colours and
    // the panel data in the UV channels), the triangles, and the three submesh runs at the index counts town.js's build gives.
    // The town is mirrored into Unity's frame (see TownFrame), so the expected positions, normals and triangles are the mirrored ones.
    // Colours are stored at eight bits in a mesh, so they are compared to within one step of that. The town's chunk geometry is
    // never tinted, which the mesh does not carry, so the test checks that too.
    public class TownChunkMeshTests
    {
        const int ChunkCount = 49;   // the chunks town.js's build makes at seed 7, as the geometry check prints them
        const float ColourStep = 1f / 255f;

        [Test]
        public void EveryChunkMeshCarriesItsSewnGeometry()
        {
            var town = new TownBuilder(new TownLayout(), 7);
            town.Build();

            int meshes = 0;
            foreach (TownChunk c in town.Chunks.All)
            {
                TownSewn sewn = c.Sew();
                Mesh mesh = TownChunkMesh.Build(sewn, "chunk " + c.Key);
                if (sewn.End == 0)
                {
                    Assert.IsNull(mesh, "chunk " + c.Key + " is empty, so it has no mesh");
                    continue;
                }
                Assert.IsNotNull(mesh, "chunk " + c.Key + " mesh");
                meshes++;
                CheckChunk(c.Key, sewn, mesh);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            Assert.AreEqual(ChunkCount, meshes, "chunks with a mesh");
        }

        static void CheckChunk(int key, TownSewn sewn, Mesh mesh)
        {
            string where = "chunk " + key;
            PlushMesh m = PlushMesh.From(sewn.All).MirrorZ(false);
            int n = m.VertexCount;
            Assert.AreEqual(n, mesh.vertexCount, where + " vertex count");

            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Color[] colours = mesh.colors;
            var st = new List<Vector2>();
            var size = new List<Vector2>();
            var fab = new List<Vector4>();
            var pat = new List<Vector4>();
            mesh.GetUVs(0, st);
            mesh.GetUVs(1, size);
            mesh.GetUVs(2, fab);
            mesh.GetUVs(3, pat);

            for (int v = 0; v < n; v++)
            {
                if (m.Tint[v] != 0) Assert.Fail(where + " vertex " + v + " is tinted");
                if (!Same(vertices[v], m.Pos, v * 3)) Assert.Fail(where + " vertex " + v + " position");
                if (!Same(normals[v], m.Nrm, v * 3)) Assert.Fail(where + " vertex " + v + " normal");
                if (!NearColour(colours[v], m.Col, v * 3)) Assert.Fail(where + " vertex " + v + " colour");
                if (st[v].x != (float)m.St[v * 2] || st[v].y != (float)m.St[v * 2 + 1]) Assert.Fail(where + " vertex " + v + " panel coordinates");
                if (size[v].x != (float)m.Pan[v * 2] || size[v].y != (float)m.Pan[v * 2 + 1]) Assert.Fail(where + " vertex " + v + " panel size");
                if (!Same(fab[v], m.Fab, v * 4)) Assert.Fail(where + " vertex " + v + " fabric");
                if (!Same(pat[v], m.Pat, v * 4)) Assert.Fail(where + " vertex " + v + " pattern");
            }

            Assert.AreEqual(3, mesh.subMeshCount, where + " submeshes");
            // the three runs are disjoint: LOD0 [0, S0), LOD1 [S0, End) and the shadow casters' copy [End, End + S1 - S0)
            CheckRun(where, mesh, TownChunkMesh.Lod0, m.Idx, 0, sewn.S0, 0);
            CheckRun(where, mesh, TownChunkMesh.Lod1, m.Idx, sewn.S0, sewn.End, sewn.S0);
            CheckRun(where, mesh, TownChunkMesh.Shadow, m.Idx, sewn.S0, sewn.S1, sewn.End);
        }

        // The submesh starts at the given index in the mesh, and its indices are the same as the sewn triangles' indices in [from, to).
        static void CheckRun(string where, Mesh mesh, int submesh, int[] idx, int from, int to, int start)
        {
            SubMeshDescriptor d = mesh.GetSubMesh(submesh);
            Assert.AreEqual(start, d.indexStart, where + " submesh " + submesh + " start");
            Assert.AreEqual(to - from, d.indexCount, where + " submesh " + submesh + " count");
            int[] got = mesh.GetIndices(submesh);
            Assert.AreEqual(to - from, got.Length, where + " submesh " + submesh + " index count");
            for (int i = 0; i < got.Length; i++)
            {
                if (got[i] != idx[from + i]) Assert.Fail(where + " submesh " + submesh + " index " + i);
            }
        }

        // Exact comparisons: a mesh stores positions, normals and panel data as the floats they are converted to.
        static bool Same(Vector3 a, double[] values, int i)
        {
            return a.x == (float)values[i] && a.y == (float)values[i + 1] && a.z == (float)values[i + 2];
        }

        static bool Same(Vector4 a, double[] values, int i)
        {
            return a.x == (float)values[i] && a.y == (float)values[i + 1] && a.z == (float)values[i + 2] && a.w == (float)values[i + 3];
        }

        static bool NearColour(Color a, double[] values, int i)
        {
            return Mathf.Abs(a.r - (float)values[i]) <= ColourStep
                && Mathf.Abs(a.g - (float)values[i + 1]) <= ColourStep
                && Mathf.Abs(a.b - (float)values[i + 2]) <= ColourStep;
        }
    }
}
