using NUnit.Framework;
using WackyTown.Plush;

namespace WackyTown.Tests
{
    // Checks the plush car models against the numbers the three.js code gives for each one (the same counts as
    // unity/tools/plush/compare_car.mjs reports): the vertex and triangle counts, no triangle facing inwards once the mesh
    // is turned into Unity's frame, and the degenerate triangles (the ball poles and the cone tip).
    public class CarModelsTests
    {
        [Test]
        public void EveryPortedModelHasTheCountsThreeJsGives()
        {
            AssertModel("jumper", 2395, 2063, 96);
            AssertModel("zippy", 2565, 2240, 80);
            AssertModel("police", 2675, 2454, 112);
            AssertModel("sedan", 2313, 1952, 80);
            AssertModel("van", 2328, 1980, 80);
            AssertModel("bus", 2172, 1772, 80);
            AssertModel("sundae", 2942, 2876, 156);
            AssertModel("hotdog", 3201, 3074, 104);
        }

        [Test]
        public void TheWheelHasTheCountsThreeJsGives()
        {
            PlushMesh wheel = PlushMesh.From(CarModels.Wheel());
            Assert.AreEqual(122, wheel.VertexCount, "wheel vertices");
            Assert.AreEqual(168, wheel.TriangleCount, "wheel triangles");
        }

        static void AssertModel(string model, int vertices, int triangles, int degenerate)
        {
            Assert.IsTrue(CarModels.IsPorted(model), model + " is ported");
            string colour = CarModels.DefaultColour(model);
            CarModels.Built car = CarModels.Build(model, colour, true, false);
            PlushMesh mesh = PlushMesh.From(car.Body, PlushMath.LinearFromHex(colour)).InUnityFrame(true);
            Assert.AreEqual(vertices, mesh.VertexCount, model + ": vertices");
            Assert.AreEqual(triangles, mesh.TriangleCount, model + ": triangles");
            Assert.AreEqual(0, mesh.Inward(false), model + ": triangles facing inwards after the turn");
            Assert.AreEqual(degenerate, mesh.Degenerate(), model + ": degenerate triangles");
        }
    }
}
