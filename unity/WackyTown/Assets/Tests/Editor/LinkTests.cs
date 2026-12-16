using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools;
using WackyTown.Driving;
using WackyTown.Game;
using WackyTown.Town;
using static WackyTown.Town.WestRoute;

namespace WackyTown.Tests
{
    public sealed class LinkTests
    {
        [TestCase("jumper","jump")]
        [TestCase("zippy","nitro")]
        [TestCase("hotdog","grip")]
        [TestCase("sundae","shock")]
        public void TrackSpecial(string type, string kind)
        {
            var race = new StuntRace(RaceTestTracks.Path("loom"), StuntCourses.Find("loom"),
                RaceKind.Race, type, 2, ()=>.45, new MemoryGameStore());
            Assert.IsFalse(race.PressAbility());
            for (int i=0; i<217; i++) race.Advance(StuntRace.FixedStep);
            var a = race.Player.Car.Abil;
            Assert.AreEqual(1,a.Meter);
            Assert.IsTrue(race.PressAbility());
            race.Advance(StuntRace.FixedStep);
            Assert.IsTrue(race.PlayerCarEvents.Exists(e=>e.T=="ability" && e.Kind==kind));
            Assert.IsFalse(race.PressAbility());
            if (kind=="shock") Assert.IsFalse(race.Racers[3].Car.OnGround);
            if (kind=="jump") Assert.IsFalse(race.Player.Rider.Grounded);
            if (kind=="nitro" || kind=="grip")
            {
                double first = a.Meter;
                for (int i=0;i<60;i++) race.Advance(StuntRace.FixedStep);
                Assert.That(a.Meter,Is.InRange(.4,.85));
                Assert.Less(a.Meter,first);
                race.Player.Car.AbilityTick(a.Active);
            }
            Assert.Less(a.Meter,.01);
            race.Player.Car.AbilityTick(20);
            Assert.AreEqual(1,a.Meter);
        }

        [Test]
        public void UpgradedPartialNitro()
        {
            var car = new Car("zippy",null,2,()=>.5);
            car.Abil.Lvl=3;
            car.Abil.Charge=.4;
            Assert.IsTrue(car.UseAbility());
            Assert.AreEqual(.4,car.Abil.Meter,.00001);
            car.AbilityTick(.2*2.6*1.3);
            Assert.AreEqual(.2,car.Abil.Meter,.00001);
        }

        [Test]
        public void BothLanesAndVillageWalks()
        {
            var layout = new TownLayout();
            layout.WestGround=(x,z)=>new TownGround(Grade(-x),Street(-x,z)?"road":"grass");
            var town = new TownBuilder(layout,7);
            town.Build();
            var rng = new Random(44);
            var traffic = new Traffic(layout,town,rng.NextDouble,34);
            traffic.Reset(-500,0);
            var others = new List<Body>();
            bool east=false, west=false, village=false;
            var lead=traffic.Cars[34];
            double peak=0, low=2000;
            for (int i=0;i<3300;i++)
            {
                traffic.Update(.1,i*.1,-600,0,false,others);
                foreach (var c in traffic.Cars)
                {
                    if (c.Phase!="pass" || c.State!="drive") continue;
                    double u=-c.Pos.X;
                    if (c==lead) { peak=Math.Max(peak,u); low=Math.Min(low,u); }
                    if (u<310) continue;
                    Assert.IsTrue(Street(u,c.Pos.Z));
                    Assert.AreEqual(Grade(u),c.Pos.Y,.01);
                    if (u>1050) village |= Math.Abs(c.Pos.Z)>40;
                    else if (c.Vel.X < -1) west |= c.Pos.Z < Center(u);
                    else if (c.Vel.X > 1) east |= c.Pos.Z > Center(u);
                }
            }
            Assert.IsTrue(east && west && village && peak>1230 && low<258,$"{east} {west} {village} {low}..{peak}");
            traffic.PassClosed=true;
            traffic.Reset(-1100,0);
            Assert.IsTrue(traffic.Cars.TrueForAll(c=>c.State=="off"));
            var folk=new Townsfolk(layout,town,rng.NextDouble,60);
            folk.Reset(-620,0);
            var approach = new List<IDanger>();
            for(int u=620;u<=1152;u++) folk.Update(.05,-u,Center(u),approach);
            foreach (var block in folk.Sidewalks.FindAll(s=>s.Cx<-1056))
                Assert.AreEqual(10,folk.People.FindAll(p=>p.State=="walk" && p.Ring==block).Count);
            Assert.AreEqual(6,folk.Sidewalks.FindAll(s=>s.Cx<-1056).Count);
            var dangers=new List<IDanger>();
            for (int i=0;i<1800;i++)
            {
                folk.Update(.1,-1152,0,dangers);
                foreach (var p in folk.People)
                    if (p.State=="walk" && (Street(-p.X,p.Z) || p.Y<4.15))
                        Assert.Fail($"Walker off sidewalk {p.X} {p.Y} {p.Z}");
            }
            Assert.Greater(folk.People.FindAll(p=>p.State=="walk").Count,30);
        }

