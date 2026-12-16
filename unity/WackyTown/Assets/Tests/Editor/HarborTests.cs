using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;
using WackyTown.Plush;

namespace WackyTown.Tests
{
    public sealed class HarborTests
    {
        [Test]
        public void MooringsAndLanesFollowSwell()
        {
            var positions=new Vector3[HarborMotion.Count];
            for(int s=0;s<600;s++)
            {
                float t=s*.5f;
                for(int i=0;i<HarborMotion.Count;i++)
                {
                    var matrix=HarborMotion.Pose(i,t);
                    Vector3 p=matrix.GetColumn(3);
                    if(Mathf.Abs(p.y+1.5f-HarborMotion.Height(p.x,p.z,t))>.0001f) Assert.Fail("Hull height");
                    if(i>=25)
                    {
                        if(Mathf.Abs(p.x-(1610+31*(i-25)))>.5f || Mathf.Abs(p.z+117)>.85f)
                            Assert.Fail("A moored boat drifted off");
                    }
                    else if(i<16 ? p.x<1824 : p.z> -146) Assert.Fail("Crossed the shoreline");
                    for(int j=0;j<i;j++)
                        if((positions[j]-p).sqrMagnitude<18*18) Assert.Fail($"Boats {i}, {j} at {t}");
                    positions[i]=p;
                }
            }
            Vector3 start=HarborMotion.Pose(0,0).GetColumn(3);
            Vector3 later=HarborMotion.Pose(0,4).GetColumn(3);
            Assert.Greater(Vector3.Distance(start,later),15);
        }

        [Test]
        public void OneSweepInTwelveSeconds()
        {
            Assert.IsNotNull(Resources.Load<Shader>("HarborBeam"));
            Assert.Less((HarborMotion.Beam(0)-HarborMotion.Beam(12)).magnitude,.0001f);
            Assert.Less(Vector3.Dot(HarborMotion.Beam(0),HarborMotion.Beam(6)),-.9);
            Assert.Less(HarborMotion.Beam(3).y,0);
        }

        [Test]
        public void WindOnlyAffectsTaggedGeometry()
        {
            var b=new PlushBuilder();
            var dye=PlushStyle.Make("#ee9911");
            b.Box(new BoxOpts{W=1,H=1,D=1,Style=dye});
            int start=b.VCount;
            b.Sphere(new SphereOpts{R=2,Style=dye});
            b.Wind(start,2,5,.42);
            Assert.AreEqual(PatKind.None,b.Styles[0].Pat);
            Assert.AreEqual(PatKind.Foliage,b.Styles[start].Pat);
            Assert.AreEqual(PatKind.None,dye.Pat);
            Assert.AreEqual(.42,b.Styles[start].Pp[2]);
        }
    }
}
