using System;
using UnityEngine;

namespace WackyTown.Game
{
    // The Settings screen's six choices (index.html's #settings, and the settings main.js keeps with its DEFAULTS). Each is kept as text in
    // PlayerPrefs under "wt." and its key. A value that is not one of the choices reads as the default.
    //
    // The units, the graphics, the time of day, the sound and the music act. Steering is saved here for when it is ported.
    public static class GameSettings
    {
        public const string Quality = "quality";   // graphics: auto, high, medium or low
        public const string Steering = "steering"; // buttons or tilt
        public const string TimeOfDay = "tod";     // day, sunset or night
        public const string Weather = "weather";
        public const string Sound = "sound";       // true or false
        public const string Music = "music";       // true or false

        const string KeyPrefix = "wt.";

        // the settings in the order the screen lists them
        public static string[] Keys()
        {
            return new[] { Quality, Steering, TimeOfDay, Weather, Sound, Music };
        }

        // a setting's label on the screen
        public static string Label(string key)
        {
            switch (key)
            {
                case Quality: return "Graphics";
                case Steering: return "Steering";
                case TimeOfDay: return "Time of day";
                case Weather: return "Weather";
                case Sound: return "Sound";
                case Music: return "Music";
                default: return key;
            }
        }

        // the choices a setting offers, in the order its buttons are shown
        public static string[] Choices(string key)
        {
            switch (key)
            {
                case Quality: return new[] { "auto", "high", "medium", "low" };
                case Steering: return new[] { "buttons", "tilt" };
                case TimeOfDay: return new[] { "cycle", "day", "sunset", "night" };
                case Weather: return new[] { "changing", "clear", "storm" };
                case Sound:
                case Music: return new[] { "true", "false" };
                default: return Array.Empty<string>();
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
                case "cycle": return "Cycle";
                case "changing": return "Auto";
                case "clear": return "Clear";
                case "storm": return "Storm";
                case "day": return "Day";
                case "sunset": return "Sunset";
                case "night": return "Night";
                case "true": return "On";
                case "false": return "Off";
                default: return choice;
            }
        }

        // the choice a setting has until the player picks one (main.js's DEFAULTS)
        public static string Default(string key)
        {
            switch (key)
            {
                case Quality: return "auto";
                case Steering: return "buttons";
                case TimeOfDay: return "cycle";
                case Weather: return "changing";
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
    }
}
