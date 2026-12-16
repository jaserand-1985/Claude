using NUnit.Framework;
using WackyTown.Driving;
using WackyTown.Game;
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
        public void OpposingTrafficWaitsThroughTheClearanceInterval()
        {
            var j=new TownLayout().NearestNode(0,0);
            j.Phase=0;
            Assert.AreEqual("g",TownLayout.Signal(j,"x",5.99));
            Assert.AreEqual("a",TownLayout.Signal(j,"x",6));
            Assert.AreEqual("r",TownLayout.Signal(j,"x",8));
            Assert.AreEqual("r",TownLayout.Signal(j,"z",8.99));
            Assert.AreEqual("g",TownLayout.Signal(j,"z",9));
            for(int i=0;i<1800;i++)
            {
                double t=i*.01;
                if(TownLayout.Signal(j,"x",t)!="r") Assert.AreEqual("r",TownLayout.Signal(j,"z",t));
            }
        }

        [Test]
        public void TrafficStopsBehindTheLineAndRestartsInOrder()
        {
            var map=new TownLayout();
            var traffic=new Traffic(map,new TownBuilder(map,7),()=>.5,2);
            var dyn=new System.Collections.Generic.List<Body>();
            var j=map.NearestNode(0,0);
            j.Phase=0;
            var lead=traffic.Cars[0];var second=traffic.Cars[1];
            foreach(var c in traffic.Cars)
            {
                c.State="drive";
                c.A=map.NearestNode(-60,0);c.B=j;c.C=map.NearestNode(60,0);
                c.LaneLen=48;c.Speed=10;
                c.S=c==lead?31:17;
                c.Heading=System.Math.PI/2;
                c.Pos.Set(-54+c.S,0,3);
            }
            for(int i=0;i<179;i++)
            {
                traffic.Update(.05,9+i*.05,0,0,false,dyn);
                Assert.LessOrEqual(lead.Pos.X+lead.L*.5,-10);
                Assert.Greater(lead.Pos.X-second.Pos.X,(lead.L+second.L)*.5);
            }
            Assert.AreEqual(0,lead.Speed,.02);
            Assert.AreEqual(0,second.Speed,.04);
            for(int i=0;i<65;i++) traffic.Update(.05,18+i*.05,0,0,false,dyn);
            Assert.Greater(lead.Pos.X,0);
            Assert.Greater(second.Pos.X,-17);
        }

        [Test]
        public void ThroughTrafficAlsoObeysTownSignals()
        {
            var map=new TownLayout();
            map.WestGround=(x,z)=>new TownGround(WestRoute.Grade(-x),"road");
            var traffic=new Traffic(map,new TownBuilder(map,7),()=>.5,1);
            var dyn=new System.Collections.Generic.List<Body>();
            var car=traffic.Cars[1];
            traffic.Cars.Clear();
            traffic.Cars.Add(car);
            car.State="drive";car.Speed=10;car.Cruise=13;car.S=0;
            var junction=map.NearestNode(-300,0);
            Assert.GreaterOrEqual(junction.Deg,3);
            junction.Phase=0;
            for(int i=0;i<6000;i++)
            {
                traffic.Update(.05,10,-480,0,false,dyn);
                if(car.Pos.X> -320 && car.Pos.Z>0 && car.Speed<.1) break;
            }
            Assert.That(car.Pos.X+car.L*.5,Is.InRange(-312.0,-310.0));
            for(int i=0;i<80;i++) traffic.Update(.05,1,-480,0,false,dyn);
            Assert.Greater(car.Pos.X,-300);
        }

        [Test]
        public void RainSnowAndTunnels()
        {
            Assert.AreEqual(1,DriveWeather.Grip(0,455),.001);
            Assert.AreEqual(.79,DriveWeather.Grip(1,0),.001);
            Assert.AreEqual(.58,DriveWeather.Grip(1,422),.001);
            Assert.IsTrue(DriveWeather.InTunnel(-60,612));
            Assert.IsFalse(DriveWeather.InTunnel(-60,525));
            Assert.AreEqual(0,DriveWeather.Storm(0));
            Assert.AreEqual(1,DriveWeather.Storm(140));
            Assert.AreEqual(0,DriveWeather.Storm(254));
            Assert.AreEqual(DriveWeather.Day(0),DriveWeather.Day(720));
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
            // Six seconds green, two amber, one all-red before cross traffic starts.
            Assert.AreEqual(6.0 / 18, (double)green / steps, 0.01);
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
