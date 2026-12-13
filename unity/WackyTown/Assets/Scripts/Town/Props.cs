using System;
using System.Collections.Generic;
using WackyTown.Driving;

namespace WackyTown.Town
{
    // What a car needs to knock props over (props.js's car argument): its radius, mass, height and velocity, the circles it is made
    // of, and the three things a hit changes. Traffic cars have it, and so will the player's car.
    public interface IPropHit
    {
        double Radius { get; }
        double Mass { get; }
        double Height { get; }
        double VelX { get; }
        double VelZ { get; }

        // car.circles(): the circles the car is made of, as x, z pairs.
        double[] Circles();

        // car.pos.x -= dx; car.pos.z -= dz
        void Nudge(double dx, double dz);

        // car.vel.x *= factor; car.vel.z *= factor
        void Slow(double factor);

        // car.squashV += dv
        void AddSquash(double dv);
    }

    // One prop of the town (props.js's list items): where it stands and where it came from, and, while it is knocked over, its flight.
    public sealed class PropInstance
    {
        public int Index;
        public string Type;
        public PropKind Def;
        public double X, Y, Z;       // where it is
        public double Ox, Oz, Orot;  // where it stands to begin with, and its turn
        public int State;            // 0 standing, 1 flying, 2 down, waiting to be put back
        public double T;             // seconds in this state
        public double Vx, Vy, Vz;    // its velocity while it flies
        public double Wx, Wy, Wz;    // its spin while it flies
        public Quat Q;               // its turn
    }

    // props.js's Props: the breakable street furniture of the town, the cars that knock it over, and its flight and its return. The
    // drawing is the view's. The random numbers come from random, in the order the JavaScript draws Math.random.
    public sealed class Props
    {
        public readonly List<PropInstance> Items = new List<PropInstance>();
        public readonly List<PropInstance> Flying = new List<PropInstance>();
        readonly TownLayout layout;
        readonly Func<double> random;
        readonly SpatialHash<PropInstance> hash = new SpatialHash<PropInstance>(12);
        readonly List<PropInstance> near = new List<PropInstance>();

        public Props(TownLayout layout, IList<TownProp> props, Func<double> random)
        {
            this.layout = layout;
            this.random = random;
            foreach (TownProp tp in props)
            {
                Items.Add(new PropInstance
                {
                    Index = Items.Count, Type = tp.Type, Def = PropModels.Info(tp.Type),
                    X = tp.X, Z = tp.Z, Ox = tp.X, Oz = tp.Z, Orot = tp.Rot, Q = Quat.YawTurn(tp.Rot),
                });
            }
            foreach (PropInstance p in Items) p.Y = layout.GroundAt(p.X, p.Z).H;
            foreach (PropInstance p in Items)
            {
                double r = p.Def.R;
                hash.Insert(p, p.X - r, p.Z - r, p.X + r, p.Z + r);
            }
        }

        // props.js collide(car, onSmash): the props a car knocks over this step. A gentle nudge only wobbles a prop, and pushes the car
        // back a touch. onSmash is told of each prop that is knocked over (it may be null).
        public void Collide(IPropHit car, Action<PropInstance, IPropHit, double> onSmash)
        {
            double r = car.Radius;
            double[] circles = car.Circles();
            for (int k = 0; k + 1 < circles.Length; k += 2)
            {
                double cx = circles[k], cz = circles[k + 1];
                near.Clear();
                hash.Query(cx - r - 1, cz - r - 1, cx + r + 1, cz + r + 1, near);
                foreach (PropInstance p in near)
                {
                    if (p.State != 0) continue;
                    double rs = r + p.Def.R, dx = p.X - cx, dz = p.Z - cz;
                    if (dx * dx + dz * dz > rs * rs) continue;
                    if (car.Height > p.Y + 2.2) continue;
                    double sp = Mathx.Hypot2(car.VelX, car.VelZ);
                    if (sp < 1.5)
                    {
                        double d = Mathx.Hypot2(dx, dz);
                        if (d == 0) d = 1;
                        car.Nudge((dx / d) * 0.05, (dz / d) * 0.05);
                        continue;
                    }
                    Launch(p, car, sp);
                    if (onSmash != null) onSmash(p, car, sp);
                }
            }
        }

        // props.js's hash.query, for a Sprinkle Blast: the props in the box from (minX, minZ) to (maxX, maxZ), found into the list, which is
        // cleared first. The blast then shoves each one that stands.
        public void Near(double minX, double minZ, double maxX, double maxZ, List<PropInstance> found)
        {
            found.Clear();
            hash.Query(minX, minZ, maxX, maxZ, found);
        }

