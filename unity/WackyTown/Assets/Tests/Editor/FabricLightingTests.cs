using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;

namespace WackyTown.Tests
{
    public class FabricLightingTests
    {
        [Test]
        public void LoomChevronsUseTheKeptVertexShader()
        {
            var go = new GameObject("Stunt lighting test");
            try
            {
                var track = go.AddComponent<WackyTown.Tracks.TrackView>();
                track.trackId = "loom";
                track.Build();
                Assert.IsTrue(track.Built);
                foreach (string name in new[] { "Speed pads", "Gap warnings" })
                {
                    Transform piece = go.transform.Find(name);
                    var material = piece.GetComponent<MeshRenderer>().sharedMaterial;
                    Assert.AreEqual(PlushCar.VertexColourShaderName, material.shader.name);
                    CollectionAssert.Contains(WackyTown.Tools.GameBuildSetup.ShaderNames(), material.shader.name);
                    Mesh mesh = piece.GetComponent<MeshFilter>().sharedMesh;
                    Assert.AreEqual(mesh.vertexCount, mesh.colors.Length);
                    if (mesh.vertexCount > 0) Assert.Greater(mesh.colors[0].r, 0.7f);
                }
            }
            finally
            {
                foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
                    if (filter.sharedMesh != null) Object.DestroyImmediate(filter.sharedMesh);
                foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>())
                    if (renderer.sharedMaterial != null) Object.DestroyImmediate(renderer.sharedMaterial);
                Object.DestroyImmediate(go);
            }
        }

        [TestCase("day", 0f)]
        [TestCase("sunset", 0.35f)]
        [TestCase("night", 1f)]
        public void HemisphereUsesTheSelectedSky(string name, float night)
        {
            SkyLook look = SkyLook.Of(name);
            SkyView.FabricLight(look, look.Night, out Vector4 upper, out Vector4 lower);
            Assert.AreEqual(1f, upper.w);
            Assert.AreEqual(night, lower.w, 0.001f);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(lower[i], Is.GreaterThan(0f));
                Assert.That(upper[i], Is.GreaterThan(lower[i]).And.LessThan(1f));
            }
            if (name == "sunset") Assert.Greater(upper.x, upper.z);
            else Assert.Greater(upper.z, upper.x);
        }

        [Test]
        public void SpaceAndNightDimTheFillWithoutLosingTheBlueTint()
        {
            SkyLook day = SkyLook.Of("day");
            SkyView.FabricLight(day, 0f, out Vector4 noon, out _);
            SkyView.FabricLight(day, SkyTint.Of("space").Night.Value, out Vector4 space, out Vector4 ground);
            SkyView.FabricLight(SkyLook.Of("night"), 1f, out Vector4 night, out _);
            Assert.AreEqual(0.85f, ground.w, 0.001f);
            Assert.Greater(noon.z, space.z);
            Assert.Greater(space.z, night.z);
            Assert.Greater(night.z, 2f * night.x);
        }
    }
}
