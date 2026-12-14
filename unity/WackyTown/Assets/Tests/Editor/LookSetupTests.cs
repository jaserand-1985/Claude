using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WackyTown.Tools;

namespace WackyTown.Tests
{
    // The Game scene's look lives in a profile asset, so it has to survive a restart of the Editor. These check that the four
    // overrides are saved as sub-assets of the profile with the look's values, that running the setup again changes nothing, and that
    // a value the owner has tuned is kept.
    public class LookSetupTests
    {
        [Test]
        public void TheLookHasItsFourOverridesSavedOnce()
        {
            VolumeProfile profile = LookSetup.EnsureProfile();

            Assert.That(profile.TryGet(out Tonemapping tone), Is.True, "tone mapping is saved in the profile");
            Assert.That(tone.mode.value, Is.EqualTo(TonemappingMode.ACES));
            Assert.That(profile.TryGet(out Bloom bloom), Is.True, "bloom is saved in the profile");
            Assert.That(bloom.intensity.value, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(profile.TryGet(out ColorAdjustments colour), Is.True, "colour adjustments are saved in the profile");
            Assert.That(colour.saturation.value, Is.EqualTo(10f).Within(0.0001f));
            Assert.That(profile.TryGet(out Vignette vignette), Is.True, "vignette is saved in the profile");
            Assert.That(vignette.intensity.value, Is.EqualTo(0.18f).Within(0.0001f));

            Assert.That(profile.components.Count, Is.EqualTo(4), "four overrides, with no empty slots or duplicates");
            foreach (VolumeComponent c in profile.components)
                Assert.That(c, Is.Not.Null);
            // the overrides are in the profile file itself, so they come back when the Editor restarts
            int saved = 0;
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(LookSetup.ProfilePath))
                if (o is VolumeComponent) saved++;
            Assert.That(saved, Is.EqualTo(4), "the four overrides are sub-assets of the profile file on disk");
        }

        [Test]
        public void RunningTheSetupAgainChangesNothing()
        {
            VolumeProfile first = LookSetup.EnsureProfile();
            int count = first.components.Count;
            VolumeProfile second = LookSetup.EnsureProfile();

            Assert.That(second, Is.SameAs(first));
            Assert.That(second.components.Count, Is.EqualTo(count));
            Assert.That(second.components.Count, Is.EqualTo(4));
        }

        [Test]
        public void ATunedValueIsKept()
        {
            VolumeProfile profile = LookSetup.EnsureProfile();
            Assert.That(profile.TryGet(out Bloom bloom), Is.True);
            float before = bloom.intensity.value;

            bloom.intensity.value = 0.5f;
            LookSetup.EnsureProfile();
            Assert.That(bloom.intensity.value, Is.EqualTo(0.5f).Within(0.0001f));

            bloom.intensity.value = before;
        }
    }
}
