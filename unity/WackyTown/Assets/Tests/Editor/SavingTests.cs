using System;
using System.IO;
using NUnit.Framework;
using WackyTown.Driving;

namespace WackyTown.Tests
{
    // Checks the save file (Driving/FileGameStore.cs): what is saved is there after a reload, with its exact value; a missing
    // file is an empty save; a damaged file keeps its good lines; and a failed write is reported without stopping the game.
    // Each test writes to its own temporary file and removes it afterwards.
    [TestFixture]
    public class SavingTests
    {
        static string NewPath()
        {
            return Path.Combine(Path.GetTempPath(), "wacky-town-test-" + Guid.NewGuid().ToString("N") + ".txt");
        }

        static void Delete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
        }

        [Test]
        public void WhatIsSavedIsThereAfterAReload()
        {
            string path = NewPath();
            try
            {
                var first = new FileGameStore(path);
                first.Bank = 1234;
                first.SetBest("best.loom.race", 40.123456789012);
                first.SetFlag("win.loom", true);
                first.SetLevels("jumper", new UpgradeLevels { Engine = 2, Accel = 3, Handling = 1, Special = 4 });

                var again = new FileGameStore(path);
                Assert.AreEqual(1234, again.Bank);
                Assert.AreEqual(40.123456789012, again.GetBest("best.loom.race").Value, 0, "the best time keeps its exact value");
                Assert.IsTrue(again.GetFlag("win.loom"));
                Assert.IsFalse(again.GetFlag("win.bobbin"), "a course not won has no flag");
                Assert.IsNull(again.GetBest("best.loom.clock"), "a course never run has no best");
                UpgradeLevels levels = again.GetLevels("jumper");
                Assert.AreEqual(2, levels.Engine);
                Assert.AreEqual(3, levels.Accel);
                Assert.AreEqual(1, levels.Handling);
                Assert.AreEqual(4, levels.Special);
                Assert.IsNull(again.SaveError, "the writes worked");
            }
            finally
            {
                Delete(path);
            }
        }

        [Test]
        public void AMissingFileIsAnEmptySave()
        {
            string path = NewPath();
            var store = new FileGameStore(path);
            Assert.AreEqual(0, store.Bank);
            Assert.IsNull(store.GetBest("best.loom.race"));
            Assert.IsFalse(store.GetFlag("win.loom"));
            Assert.AreEqual(0, store.GetLevels("jumper").Engine);
            Assert.IsFalse(File.Exists(path), "reading does not create the file");
        }

        [Test]
        public void ADamagedFileKeepsItsGoodLines()
        {
            string path = NewPath();
            try
            {
                File.WriteAllText(path, "wacky-town-save 1\nbank\t700\nthis line has no tab\nbest.loom.race\tfast\nupg.jumper\t2,x,1,4\nwin.loom\ttrue\n");
                var store = new FileGameStore(path);
                Assert.AreEqual(700, store.Bank, "the bank line is read");
                Assert.IsNull(store.GetBest("best.loom.race"), "a best that is not a number is no best");
                Assert.AreEqual(0, store.GetLevels("jumper").Engine, "levels that do not parse are zero");
                Assert.IsTrue(store.GetFlag("win.loom"), "a flag written as true reads as true");

                store.Bank = 800; // saving again rewrites the file in full, so the damage is gone
                var again = new FileGameStore(path);
                Assert.AreEqual(800, again.Bank);
                Assert.IsTrue(again.GetFlag("win.loom"));
            }
            finally
            {
                Delete(path);
            }
        }

        [Test]
        public void AFailedWriteIsReportedAndTheGameKeepsGoing()
        {
            // a folder that does not exist, so the write fails
            string path = Path.Combine(NewPath() + ".folder", "save.txt");
            var store = new FileGameStore(path);
            store.Bank = 500;
            Assert.AreEqual(500, store.Bank, "the value is kept in memory");
            Assert.IsNotNull(store.SaveError, "the failed write is reported");
        }
    }
}
