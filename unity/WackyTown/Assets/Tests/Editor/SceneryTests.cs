using System;
using System.Collections.Generic;
using NUnit.Framework;
using WackyTown.Game;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    public class SceneryTests
    {
        [Test]
        public void AllCoursesBuildSceneryWithoutAlteringRoadGeometry()
        {
            var file=TrackLibrary.LoadTracks();
            int count=0,groves=0,signs=0,ponds=0,max=0;
            foreach(var data in file.tracks)
            {
                var path=TrackBuilder.Build(data,TrackBuilder.DefaultGravity);
                var original=(double[])path.P.Clone();
                var flags=(byte[])path.Flags.Clone();
                var landmarks=StuntLandmarks.Build(path,data,StuntPalette.For(data.id));
                var garden=new CourseGarden(path,data,file.park,landmarks.Footprints);
                Assert.Greater(garden.Clusters,0,data.id);
                Assert.Greater(garden.Markers,0,data.id);
                if(data.theme=="beach") Assert.Greater(garden.Pools,0);
                Assert.AreEqual(original,path.P,data.id);
                Assert.AreEqual(flags,path.Flags,data.id);
                Assert.IsFalse(garden.Mesh.Pos.Exists(p=>double.IsInfinity(p)||double.IsNaN(p)),data.id);
                int vertices=garden.Mesh.VCount;
                Assert.IsFalse(garden.Mesh.Idx.Exists(i=>i<0 || i>=vertices),data.id);
                max=Math.Max(max,vertices);
                groves+=garden.Clusters; signs+=garden.Markers; ponds+=garden.Pools;
                count++;
            }
            UnityEngine.Debug.Log($"[Scenery] {count} circuits, {groves} clusters, {signs} markers, {ponds} pools, peak {max} vertices");
            Assert.AreEqual(21,count);
        }
    }
}
