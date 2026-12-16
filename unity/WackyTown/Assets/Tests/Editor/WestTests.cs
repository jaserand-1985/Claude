using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using WackyTown.Driving;
using WackyTown.Game;
using WackyTown.Town;
using static WackyTown.Town.WestRoute;

namespace WackyTown.Tests
{
    public sealed class WestTests
    {
        [UnityTest]
        public IEnumerator WestPassToPineFalls()
        {
            yield return new EnterPlayMode();
            var layout=new TownLayout();
            using(var east=new EastValley(layout))
            using(var west=new WestPass(layout))
            {
                var town=new TownBuilder(layout,7);
                town.Build();
                west.Build(town);
                double length=0;
                for(int u=300;u<FirstStreet;u++)
                {
                    double dy=Grade(u+1)-Grade(u), dz=Center(u+1)-Center(u);
                    length+=Math.Sqrt(1+dy*dy+dz*dz);
                    foreach(int lane in new[]{-5,0,5})
                    {
                        var g=layout.GroundAt(-u,Center(u)+lane);
                        Assert.That(g.Type,Is.EqualTo("road"),$"u={u} z={lane}");
                        Assert.That(g.H,Is.EqualTo(Grade(u)).Within(.015),$"u={u} z={lane}");
                    }
                }
                UnityEngine.Debug.Log($"[West] Gateway junction to first Pine Falls intersection {length:F2} m");
                foreach(int span in new[]{HighSpan,LowSpan})
                    Assert.Less(west.Height(span,Center(span)),-2);
                var map=new Minimap(layout,town.Landmarks);
                Assert.Greater((map.Current.Ox-LastStreet)*Minimap.K,100);
                Assert.Greater(map.Current.W-(map.Current.Ox+east.EndX)*Minimap.K,100);
                using(var world=new NativeRide(layout,town,null))
                {
                    world.AddLandscape(east.Data);
                    world.AddWestPass(west.Data);
                    var car=new Car("jumper",null,2,()=>.5);
                    car.Bind(layout,town);
                    Car[] cars={car};
                    foreach(int dir in new[]{1,-1})
                    {
                        double start=dir>0?292:1248;
                        car.Place(-start,0,-dir*Math.PI/2);
                        double worst=0,air=0;
                        int n=0;
                        while(dir*(-car.Pos.X-(dir>0?1246:296))<0 && ++n<12000)
                        {
                            double u=-car.Pos.X;
                            double aim=Math.Atan2(-dir*12,Center(u+dir*12)-car.Pos.Z);
                            car.Steer=Math.Max(-1,Math.Min(1,2.7*Math.Sin(aim-car.Heading)));
                            car.Throttle=Math.Max(0,Math.Min(1,(17-car.Speed)*.35));
                            world.Step(cars,1.0/120);
                            worst=Math.Max(worst,Math.Abs(car.Pos.Z-Center(-car.Pos.X)));
                            air=Math.Max(air,car.Air);
                        }
                        UnityEngine.Debug.Log($"[West] dir={dir} ticks={n} offset={worst:F2} air={air:F3} x={car.Pos.X:F2} damage={car.Dmg}");
                        Assert.IsTrue(n<12000 && car.Finite() && car.Dmg==0 && !car.Sunk && worst<5 && air<.1,
                            $"direction {dir} position {car.Pos.X} / {car.Pos.Z} peak error {worst} air {air} damage {car.Dmg}");
                    }
                    car.Throttle=car.Steer=0;
                    int passes=0;
                    double seamAir=0;
                    foreach(int seam in new[]{344,612,676,922,982})
                    foreach(int dir in new[]{1,-1})
                    foreach(int lane in new[]{-3,0,3})
                    foreach(int speed in new[]{20,40,55})
                    {
                        car.Place(-seam+dir*8,Center(seam)+lane,-dir*Math.PI/2);
                        car.Vel.X=-dir*speed;
                        for(int t=0;t<240 && dir*(-car.Pos.X-seam)<8;t++)
                        {
                            world.Step(cars,1.0/120);
                            seamAir=Math.Max(seamAir,car.Air);
                        }
                        Assert.IsTrue(seamAir<.06 && dir*(-car.Pos.X-seam)>=8 && car.OnGround && car.Dmg==0 && !car.Sunk,
                            $"x={car.Pos.X} crossing {seam} dir {dir} speed {speed} lane {lane} air {seamAir} contact {car.WheelContacts} dmg {car.Dmg}");
                        passes++;
                    }
                    UnityEngine.Debug.Log($"[West] {passes} town and bridge seam traversals, peak air={seamAir:F3}");
                    foreach(int col in new[]{1056,1120,1184,1248})
                    {
                        car.Place(-col,-61,0);
                        car.Throttle=1;
                        for(int t=0;t<1200 && car.Pos.Z<60;t++) world.Step(cars,1.0/120);
                        Assert.IsTrue(car.Pos.Z>=60 && car.Dmg==0,$"Cross street {col}");
                    }
                }
            }
            Assert.IsNull(layout.WestGround);
        }
        [UnityTearDown]
        public IEnumerator RestoreEditor()
        {
            if(UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
