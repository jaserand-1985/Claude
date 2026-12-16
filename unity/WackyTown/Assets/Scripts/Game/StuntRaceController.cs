using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Tracks;

namespace WackyTown.Game
{
    // Runs a race or a clock on one stunt track. The rules are in Driving/StuntRace.cs, which steps every car; this script
    // feeds it the player's keys, draws each car with a TrackCar, and reports what happens to the console. TownView draws the
    // HUD, the gates and the results, and plays the sound, from the race each frame and the OnEvent, OnResult and OnPlayerCarEvents hooks.
    public sealed class StuntRaceController : MonoBehaviour
    {
        public string courseId = "loom";  // a stunt course, as StuntCourses.cs names them
        public bool beatTheClock;         // false: a checkpoint race against three rivals
        public string playerType = "jumper";
        public ChaseCamera chase;         // optional: the chase camera follows the player's car
        public bool logEvents = true;
        public IGameStore Store;          // the store the race writes to: the town's, when the game gives one, so that both write one state
        public bool Paused;               // true: the race stands still (the pause menu)
        public string PlayerColour;       // the player's car's body colour as hex, or null or empty for the car's own colour
        public Action<RaceEvent> OnEvent; // the owner's hook: each event of a frame, after it is logged (its banners and sounds)
        public Action<RaceResult> OnResult; // the owner's hook: the results, once, when the race is over
        public Action<List<CarEvent>> OnPlayerCarEvents; // the owner's hook: the player's car events of each frame (its sounds)
        public Action<List<RaceCarEvent>> OnRivalCarEvents; // the owner's hook: the rivals' car events of each frame, with their places (its sounds)

        // The save file the stunt race and the town share (the bank, the garage and the bests).
        public const string SaveFileName = "wacky-town-save.txt";

        StuntRace race;
        readonly List<TrackCar> views = new List<TrackCar>();
        IGameStore store; // the bests, the bank, the first-win flags and the upgrades

        // The race, once it has started (null before), and the player's car, for the owner's HUD and camera.
        public StuntRace Race { get { return race; } }
        public TrackCar PlayerView { get { return views.Count > 0 ? views[0] : null; } }
        public TouchControls touchControls; // the touch controls the cars read beside the keys (null: none); the owner sets it before Start
        double steer;
        bool reported;
        internal bool TourGas; // Set only by the opt-in ability screenshot tour.

        void Start()
        {
            StuntCourse course = StuntCourses.Find(courseId);
            if (course == null)
            {
                Debug.LogError("StuntRaceController: no stunt course called " + courseId);
                enabled = false;
                return;
            }

            TrackFile file = TrackLibrary.LoadTracks();
            TrackData data = Array.Find(file.tracks, t => t.id == course.Id);
            TrackPath path = TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
            RaceKind kind = beatTheClock ? RaceKind.Clock : RaceKind.Race;
            store = Store ?? new FileGameStore(Path.Combine(Application.persistentDataPath, SaveFileName));
            race = new StuntRace(path, course, kind, playerType, 2.0, () => (double)UnityEngine.Random.value, store);

            // Run the original road-frame simulation for the entire grid. Its body springs
            // are visual only, so a tire sliding across the road cannot overturn the car.
            race.Player.Rider.DriftControls = true;

            foreach (RaceRacer r in race.Racers)
            {
                // Keep the existing AI braking plan for crests and bank transitions.
                r.Driver?.PlanForSuspension();
                var go = new GameObject(r.Me ? "Player car" : r.Name);
                go.transform.SetParent(transform, false); // the cars go with the race, so that the owner can destroy this object to end it
                TrackCar view = go.AddComponent<TrackCar>();
                view.touchControls = touchControls;
                if (r.Me) view.bodyColour = PlayerColour;
                view.Attach(path, r.Car, r.Rider, !r.Me);
                views.Add(view);
            }
            if (chase != null) chase.target = views[0].transform;

            Debug.Log("[Race] " + course.Name + " (" + kind + "): " + race.Racers.Count + " cars, " + race.Gates.Count
                + " gates, track " + path.Length.ToString("F1") + " m");
        }

        void Update()
        {
            if (race == null || Paused) return;
            double dt = Time.deltaTime;

            // the keys and the gamepad, smoothed as input.js smooths them
            DriveKeys keys = DriveInput.Read(touchControls);
            steer = TrackRider.Steering(steer, keys.Left, keys.Right, keys.PadSteer, Math.Min(dt, .1));
            race.SetInput(new RaceInput
            {
                Steer = steer,
                Throttle = TourGas ? 1 : keys.GasAmount,
                Brake = keys.BrakeAmount,
                Handbrake = keys.Handbrake
            });
            // the special (main.js 'ability'): it goes off if it can; if the car has one that cannot go off yet, the button clicks
            if (keys.Ability && race.KeysOn && !race.PressAbility() && race.Player.Car.Abil != null && UiKit.ButtonSound != null)
                UiKit.ButtonSound();

            race.Advance(dt);
            foreach (TrackCar view in views) view.Refresh();
            views[0].AddShakes(race.PlayerCarEvents);
            if (OnPlayerCarEvents != null) OnPlayerCarEvents(race.PlayerCarEvents);
            if (OnRivalCarEvents != null) OnRivalCarEvents(race.RivalCarEvents);
            foreach (RaceEvent e in race.Events)
            {
                Report(e);
                if (OnEvent != null) OnEvent(e);
            }
            if (race.Result != null && !reported)
            {
                reported = true;
                ReportResult(race.Result);
                if (OnResult != null) OnResult(race.Result);
            }
        }

        void Report(RaceEvent e)
        {
            if (!logEvents) return;
            string detail = e.Text != null ? " " + e.Text : "";
            if (e.Kind == RaceEventKind.Crash) detail = " impulse " + e.Impulse.ToString("F2") + " between racers " + e.Racer + " and " + e.Other;
            Debug.Log("[Race] " + race.Time.ToString("F2") + " s " + e.Kind + " racer " + e.Racer + detail);
        }

        void ReportResult(RaceResult result)
        {
            var file = store as FileGameStore;
            if (file != null && file.SaveError != null) Debug.LogWarning("[Race] Could not save: " + file.SaveError);
            Debug.Log("[Race] Results: " + result.Title + ". Earned " + result.Earned + " (bonus " + result.Bonus + ").");
            string left = result.Left.HasValue ? ", " + result.Left.Value.ToString("F2") + " s left" : "";
            Debug.Log("[Race] Time " + Show(result.Time) + ", best " + Show(result.Best)
                + (result.IsBest ? " (a new best)" : "") + left);
            if (result.Rows == null) return;
            foreach (RaceRow row in result.Rows) Debug.Log("[Race]   " + row.Pos + ". " + row.Name + " " + Show(row.Time));
        }

        static string Show(double? seconds)
        {
            return seconds.HasValue ? seconds.Value.ToString("F2") + " s" : "--";
        }
    }
}
