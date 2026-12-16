using NUnit.Framework;
using WackyTown.Driving;
using WackyTown.Game;
using WackyTown.Sound;
using WackyTown.WebAudio;

namespace WackyTown.Tests
{
    public sealed class DashboardTests
    {
        [Test]
        public void AutoBrightOffAutoAndReset()
        {
            var d=new DashboardControls();
            var keys=new DriveKeys();
            Assert.AreEqual(1,d.BeamPower);
            d.Tap(DashSwitch.Lights);
            Assert.IsTrue(d.Collect(ref keys,true,true,true));
            Assert.AreEqual(2,d.BeamPower);
            d.Collect(ref keys,true,false,true);
            Assert.AreEqual(0,d.BeamPower);
            d.Collect(ref keys,true,false,true);
            Assert.AreEqual(BeamMode.Auto,d.Lights);
            d.Collect(ref keys,true,true,true);
            d.Reset();
            Assert.AreEqual(BeamMode.Auto,d.Lights);
        }
        [Test]
        public void NoPendingClickAcrossPauseOrCameraChange()
        {
            var d=new DashboardControls();
            var keys=new DriveKeys();
            d.Tap(DashSwitch.Horn);
            d.Tap(DashSwitch.Lights);
            d.Collect(ref keys,false,true,true);
            d.Tap(DashSwitch.Special);
            d.Collect(ref keys,true,false,false);
            d.Collect(ref keys,true,true,false);
            Assert.IsFalse(keys.Horn || keys.Ability);
            Assert.AreEqual(BeamMode.Auto,d.Lights);
            d.Tap(DashSwitch.Horn);
            d.Collect(ref keys,true,true,false);
            Assert.IsTrue(keys.Horn);
            keys=new DriveKeys();
            d.Collect(ref keys,true,true,false);
            Assert.IsFalse(keys.Horn);
        }
        [TestCase("jumper","jump")]
        [TestCase("zippy","nitro")]
        [TestCase("hotdog","grip")]
        [TestCase("sundae","shock")]
        public void SpecialIsOneShotWithNormalCharge(string model,string kind)
        {
            var car=new Car(model,null,2,()=>.5);
            var d=new DashboardControls();
            var keys=new DriveKeys();
            d.Tap(DashSwitch.Special);
            d.Tap(DashSwitch.Special);
            d.Collect(ref keys,true,true,false);
            Assert.AreEqual(kind,car.Abil.Kind);
            Assert.IsTrue(keys.Ability && car.UseAbility());
            Assert.AreEqual(0,car.Abil.Charge);
            Assert.IsFalse(car.UseAbility());
            keys=new DriveKeys();
            d.Collect(ref keys,true,true,false);
            Assert.IsFalse(keys.Ability);
        }
        [Test]
        public void KetchupPuffsAndTailRenderWithoutClipping()
        {
            var ctx=new AudioContext(48000);
            var rng=new System.Random(555);
            var sound=new Sfx { Rand=rng.NextDouble, MusicOn=false };
            sound.Init(ctx);
            sound.Horn("hotdog");
            var output=new float[48000];
            ctx.Render(output,1,output.Length);
            double start=0,end=0,peak=0,tail=0;
            for(int i=0;i<output.Length;i++)
            {
                double sample=System.Math.Abs(output[i]);
                peak=System.Math.Max(peak,sample);
                if(i<12000) start+=sample;
                if(i>33600 && i<40000) end+=sample;
                if(i>45120) tail+=sample;
            }
            Assert.Less(peak,.98);
            Assert.Greater(start,25);
            Assert.Greater(end,4);
            Assert.Less(tail,.1);
        }
    }
}
