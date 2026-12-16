using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using WackyTown.Driving;
using WackyTown.Game;
using WackyTown.Town;
using static WackyTown.Town.HighRoute;

namespace WackyTown.Tests
{
    public sealed class HighlandTests
    {
        [Test]
        public void AbruptEdgesKeepBarriersAndOpenRoadsHaveExits()
        {
            for(int x=612;x<1568;x+=2)
                if(CanyonRoute.Bore(x+1)||CanyonRoute.Span(x+1)) Assert.True(CanyonRoute.Protected(x+1));
            for(int u=350;u<1038;u+=2)
                if(WestRoute.Tunnel(u+1)||WestRoute.Bridge(u+1)) Assert.True(WestRoute.Protected(u+1));
            Assert.False(CanyonRoute.Protected(679));
            Assert.False(WestRoute.Protected(383));
            for(int s=344;s<Finish;s+=2)
            {
                Assert.Less(Math.Abs(Y(s+2)-Y(s)),.36);
                if(Tunnel(s+1)||Bridge(s+1)) Assert.True(Guard(s+1));
            }
        }

        [Test]
        public void NorthStarCrossingsAndTurnaroundStayClear()
        {
            Assert.True(DriveWeather.InTunnel((float)X(NoelTunnel),NoelTunnel));
            Assert.False(DriveWeather.InTunnel((float)X(NoelBridge),NoelBridge));
            foreach(int c in new[]{NoelBridge,NoelTunnel})
                for(int s=c-200;s<=c+200;s++)
                    if(Guard(s)) { Assert.AreEqual(X(c),X(s)); Assert.AreEqual(Y(c),Y(s)); }
            for(int i=-28;i<=28;i+=4)
                Assert.True(Road(X(Station)+i,Station));
        }

        [Test]
        public void ElevationsAndDistanceUseUsUnits()
        {
            Assert.AreEqual("ELEV. 0 FT",ElevationLabel(316));
            Assert.AreEqual("ELEV. 256 FT",ElevationLabel(Juniper));
            Assert.AreEqual("ELEV. 1,385 FT",ElevationLabel(Vista));
            Assert.AreEqual("ELEV. 1,490 FT",ElevationLabel(Summit));
            Assert.That(MilesToSummit(1248),Is.InRange(1.8,2.0));
        }

        [Test]
        public void SkylinePassIsClearOfLegacyScenery()
        {
            // Terrain probes only see the driving surface. Check the visible, non-colliding
            // patchwork hills as well, including the old hill at x=-17, z=-571.
            var layout=new TownLayout();
            layout.HighGround=(x,z)=>new TownGround(HighRoute.Y(-z),"road");
            var town=new TownBuilder(layout,7);
            town.Build();
            var p=town.Countryside.Pos;
            int intrusions=0,remaining=0;
            for(int i=0;i<p.Count;i+=3)
            {
                if(p[i+1]>0 && p[i+2]>TownLayout.EDGE) remaining++;
                if(p[i+1]>0 && Math.Abs(p[i])<=TownLayout.EDGE && p[i+2]<=-HighRoute.Start)
                    intrusions++;
            }
            Assert.Zero(intrusions,"Legacy hill vertices above the north terrain");
            Assert.Greater(remaining,0,"Preserve the surrounding hills south of town");
        }

