using System;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // A checkpoint on a town course, as modes.js's cpFrom gives it: where it is, its height on the ground, and its yaw (a quarter turn for a
    // checkpoint on a road that runs along x).
    public struct TownCheckpoint
    {
        public double X, Y, Z, Yaw;
    }

    // A town course (modes.js COURSES, the ones without a stunt track): its name, where the grid starts, how long the clock gives, and its
    // checkpoints in junction-grid units. Tier is the course's place in COURSES, which is also how much it pays.
    public sealed class TownCourse
    {
        public string Id, Name, Blurb;
        public double StartI, StartJ, StartH; // the grid's start, in grid units, and the heading of the cars on it
        public double Clock;                  // the seconds on the clock
        public int Tier;
        public int PassDirection; // +/- direction on a closed course, 0 uses the town street graph
        public double[] FestivalGates; // distance along FestivalRoute, including the grid
        public double[][] Checkpoints;        // each one is [i, j]; one of the two is a half, so that the checkpoint is on a road
    }

    public static class TownCourses
    {
        static TownCourse Coast(bool outbound)
        {
            double Grid(double m) => (TownLayout.HALF+m)/TownLayout.P;
            int[] gates=outbound ? new[]{356,439,554,662,735,873,964,1086,1146,1280,1372,1490,1616,1712}
                                 : new[]{1642,1536,1438,1372,1294,1244,1110,1044,964,852,731,620,439,278};
            double Z(int x) => x==439 ? 15 : x==554 ? -9 : x<612 ? 0 : CanyonRoute.Z(x);
            return new TownCourse
            {
                Id=outbound?"sunset-sprint":"ribbon-run",
                Name=outbound?"Sunset Sprint":"Ribbon Run",
                Blurb=outbound?"Over the canyon to Sunset Cove and the sea."
                              :"Race from the lighthouse to Wacky Town.",
                StartI=Grid(outbound?272:1742), StartJ=5,
                StartH=(outbound?1:-1)*Math.PI/2, PassDirection=outbound?-1:1,
                Tier=2, Clock=outbound?82:85,
                Checkpoints=Array.ConvertAll(gates,x=>new[]{Grid(x),Grid(Z(x))})
            };
        }

        static TownCourse Pass(bool west)
        {
            // Keep the gates out of the tunnel roofs. Both finishes leave braking room.
            double[] gates = west ? new double[] { 325, 432, 536, 644, 759, 875, 952, 1086, 1160 }
                                  : new double[] { 1100, 995, 906, 746, 628, 555, 425, 362, 272 };
            double Grid(double metres) => (TownLayout.HALF + metres) / TownLayout.P;
            return new TownCourse
            {
                Id = west ? "pine-express" : "summit-return",
                Name = west ? "Pine Falls Express" : "Summit Return",
                Blurb = west ? "Wacky Town to Pine Falls via the high bridge."
                             : "From Pine Falls, chase the downhill into Wacky Town.",
                StartI = Grid(west ? -275 : -1215), StartJ = Grid(0),
                StartH = (west ? -1 : 1) * Math.PI / 2, PassDirection = west ? 1 : -1,
                Tier = 1, Clock = west ? 53 : 56,
                Checkpoints = Array.ConvertAll(gates, u => new[] { Grid(-u), Grid(WestRoute.Center(u)) })
            };
        }

        // COURSES in modes.js, the town ones, in the order it lists them.
        public static TownCourse[] All()
        {
            return new[]
            {
                new TownCourse
                {
                    Id = "dash", Name = "Button Dash", Tier = 0, Clock = 52,
                    Blurb = "A quick loop round downtown and the park.",
                    StartI = 5.35, StartJ = 5, StartH = Math.PI / 2,
                    Checkpoints = new[] { new[] { 7.5, 5 }, new[] { 8, 3.5 }, new[] { 5.5, 2 }, new[] { 3, 3.5 }, new[] { 4.5, 5 } },
                },
                new TownCourse
                {
                    Id = "river", Name = "Riverside Rumble", Tier = 1, Clock = 95,
                    Blurb = "Over the bridges and back. Brave drivers take the river jump.",
                    StartI = 2.6, StartJ = 5, StartH = Math.PI / 2,
                    Checkpoints = new[] { new[] { 2.5, 6 }, new[] { 2, 7.5 }, new[] { 5.5, 9 }, new[] { 9, 7.5 }, new[] { 8, 5.5 }, new[] { 4.5, 6 }, new[] { 4, 8.5 } },
                },
                new TownCourse
                {
                    Id = "tour", Name = "Grand Fluff Tour", Tier = 2, Clock = 150,
                    Blurb = "The whole town, edge to edge. Bring snacks.",
                    StartI = 0.6, StartJ = 0, StartH = Math.PI / 2,
                    Checkpoints = new[]
                    {
                        new[] { 5.5, 0 }, new[] { 9, 1.5 }, new[] { 10, 4.5 }, new[] { 8, 7.5 }, new[] { 9.5, 10 },
                        new[] { 5.5, 9 }, new[] { 1, 8.5 }, new[] { 2, 5.5 }, new[] { 0, 3.5 }, new[] { 3.5, 4 },
                    },
                },
                Pass(true), Pass(false),
                Coast(true), Coast(false),
                FestivalRoute.Course(true), FestivalRoute.Course(false),
            };
        }

        // The course with this id, or null.
        public static TownCourse Find(string id)
        {
            foreach (TownCourse course in All())
            {
                if (course.Id == id) return course;
            }
            return null;
        }
    }
}
