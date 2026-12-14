using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WackyTown.Tools
{
    // Makes the Game scene look better: one global Volume with its profile (tone mapping, bloom, colour and a light vignette),
    // post-processing on the main camera, and the URP asset's shadow distance and anti-aliasing. Run Wacky Town > Make the game
    // look better with Assets/Scenes/Game.unity open. The profile's overrides are sub-assets of ProfilePath, so they persist with it.
    // Running it again repairs the profile: empty slots are removed, missing overrides are added, and the values already there are
    // kept. It does not save the scene: save that yourself (File > Save) once it looks right.
    public static class LookSetup
    {
        public const string ProfilePath = "Assets/Settings/GameLook.asset";
        const string VolumeName = "Look";

        [MenuItem("Wacky Town/Make the game look better")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Look setup: stop Play mode first.");
                return;
            }
            if (SceneManager.GetActiveScene().path != GameBuildSetup.GameScenePath)
            {
                Debug.LogError("Look setup: open " + GameBuildSetup.GameScenePath + " first, so it is the active scene.");
                return;
            }

            VolumeProfile profile = EnsureProfile();

            GameObject look = GameObject.Find(VolumeName);
            if (look == null) look = new GameObject(VolumeName);
            Volume volume = look.GetComponent<Volume>();
            if (volume == null) volume = look.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1;
            volume.sharedProfile = profile;

            Camera cam = Camera.main;
            if (cam != null)
            {
                UniversalAdditionalCameraData data = cam.GetComponent<UniversalAdditionalCameraData>();
                if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
            }

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.shadowDistance = 120f;
                urp.msaaSampleCount = 4;
                EditorUtility.SetDirty(urp);
                AssetDatabase.SaveAssetIfDirty(urp);
            }
            else Debug.LogWarning("Look setup: the URP asset was not found, so shadows and anti-aliasing are unchanged.");

            Debug.Log("Look setup: done. The Game scene is not saved yet. Check it in Play mode, then File > Save.");
        }

        // The look's profile at ProfilePath, made if it is missing and repaired if it is not. Running it again changes nothing that
        // is already right. Returns the profile, with its four overrides present once.
        public static VolumeProfile EnsureProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            // an empty slot (a component whose sub-asset is gone) is dropped, so the type can be added again
            profile.components.RemoveAll(c => c == null);

            Tonemapping tone = Ensure<Tonemapping>(profile, out bool added);
            if (added) tone.mode.Override(TonemappingMode.ACES);

            Bloom bloom = Ensure<Bloom>(profile, out added);
            if (added)
            {
                bloom.intensity.Override(0.25f);
                bloom.threshold.Override(1.0f);
                bloom.scatter.Override(0.7f);
            }

            ColorAdjustments colour = Ensure<ColorAdjustments>(profile, out added);
            if (added)
            {
                colour.postExposure.Override(0.1f);
                colour.contrast.Override(8f);
                colour.saturation.Override(10f);
            }

            Vignette vignette = Ensure<Vignette>(profile, out added);
            if (added)
            {
                vignette.intensity.Override(0.18f);
                vignette.smoothness.Override(0.4f);
            }

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return profile;
        }

        // The override of type T, added as a sub-asset of the profile if it is not there. Only a new one gets the look's values, so a
        // value the owner has tuned is kept. added says whether one was just added.
        static T Ensure<T>(VolumeProfile profile, out bool added) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing))
            {
                added = false;
                EditorUtility.SetDirty(existing);
                return existing;
            }
            T made = profile.Add<T>(true);
            made.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(made, profile);
            EditorUtility.SetDirty(made);
            added = true;
            return made;
        }
    }
}
