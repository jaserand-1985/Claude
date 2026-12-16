using System;
using System.Collections.Generic;
using WackyTown.Driving;
using WackyTown.Town;

namespace WackyTown.Game
{
    // The particles that main.js's events(dt) makes on top of the game's own events and the props' smashes: the spray of a hydrant that
    // has been knocked over, the stars over the dizzy townsfolk and the dazed cars, the flames of a nitro and the sparkles of a super
    // grip while the special runs, the stuffing a battered car sheds, the tyre smoke of a hard drift, and the ring of stars that flies out
    // of a Sprinkle Blast. They draw their random numbers from the particles' own stream, so the game's physics keeps its random numbers.
    public sealed class JoyrideFx
    {
        const double SprayTime = 5;      // seconds a hydrant sprays after it is knocked over (main.js: t: 5)
        const double StarEvery = 0.12;   // seconds between rounds of stars (main.js: starT = 0.12)
        const double StarReach = 60;     // metres from the focus within which stars show (main.js: 3600, which is 60 squared)

        // A hydrant's spray: where it was knocked over, and how long it has left to spray.
        sealed class Spray
        {
            public double X, Y, Z, T;
        }

        readonly Particles particles;
        readonly Func<double> random;
        readonly List<Spray> sprays = new List<Spray>();
        double starT;

        public JoyrideFx(Particles particles, Func<double> random)
        {
            this.particles = particles;
            this.random = random;
        }

        // main.js smash: a hydrant that is knocked over sprays from where it fell (x, y, z), in the game's frame.
        public void AddSpray(double x, double y, double z)
        {
            sprays.Add(new Spray { X = x, Y = y, Z = z, T = SprayTime });
        }

        // main.js events, the sprays: each one still spraying puffs out water seven times in ten, and loses its time.
        public void Sprays(double dt)
        {
            for (int i = sprays.Count - 1; i >= 0; i--)
            {
                Spray s = sprays[i];
                s.T -= dt;
                if (s.T <= 0)
                {
                    sprays.RemoveAt(i);
                    continue;
                }
                if (random() >= 0.7) continue;
                double vx = (random() - 0.5) * 1.5;
                double vy = 8 + random() * 3;
                double vz = (random() - 0.5) * 1.5;
                double size = 0.3 + random() * 0.2;
                string colour = random() < 0.5 ? "#9fd8f7" : "#ffffff";
                particles.Spawn("puff", s.X, s.Y + 0.4, s.Z, vx, vy, vz, size, colour, 1.2, 0.5, 12);
            }
        }

        // main.js events, the stars: every 0.12 s a star rises from each dizzy townsperson and each dazed car within 60 m of the focus,
        // which is (fx, fz) in the game's frame. time is the game's clock, which turns the stars round.
        public void Stars(double dt, double fx, double fz, IList<Townsperson> dizzy, IList<TrafficCar> dazed, double time)
        {
            starT -= dt;
            if (starT > 0) return;
            starT = StarEvery;
            if (dizzy != null)
            {
                foreach (Townsperson p in dizzy)
                {
                    if (p.State != "dizzy" || Reach(p.X, p.Z, fx, fz) >= StarReach * StarReach) continue;
                    double a = time * 6;
                    particles.Spawn("star", p.X + Math.Cos(a) * 0.5, p.Y + 1.1, p.Z + Math.Sin(a) * 0.5, 0, 0.5, 0, 0.28, "#ffd23f", 0.5, 2, 0);
                }
            }
            if (dazed != null)
            {
                foreach (TrafficCar c in dazed)
                {
                    if (c.State != "dazed" || c.T >= 5 || Reach(c.Pos.X, c.Pos.Z, fx, fz) >= StarReach * StarReach) continue;
                    double a = time * 5;
                    particles.Spawn("star", c.Pos.X + Math.Cos(a) * 1.2, c.Pos.Y + 2.8, c.Pos.Z + Math.Sin(a) * 1.2, 0, 0.3, 0, 0.4, "#ffd23f", 0.6, 2, 0);
                }
            }
        }

