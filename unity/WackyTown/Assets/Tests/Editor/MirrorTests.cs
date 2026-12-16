using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;

namespace WackyTown.Tests
{
    public sealed class MirrorTests
    {
        [Test]
        public void PanesReverseAndOverlapBehindTheCar()
        {
            Assert.IsNotNull(Resources.Load<Shader>("RearGlass"));
            Assert.That(MirrorView.SampleX(true,0),Is.EqualTo(1f));
            Assert.That(MirrorView.SampleX(false,1),Is.EqualTo(0f));
            Assert.Less(MirrorView.SampleX(true,1),.5f);
            Assert.Greater(MirrorView.SampleX(false,0),.5f);
            Assert.Greater(MirrorView.SampleX(true,.5f),.5f);
            Assert.Less(MirrorView.SampleX(false,.5f),.5f);
        }
        [Test]
        public void RearViewStaysAlignedOnABankedTurn()
        {
            var seat=Quaternion.Euler(16,107,32);
            var rotation=MirrorView.Facing(seat);
            Assert.Greater(Vector3.Dot(rotation*Vector3.forward,seat*Vector3.back),.98f);
            Assert.Greater(Vector3.Dot(rotation*Vector3.up,seat*Vector3.up),.98f);
            Assert.Greater(Vector3.Dot(rotation*Vector3.right,seat*Vector3.left),.999f);
        }
        [Test]
        public void PresetsBoundRearRenderingCost()
        {
            Assert.Less(MirrorView.Height("low"),MirrorView.Height("medium"));
            Assert.Less(MirrorView.Height("medium"),MirrorView.Height("high"));
            Assert.Less(MirrorView.Rate("low"),MirrorView.Rate("medium"));
            Assert.Less(MirrorView.Rate("medium"),MirrorView.Rate("high"));
            Assert.LessOrEqual(MirrorView.Rate("high"),30);
            Assert.Greater(MirrorView.Rate("low"),0);
        }
    }
}
