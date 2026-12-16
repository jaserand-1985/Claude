using System;

namespace WackyTown.Driving
{
    // A course in the stunt park (COURSES in modes.js). Its id is the stunt track's id. Tier is how well it pays (1 to 4,
    // as the town courses' order), Clock is the time to beat, in seconds, and Blurb is the card's text, as modes.js has it.
    public sealed class StuntCourse
    {
        public string Id;
        public string Name;
        public string Blurb;
        public int Tier;
        public double Clock;
    }

    public static class StuntCourses
    {
        // The stunt courses, in the order the game lists them. A new array each call, so a test may change a clock.
        public static StuntCourse[] All()
        {
            return new[]
            {
                Make("loom", "Loop-de-Loom", 1, 45, "A banked sweeper, a hill to fly off, a loop, a gap to jump and a hairpin."),
                Make("bobbin", "Bobbin Twister", 2, 55, "Spiral up round a giant cotton reel, plunge, loop twice, ride the wall and jump two gaps."),
                Make("thimble", "Thimble Thunder", 3, 55, "A ski jump past a giant thimble, a huge loop, a slalom, stepping-stone jumps and a wall ride."),
                Make("button", "Button Bounce", 3, 55, "Camel humps, zigzag hairpins up a hill, islands on stacks of giant buttons, a wall ride and a loop."),
                Make("pincushion", "Pincushion Peak", 4, 60, "A narrow ridge high over the mat, a corkscrew down round a giant pincushion, a loop and a jump."),
                Make("zipper", "Zipper Zoom", 1, 85, "Two zips of little humps, a stacked crossing over itself, a loop, a building tunnel and two speed-gated jumps."),
                Make("slalom", "Needle Slalom", 2, 75, "Two slaloms of tight banked bends between giant needles, a corkscrew, a wall ride, a loop and a jump."),
                Make("rolling", "Rolling Pin Hops", 2, 70, "Six big humps to fly over, a loop with a speed pad, and three jumps, two of them with an island between."),
                Make("yoyo", "Yo-Yo Drop", 3, 70, "A steep plunge off the top, a big loop, a banked hairpin, a jump, an open sweeper and a double jump."),
                Make("thread", "Thread Walk", 4, 100, "A stacked ring over the start, a narrow thread of road, a corkscrew round a giant pompom, a loop, two jumps and bends with open edges."),
                Make("gate", "Speed Gate", 3, 90, "Five speed gates on a snowy plateau, each needing its own speed, with a long straight between to build up. Then a U-turn, an open sweep, a speed pad and a loop."),
                Make("double", "Double Trouble", 3, 90, "A double jump (a medium speed clears both gaps), a stacked ring over the start, a tunnel, a loop, a second double jump and a sweeper with open edges and humps."),
                Make("crest", "Crest Control", 3, 90, "A stacked ring over the start, then two steep climbs over crests: take each top at a controlled speed or fly off the far side. A tunnel, a loop and a sweeper with open edges."),
                Make("twin", "Twin Gaps", 4, 100, "A stacked ring over the start, two double jumps back to back, the second with a faster window, a tunnel, a loop and a sweeper with open edges."),
                Make("summit", "Summit Control", 4, 100, "A stacked ring over the start, a steep climb over a tight crest, a double jump, a loop and a sweeper with open edges."),
                Make("triple", "Triple Trouble", 4, 75, "A stacked ring over the start, then two rows of three gaps with short islands between them, a tunnel, a loop and an open sweeper. The speed has to stay in a narrow window all the way through."),
                Make("gatekeep", "Gate Keeper", 4, 100, "A stacked ring over the start, then five gaps that need 98 to 107 mph, with speed pads, a loop, a sweeper with open edges and a rock tunnel."),
                Make("climbdrop", "Summit Drop", 4, 100, "A stacked ring over the start, a long steep climb over a tight crest, a drop, then a gap that needs 103 mph. After a loop, an open sweeper, humps and a tunnel, a last gap needs 98 mph."),
                Make("loopline", "Loop Relay", 4, 85, "A stacked ring over the start, then three loops and two double jumps, with an open sweeper before the finish."),
                Make("finale", "Grand Finale", 4, 105, "A stacked ring over the start, then a crest, a tunnel, a double jump, a controlled crest, two gaps, a loop and an open sweeper."),
                Make("ribbonrush", "Ribbon Rush", 2, 76, "Follow the red ribbon downhill, loop through the bows and jump the gift gap."),
            };
        }

        // The course with this id, or null when there is none.
        public static StuntCourse Find(string id)
        {
            return Array.Find(All(), course => course.Id == id);
        }

        static StuntCourse Make(string id, string name, int tier, double clock, string blurb)
        {
            return new StuntCourse { Id = id, Name = name, Tier = tier, Clock = clock, Blurb = blurb };
        }
    }
}
