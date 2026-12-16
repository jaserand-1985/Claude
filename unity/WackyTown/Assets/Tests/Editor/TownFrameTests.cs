using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;
using WackyTown.Plush;
using WackyTown.Town;

namespace WackyTown.Tests
{
    // The town is mirrored into Unity's frame as the stunt track is (see TownFrame): z is negated, and each triangle is turned
    // round, so that every triangle faces the side it faces in the game. These tests check the mirror on the town's own geometry,
    // the matrices of its copies, and that TownView builds the whole town.
    public class TownFrameTests
    {
        const float Tolerance = 1e-5f;
        const int ChunkCount = 49;   // the chunks town.js's build makes at seed 7 (see TownChunkMeshTests)
        const int ModelCount = 7;    // the instanced models of TownModels.Build

        [Test]
        public void MirrorKeepsEachTriangleFacingItsGameSide()
        {
            var town = new TownBuilder(new TownLayout(), 7);
            town.Build();

            int triangles = 0;
            foreach (TownChunk c in town.Chunks.All)
            {
                TownSewn sewn = c.Sew();
                if (sewn.End == 0) continue;
                triangles += CheckMirror(PlushMesh.From(sewn.All), "chunk " + c.Key);
            }
            foreach (TownModel model in TownModels.Build())
                triangles += CheckMirror(PlushMesh.From(model.Geometry), "model " + model.Name);
            foreach (TownWheel wheel in town.Wheels)
            {
                triangles += CheckMirror(PlushMesh.From(wheel.Near), "wheel near");
                triangles += CheckMirror(PlushMesh.From(wheel.Far), "wheel far");
                triangles += CheckMirror(PlushMesh.From(wheel.Gondola), "gondola");
            }
            Assert.Greater(triangles, 0, "triangles checked");
        }

        // The mirror keeps each triangle's facing: the front (cross(b - a, c - a)) faces out against the vertex normals in the mirrored
        // mesh exactly when it does in the game's mesh. Returns the number of triangles checked.
        static int CheckMirror(PlushMesh m, string where)
        {
            PlushMesh mirrored = m.MirrorZ(false);
            Assert.AreEqual(m.TriangleCount, mirrored.TriangleCount, where + " triangle count");
            for (int t = 0; t < m.TriangleCount; t++)
            {
                if (Facing(m, t) != Facing(mirrored, t)) Assert.Fail(where + " triangle " + t + " faces the other way after the mirror");
            }
            return m.TriangleCount;
        }

        // The sign of a triangle's front against the sum of its vertices' normals: 1 when the front faces out, -1 when it faces in,
        // and 0 when the triangle is degenerate.
        static int Facing(PlushMesh m, int t)
        {
            int a = m.Idx[t * 3], b = m.Idx[t * 3 + 1], c = m.Idx[t * 3 + 2];
            double ux = m.Pos[b * 3] - m.Pos[a * 3], uy = m.Pos[b * 3 + 1] - m.Pos[a * 3 + 1], uz = m.Pos[b * 3 + 2] - m.Pos[a * 3 + 2];
            double vx = m.Pos[c * 3] - m.Pos[a * 3], vy = m.Pos[c * 3 + 1] - m.Pos[a * 3 + 1], vz = m.Pos[c * 3 + 2] - m.Pos[a * 3 + 2];
            double fx = uy * vz - uz * vy, fy = uz * vx - ux * vz, fz = ux * vy - uy * vx;
            double nx = m.Nrm[a * 3] + m.Nrm[b * 3] + m.Nrm[c * 3];
            double ny = m.Nrm[a * 3 + 1] + m.Nrm[b * 3 + 1] + m.Nrm[c * 3 + 1];
            double nz = m.Nrm[a * 3 + 2] + m.Nrm[b * 3 + 2] + m.Nrm[c * 3 + 2];
            double d = fx * nx + fy * ny + fz * nz;
            return d > 0 ? 1 : (d < 0 ? -1 : 0);
        }

        // A game matrix becomes its mirror image, S M S: the translation's z changes sign, and a turn about y turns the other way.
        [Test]
        public void MatrixBecomesItsMirrorImage()
        {
            double[] game = PlushMath.TRS(1.5, 2.0, -3.0, 0.5, 0, 0, 2.0);
            Matrix4x4 expected = Matrix4x4.TRS(new Vector3(1.5f, 2f, 3f), Quaternion.Euler(0f, -0.5f * Mathf.Rad2Deg, 0f), Vector3.one * 2f);
            Matrix4x4 actual = TownFrame.ToMatrix(game);
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                    Assert.AreEqual(expected[row, col], actual[row, col], Tolerance, "row " + row + " column " + col);
            }
        }

        // TownView builds every chunk, every instanced model and every ferris wheel, and sets the contact shadows' transform. Once the
        // view is released, the contact shadows are off again.
        [Test]
        public void TownViewBuildsTheWholeTown()
        {
            var town = new TownBuilder(new TownLayout(), 7);
            town.Build();

            GameObject go = new GameObject("Town view test");
            TownView view = null;
            try
            {
                view = go.AddComponent<TownView>();
                view.Build();
                Assert.AreEqual(ChunkCount, view.ChunkCount, "chunk meshes");
                Assert.AreEqual(ModelCount, view.ModelCount, "instanced models");
                Assert.AreEqual(town.Wheels.Count, view.WheelCount, "ferris wheels");
                Assert.AreEqual(TrafficView.CarCount + 18, view.TrafficCount, "town pool and 18 through cars");
                Vector4 xform = Shader.GetGlobalVector("_TownAoXform");
                Assert.AreEqual((float)TownAoMap.Offset, xform.x, Tolerance, "contact shadow origin");
                Assert.AreEqual((float)(1.0 / TownAoMap.Span), xform.z, Tolerance, "contact shadow scale");
            }
            finally
            {
                // In Play mode OnDestroy releases the view. In Edit mode Unity sends OnDestroy only to [ExecuteAlways] scripts, so the
                // test releases the view itself, as OnDestroy would, before destroying it.
                if (view != null) view.Release();
                UnityEngine.Object.DestroyImmediate(go);
            }
            Assert.AreEqual(0f, Shader.GetGlobalVector("_TownAoXform").z, 0f, "contact shadows off after the view is released");
        }
    }
}
