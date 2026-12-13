using System;
using UnityEngine;

namespace WackyTown.Game
{
    // The Settings screen's six choices (index.html's #settings, and the settings main.js keeps with its DEFAULTS). Each is kept as text in
    // PlayerPrefs under "wt." and its key. A value that is not one of the choices reads as the default.
    //
    // Only the speed's units act so far. The graphics, steering, time of day, sound and music are saved here for when those parts of the
    // game are ported.
    public static class GameSettings
    {
        public const string Quality = "quality";   // graphics: auto, high, medium or low
        public const string Steering = "steering"; // buttons or tilt
        public const string TimeOfDay = "tod";     // day, sunset or night
        public const string Sound = "sound";       // true or false
        public const string Music = "music";       // true or false
        public const string Units = "units";       // mph or kmh

        const string KeyPrefix = "wt.";

        // the settings in the order the screen lists them
        public static string[] Keys()
        {
            return new[] { Quality, Steering, TimeOfDay, Sound, Music, Units };
        }

        // a setting's label on the screen
        public static string Label(string key)
        {
            switch (key)
            {
                case Quality: return "Graphics";
                case Steering: return "Steering";
                case TimeOfDay: return "Time of day";
                case Sound: return "Sound";
                case Music: return "Music";
                default: return "Speed in";
            }
        }

        // the choices a setting offers, in the order its buttons are shown
        public static string[] Choices(string key)
        {
            switch (key)
            {
                case Quality: return new[] { "auto", "high", "medium", "low" };
                case Steering: return new[] { "buttons", "tilt" };
                case TimeOfDay: return new[] { "day", "sunset", "night" };
                case Sound:
                case Music: return new[] { "true", "false" };
                default: return new[] { "mph", "kmh" };
            }
        }

        // the words on a choice's button
        public static string Name(string choice)
        {
            switch (choice)
            {
                case "auto": return "Auto";
                case "high": return "High";
                case "medium": return "Medium";
                case "low": return "Low";
                case "buttons": return "Buttons";
                case "tilt": return "Tilt phone";
                case "day": return "Day";
                case "sunset": return "Sunset";
                case "night": return "Night";
                case "true": return "On";
                case "false": return "Off";
                case "mph": return "MPH";
                default: return "KM/H";
            }
        }

        // the choice a setting has until the player picks one (main.js's DEFAULTS)
        public static string Default(string key)
        {
            switch (key)
            {
                case Quality: return "auto";
                case Steering: return "buttons";
                case TimeOfDay: return "day";
                case Units: return "mph";
                default: return "true";
            }
        }

        // the choice a setting has now: the one saved, or the default
        public static string Get(string key)
        {
            string saved = PlayerPrefs.GetString(KeyPrefix + key, Default(key));
            return Array.IndexOf(Choices(key), saved) >= 0 ? saved : Default(key);
        }

        public static void Set(string key, string choice)
        {
            PlayerPrefs.SetString(KeyPrefix + key, choice);
        }

        // the speed is shown in km/h rather than in miles an hour
        public static bool KmH
        {
            get { return Get(Units) == "kmh"; }
        }
    }
}
