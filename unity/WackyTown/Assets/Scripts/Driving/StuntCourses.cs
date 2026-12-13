using System;

namespace WackyTown.Driving
{
    // A course in the stunt park (COURSES in modes.js). Its id is the stunt track's id. Tier is how well it pays (1 to 4,
    // as the town courses' order), and Clock is the time to beat, in seconds.
    public sealed class StuntCourse
    {
        public string Id;
        public string Name;
        public int Tier;
        public double Clock;
    }

    public static class StuntCourses
    {
        // The twenty stunt courses, in the order the game lists them. A new array each call, so a test may change a clock.
        public static StuntCourse[] All()
        {
            return new[]
            {
                Make("loom", "Loop-de-Loom", 1, 45),
                Make("bobbin", "Bobbin Twister", 2, 55),
                Make("thimble", "Thimble Thunder", 3, 55),
                Make("button", "Button Bounce", 3, 55),
                Make("pincushion", "Pincushion Peak", 4, 60),
                Make("zipper", "Zipper Zoom", 1, 85),
                Make("slalom", "Needle Slalom", 2, 75),
                Make("rolling", "Rolling Pin Hops", 2, 70),
                Make("yoyo", "Yo-Yo Drop", 3, 70),
                Make("thread", "Thread Walk", 4, 100),
                Make("gate", "Speed Gate", 3, 90),
                Make("double", "Double Trouble", 3, 90),
                Make("crest", "Crest Control", 3, 90),
                Make("twin", "Twin Gaps", 4, 100),
                Make("summit", "Summit Control", 4, 100),
                Make("triple", "Triple Trouble", 4, 75),
                Make("gatekeep", "Gate Keeper", 4, 100),
                Make("climbdrop", "Summit Drop", 4, 100),
                Make("loopline", "Loop Relay", 4, 85),
                Make("finale", "Grand Finale", 4, 105),
            };
        }

        // The course with this id, or null when there is none.
        public static StuntCourse Find(string id)
        {
            return Array.Find(All(), course => course.Id == id);
        }

        static StuntCourse Make(string id, string name, int tier, double clock)
        {
            return new StuntCourse { Id = id, Name = name, Tier = tier, Clock = clock };
        }
    }
}