        // props.js launch(p, car, sp): the prop is knocked off its feet and flies on with the car's speed, and a random spin. The car
        // loses a little speed, and its squash gets a knock.
        public void Launch(PropInstance p, IPropHit car, double sp)
        {
            p.State = 1;
            p.T = 0;
            double k = 1.05 + random() * 0.35;
            p.Vx = car.VelX * k + (random() - 0.5) * sp * 0.4;
            p.Vz = car.VelZ * k + (random() - 0.5) * sp * 0.4;
            p.Vy = 3 + sp * 0.3 + random() * 3;
            p.Wx = (random() - 0.5) * sp;
            p.Wy = (random() - 0.5) * sp * 0.6;
            p.Wz = (random() - 0.5) * sp;
            double slow = 1 - Mathx.Clamp(p.Def.Mass / car.Mass * 0.12, 0, 0.3);
            car.Slow(slow);
            car.AddSquash(-0.6);
            Flying.Add(p);
        }

        // props.js update(dt, cam): the flying props fly, bounce and settle. One that has settled and that nobody is looking at (the camera
        // and its home are both 70 m or more away) is put back where it stood, after 25 s.
        public void Update(double dt, double camX, double camZ)
        {
            for (int i = Flying.Count - 1; i >= 0; i--)
            {
                PropInstance p = Flying[i];
                p.T += dt;
                if (p.State == 1)
                {
                    p.Vy -= 18 * dt;
                    p.X += p.Vx * dt;
                    p.Y += p.Vy * dt;
                    p.Z += p.Vz * dt;
                    double ang = Math.Sqrt(p.Wx * p.Wx + p.Wy * p.Wy + p.Wz * p.Wz);
                    if (ang > 1e-4)
                    {
                        double inv = 1 / ang;  // Vector3.divideScalar: multiply by 1 / ang
                        Quat dq = Quat.AxisAngle(p.Wx * inv, p.Wy * inv, p.Wz * inv, ang * dt);
                        p.Q = p.Q.PremultipliedBy(dq);
                    }
                    double gh = layout.GroundAt(p.X, p.Z).H;
                    if (p.Y < gh)
                    {
                        p.Y = gh;
                        if (p.Vy < -2.5)
                        {
                            p.Vy *= -0.32;
                            p.Vx *= 0.7;
                            p.Vz *= 0.7;
                            p.Wx *= 0.6;
                            p.Wy *= 0.6;
                            p.Wz *= 0.6;
                        }
                        else
                        {
                            p.Vy = 0;
                            p.Vx *= 0.85;
                            p.Vz *= 0.85;
                            p.Wx *= 0.85;
                            p.Wy *= 0.85;
                            p.Wz *= 0.85;
                        }
                        if (Math.Abs(p.Vx) + Math.Abs(p.Vz) < 0.4 && p.Vy == 0)
                        {
                            p.State = 2;
                            p.T = 0;
                        }
                    }
                    if (p.Y < -6)
                    {
                        p.State = 2;
                        p.T = 0;
                    }
                }
                else if (p.State == 2)
                {
                    double d2 = (p.X - camX) * (p.X - camX) + (p.Z - camZ) * (p.Z - camZ);
                    double o2 = (p.Ox - camX) * (p.Ox - camX) + (p.Oz - camZ) * (p.Oz - camZ);
                    if (p.T > 25 && d2 > 70 * 70 && o2 > 70 * 70)
                    {
                        p.X = p.Ox;
                        p.Z = p.Oz;
                        p.Y = layout.GroundAt(p.X, p.Z).H;
                        p.Q = Quat.YawTurn(p.Orot);
                        p.State = 0;
                        Flying.RemoveAt(i);
                    }
                }
            }
        }

        // props.js reset(): every prop back where it stood, and nothing flying.
        public void Reset()
        {
            foreach (PropInstance p in Items)
            {
                p.X = p.Ox;
                p.Z = p.Oz;
                p.Y = layout.GroundAt(p.X, p.Z).H;
                p.Q = Quat.YawTurn(p.Orot);
                p.State = 0;
            }
            Flying.Clear();
        }

        // main.js smash(p, car, sp), for the effects: the stuffing and the felt scraps that fly out of a prop knocked over. The sound,
        // a hydrant's spray and the game mode are the game's.
        public static void Smash(Particles fx, PropInstance p, double sp)
        {
            fx.Stuffing(p.X, p.Y + 1, p.Z, 8 + (int)Math.Floor(p.Def.Mass * 8 + 0.5), 0.8 + sp / 40);
            fx.Scraps(p.X, p.Y + 1, p.Z, 5, ScrapColour(p.Type));
        }

        static string ScrapColour(string type)
        {
            if (type == "lamp") return "#3a3f55";
            if (type == "hydrant") return "#e84a5f";
            if (type == "mailbox") return "#3d7fd9";
            return "#fff3dc";
        }
    }
}
