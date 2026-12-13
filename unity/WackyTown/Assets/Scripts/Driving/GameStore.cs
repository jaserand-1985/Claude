using System.Collections.Generic;

namespace WackyTown.Driving
{
    // What the game keeps between runs: the best time of each course and kind, the first-win flags, the bank, and each car's
    // garage upgrades. The three.js game keeps these in localStorage (store.get and store.set in util.js). The Unity side
    // saves them to a file with FileGameStore. MemoryGameStore is for the tests and the harness.
    public interface IGameStore
    {
        double? GetBest(string key);
        void SetBest(string key, double time);
        bool GetFlag(string key);
        void SetFlag(string key, bool value);
        int Bank { get; set; }
        UpgradeLevels GetLevels(string car);
        void SetLevels(string car, UpgradeLevels levels);
    }

    // The store in memory: for the tests, the harness and the controller.
    public sealed class MemoryGameStore : IGameStore
    {
        readonly Dictionary<string, double> bests = new Dictionary<string, double>();
        readonly Dictionary<string, bool> flags = new Dictionary<string, bool>();
        readonly Dictionary<string, UpgradeLevels> levels = new Dictionary<string, UpgradeLevels>();

        public int Bank { get; set; }

        public double? GetBest(string key)
        {
            double value;
            return bests.TryGetValue(key, out value) ? value : (double?)null;
        }

        public void SetBest(string key, double time)
        {
            bests[key] = time;
        }

        public bool GetFlag(string key)
        {
            bool value;
            return flags.TryGetValue(key, out value) && value;
        }

        public void SetFlag(string key, bool value)
        {
            flags[key] = value;
        }

        // a car with nothing saved has no upgrades
        public UpgradeLevels GetLevels(string car)
        {
            UpgradeLevels saved;
            return levels.TryGetValue(car, out saved) ? saved.Copy() : new UpgradeLevels();
        }

        public void SetLevels(string car, UpgradeLevels value)
        {
            levels[car] = value.Copy();
        }
    }
}
