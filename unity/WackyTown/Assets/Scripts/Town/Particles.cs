using System;
using System.Collections.Generic;
using WackyTown.Driving;

namespace WackyTown.Town
{
    // One particle (props.js's FX parts): a puff of stuffing, smoke or spray (puff), a felt scrap (chip), or a sparkle (star).
    public sealed class Particle
    {
        public string Kind;        // "puff", "chip" or "star"
        public double X, Y, Z;     // where it is
        public double Vx, Vy, Vz;  // its velocity
        public double Size;        // its size before the growth and fade of its life
        public string Colour;      // a hex colour (the drawing turns it into linear RGB)
        public double Life, T;     // how long it lives, and its age
        public double Drag, Grav;  // the drag on its motion, and the pull down
        public double Rx, Ry, Wr;  // its turn, and the spin about its axis
        public double Scale;       // how big it is drawn, as of the last update
    }

    // props.js's FX: the particles of the smashed toys (stuffing, felt scraps, sparkles and smoke). This is the simulation. Each random
    // number is drawn where, and in the order, the JavaScript draws it: a call's arguments first, then spawn's turn and spin.
    public sealed class Particles
    {
        // fx.spawn lets a particle in only while there are no more than this many
        const int Limit = 600;

        public readonly List<Particle> Parts = new List<Particle>();
        readonly Func<double> random;

        public Particles(Func<double> random)
        {
            this.random = random;
        }

        // fx.spawn(kind, x, y, z, vx, vy, vz, size, color, life, drag = 1.5, grav = 4). When it is full, the particle is not made, and
        // its turn and spin are not drawn.
        public void Spawn(string kind, double x, double y, double z, double vx, double vy, double vz, double size, string colour,
            double life, double drag = 1.5, double grav = 4)
        {
            if (Parts.Count > Limit) return;
            var p = new Particle
            {
                Kind = kind, X = x, Y = y, Z = z, Vx = vx, Vy = vy, Vz = vz, Size = size, Colour = colour,
                Life = life, T = 0, Drag = drag, Grav = grav,
            };
            p.Rx = random() * 6;
            p.Ry = random() * 6;
            p.Wr = (random() - 0.5) * 10;
            Parts.Add(p);
        }

        // fx.stuffing(x, y, z, n, power, color): n puffs of stuffing thrown out sideways and up.
        public void Stuffing(double x, double y, double z, int n, double power = 1, string colour = "#fffdf6")
        {
            for (int k = 0; k < n; k++)
            {
                double a = random() * Math.PI * 2, u = random();
                double vx = JsMath.Cos(a) * (2 + u * 4) * power;
                double vy = 2 + random() * 5 * power;
                double vz = JsMath.Sin(a) * (2 + u * 4) * power;
                double size = 0.35 + random() * 0.4;
                double life = 1.2 + random() * 0.8;
                Spawn("puff", x, y, z, vx, vy, vz, size, colour, life, 2.2, 3);
            }
        }

        // fx.scraps(x, y, z, n, color, power): n felt scraps thrown out and up.
        public void Scraps(double x, double y, double z, int n, string colour, double power = 1)
        {
            for (int k = 0; k < n; k++)
            {
                double a = random() * Math.PI * 2;
                double vx = JsMath.Cos(a) * (2 + random() * 5) * power;
                double vy = 3 + random() * 6 * power;
                double vz = JsMath.Sin(a) * (2 + random() * 5) * power;
                double size = 0.6 + random() * 0.6;
                double life = 1.6 + random();
                Spawn("chip", x, y, z, vx, vy, vz, size, colour, life, 0.6, 14);
            }
        }

        // fx.splash(x, y, z, n, power): n drops of water that fly up and come down (every third is white foam).
        public void Splash(double x, double y, double z, int n, double power = 1)
        {
            for (int k = 0; k < n; k++)
            {
                double a = random() * Math.PI * 2, u = random();
                double vx = JsMath.Cos(a) * u * 5 * power;
                double vy = 4 + random() * 7 * power;
                double vz = JsMath.Sin(a) * u * 5 * power;
                double size = 0.25 + random() * 0.35;
                string colour = k % 3 != 0 ? "#8fd0f5" : "#ffffff";
                double life = 0.9 + random() * 0.5;
                Spawn("puff", x, y, z, vx, vy, vz, size, colour, life, 0.8, 16);
            }
        }

        // fx.smoke(x, y, z, color): one puff of smoke that rises.
        public void Smoke(double x, double y, double z, string colour = "#e8e4dc")
        {
            double vx = (random() - 0.5) * 1.5;
            double vy = 0.8 + random();
            double vz = (random() - 0.5) * 1.5;
            Spawn("puff", x, y, z, vx, vy, vz, 0.35, colour, 0.9, 2.5, -0.5);
        }

        // fx.sparkle(x, y, z, n, color): n sparkles shot out sideways and up.
        public void Sparkle(double x, double y, double z, int n, string colour = "#ffd23f")
        {
            for (int k = 0; k < n; k++)
            {
                double a = random() * 6.28;
                double vx = JsMath.Cos(a) * 4;
                double vy = 3 + random() * 5;
                double vz = JsMath.Sin(a) * 4;
                Spawn("star", x, y, z, vx, vy, vz, 0.45, colour, 0.9, 1.2, 6);
            }
        }

        // fx.update(dt): every particle moves on, turns and changes size; one past its life is taken out, and the last one takes its place.
        public void Update(double dt)
        {
            for (int i = Parts.Count - 1; i >= 0; i--)
            {
                Particle p = Parts[i];
                p.T += dt;
                if (p.T >= p.Life)
                {
                    Parts[i] = Parts[Parts.Count - 1];
                    Parts.RemoveAt(Parts.Count - 1);
                    continue;
                }
                double d = JsMath.Exp(-p.Drag * dt);
                p.Vx *= d;
                p.Vz *= d;
                p.Vy = p.Vy * d - p.Grav * dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                p.Z += p.Vz * dt;
                if (p.Y < 0.05 && p.Kind == "chip")
                {
                    p.Y = 0.05;
                    p.Vy = 0;
                    p.Vx *= 0.8;
                    p.Vz *= 0.8;
                    p.Wr *= 0.8;
                }
                p.Rx += p.Wr * dt;
                p.Ry += p.Wr * 0.7 * dt;

                double f = p.T / p.Life, sc = p.Size;
                if (p.Kind == "puff") sc *= Math.Min(1, f * 6) * (1 - f * f) * (1 + f * 0.8);
                else if (p.Kind == "star") sc *= (1 - f) * (1 + JsMath.Sin(p.T * 20) * 0.2);
                else sc *= f > 0.8 ? (1 - f) * 5 : 1;
                p.Scale = sc;
            }
        }

        public void Clear()
        {
            Parts.Clear();
        }
    }
}
