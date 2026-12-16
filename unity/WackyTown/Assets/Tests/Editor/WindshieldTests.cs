using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;

namespace WackyTown.Tests
{
    public sealed class WindshieldTests
    {
        readonly Windshield seat=new Windshield(Matrix4x4.identity,64,16f/9f);

        [Test]
        public void KeepTheRoadClear()
        {
            foreach(float aspect in new[]{4f/3f,16f/9f,21f/9f})
            {
                var view=new Windshield(Matrix4x4.identity,64,aspect);
                for(int i=0;i<=100;i++)
                {
                    float z=i*.1f;
                    float h=z*Mathf.Tan(32*Mathf.Deg2Rad);
                    Assert.Zero(view.Factor(new Vector3(.63f*h*aspect,.57f*h,z),.4f));
                    Assert.Zero(view.Factor(new Vector3(-.63f*h*aspect,-.57f*h,z),.4f));
                }
            }
        }
        [Test]
        public void CloseEdgesAndNearPlaneCrossingsAreProtected()
        {
            Assert.Zero(seat.Factor(new Vector3(2,1,-.1f),1));
            Assert.Zero(seat.Factor(new Vector3(3,1,1.6f),.48f));
            Assert.Zero(seat.Factor(new Vector3(4.2f,0,5),2));
            var p=new Vector3(6,0,5);
            Assert.That(seat.Factor(p,.8f),Is.InRange(.01f,.24f));
        }
        [Test]
        public void DistantParticlesKeepTheirSize()
        {
            Assert.AreEqual(1,seat.Factor(Vector3.forward*26,1.5f));
            Assert.AreEqual(1,seat.Factor(Vector3.back*12,.4f));
            float last=0;
            for(int i=1;i<270;i++)
            {
                float current=seat.Factor(Vector3.forward*(i*.1f),1.2f);
                Assert.GreaterOrEqual(current,last);
                Assert.LessOrEqual(current-last,.04f);
                last=current;
            }
        }
        [Test]
        public void NearMirrorTrailStaysVisibleWithoutFillingThePane()
        {
            Assert.That(seat.Factor(Vector3.back*2,.4f),Is.InRange(.15f,.25f));
            Assert.Zero(seat.Factor(Vector3.back*.12f,.5f));
        }
        [Test]
        public void LeavingGarageCancelsOnlyThePendingHorn()
        {
            int delay=0,cancelled=0;
            var sound=new WackyTown.Sound.Sfx();
            sound.Init(new WackyTown.WebAudio.AudioContext(48000));
            sound.SetTimeout=(ms,callback)=>{delay=(int)ms;return 73;};
            sound.ClearTimeout=id=>cancelled=id;
            sound.Showcase("hotdog");
            Assert.AreEqual(1900,delay);
            sound.EndShowcase();
            Assert.AreEqual(73,cancelled);
            cancelled=0;
            sound.EndShowcase();
            Assert.AreEqual(0,cancelled);
        }
        [Test]
        public void EngineGainReturnsAfterTheSqueeze()
        {
            var sound=new WackyTown.Sound.Sfx();
            sound.Init(new WackyTown.WebAudio.AudioContext(48000));
            var motor=new WackyTown.Sound.SfxCar{Type="hotdog",SpecTop=50,TopMul=1,Throttle=1,OnGround=true};
            sound.Drive(motor,true,.016);
            Assert.AreEqual(1,sound.HornEngineGain(0,1));
            sound.Horn("hotdog");
            Assert.AreEqual(1,sound.HornEngineGain(.25,0));
            Assert.AreEqual(.6,sound.HornEngineGain(.25,1),.0001);
            Assert.That(sound.HornEngineGain(.87,1),Is.InRange(.79,.81));
            Assert.AreEqual(1,sound.HornEngineGain(1,1));
            motor.Type="zippy";
            sound.Drive(motor,true,.016);
            Assert.AreEqual(1,sound.HornEngineGain(.25,1));
        }
        [Test]
        public void BankedSeatUsesCameraCoordinates()
        {
            var pose=Matrix4x4.TRS(new Vector3(958,23,-43),Quaternion.Euler(21,118,43),Vector3.one);
            var banked=new Windshield(pose.inverse,64,16f/9f);
            foreach(var p in new[]{new Vector3(0,0,6),new Vector3(-4.6f,1,5),new Vector3(0,0,16)})
                Assert.AreEqual(seat.Factor(p,.25f),banked.Factor(pose.MultiplyPoint3x4(p),.25f),.001f);
        }
    }
}
