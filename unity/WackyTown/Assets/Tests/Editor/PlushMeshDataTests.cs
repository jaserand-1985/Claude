using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;
using WackyTown.Plush;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    // Checks that each plush mesh carries its panel data in the UV channels, the way PlushCar.ToMesh sets them and the fabric
    // shader reads them: UV0 the panel coordinates, UV1 the panel's size, UV2 the fabric, pattern, scale times 16 and seam, and
    // UV3 the pattern's four parameters. The values must be the ones PlushMesh holds, which are the ones fabric.js gives.
    public class PlushMeshDataTests
    {
        static readonly string[] Models = { "jumper", "zippy", "police", "sedan", "van", "bus", "sundae", "hotdog" };

        // The road's own panel data (RoadMesh), which TrackView passes to the same UV channels.
        [Test]
        public void TheRoadCarriesItsPanelData()
        {
            TrackFile file = TrackLibrary.LoadTracks();
            TrackData data = Array.Find(file.tracks, t => t.id == "loom");
            TrackPath path = TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
            RoadMesh road = RoadMesh.Build(path, StuntPalette.For("loom"));

            int n = road.VertexCount;
            Assert.AreEqual(2 * n, road.St.Count, "road panel coordinates");
            Assert.AreEqual(2 * n, road.Pan.Count, "road panel sizes");
            Assert.AreEqual(4 * n, road.Fab.Count, "road fabrics");
            Assert.AreEqual(4 * n, road.Pat.Count, "road patterns");

            // the first vertex is the road's own slab at the first sample: cord (2), the road pattern (8), scale 1.4 (22 sixteenths),
            // no seam, and the road's pattern parameters (a dashed centre line)
            Assert.AreEqual(2, road.Fab[0], "road fabric");
            Assert.AreEqual(8, road.Fab[1], "road pattern");
            Assert.AreEqual(22, road.Fab[2], "road scale");
            Assert.AreEqual(0, road.Fab[3], "road seam");
            Assert.AreEqual(1, road.Pat[2], "road centre line");
        }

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
