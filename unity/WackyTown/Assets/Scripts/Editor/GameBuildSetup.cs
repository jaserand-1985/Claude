using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WackyTown.Game;

namespace WackyTown.Tools
{
    // Sets the project up to play and build the whole game. Run Wacky Town > Set up the game build. It:
    //  1. makes Assets/Scenes/Game.unity, the startup scene, if it is not there: a camera (with the chase camera), the sun, the day's
    //     fog and ambient, and the Town (TownView with its menus on), which opens on the title menu. An existing Game scene is left as it is.
    //  2. puts the Game scene first in File > Build Profiles' scene list, switched on; any other scene stays in the list, switched off.
    //  3. makes the menus' font assets (MenuFontSetup), if they are not there.
    //  4. adds the shaders the game finds by name (Shader.Find) to Always Included Shaders, so a build keeps them and all their variants.
    // The scene that is open is not touched, saved or closed: the Game scene is made beside it and closed again once it is saved. An
    // untitled scene has to be saved or closed first, as Unity cannot make a scene beside one. Running it again changes nothing.
    public static class GameBuildSetup
    {
        public const string GameScenePath = "Assets/Scenes/Game.unity";

        // The shaders the game finds by name. Nothing in a scene or a material asset uses them, so without this a build strips them.
        public static string[] ShaderNames()
        {
            return new[] { PlushCar.FabricShaderName, PlushCar.VertexColourShaderName, SkyView.ShaderName };
        }

