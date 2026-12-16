using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using WackyTown.Driving;
using WackyTown.Game;
using WackyTown.Town;

namespace WackyTown.Tests
{
    public sealed class ValleyTests
    {
        [Test]
        public void DriverViewCyclesBackToChase()
        {
            var town = new TownChase(null,null);
            var track = new TrackChase();
            for (int i=1;i<=4;i++)
            {
                Assert.AreEqual(i%4,town.Cycle());
                Assert.AreEqual(i%4,track.Cycle());
                Assert.AreEqual(i==3,town.DriverView);
                Assert.AreEqual(TownChase.ModeName(i%4),TrackChase.ModeName(i%4));
            }
        }

        [UnityTest]
        public IEnumerator CrossingAndGrading()
        {
            yield return new EnterPlayMode();
            var layout = new TownLayout();
            using (var valley = new EastValley(layout))
            {
                var town = new TownBuilder(layout,7);
                town.Build();
                valley.Build(town);
                double length=0;
                for (float x=300;x<valley.EndX;x+=.5f)
                {
                    float next=Math.Min(valley.EndX,x+.5f);
                    double dz=valley.Center(next)-valley.Center(x), dy=valley.Grade(next)-valley.Grade(x);
                    length+=Math.Sqrt((next-x)*(next-x)+dz*dz+dy*dy);
                    foreach(int offset in new[]{-5,0,5})
                    {
                        var g=layout.GroundAt(x,valley.Center(x)+offset);
                        Assert.That(g.H,Is.EqualTo(valley.Grade(x)).Within(.015),$"x={x} lane={offset}");
                        Assert.AreEqual("road",g.Type,$"x={x} lane={offset}");
                    }
                }
                Assert.That(length,Is.EqualTo(300).Within(.15));
                Assert.AreEqual("road",layout.GroundAt(valley.EndX+18,-9).Type);
                Assert.AreEqual("water",layout.GroundAt(455,valley.River(455)).Type);
                int passes=0;
                double peak=0;
                using (var world=new NativeRide(layout,town,null))
                {
                    world.AddLandscape(valley.Data);
                    var car=new Car("jumper",null,2,()=>.5);
                    car.Bind(layout,town);
                    Car[] cars={car};
                    foreach(int dir in new[]{1,-1})
                    foreach(int speed in new[]{20,40,55})
                    foreach(int lane in new[]{-3,0,3})
                    {
                        car.Place(dir==1?290:356,lane,dir*Math.PI/2);
                        car.Vel.X=dir*speed;
                        int ticks=0;
                        while (dir*(car.Pos.X-(dir==1?355:291))<0 && ++ticks<720)
                        {
                            world.Step(cars,1.0/120);
                            peak=Math.Max(peak,Math.Abs(car.Pos.Y));
                        }
                        Assert.IsTrue(car.Finite() && ticks<720 && !car.Sunk && car.Dmg==0,
                            $"dir={dir}, lane={lane}, v={speed}, x={car.Pos.X}, damage={car.Dmg}");
                        passes++;
                    }
                    // Approach each bend using only regular steering and throttle.
                    foreach (int dir in new[]{1,-1})
                    {
                        float start = dir>0 ? EastValley.Start : valley.EndX;
                        car.Place(start,valley.Center(start),dir*Math.PI/2);
                        double maxOffset=0;
                        int ticks=0;
                        while (dir*(car.Pos.X-(dir>0?valley.EndX:EastValley.Start))<0 && ++ticks<3600)
                        {
                            float x=(float)car.Pos.X;
                            double aim=Math.Atan2(dir*13,valley.Center(x+dir*13)-car.Pos.Z);
                            car.Steer=Math.Max(-1,Math.Min(1,2.7*Math.Sin(aim-car.Heading)));
                            car.Throttle=Math.Max(0,Math.Min(1,(18-car.Speed)*.35));
                            world.Step(cars,1.0/120);
                            maxOffset=Math.Max(maxOffset,Math.Abs(car.Pos.Z-valley.Center((float)car.Pos.X)));
                        }
                        UnityEngine.Debug.Log($"[Valley] Through-drive dir={dir} ticks={ticks} max offset={maxOffset:F2} m");
                        Assert.IsTrue(ticks<3600 && car.Finite() && !car.Sunk && car.Dmg==0 && maxOffset<5,
                            $"dir={dir} x={car.Pos.X} z={car.Pos.Z} offset={maxOffset} dmg={car.Dmg}");
                    }
                }
                UnityEngine.Debug.Log($"[Valley] {length:F3} m, {passes} crossings, peak height {peak:F3} m");
                Assert.Less(peak,.18);
            }
            Assert.IsNull(layout.EastGround);
        }

        [UnityTearDown]
        public IEnumerator RestoreEditor()
        {
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
