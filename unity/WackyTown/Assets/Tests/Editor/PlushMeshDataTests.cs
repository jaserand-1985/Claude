using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;
using WackyTown.Plush;

namespace WackyTown.Tests
{
    // Checks that each plush mesh carries its panel data in the UV channels, the way PlushCar.ToMesh sets them and the fabric
    // shader reads them: UV0 the panel coordinates, UV1 the panel's size, UV2 the fabric, pattern, scale times 16 and seam, and
    // UV3 the pattern's four parameters. The values must be the ones PlushMesh holds, which are the ones fabric.js gives.
    public class PlushMeshDataTests
    {
        static readonly string[] Models = { "jumper", "zippy", "police", "sedan", "van", "bus", "sundae", "hotdog" };

        [Test]
        public void EveryPortedModelCarriesItsPanelData()
        {
            foreach (string model in Models)
            {
                string colour = CarModels.DefaultColour(model);
                CarModels.Built car = CarModels.Build(model, colour, true, false);
                PlushMesh mesh = PlushMesh.From(car.Body, PlushMath.LinearFromHex(colour)).InUnityFrame(true);
                AssertPanelData(mesh, model);
            }
        }

        [Test]
        public void TheWheelCarriesItsPanelData()
        {
            AssertPanelData(PlushMesh.From(CarModels.Wheel()), "wheel");
        }

        static void AssertPanelData(PlushMesh plush, string name)
        {
            Mesh mesh = PlushCar.ToMesh(plush, name);
            int n = plush.VertexCount;

            var st = new List<Vector2>();
            var panel = new List<Vector2>();
            var fabric = new List<Vector4>();
            var pattern = new List<Vector4>();
            mesh.GetUVs(0, st);
            mesh.GetUVs(1, panel);
            mesh.GetUVs(2, fabric);
            mesh.GetUVs(3, pattern);

            Assert.AreEqual(n, mesh.vertexCount, name + ": vertices");
            Assert.AreEqual(n, st.Count, name + ": panel coordinates");
            Assert.AreEqual(n, panel.Count, name + ": panel sizes");
            Assert.AreEqual(n, fabric.Count, name + ": fabrics");
            Assert.AreEqual(n, pattern.Count, name + ": patterns");

            // the values are single precision in Unity, so a tolerance of 1e-4 covers the rounding
            for (int v = 0; v < n; v++)
            {
                for (int k = 0; k < 2; k++)
                {
                    Assert.AreEqual(plush.St[v * 2 + k], st[v][k], 1e-4, name + ": panel coordinates of vertex " + v);
                    Assert.AreEqual(plush.Pan[v * 2 + k], panel[v][k], 1e-4, name + ": panel size of vertex " + v);
                }
                for (int k = 0; k < 4; k++)
                {
                    Assert.AreEqual(plush.Fab[v * 4 + k], fabric[v][k], 1e-4, name + ": fabric of vertex " + v);
                    Assert.AreEqual(plush.Pat[v * 4 + k], pattern[v][k], 1e-4, name + ": pattern of vertex " + v);
                }
            }
        }
    }
}
