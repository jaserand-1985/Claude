using System;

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
        public double[][] Checkpoints;        // each one is [i, j]; one of the two is a half, so that the checkpoint is on a road
    }

    public static class TownCourses
    {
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