        sealed class Grid : ITownRaceGame
        {
            public TownLayout layout;
            public TownBuilder town;
            public readonly List<Car> cars = new List<Car>();
            public RaceResult result;
            public Car AddCar(string type, CarSpec spec)
            {
                var car=new Car(type,spec,2,()=>.5);
                car.Bind(layout,town);
                cars.Add(car);
                return car;
            }
            public ITownSound Sounds => null;
            public void RemoveCar(Car car) => cars.Remove(car);
            public void ShowResults(RaceResult value) => result=value;
            public void ResetChase(Car car) {}
            public void Big(string text,string tone) {}
            public void SetInputEnabled(bool on) {}
            public void Sparkle(double x,double y,double z,int n,string colour) {}
        }

        [UnityTest]
        public IEnumerator BothDirectionsWithRivalsAndAgainstClock()
        {
            yield return new EnterPlayMode();
            var layout = new TownLayout();
            using(var pass = new WestPass(layout))
            {
                var town = new TownBuilder(layout,7);
                town.Build();
                pass.Build(town);
                var store = new MemoryGameStore();
                foreach (string id in new[]{"pine-express","summit-return"})
                foreach (var kind in new[]{RaceKind.Race,RaceKind.Clock})
                using (var ride=new NativeRide(layout,town,null))
                {
                    ride.AddWestPass(pass.Data);
                    var course=TownCourses.Find(id);
                    var grid=new Grid{layout=layout,town=town};
                    var player=grid.AddCar("jumper",null);
                    var race=new TownRace(course,kind,player,layout,new Nav(layout,town),
                        new List<IDanger>(),grid,store);
                    race.Start();
                    Assert.Greater(race.Length,900);
                    Assert.AreEqual(kind==RaceKind.Race ? 4 : 1,race.Racers.Count);
                    int dir = course.PassDirection;
                    const double dt=1.0/60;
                    for(int i=0;i<5400;i++)
                    {
                        race.Update(dt);
                        if (race.Started && !race.Over)
                        {
                            double u=-player.Pos.X;
                            double aim=Math.Atan2(-dir*12,Center(u+dir*12)+2.65*dir-player.Pos.Z);
                            player.Steer=Math.Max(-1,Math.Min(1,2.7*Math.Sin(aim-player.Heading)));
                            player.Throttle=Math.Max(0,Math.Min(1,(23-player.Speed)*.35));
                        }
                        else {player.Throttle=0; player.Brake=player.Speed>1?.7:0;}
                        ride.Step(grid.cars,dt);
                        if (grid.result!=null && race.Finished==race.Racers.Count) break;
                    }
                    foreach (var r in race.Racers)
                        UnityEngine.Debug.Log($"[Link] {id} {kind} {r.Name} gates={r.Cp} t={r.Time:F2} x={r.Car.Pos.X:F1} dmg={r.Car.Dmg:F2} placements={r.Car.Placement}");
                    Assert.AreEqual(race.Racers.Count,race.Finished,id);
                    Assert.IsFalse(race.Failed,id);
                    Assert.NotNull(grid.result);
                    Assert.Greater(grid.result.Earned,0);
                    Assert.NotNull(grid.result.Best);
                }
            }
        }

