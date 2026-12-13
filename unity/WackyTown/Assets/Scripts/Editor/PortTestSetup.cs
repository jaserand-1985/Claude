using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WackyTown.Game;
using WackyTown.Tracks;

namespace WackyTown.Tools
{
    // Editor menu item for the first Unity test: puts the loom track's road and a car into the open scene, and points the
    // main camera at the car. Nothing is deleted. Back up the scene first; then run Wacky Town > Add stunt test road and car.
    public static class PortTestSetup
    {
        [MenuItem("Wacky Town/Add stunt test road and car")]
        public static void AddTestRoadAndCar()
        {
            var road = new GameObject("Road (loom)");
            var view = road.AddComponent<TrackView>(); // adds the MeshFilter and MeshRenderer it needs
            view.trackId = "loom";

            var car = new GameObject("Car (loom)");
            var drive = car.AddComponent<TrackCar>();
            drive.trackId = "loom";
            drive.carType = "jumper";

            if (Camera.main != null)
            {
                var chase = Camera.main.gameObject.AddComponent<ChaseCamera>();
                chase.target = car.transform;
            }

            Selection.activeGameObject = car;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Added the loom road and a car. Press Play. Arrow keys or WASD drive; set Auto Drive on the Car to let the AI drive.");
        }
    }
}
