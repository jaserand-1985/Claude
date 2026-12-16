using System;
using NUnit.Framework;
using UnityEngine;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    // Checks the Unity port of trackgeo.js against the numbers the three.js code gives for every stunt track.
    public class TrackBuilderTests
    {
        const double PosTolerance = 0.01; // metres
        const double VecTolerance = 0.001; // unit vectors, half widths and curvature

        [Test]
        public void RibbonRushIsPlayableAlongsideEveryImportedTrack()
        {
            var all=TrackLibrary.LoadTracks().tracks;
            Assert.AreEqual(21,all.Length);
            Assert.AreEqual(1,Array.FindAll(all,t=>t.id==RibbonRush.Id).Length);
            var road=TrackBuilder.Build(Array.Find(all,t=>t.id==RibbonRush.Id));
            Assert.AreEqual(3,road.Checkpoints.Count);
            Assert.AreEqual(1,road.Gaps.Count);
            Assert.Greater(road.Finish,1300);
            for(int k=0;k<road.Count;k++) Assert.Greater(road.P[3*k+1],6);
            Assert.Greater(StuntLandmarks.Build(road,RibbonRush.Create(),StuntPalette.For(RibbonRush.Id)).Builder.VCount,1000);
        }

        [Test]
        public void EveryImportedTrackMatchesTheThreeJsReference()
        {
            TrackFile file = TrackLibrary.ImportedTracks();
            ReferenceFile reference = JsonUtility.FromJson<ReferenceFile>(
                TrackLibrary.ReadStreamingAsset(TrackLibrary.ReferenceFilePath));
            Assert.AreEqual(reference.tracks.Length, file.tracks.Length, "track count");

            foreach (ReferenceTrack expected in reference.tracks)
            {
                string id = expected.id;
                TrackData data = Array.Find(file.tracks, t => t.id == id);
                Assert.IsNotNull(data, id + " is in stunt_tracks.json");
                TrackPath path = TrackBuilder.Build(data, reference.gravity);

                Assert.AreEqual(expected.samples, path.Count, id + ": samples");
                Assert.AreEqual(expected.length, path.Length, PosTolerance, id + ": length");
                Assert.AreEqual(expected.finish, path.Finish, PosTolerance, id + ": finish");

                Assert.AreEqual(expected.checkpoints.Length, path.Checkpoints.Count, id + ": checkpoint count");
                for (int i = 0; i < expected.checkpoints.Length; i++)
                    Assert.AreEqual(expected.checkpoints[i], path.Checkpoints[i], PosTolerance, id + ": checkpoint " + i);

                Assert.AreEqual(expected.gaps.Length, path.Gaps.Count, id + ": gap count");
                for (int i = 0; i < expected.gaps.Length; i++)
                {
                    Assert.AreEqual(expected.gaps[i].s, path.Gaps[i].S, PosTolerance, id + ": gap " + i + " start");
                    Assert.AreEqual(expected.gaps[i].len, path.Gaps[i].Len, PosTolerance, id + ": gap " + i + " length");
                    Assert.AreEqual(expected.gaps[i].v, path.Gaps[i].V, PosTolerance, id + ": gap " + i + " speed");
                }

                int last = path.Count - 1;
                AssertPoint(expected.first.x, expected.first.y, expected.first.z,
                    path.P[0], path.P[1], path.P[2], PosTolerance, id + ": first sample");
                AssertPoint(expected.last.x, expected.last.y, expected.last.z,
                    path.P[last * 3], path.P[last * 3 + 1], path.P[last * 3 + 2], PosTolerance, id + ": last sample");

                double maxHw = 0;
                for (int i = 0; i < path.Count; i++) maxHw = Math.Max(maxHw, path.Hw[i]);
                Assert.AreEqual(expected.maxHw, maxHw, VecTolerance, id + ": widest half width");

                foreach (ReferenceProbe probe in expected.probes)
                {
                    FrameInfo o = TrackBuilder.FrameAt(path, probe.s);
                    string where = id + " at " + probe.s.ToString("F0") + " m";
                    AssertPoint(probe.x, probe.y, probe.z, o.X, o.Y, o.Z, PosTolerance, where + ": position");
                    AssertPoint(probe.Tx, probe.Ty, probe.Tz, o.Tx, o.Ty, o.Tz, VecTolerance, where + ": along");
                    AssertPoint(probe.Nx, probe.Ny, probe.Nz, o.Nx, o.Ny, o.Nz, VecTolerance, where + ": up");
                    AssertPoint(probe.Bx, probe.By, probe.Bz, o.Bx, o.By, o.Bz, VecTolerance, where + ": left");
                    Assert.AreEqual(probe.hw, o.Hw, VecTolerance, where + ": half width");
                    Assert.AreEqual(probe.kn, o.Kn, VecTolerance, where + ": curvature up");
                    Assert.AreEqual(probe.kg, o.Kg, VecTolerance, where + ": curvature left");
                    Assert.AreEqual(probe.fl, o.Fl, where + ": flags");
                }
            }
        }

        static void AssertPoint(double ex, double ey, double ez, double ax, double ay, double az,
            double tolerance, string what)
        {
            Assert.AreEqual(ex, ax, tolerance, what + " x");
            Assert.AreEqual(ey, ay, tolerance, what + " y");
            Assert.AreEqual(ez, az, tolerance, what + " z");
        }
    }
}
