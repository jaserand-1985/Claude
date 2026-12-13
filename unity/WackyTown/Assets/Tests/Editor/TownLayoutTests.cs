using NUnit.Framework;
using WackyTown.Town;

namespace WackyTown.Tests
{
    // Checks the town's grid, roads and ground (Town/TownLayout.cs) against town.js: the block types, the river, the park,
    // the roads and their bridges, the ground under a point, the features that stand on it (the bridges, the ramps, the pond
    // and the jump hill), and the traffic lights. TownCheck.cs (TrackCheck --town) prints
    // the whole layout, and tools/town/dump_town_js.mjs prints the same lines from town.js.
    [TestFixture]
    public class TownLayoutTests
    {
        [Test]
        public void TheBlocksHaveTheirTypesAndTheRiverRunsAcrossRowSix()
        {
            var layout = new TownLayout();
            Assert.AreEqual("river", layout.Cell(0, 6).Type);
            Assert.AreEqual("river", layout.Cell(6, 6).Type);
            Assert.AreEqual("plaza", layout.Cell(4, 4).Type);
            Assert.AreEqual("park", layout.Cell(6, 2).Type);
            Assert.AreEqual("down", layout.Cell(5, 5).Type, "the middle block is down town");
            Assert.AreEqual("sub", layout.Cell(0, 0).Type, "a corner block is in the suburbs");
        }

        [Test]
        public void RoadsRunAlongTheBlockEdges()
        {
            var layout = new TownLayout();
            Assert.AreEqual("road", layout.GroundAt(0, 0).Type, "a junction");
            Assert.AreEqual("road", layout.GroundAt(30, 0).Type, "a road along x, between two junctions");
            Assert.AreEqual("walk", layout.GroundAt(30, 30).Type, "the middle of a block is a walk");
            Assert.AreEqual(0, layout.GroundAt(30, 0).H, 1e-12);
            Assert.AreEqual(TownLayout.CURB, layout.GroundAt(30, 30).H, 1e-12);
        }

        [Test]
        public void TheRiverRunsAcrossTheTownBetweenRowSixAndRowSeven()
        {
            var layout = new TownLayout();
            TownGround water = layout.GroundAt(-100, 90);
            Assert.AreEqual("water", water.Type);
            Assert.AreEqual(TownLayout.WaterY - 2, water.H, 1e-12);
            Assert.AreEqual("road", layout.GroundAt(-100, 60).Type, "the road runs along the river's south bank");
            Assert.AreEqual("walk", layout.GroundAt(-100, 66).Type, "the verge between that road and the river is a walk");
        }

        [Test]
        public void TheParkIsGrassBetweenItsPaths()
        {
            var layout = new TownLayout();
            TownGround park = layout.GroundAt(90, -150);
            Assert.AreEqual("grass", park.Type);
            Assert.AreEqual(TownLayout.CURB, park.H, 1e-12);
        }

        [Test]
        public void TheEdgeOfTheTownIsGrass()
        {
            var layout = new TownLayout();
            Assert.AreEqual("grass", layout.GroundAt(400, 0).Type);
            Assert.AreEqual("grass", layout.GroundAt(0, -400).Type);
        }

        [Test]
        public void EveryRoadIsBetweenTwoNeighbouringJunctions()
        {
            var layout = new TownLayout();
            TownSegment road = layout.SegBetween(5, 5, 6, 5);
            Assert.IsNotNull(road, "the road between two junctions along x");
            Assert.AreEqual("x", road.Axis);
            Assert.IsNull(layout.SegBetween(7, 2, 7, 3), "the park's inside has no road");
        }

        [Test]
        public void TheBridgesAreOnlyInColumnsTwoFiveAndEight()
        {
            var layout = new TownLayout();
            int bridges = 0;
            foreach (TownSegment s in layout.Segments)
            {
                if (!s.Bridge) continue;
                bridges++;
                Assert.AreEqual("z", s.Axis);
                Assert.IsTrue(s.A.I == 2 || s.A.I == 5 || s.A.I == 8, "a bridge in column " + s.A.I);
                Assert.AreEqual(TownLayout.RiverRow, s.A.J);
            }
            Assert.AreEqual(3, bridges);
        }

        [Test]
        public void TheTrafficLightsCycleEveryEighteenSeconds()
        {
            var layout = new TownLayout();
            TownNode junction = layout.NearestNode(0, 0); // a junction with four roads
            Assert.AreEqual(4, junction.Deg);
            int green = 0, steps = 0;
            for (double t = 0; t < 18; t += 0.01)
            {
                if (TownLayout.Signal(junction, "x", t) == "g") green++;
                steps++;
            }
            // 7.5 seconds of green in every 18
            Assert.AreEqual(7.5 / 18, (double)green / steps, 0.01);
        }

        [Test]
        public void TheFeaturesAreThereOnceTheGroundFeaturesAreAdded()
        {
            var layout = new TownLayout();
            Assert.AreEqual("road", layout.GroundAt(0, 90).Type, "before the build, the bridge's place is the road along the grid");
            layout.AddGroundFeatures();
            Assert.AreEqual(8, layout.Features.Count, "three bridges, the pond, the jump hill and three ramps");
            Assert.AreEqual("bridge", layout.Features[0].Type);
            Assert.AreEqual("pond", layout.Features[3].Type);
            Assert.AreEqual("hill", layout.Features[4].Type);
            Assert.AreEqual("ramp", layout.Features[5].Type);
            layout.AddGroundFeatures();
            Assert.AreEqual(8, layout.Features.Count, "a second call adds nothing");
        }

        [Test]
        public void ABridgeArchesOverTheRiverAtItsMiddle()
        {
            var layout = new TownLayout();
            layout.AddGroundFeatures();
            TownGround middle = layout.GroundAt(0, 90);
            Assert.AreEqual("bridge", middle.Type);
            Assert.AreEqual(2.6, middle.H, 1e-9);
            Assert.AreEqual("water", layout.GroundAt(30, 90).Type, "beside the bridge the river is still water");
        }

        [Test]
        public void ThePondIsWaterInThePark()
        {
            var layout = new TownLayout();
            layout.AddGroundFeatures();
            TownGround pond = layout.GroundAt(144, -96);
            Assert.AreEqual("pond", pond.Type);
            Assert.AreEqual(TownLayout.CURB + 0.15, pond.H, 1e-12);
            Assert.AreEqual("grass", layout.GroundAt(120, -120).Type, "the park away from the pond and the hill is grass");
        }

        [Test]
        public void TheJumpHillIsAMoundInThePark()
        {
            var layout = new TownLayout();
            layout.AddGroundFeatures();
            TownGround top = layout.GroundAt(94, -144);
            Assert.AreEqual("hill", top.Type);
            Assert.AreEqual(TownLayout.CURB + 3.6, top.H, 1e-9);
        }

        [Test]
        public void ARampRisesAlongItsRun()
        {
            var layout = new TownLayout();
            layout.AddGroundFeatures();
            TownGround halfway = layout.GroundAt(-60, 69);
            Assert.AreEqual("ramp", halfway.Type);
            Assert.AreEqual(0.05 + 0.5 * 2.8, halfway.H, 1e-9, "half way up a 7 m run to 2.8 m");
        }
    }
}