        [UnityTest]
        public IEnumerator CoastThroughDrive()
        {
            yield return new EnterPlayMode();
            var layout=new TownLayout();
            using(var valley=new EastValley(layout))
            {
                var town=new TownBuilder(layout,7);
                town.Build();
                valley.Build(town);
                var map=new Minimap(layout,town.Landmarks);
                Assert.Greater(map.Current.W-(map.Current.Ox+CanyonRoute.Last)*Minimap.K,100);
                foreach(int x in new[]{964,1372})
                    Assert.Less(valley.Height(x,valley.Center(x)),-2);
                for(int x=306;x<=1776;x++)
                foreach(int lane in new[]{-5,0,5})
                {
                    var g=layout.GroundAt(x,valley.Center(x)+lane);
                    Assert.AreEqual("road",g.Type,$"x={x} lane={lane}");
                    Assert.AreEqual(valley.Grade(x),g.H,.016,$"x={x} lane={lane}");
                }
                var traffic=new Traffic(layout,town,new Random(42).NextDouble,34);
                traffic.Reset(0,0);
                var others=new List<Body>();
                bool outLane=false,backLane=false,pier=false;
                for(int n=0;n<650;n++)
                {
                    traffic.Update(.1,.1*n,1100,0,false,others);
                    foreach(var c in traffic.Cars)
                    {
                        if(c.Phase!="pass" || c.State!="drive" || c.Pos.X<620) continue;
                        if(!CanyonRoute.Road(c.Pos.X,c.Pos.Z)) Assert.Fail($"Off route {c.Pos.X} {c.Pos.Z}");
                        if(c.Pos.X>1650 && c.Pos.Z>42) pier=true;
                        if(c.Pos.X>905 && c.Pos.X<1010)
                        {
                            outLane |= c.Vel.X>0;
                            backLane |= c.Vel.X<0;
                        }
                    }
                }
                Assert.IsTrue(outLane && backLane && pier);
                foreach(string id in new[]{"sunset-sprint","ribbon-run"})
                foreach(var kind in new[]{RaceKind.Race,RaceKind.Clock})
                using(var world=new NativeRide(layout,town,null))
                {
                    world.AddLandscape(valley.Data);
                    world.AddCoast(valley.CoastData);
                    var grid=new Grid{layout=layout,town=town};
                    var car=grid.AddCar("jumper",null);
                    var course=TownCourses.Find(id);
                    var race=new TownRace(course,kind,car,layout,new Nav(layout,town),
                        new List<IDanger>(),grid,new MemoryGameStore());
                    race.Start();
                    int dir=-course.PassDirection;
                    const double dt=1.0/60;
                    for(int i=0;i<6100;i++)
                    {
                        race.Update(dt);
                        if(race.Started && !race.Over)
                        {
                            double aim=Math.Atan2(dir*12,valley.Center((float)car.Pos.X+dir*12)-dir*2.7-car.Pos.Z);
                            car.Steer=Math.Max(-1,Math.Min(1,2.7*Math.Sin(aim-car.Heading)));
                            car.Throttle=Math.Max(0,Math.Min(1,(23-car.Speed)*.35));
                        }
                        else {car.Throttle=0; car.Brake=car.Speed>1?.7:0;}
                        world.Step(grid.cars,dt);
                        if(grid.result!=null && race.Finished==race.Racers.Count) break;
                    }
                    foreach(var r in race.Racers)
                        UnityEngine.Debug.Log($"[Coast] {id} {kind} {r.Name} gates={r.Cp} time={r.Time:F2} x={r.Car.Pos.X:F1} dmg={r.Car.Dmg:F2} placements={r.Car.Placement}");
                    Assert.AreEqual(race.Racers.Count,race.Finished,id);
                    Assert.IsFalse(race.Failed,id);
                    Assert.AreEqual(0,car.Dmg,id);
                    Assert.Greater(grid.result.Earned,0);
                }
            }
        }

        [TestCase("auto",8006,"NVIDIA GeForce RTX 2060 SUPER","high")]
        [TestCase("auto",2048,"Desktop GPU","low")]
        [TestCase("auto",4096,"Desktop GPU","medium")]
        [TestCase("auto",0,"Unknown","medium")]
        [TestCase("low",8006,"NVIDIA GeForce RTX 2060 SUPER","low")]
        public void GraphicsTiers(string setting,int memory,string device,string expected)
        {
            Assert.AreEqual(expected,ScenicGraphics.Resolve(setting,memory,device));
        }

