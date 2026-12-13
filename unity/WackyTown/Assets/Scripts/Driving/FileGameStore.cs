using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace WackyTown.Driving
{
    // The game's saved values in one text file: the bank, each course's best time, the first-win flags and each car's upgrade
    // levels. The three.js game keeps the same values in localStorage under the same keys ('bank', 'best.<course>.<kind>',
    // 'win.<course>' and 'upg'), so the keys here follow it. The file is a header line, then one key, a tab and a value per line.
    // A missing file, or a line that does not parse, reads as the default for that value, as store.get does in util.js.
    public sealed class FileGameStore : IGameStore
    {
        const string Header = "wacky-town-save 1";
        readonly string path;
        readonly Dictionary<string, string> values = new Dictionary<string, string>();

        // The message from the last write that failed, or null when the last write worked. A failed write leaves the game
        // running with the value in memory, as store.set does in util.js when the browser refuses to store it.
        public string SaveError { get; private set; }

        public FileGameStore(string path)
        {
            this.path = path;
            Read();
        }

        public int Bank
        {
            get { return Math.Max(0, ReadInt("bank")); }
            set
            {
                values["bank"] = value.ToString(CultureInfo.InvariantCulture);
                Write();
            }
        }

        public double? GetBest(string key)
        {
            string text;
            double value;
            if (values.TryGetValue(key, out text) && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return value;
            return null;
        }

        public void SetBest(string key, double time)
        {
            values[key] = time.ToString("R", CultureInfo.InvariantCulture); // the shortest text that reads back as the same number
            Write();
        }

        public bool GetFlag(string key)
        {
            string text;
            return values.TryGetValue(key, out text) && text == "true";
        }

        public void SetFlag(string key, bool value)
        {
            values[key] = value ? "true" : "false";
            Write();
        }

        // A car with nothing saved, or with levels that do not parse, has no upgrades
        public UpgradeLevels GetLevels(string car)
        {
            string text;
            UpgradeLevels parsed = values.TryGetValue("upg." + car, out text) ? ParseLevels(text) : null;
            return parsed ?? new UpgradeLevels();
        }

        public void SetLevels(string car, UpgradeLevels levels)
        {
            values["upg." + car] = string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}",
                levels.Engine, levels.Accel, levels.Handling, levels.Special);
            Write();
        }

        int ReadInt(string key)
        {
            string text;
            int value;
            return values.TryGetValue(key, out text) && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)
                ? value
                : 0;
        }

        static UpgradeLevels ParseLevels(string text)
        {
            string[] parts = text.Split(',');
            if (parts.Length != 4) return null;
            int[] v = new int[4];
            for (int i = 0; i < 4; i++)
            {
                if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i])) return null;
            }
            return new UpgradeLevels { Engine = v[0], Accel = v[1], Handling = v[2], Special = v[3] };
        }

        // Reads the file into memory. A missing file reads as an empty save. A line with no tab (the header, or damage) is skipped.
        void Read()
        {
            values.Clear();
            if (!File.Exists(path)) return;
            try
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    int tab = line.IndexOf('\t');
                    if (tab > 0) values[line.Substring(0, tab)] = line.Substring(tab + 1);
                }
            }
            catch (IOException e)
            {
                SaveError = e.Message;
            }
            catch (UnauthorizedAccessException e)
            {
                SaveError = e.Message;
            }
        }

        // Writes the whole save to a temporary file, then puts it in place, so a write that fails part way keeps the last good save.
        void Write()
        {
            var text = new StringBuilder(Header).Append('\n');
            foreach (KeyValuePair<string, string> pair in values)
            {
                text.Append(pair.Key).Append('\t').Append(pair.Value).Append('\n');
            }

            string temp = path + ".tmp";
            try
            {
                File.WriteAllText(temp, text.ToString());
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                SaveError = null;
            }
            catch (IOException e)
            {
                SaveError = e.Message;
            }
            catch (UnauthorizedAccessException e)
            {
                SaveError = e.Message;
            }
        }
    }
}