        static double Reach(double x, double z, double fx, double fz)
        {
            double dx = x - fx, dz = z - fz;
            return dx * dx + dz * dz;
        }

        // main.js events, the cars, after their own events: a battered car that is not wrecked sheds stuffing as it goes; a special that
        // is running flames (a nitro) or sparkles (a super grip); and a car drifting hard on the ground leaves tyre smoke behind.
        public void Cars(IReadOnlyList<Car> cars)
        {
            for (int i = 0; i < cars.Count; i++)
            {
                Car c = cars[i];
                if (c.WreckT <= 0 && c.Dmg > 0.6 && random() < (c.Dmg - 0.6) * 0.5)
                {
                    double x = c.Pos.X + (random() - 0.5) * c.W;
                    double z = c.Pos.Z + (random() - 0.5) * c.W;
                    double vy = 1 + random();
                    double size = 0.2 + random() * 0.15;
                    particles.Spawn("puff", x, c.Pos.Y + c.H * 0.6, z, c.Vel.X * 0.3, vy, c.Vel.Z * 0.3, size, "#fffdf6", 0.9, 2.5, 1.5);
                }
                if (c.Abil != null && c.Abil.Active > 0 && random() < 0.8)
                {
                    double fx = Math.Sin(c.Heading), fz = Math.Cos(c.Heading);
                    double bx = c.Pos.X - fx * c.L * 0.55, bz = c.Pos.Z - fz * c.L * 0.55;
                    if (c.Abil.Kind == "nitro")
                    {
                        for (int k = 0; k < 2; k++)
                        {
                            double sx = k == 0 ? -0.45 : 0.45;
                            double vx = c.Vel.X - fx * 9 + (random() - 0.5) * 1.5;
                            double vz = c.Vel.Z - fz * 9 + (random() - 0.5) * 1.5;
                            double size = 0.22 + random() * 0.16;
                            string colour = random() < 0.5 ? "#ff8a3d" : "#ffd23f";
                            particles.Spawn("puff", bx + fz * sx, c.Pos.Y + 0.6, bz - fx * sx, vx, 0.4, vz, size, colour, 0.2, 2.5, 0);
                        }
                    }
                    else if (c.Abil.Kind == "grip" && c.OnGround)
                    {
                        // Spark trails clear the rear bumper even in a tight chase view.
                        for (int side = -1; side <= 1; side += 2)
                        {
                            double sx = side*(c.W*.53+random()*.14);
                            particles.Spawn("star", bx+fz*sx, c.Pos.Y+.31, bz-fx*sx,
                                side*fz*1.8-fx*2, 1.4+random(), -side*fx*1.8-fz*2,
                                .25+random()*.11, random()<.5 ? "#b5f550" : "#58efb1", .44, 2, .8);
                        }
                    }
                }
                if (c.OnGround && c.Slip > 6 && Math.Abs(c.Speed) > 6 && random() < 0.5)
                {
                    double bx = c.Pos.X - Math.Sin(c.Heading) * c.L * 0.4;
                    double bz = c.Pos.Z - Math.Cos(c.Heading) * c.L * 0.4;
                    particles.Smoke(bx, c.Pos.Y + 0.3, bz);
                }
            }
        }

        // main.js blast: forty stars fly out of a Sprinkle Blast, in a ring round the car, in five colours.
        public void BlastRing(double x, double y, double z)
        {
            string[] colours = { "#e84a5f", "#f2c14e", "#7fc8f0", "#90be6d", "#f7a1c4" };
            for (int k = 0; k < 40; k++)
            {
                double a = k / 40.0 * Math.PI * 2;
                double v = 14 + random() * 6;
                double vy = 2 + random() * 2;
                particles.Spawn("star", x + Math.Cos(a) * 2, y, z + Math.Sin(a) * 2, Math.Cos(a) * v, vy, Math.Sin(a) * v, 0.3, colours[k % 5], 0.7, 2.5, 3);
            }
        }
    }
}