        [UnityTest]
        public IEnumerator DriveFromTownToSummitAndBack()
        {
            yield return new EnterPlayMode();
            var layout=new TownLayout();
            using(var high=new HighPass(layout))
            using(var east=new EastValley(layout))
            using(var west=new WestPass(layout))
            {
                var town=new TownBuilder(layout,7);
                town.Build();
                high.Build(town);
                double length=0;
                for(int s=306;s<=Finish;s++)
                {
                    double dx=X(s+1)-X(s), dy=Y(s+1)-Y(s);
                    length+=Math.Sqrt(1+dx*dx+dy*dy);
                    foreach(int lane in new[]{-5,0,5})
                    {
                        var g=layout.GroundAt(X(s)+lane,-s);
                        Assert.AreEqual("road",g.Type);
                        Assert.That(g.H,Is.EqualTo(Y(s)).Within(.035),$"road {s} lane {lane}");
                    }
                }
                foreach(int s in Bridges) Assert.Less(high.Height(X(s),s),Y(s)-30);
                var map=new Minimap(layout,town.Landmarks);
                Assert.Greater((map.Current.Oz-Finish)*Minimap.K,100);
                Assert.AreEqual(3,high.Tiles.Length);
                foreach(int seam in new[]{2392,4440})
                    for(int x=-320;x<=320;x+=20)
                        Assert.Less(Math.Abs(high.Height(x,seam-.001)-high.Height(x,seam+.001)),.1);
                UnityEngine.Debug.Log($"[Highland] road length {length:F1} m");
                using(var world=new NativeRide(layout,town,null))
                {
                    world.AddHighPass(high.Tiles);
                    world.AddLandscape(east.Data);
                    world.AddCoast(east.CoastData);
                    world.AddWestPass(west.Data);
                    var car=new Car("jumper",null,2,()=>.5);
                    car.Bind(layout,town);
                    Car[] cars={car};
                    foreach(int dir in new[]{1,-1})
                    {
                        int start=dir>0?292:Station,target=dir>0?Station:296;
                        car.Place(X(start),-start,dir>0?Math.PI:0);
                        double worst=0,air=0;
                        int n=0;
                        while(dir*(-car.Pos.Z-target)<0 && ++n<56000)
                        {
                            double s=-car.Pos.Z;
                            double aim=Math.Atan2(X(s+dir*10)-car.Pos.X,-dir*10);
                            car.Steer=Math.Max(-1,Math.Min(1,2.8*Math.Sin(aim-car.Heading)));
                            car.Throttle=Math.Max(0,Math.Min(1,(18-car.Speed)*.35));
                            world.Step(cars,1.0/120);
                            worst=Math.Max(worst,Math.Abs(car.Pos.X-X(-car.Pos.Z)));
                            air=Math.Max(air,car.Air);
                            if(worst>7 || car.Sunk) break;
                        }
                        string msg=$"[Highland] dir={dir} position {car.Pos.X:F1} / {car.Pos.Z:F1} peak error {worst:F2} air {air:F3} damage {car.Dmg}";
                        UnityEngine.Debug.Log(msg);
                        Assert.True(n<56000 && car.Finite() && car.Dmg==0 && !car.Sunk && worst<6 && air<.14,msg);
                    }
                    car.Throttle=car.Steer=0;
                    // Drive the market branch through every corner and check it in both directions.
                    var street=MarketRoad.Line;
                    foreach(var p in street)
                    {
                        var ground=layout.GroundAt(p.x,-p.s);
                        Assert.AreEqual("road",ground.Type);
                        Assert.That(ground.H,Is.EqualTo(MarketRoad.Level).Within(.038),$"market {p.x} {p.s}");
                    }
                    foreach(int direction in new[]{1,-1})
                    {
                        int ix=direction>0?0:street.Length-1;
                        var start=street[ix];var next=street[ix+direction];
                        car.Place(start.x,-start.s,Math.Atan2(next.x-start.x,start.s-next.s));
                        double worst=0;
                        int steps=0;
                        while(ix+direction>=0 && ix+direction<street.Length && ++steps<24000)
                        {
                            double Dist(int i)=>Math.Pow(street[i].x-car.Pos.X,2)+Math.Pow(street[i].s+car.Pos.Z,2);
                            if(Dist(ix+direction)<Dist(ix)) ix+=direction;
                            int look=Math.Max(0,Math.Min(street.Length-1,ix+direction*3));
                            double angle=Math.Atan2(street[look].x-car.Pos.X,-street[look].s-car.Pos.Z);
                            car.Steer=Math.Max(-1,Math.Min(1,3.5*Math.Sin(angle-car.Heading)));
                            car.Throttle=Math.Max(0,Math.Min(1,(9-car.Speed)*.45));
                            world.Step(cars,1.0/120);
                            worst=Math.Max(worst,Math.Sqrt(Dist(ix)));
                            if(worst>6 || car.Sunk) break;
                        }
                        string result=$"[Market] dir={direction} reached {ix}/{street.Length-1} peak error {worst:F2} damage {car.Dmg}";
                        UnityEngine.Debug.Log(result);
                        Assert.True(steps<24000 && worst<5.3 && car.Dmg==0 && !car.Sunk,result);
                    }
                    car.Throttle=car.Steer=0;
                    // A centerline drive misses a beam protruding into only the outside lane.
                    var rail=town.Solids.Find(r=>r.Kind=="rail" && r.MinZ<=-3490 && r.MaxZ>=-3490 && r.MinX<-160);
                    Assert.NotNull(rail);
                    Assert.That(rail.MaxX,Is.InRange(X(3490)-Rail-6,X(3490)-Rail));
                    foreach(int dir in new[]{1,-1})
                    {
                        double edge=X(3490)-6.6;
                        car.Place(edge,-3490+dir*12,dir>0?Math.PI:0);
                        car.Vel.Z=-dir*16;
                        for(int k=0;k<240 && dir*(-car.Pos.Z-3490)<6;k++) world.Step(cars,1.0/120);
                        UnityEngine.Debug.Log($"[Lookout] direction={dir} x={car.Pos.X:F2} north={-car.Pos.Z:F2} damage={car.Dmg}");
                        Assert.GreaterOrEqual(dir*(-car.Pos.Z-3490),6);
                        Assert.That(car.Pos.X,Is.EqualTo(edge).Within(.4));
                        Assert.Zero(car.Dmg);
                    }
                    void Exit(double x,double z,double heading)
                    {
                        car.Place(x,z,heading);
                        car.Vel.X=15*Math.Sin(heading);
                        car.Vel.Z=15*Math.Cos(heading);
                        for(int i=0;i<123;i++) world.Step(cars,1.0/120);
                        double d=Math.Sqrt((car.Pos.X-x)*(car.Pos.X-x)+(car.Pos.Z-z)*(car.Pos.Z-z));
                        Assert.True(d>10 && car.Dmg==0 && !car.Sunk && car.Surface=="grass",$"exit {x} {z} {d} {car.Surface}");
                    }
                    Exit(-382,WestRoute.Center(382),0);
                    Exit(678,CanyonRoute.Z(678),0);
                    Exit(X(2280),-2280,-Math.PI/2);
                    double BrakingDistance(int s,float water)
                    {
                        world.Wetness=water;
                        car.Place(X(s),-s,Math.PI);
                        car.Brake=1;
                        car.Vel.Z=-20;
                        for(int k=0;k<300;k++)
                        {
                            world.Step(cars,1.0/120);
                            if(car.Speed<.65) break;
                        }
                        Assert.Less(car.Speed,.65);
                        return -car.Pos.Z-s;
                    }
                    double dry=BrakingDistance(1075,0),rain=BrakingDistance(1075,1),snow=BrakingDistance(4050,1);
                    UnityEngine.Debug.Log($"[Brakes] 45 mph dry={dry/.3048:F1} ft rain={rain/.3048:F1} ft snow={snow/.3048:F1} ft");
                    Assert.Greater(rain,dry*1.1);
                    Assert.Greater(snow,rain*1.1);
                    world.Wetness=0;
                    car.Brake=0;
                    car.Place(0,-378,0);
                    car.Pos.Y+=12;
                    for(int i=0;i<30;i++) world.Step(cars,1.0/120);
                    Assert.That(car.Vy,Is.EqualTo(-5).Within(.12));
                }
            }
            Assert.IsNull(layout.HighGround);
        }
        [UnityTearDown]
        public IEnumerator RestoreEditor()
        {
            if(UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
