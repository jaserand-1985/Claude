using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Tracks;

namespace WackyTown.Game
{
    // Runs a race or a clock on one stunt track. The rules are in Driving/StuntRace.cs, which steps every car; this script
    // feeds it the player's keys, draws each car with a TrackCar, and reports what happens to the console. The HUD, the
    // results screen, the gates and the sound are not ported yet.
    public sealed class StuntRaceController : MonoBehaviour
    {
        public string courseId = "loom";  // a stunt course, as StuntCourses.cs names them
        public bool beatTheClock;         // false: a checkpoint race against three rivals
        public string playerType = "jumper";
        public ChaseCamera chase;         // optional: the chase camera follows the player's car
        public bool logEvents = true;

        // The save file the stunt race and the town share (the bank, the garage and the bests).
        public const string SaveFileName = "wacky-town-save.txt";

        StuntRace race;
        readonly List<TrackCar> views = new List<TrackCar>();
        FileGameStore store; // the bests, the bank, the first-win flags and the upgrades, saved to the game's save file
        double steer;
        bool reported;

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
            store = new FileGameStore(Path.Combine(Application.persistentDataPath, SaveFileName));
            race = new StuntRace(path, course, kind, playerType, 2.0, () => (double)UnityEngine.Random.value, store);

            foreach (RaceRacer r in race.Racers)
            {
                var go = new GameObject(r.Me ? "Player car" : r.Name);
                TrackCar view = go.AddComponent<TrackCar>();
                view.Attach(path, r.Car, r.Rider, !r.Me);
                views.Add(view);
            }
            if (chase != null) chase.target = views[0].transform;

            Debug.Log("[Race] " + course.Name + " (" + kind + "): " + race.Racers.Count + " cars, " + race.Gates.Count
                + " gates, track " + path.Length.ToString("F1") + " m");
        }

        void Update()
        {
            if (race == null) return;
            double dt = Time.deltaTime;

            // the keys, smoothed as input.js smooths them
            DriveKeys keys = DriveInput.Read();
            double target = (keys.Right ? 1 : 0) - (keys.Left ? 1 : 0);
            steer = SteerSmoothing.Smooth(steer, target, Math.Min(dt, 0.1));
            race.SetInput(new RaceInput
            {
                Steer = steer,
                Throttle = keys.Gas ? 1 : 0,
                Brake = keys.Brake ? 1 : 0,
                Handbrake = keys.Handbrake
            });

            race.Advance(dt);
            foreach (TrackCar view in views) view.Refresh();
            views[0].AddShakes(race.PlayerCarEvents);
            foreach (RaceEvent e in race.Events) Report(e);
            if (race.Result != null && !reported)
            {
                reported = true;
                ReportResult(race.Result);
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
            if (store.SaveError != null) Debug.LogWarning("[Race] Could not save: " + store.SaveError);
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