        [MenuItem("Wacky Town/Set up the game build")]
        public static void SetUp()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Game build setup: stop Play mode first, then run Wacky Town > Set up the game build again.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath) == null)
            {
                if (!MakeGameScene()) return;
                Debug.Log("Game build setup: made " + GameScenePath + ".");
            }
            else
            {
                Debug.Log("Game build setup: " + GameScenePath + " is already there, so it is left as it is.");
            }
            PutGameSceneFirst();
            MenuFontSetup.Make();
            bool shaders = IncludeShaders();
            Debug.Log("Game build setup: done" + (shaders ? "." : ", but a shader is missing (see the error above).") +
                      " Open " + GameScenePath + " and press Play.");
        }

        // The startup scene, made beside the open scene and closed once saved. False, with the reason logged, if it could not be made.
        static bool MakeGameScene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene open = SceneManager.GetSceneAt(i);
                if (open.isLoaded && string.IsNullOrEmpty(open.path))
                {
                    Debug.LogError("Game build setup: an untitled scene is open. Save it (File > Save) or close it, then run " +
                                   "Wacky Town > Set up the game build again. Nothing was changed.");
                    return false;
                }
            }
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

            Scene before = SceneManager.GetActiveScene();
            Scene game = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(game); // new objects and the lighting settings go to the active scene
            SkyLook day = SkyLook.Of("day");

            // the camera: render.js's PerspectiveCamera(58, 16/9, 0.3, 1100); the chase camera sets the field of view as it drives
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 58f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 1100f;
            cameraObject.AddComponent<AudioListener>();
            ChaseCamera chase = cameraObject.AddComponent<ChaseCamera>();
            cameraObject.transform.position = new Vector3(0f, 30f, -60f); // render.js's camera.position.set(0, 30, 60), mirrored in z

            // the sun: the scene's main light, which the plush shaders and the road take; SkyView turns and tints it with the time of day
            var sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft; // the bias comes from the URP asset, as a light's own settings follow it by default
            RenderSettings.sun = sun;
            SkyView.ApplyLights(day);

            // the fog as SkyView sets it, so the build keeps the linear fog's shader variants (Unity keeps the fog modes its scenes use)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = UiKit.Hex(day.Fog);
            RenderSettings.fogStartDistance = 130f; // the medium tier's (SkyView.FogOf); the game sets its own as it starts
            RenderSettings.fogEndDistance = 540f;

            // the town, which opens on the title menu
            var townObject = new GameObject("Town");
            TownView town = townObject.AddComponent<TownView>();
            town.menus = true;
            town.viewCamera = camera;
            town.chase = chase;

            bool saved = EditorSceneManager.SaveScene(game, GameScenePath);
            if (before.IsValid() && before.isLoaded) SceneManager.SetActiveScene(before);
            EditorSceneManager.CloseScene(game, true);
            if (!saved)
            {
                Debug.LogError("Game build setup: could not save " + GameScenePath + ". Nothing else was changed.");
                return false;
            }
            return true;
        }

        // The Game scene first and switched on; the other scenes keep their places after it, switched off. Then the list is written to
        // disk, so it outlasts this Editor session.
        static void PutGameSceneFirst()
        {
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(GameScenePath, true) };
            foreach (EditorBuildSettingsScene s in current)
            {
                if (s.path == GameScenePath) continue;
                scenes.Add(new EditorBuildSettingsScene(s.path, false));
            }
            if (!SameList(current, scenes)) EditorBuildSettings.scenes = scenes.ToArray();
            SaveSceneList();
        }

        static bool SameList(EditorBuildSettingsScene[] a, System.Collections.Generic.List<EditorBuildSettingsScene> b)
        {
            if (a.Length != b.Count) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i].path != b[i].path || a[i].enabled != b[i].enabled) return false;
            return true;
        }

        public const string SceneListPath = "ProjectSettings/EditorBuildSettings.asset";

        // Writes only the scene list's settings file. AssetDatabase.SaveAssets would also write every other unsaved asset in the project.
        // The file is then read back, and the log says whether it starts on the Game scene.
        static void SaveSceneList()
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(SceneListPath))
                if (o != null) AssetDatabase.SaveAssetIfDirty(o);
            if (SceneListSavedWithGameFirst())
                Debug.Log("Game build setup: the scene list is saved to " + SceneListPath + ", with the Game scene first.");
            else
                Debug.LogWarning("Game build setup: the scene list starts on the Game scene in this Editor session, but " + SceneListPath +
                                 " on disk does not yet. File > Save Project writes it, along with any other unsaved changes.");
        }

        // True if the scene list on disk has the Game scene first and switched on.
        public static bool SceneListSavedWithGameFirst()
        {
            if (!File.Exists(SceneListPath)) return false;
            string text = File.ReadAllText(SceneListPath);
            return Regex.IsMatch(text, @"m_Scenes:\s*-\s*enabled:\s*1\s+path:\s*" + Regex.Escape(GameScenePath) + @"\s");
        }

        // Adds the game's shaders to Graphics settings' Always Included Shaders, where they are not there yet. False if one is missing
        // from the project (logged).
        public static bool IncludeShaders()
        {
            var settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            SerializedProperty list = settings.FindProperty("m_AlwaysIncludedShaders");
            bool allThere = true;
            bool changed = false;
            foreach (string name in ShaderNames())
            {
                Shader shader = Shader.Find(name);
                if (shader == null)
                {
                    Debug.LogError("Game build setup: the shader " + name + " is missing from the project.");
                    allThere = false;
                    continue;
                }
                if (Listed(list, shader)) continue;
                int at = list.arraySize;
                list.InsertArrayElementAtIndex(at);
                list.GetArrayElementAtIndex(at).objectReferenceValue = shader;
                changed = true;
            }
            if (changed)
            {
                settings.ApplyModifiedProperties();
                // only the graphics settings are written; AssetDatabase.SaveAssets would also write every other unsaved asset in the project
                AssetDatabase.SaveAssetIfDirty(GraphicsSettings.GetGraphicsSettings());
            }
            return allThere;
        }

        // True if every one of the game's shaders is in Always Included Shaders.
        public static bool ShadersIncluded()
        {
            var settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            SerializedProperty list = settings.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in ShaderNames())
            {
                Shader shader = Shader.Find(name);
                if (shader == null || !Listed(list, shader)) return false;
            }
            return true;
        }

        static bool Listed(SerializedProperty list, Shader shader)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return true;
            return false;
        }
    }

    // Before a player build: stops it if the game's shaders are not kept (the cars and the sky would draw pink), and warns if the
    // build does not start on the Game scene. Run Wacky Town > Set up the game build to fix either.
    public sealed class GameBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return 0; } }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!GameBuildSetup.ShadersIncluded())
                throw new BuildFailedException("Wacky Town: the game's shaders are not in Always Included Shaders, so the cars and the sky " +
                                               "would draw pink. Run Wacky Town > Set up the game build, then build again.");
            if (!MenuFontSetup.Made())
                Debug.LogWarning("Wacky Town: the menu fonts are not made, so the menus use the default font. Run Wacky Town > Make the menu fonts.");
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (!s.enabled) continue;
                if (s.path != GameBuildSetup.GameScenePath)
                    Debug.LogWarning("Wacky Town: the build starts on " + s.path + ", not " + GameBuildSetup.GameScenePath +
                                     ". Run Wacky Town > Set up the game build to start on the game.");
                return;
            }
        }
    }
}