        [Test]
        public void HolidayTrafficAndWalksStayInTheirLanes()
        {
            var layout=new TownLayout();
            layout.HighGround=(x,z)=>new TownGround(HighRoute.Y(-z),"road");
            var town=new TownBuilder(layout,11);
            town.Build();
            var rng=new Random(17);
            var walkers=new Townsfolk(layout,town,rng.NextDouble,60);
            var noCars=new List<IDanger>();
            foreach(int s in new[]{4100,5158})
            {
                int x=s==4100?12:91;
                walkers.Reset(x,-s);
                Assert.AreEqual(60,walkers.People.FindAll(p=>p.State=="walk").Count);
                for(int i=0;i<800;i++)
                {
                    walkers.Update(.1,x,-s,noCars);
                    foreach(var p in walkers.People)
                        if(HighRoute.Road(p.X,-p.Z)) Assert.Fail($"Walk in the lane at {p.X:F2}, {-p.Z:F2}");
                }
            }
            walkers.Reset(-94,-5012);
            Assert.False(walkers.People.Exists(p=>p.State=="walk"),"No walkers on the bridge");
            var traffic=new Traffic(layout,town,rng.NextDouble,34);
            var empty=new List<Body>();
            traffic.Reset(12,-4100);
            int market=0,summit=0;
            bool north=false,south=false;
            for(int i=0;i<1200;i++)
            {
                traffic.Update(.1,i*.1,12,-4100,false,empty);
                foreach(var c in traffic.Cars)
                {
                    if(c.State!="drive") continue;
                    double x=c.Pos.X,s=-c.Pos.Z;
                    if(!HighRoute.Road(x,s)) Assert.Fail($"Traffic outside pavement {x:F2}, {s:F2}");
                    if(x>25 && s>5119 && s<5200) market++;
                    if(s<4180) summit++;
                    if(Math.Abs(s-5012)<100)
                    {
                        if(c.Vel.Z<0 && x>HighRoute.X(s)) north=true;
                        if(c.Vel.Z>0 && x<HighRoute.X(s)) south=true;
                    }
                }
            }
            Assert.True(north && south && market>0 && summit>0);
            traffic.PassClosed=true;
            traffic.Reset(12,-4100);
            Assert.True(traffic.Cars.TrueForAll(c=>c.State=="off"));
            traffic.PassClosed=false;
            traffic.Reset(0,0);
            Assert.False(traffic.Cars.Exists(c=>c.Phase=="pass"));
        }

        [UnityTest]
        public IEnumerator ChristmasRaces()
        {
            yield return new EnterPlayMode();
            var layout=new TownLayout();
            using(var high=new HighPass(layout))
            {
                var town=new TownBuilder(layout,7);
                town.Build();
                high.Build(town);
                var store=new MemoryGameStore();
                foreach(var id in new[]{"north-star-express","summit-sleigh-run"})
                foreach(var kind in new[]{RaceKind.Race,RaceKind.Clock})
                using(var ride=new NativeRide(layout,town,null))
                {
                    ride.AddHighPass(high.Tiles);
                    var course=TownCourses.Find(id);
                    var grid=new Grid{layout=layout,town=town};
                    var car=grid.AddCar("jumper",null);
                    var race=new TownRace(course,kind,car,layout,new Nav(layout,town),new List<IDanger>(),grid,store);
                    race.Start();
                    Assert.AreEqual(kind==RaceKind.Race?4:1,race.Racers.Count);
                    Assert.Greater(race.Length,2650);
                    foreach(var cp in race.Checkpoints)
                    {
                        Assert.AreEqual("road",layout.GroundAt(cp.X,cp.Z).Type);
                        Assert.False(HighRoute.Tunnel(-cp.Z) && Math.Abs(cp.X-HighRoute.X(-cp.Z))<12);
                    }
                    const double dt=1.0/60;
                    var me=race.Racers[0];
                    me.Lane=-2.1*course.PassDirection;
                    for(int i=0;i<12000;i++)
                    {
                        race.Update(dt);
                        if(race.Started && !race.Over)
                        {
                            car.TopMul=.85;
                            FestivalRoute.Steer(me,course,dt,race.Racers);
                        }
                        else {car.Throttle=0;car.Brake=car.Speed>1?.7:0;}
                        ride.Step(grid.cars,dt);
                        if(grid.result!=null && race.Finished==race.Racers.Count) break;
                    }
                    foreach(var r in race.Racers)
                        UnityEngine.Debug.Log($"[Holiday] {id} {kind} {r.Name} gates={r.Cp} t={r.Time:F2} x={r.Car.Pos.X:F2} s={-r.Car.Pos.Z:F2} placements={r.Car.Placement}");
                    Assert.AreEqual(race.Racers.Count,race.Finished,id);
                    Assert.IsFalse(race.Failed,id);
                    Assert.NotNull(grid.result);
                    Assert.Greater(grid.result.Earned,0);
                    Assert.NotNull(grid.result.Best);
                    me.Cp=course.FestivalGates.Length-4;
                    race.RecoverPass(me);
                    Assert.Less(Math.Abs(FestivalRoute.Position(me,course)-course.FestivalGates[me.Cp]),1);
                }
            }
        }

        [UnityTearDown]
        public IEnumerator RestoreEditor()
        {
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
