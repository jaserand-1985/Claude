using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WackyTown.Tools
{
    // Makes the Game scene look better: one global Volume (tone mapping, bloom, colour and a light vignette), post-processing on the
    // main camera, and the URP asset's shadow distance and anti-aliasing. Run Wacky Town > Make the game look better with
    // Assets/Scenes/Game.unity open. It writes only its profile asset and the URP asset. It does not save the scene: save that
    // yourself (File > Save) once it looks right. Running it again changes nothing that is already set.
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

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null) profile = MakeProfile();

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

        // The look's settings, written once to ProfilePath.
        static VolumeProfile MakeProfile()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.25f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.7f);

            ColorAdjustments colour = profile.Add<ColorAdjustments>(true);
            colour.postExposure.Override(0.1f);
            colour.contrast.Override(8f);
            colour.saturation.Override(10f);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.4f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return profile;
        }
    }
}
