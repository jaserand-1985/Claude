using System;
using System.Collections.Generic;
using WackyTown.Driving;

namespace WackyTown.Town
{
    // A loop of sidewalk round one block (peds.js's rings): the block's edges, inset 8.4 m from its grid lines.
    public sealed class Sidewalk
    {
        public double X0, X1, Z0, Z1; // the edges: x runs from X0 to X1, z from Z0 to Z1
        public double Cx, Cz;         // the middle of the block
        public double Per;            // the length of the loop
    }

    // A point on a sidewalk loop, and the way the loop runs there: a unit step along one axis.
    public struct WalkPoint
    {
        public double X, Z;
        public double Hx, Hz;

        public WalkPoint(double x, double z, double hx, double hz)
        {
            X = x;
            Z = z;
            Hx = hx;
            Hz = hz;
        }
    }

    // One of the townsfolk: a plush bear, bunny, cat, frog or pig (peds.js's list entries).
    public sealed class Townsperson
    {
        public int Species;                 // 0 bear, 1 bunny, 2 cat, 3 frog, 4 pig
        public double X, Y, Z;              // where its feet are
        public double Yaw, Pitch, Roll;     // how it is turned
        public double Vx, Vy, Vz;           // its velocity while it is thrown
        public double Wp, Wr;               // its spin while it is thrown: the pitch and roll rates
        public double Bob, Squash;          // the hop while it walks, and the squash after a landing
        public double T;                    // seconds in its current state
        public double S;                    // its distance round its sidewalk loop
        public double Dir = 1, Speed = 1.3; // which way round the loop it goes (1 or -1), and its pace
        public double Phase;                // its walk cycle
        public double Tx, Tz;               // the point on the loop it walks back to after it gets up
        public double LandPitch;            // how it lies once it has landed
        public string State = "off";        // off, walk, return, dive, bonk, down, dizzy or getup
        public Sidewalk CoveBlock;
        public Sidewalk VillageBlock;
        public Sidewalk SummitWalk,MarketWalk;
        public double SummitSlot, MarketSlot;
        public double VillageSlot;
        public Sidewalk Ring;               // the loop it walks on
    }

    public enum PedEventKind
    {
        Eek,  // it dives out of a car's way, with a squeak
        Bonk, // a car has hit it
        Flop  // it lands with a thump
    }

    public sealed class PedEvent
    {
        public PedEventKind Kind;
        public double X, Z;
        public double S;     // a bonk: the speed of the car
        public double Voice; // an eek or a bonk: the pitch of its species' voice
        public IDanger Car;  // a bonk: the car that hit it
        public bool Blast;   // a bonk from a Sprinkle Blast, which the joyride counts gently
    }

    // The townsfolk (peds.js). They walk the sidewalks round the blocks, leap out of the way of cars coming at them, and are bonked
    // into the air by cars that catch them: they tumble, see stars, and get back up. A port of peds.js: the same random numbers are
    // drawn in the same order (one walk phase each when they are made, then a loop, a point, a direction and a pace each time one
    // is placed, and more for a flip, a dive or a bonk), so TrackCheck --town-people can be diffed against dump_people_js.mjs.
    public sealed class Townsfolk
    {
        readonly TownLayout layout;
        readonly TownBuilder builder;
        readonly Func<double> random;
        readonly List<TownSolid> found = new List<TownSolid>();

        public readonly List<Sidewalk> Sidewalks = new List<Sidewalk>();
        public readonly List<Townsperson> People = new List<Townsperson>();
        public readonly List<PedEvent> Events = new List<PedEvent>();

        // The grid's blocks, row by row, without the river and the park. Then count people, the species in turn, each with its phase.
        public Townsfolk(TownLayout layout, TownBuilder builder, Func<double> random, int count)
        {
            this.layout = layout;
            this.builder = builder;
            this.random = random;
            for (int bi = 0; bi < TownLayout.N; bi++)
            {
                for (int bj = 0; bj < TownLayout.N; bj++)
                {
                    TownCell c = layout.Cell(bi, bj);
                    if (c.Type == "river" || c.Type == "park") continue;
                    double x0 = TownLayout.LX(c.Bi) + 8.4, x1 = TownLayout.LX(c.Bi + 1) - 8.4;
                    double z0 = TownLayout.LX(c.Bj) + 8.4, z1 = TownLayout.LX(c.Bj + 1) - 8.4;
                    Sidewalks.Add(new Sidewalk
                    {
                        X0 = x0, X1 = x1, Z0 = z0, Z1 = z1,
                        Cx = (x0 + x1) / 2, Cz = (z0 + z1) / 2,
                        Per = 2 * (x1 - x0 + z1 - z0),
                    });
                }
            }
            int coveStart=Sidewalks.Count;
            if(layout.EastGround!=null)
                for(int x=CanyonRoute.First;x<CanyonRoute.Last;x+=64)
                for(int z=-64;z<64;z+=64)
                    Sidewalks.Add(new Sidewalk{X0=x+8.5,X1=x+55.5,Z0=z+8.5,Z1=z+55.5,
                        Cx=x+32,Cz=z+32,Per=188});
            // The outer strip of each raised Pine Falls sidewalk clears benches,
            // trees and flower boxes. Keep walkers off the mountain carriageway.
            if (layout.WestGround != null)
            {
                for (int u=WestRoute.FirstStreet; u<WestRoute.LastStreet; u+=WestRoute.Block)
                for (int z=-WestRoute.SideStreet; z<WestRoute.SideStreet; z+=WestRoute.SideStreet)
                {
                    const double edge = 8.25;
                    Sidewalks.Add(new Sidewalk
                    {
                        X0=-u-WestRoute.Block+edge, X1=-u-edge,
                        Z0=z+edge, Z1=z+WestRoute.SideStreet-edge,
                        Cx=-u-WestRoute.Block*.5, Cz=z+WestRoute.SideStreet*.5,
                        Per=2*(WestRoute.Block+WestRoute.SideStreet-4*edge)
                    });
                }
            }
            int pineStart=Sidewalks.Count-6;
            int summitStart=Sidewalks.Count;
            void Loop(double a,double b,double south,double north)
            {
                Sidewalks.Add(new Sidewalk{X0=a,X1=b,Z0=-north,Z1=-south,
                    Cx=(a+b)/2,Cz=-(north+south)/2,Per=2*(b-a+north-south)});
            }
            if(layout.HighGround!=null)
            {
                for(int i=-2;i<2;i++)
                for(int j=-2;j<2;j++)
                {
                    double x=HighRoute.X(HighRoute.Summit)+54*i,s=HighRoute.Summit+54*j;
                    Loop(x+9,x+45,s+9,s+45);
                }
                foreach(var path in MarketRoad.Walks) Loop(path.x0,path.x1,path.s0,path.s1);
            }
            double Slot(int i,int n)=>(i/n+.5)/Math.Ceiling((count-i%n)/(double)n);
            for (int i = 0; i < count; i++)
            {
                var p = new Townsperson { Species = i % 5 };
                if (layout.WestGround != null)
                {
                    p.VillageBlock = Sidewalks[pineStart + i%6];
                    p.VillageSlot = (i/6 + .5) / Math.Ceiling(count/6.0);
                }
                if(layout.EastGround!=null)
                {
                    p.CoveBlock=Sidewalks[coveStart+i%6];
                    p.VillageSlot=(i/6+.5)/Math.Ceiling(count/6.0);
                }
                if(layout.HighGround!=null)
                {
                    p.SummitWalk=Sidewalks[summitStart+i%16];
                    p.SummitSlot=Slot(i,16);
                    p.MarketWalk=Sidewalks[summitStart+16+i%MarketRoad.Walks.Length];
                    p.MarketSlot=Slot(i,MarketRoad.Walks.Length);
                }
                p.Phase = random() * 6;
                People.Add(p);
            }
        }

        // The pitch of a species' voice (peds.js's SPECIES voice): bear, bunny, cat, frog, pig.
        public static double VoiceOf(int species)
        {
            switch (species)
            {
                case 0: return 1.0;
                case 1: return 1.5;
                case 2: return 1.3;
                case 3: return 0.8;
                default: return 1.15;
            }
        }

        // Everyone off the street, then each placed again on a sidewalk 8 to 150 m from the player (peds.js's reset).
        public void Reset(double px, double pz)
        {
            foreach (Townsperson p in People)
            {
                p.State = "off";
                Place(p, px, pz, 8, 150);
            }
        }

        // peds.js dizzy(): the townsfolk who are seeing stars (the stars are drawn above their heads).
        public List<Townsperson> Dizzy()
        {
            var list = new List<Townsperson>();
            foreach (Townsperson p in People)
            {
                if (p.State == "dizzy") list.Add(p);
            }
            return list;
        }

        // One frame. dangers are the cars that might run someone over. Up to three of those who are off the street come back each frame.
        public void Update(double dt, double px, double pz, IList<IDanger> dangers)
        {
            int respawns = 0;
            foreach (Townsperson p in People)
            {
                if (p.State == "off")
                {
                    if (respawns++ < 3) Place(p, px, pz, 70, 150);
                    continue;
                }
                p.T += dt;
                double dx = p.X - px, dz = p.Z - pz;
                double d2 = dx * dx + dz * dz;
                bool inVillage = p.Ring == p.VillageBlock && p.VillageBlock != null &&
                    px < -WestRoute.FirstStreet+170 && px > -WestRoute.LastStreet-170;
                inVillage |= p.CoveBlock!=null && p.Ring==p.CoveBlock &&
                    px>CanyonRoute.First-170 && px<CanyonRoute.Last+170;
                inVillage |= p.Ring==p.SummitWalk && p.Ring!=null && Math.Abs(pz+HighRoute.Summit)<235;
                inVillage |= p.Ring==p.MarketWalk && p.Ring!=null && Math.Abs(pz+5158)<190 && Math.Abs(px-91)<185;
                if (!inVillage && d2 > 175 * 175 && p.State == "walk")
                {
                    p.State = "off";
                    continue;
                }
                if (p.State == "walk" || p.State == "return")
                {
                    if (d2 < 60 * 60) LookOut(p, dangers);
                    if (p.State != "walk" && p.State != "return") continue;
                    Walk(p, dt);
                }
                else if (p.State == "dive" || p.State == "bonk")
                {
                    Fly(p, dt);
                }
                else if (p.State == "down" || p.State == "dizzy")
                {
                    Lie(p, dt);
                }
                else if (p.State == "getup")
                {
                    GetUp(p, dt);
                }
            }
        }

        // Walking along the loop, or back to it after a fall.
        void Walk(Townsperson p, double dt)
        {
            p.Phase += dt * p.Speed * 5.2;
            if (p.State == "walk")
            {
                p.S += p.Dir * p.Speed * dt;
                WalkPoint q = RingAt(p.Ring, p.S);
                p.X = q.X;
                p.Z = q.Z;
                double want = JsMath.Atan2(q.Hx * p.Dir, q.Hz * p.Dir);
                p.Yaw += Mathx.WrapAngle(want - p.Yaw) * Math.Min(1, dt * 8);
                if (random() < dt * 0.02) p.Dir = -p.Dir;
            }
            else
            {
                double dx = p.Tx - p.X, dz = p.Tz - p.Z, d = Mathx.Hypot2(dx, dz);
                if (d < 0.3)
                {
                    p.State = "walk";
                    p.S = RingS(p.Ring, p.X, p.Z);
                }
                else
                {
                    p.X += (dx / d) * p.Speed * 1.3 * dt;
                    p.Z += (dz / d) * p.Speed * 1.3 * dt;
                    p.Yaw += Mathx.WrapAngle(JsMath.Atan2(dx, dz) - p.Yaw) * Math.Min(1, dt * 8);
                }
            }
            p.Y = Feet(p.X, p.Z);
            p.Roll = JsMath.Sin(p.Phase) * 0.13;
            p.Pitch = 0.05;
            p.Bob = Math.Abs(JsMath.Sin(p.Phase)) * 0.09;
            p.Squash *= JsMath.Exp(-8 * dt);
        }

        // In the air, after a dive or a bonk: gravity, spin, and landing on the ground (or on a wall, which turns it back).
        void Fly(Townsperson p, double dt)
        {
            p.Vy -= 16 * dt;
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Z += p.Vz * dt;
            if (p.State == "dive")
            {
                p.Pitch += (1.45 - p.Pitch) * Math.Min(1, dt * 7);
                p.Roll *= JsMath.Exp(-6 * dt);
            }
            else
            {
                p.Pitch += p.Wp * dt;
                p.Roll += p.Wr * dt;
            }
            TownGround g = layout.GroundAt(p.X, p.Z);
            if (BlockedAt(p.X, p.Z))
            {
                p.X -= p.Vx * dt;
                p.Z -= p.Vz * dt;
                p.Vx *= -0.3;
                p.Vz *= -0.3;
            }
            if (p.Y <= g.H && p.Vy < 0)
            {
                p.Y = g.H;
                if (p.State == "bonk" && p.Vy < -4)
                {
                    p.Vy *= -0.35;
                    p.Vx *= 0.6;
                    p.Vz *= 0.6;
                    p.Wp *= 0.5;
                    p.Wr *= 0.5;
                    p.Squash = 0.3;
                    Events.Add(new PedEvent { Kind = PedEventKind.Flop, X = p.X, Z = p.Z });
                }
                else
                {
                    p.State = p.State == "bonk" ? "dizzy" : "down";
                    p.T = 0;
                    p.Vx = 0;
                    p.Vy = 0;
                    p.Vz = 0;
                    p.Squash = 0.25;
                    p.LandPitch = p.State == "dizzy" ? -1.5 : 1.45;
                    if (p.State == "dizzy") Events.Add(new PedEvent { Kind = PedEventKind.Flop, X = p.X, Z = p.Z });
                }
            }
            p.Bob = 0;
        }

        // Lying where it fell: down for a moment after a dive, dizzy for longer after a bonk.
        void Lie(Townsperson p, double dt)
        {
            double lie = p.State == "dizzy" ? 2.6 : 0.9;
            p.Pitch += (p.LandPitch - p.Pitch) * Math.Min(1, dt * 10);
            p.Roll *= JsMath.Exp(-10 * dt);
            p.Squash *= JsMath.Exp(-6 * dt);
            if (p.T > lie)
            {
                p.State = "getup";
                p.T = 0;
            }
        }

        // Getting up, then walking back to the sidewalk from wherever it lies.
        void GetUp(Townsperson p, double dt)
        {
            p.Pitch *= JsMath.Exp(-7 * dt);
            p.Roll = 0;
            if (p.T > 0.55)
            {
                p.State = "return";
                p.T = 0;
                p.Pitch = 0;
                double s = RingS(p.Ring, p.X, p.Z);
                WalkPoint q = RingAt(p.Ring, s);
                p.Tx = q.X;
                p.Tz = q.Z;
            }
        }

        // See a car coming? Jump. A car that touches it bonks it; one that passes close by makes it dive out of the way.
        void LookOut(Townsperson p, IList<IDanger> dangers)
        {
            for (int k = 0; k < dangers.Count; k++)
            {
                IDanger c = dangers[k];
                Vec3 v = c.Velocity, at = c.Position;
                double vx = v.X, vz = v.Z, sp2 = vx * vx + vz * vz;
                double rx = p.X - at.X, rz = p.Z - at.Z;
                double r2 = rx * rx + rz * rz;
                if (r2 > 900) continue;
                if (Math.Abs(at.Y - p.Y) > 2.2) continue;
                double touch = c.Radius + 0.45;
                double[] circles = c.Circles();
                for (int i = 0; i + 1 < circles.Length; i += 2)
                {
                    double cx = circles[i], cz = circles[i + 1];
                    if ((p.X - cx) * (p.X - cx) + (p.Z - cz) * (p.Z - cz) < touch * touch && sp2 > 2)
                    {
                        Bonk(p, c);
                        return;
                    }
                }
                if (sp2 < 16) continue;
                double tStar = Mathx.Clamp((rx * vx + rz * vz) / sp2, 0, 1.15);
                double ex = rx - vx * tStar, ez = rz - vz * tStar;
                if (ex * ex + ez * ez < 3.2 * 3.2 && tStar > 0)
                {
                    Dive(p, c);
                    return;
                }
            }
        }

        // Out of the car's way: sideways, away from its path, with a jump and a squeak.
        void Dive(Townsperson p, IDanger c)
        {
            Vec3 v = c.Velocity, at = c.Position;
            double sp = Mathx.Hypot2(v.X, v.Z);
            if (sp == 0 || double.IsNaN(sp)) sp = 1;
            double ux = v.X / sp, uz = v.Z / sp;
            double rx = p.X - at.X, rz = p.Z - at.Z;
            double side = (ux * rz - uz * rx) >= 0 ? 1 : -1; // which side of the car's path it is on
            double dx = -uz * side, dz = ux * side;
            if (BlockedAt(p.X + dx * 3.5, p.Z + dz * 3.5))
            {
                dx = -dx;
                dz = -dz;
            }
            p.State = "dive";
            p.T = 0;
            double power = 6.2 + random() * 1.5;
            p.Vx = dx * power + ux * 1.5;
            p.Vz = dz * power + uz * 1.5;
            p.Vy = 5.2;
            p.Yaw = JsMath.Atan2(dx, dz);
            Events.Add(new PedEvent { Kind = PedEventKind.Eek, X = p.X, Z = p.Z, Voice = VoiceOf(p.Species) });
        }

        // Knocked flying by the car: thrown forward with the car, spinning, and a bonk on the way.
        void Bonk(Townsperson p, IDanger c)
        {
            Vec3 v = c.Velocity;
            BonkAt(p, v.X, v.Z, c, false);
        }

        // peds.js bonk(p, c), for a car moving at (vx, vz): the townsperson is thrown on at the car's pace, spinning, and the bonk is
        // reported with the car that did it (src), and whether it came from a Sprinkle Blast.
        void BonkAt(Townsperson p, double vx, double vz, IDanger src, bool blast)
        {
            p.State = "bonk";
            p.T = 0;
            double sp = Mathx.Hypot2(vx, vz);
            p.Vx = vx * 0.9 + (random() - 0.5) * 3;
            p.Vz = vz * 0.9 + (random() - 0.5) * 3;
            p.Vy = 5 + Math.Min(sp, 30) * 0.22;
            p.Wp = -(6 + random() * 6);
            p.Wr = (random() - 0.5) * 8;
            Events.Add(new PedEvent { Kind = PedEventKind.Bonk, X = p.X, Z = p.Z, S = sp, Voice = VoiceOf(p.Species), Car = src, Blast = blast });
        }

        // main.js blast, the townsfolk part: each one out walking or going home within r of the blast is bonked away from it, harder the
        // nearer it is. Each bonk is the blast's, so the joyride counts it gently.
        public void Shove(double x, double z, double r, IDanger src)
        {
            foreach (Townsperson p in People)
            {
                if (p.State != "walk" && p.State != "return") continue;
                double dx = p.X - x, dz = p.Z - z, d = Mathx.Hypot2(dx, dz);
                if (d > r) continue;
                double unit = d == 0 ? 1 : d; // main.js's (d || 1)
                double v = 10 * (1 - d / r) + 4;
                BonkAt(p, (dx / unit) * v, (dz / unit) * v, src, true);
            }
        }

        // Put on a random sidewalk loop, at a random point and pace, between minR and maxR from (px, pz). Up to eight tries.
        bool Place(Townsperson p, double px, double pz, double minR, double maxR)
        {
            if (px>TownLayout.HALF+maxR && px<CanyonRoute.First-maxR) return false;
            if (px < -TownLayout.HALF-maxR && px > -WestRoute.FirstStreet+maxR) return false;
            // Reserve equal shares of the pool for all six blocks. Approaching
            // from the pass must not spend all 60 walkers at the first corner.
            var block=px>=CanyonRoute.First-maxR ? p.CoveBlock :
                px<=-WestRoute.FirstStreet+maxR ? p.VillageBlock : null;
            if(pz< -600)
            {
                if(Math.Abs(pz+HighRoute.Summit)<260) block=p.SummitWalk;
                else if(Math.Abs(pz+5158)<205 && Math.Abs(px-91)<185) block=p.MarketWalk;
                else return false;
                if(block==null) return false;
            }
            if(block!=null)
            {
                if (Mathx.Hypot2(block.Cx-px,block.Cz-pz)>maxR+30) return false;
                double slot = (block==p.MarketWalk?p.MarketSlot:block==p.SummitWalk?p.SummitSlot:p.VillageSlot)*block.Per;
                var at = RingAt(block,slot);
                p.S = slot;
                p.Ring = block;
                p.Dir = random() < .5 ? 1 : -1;
                p.Speed = 1.05 + random()*.6;
                p.T = p.Pitch = p.Roll = p.Squash = 0;
                p.X = at.X;
                p.Z = at.Z;
                p.Y = Feet(at.X,at.Z);
                p.State = "walk";
                return true;
            }
            var ok = new List<Sidewalk>();
            foreach (Sidewalk r in Sidewalks)
            {
                double dist = Mathx.Hypot2(r.Cx - px, r.Cz - pz);
                if (dist > minR - 30 && dist < maxR) ok.Add(r);
            }
            if (ok.Count == 0) return false;
            for (int tries = 0; tries < 8; tries++)
            {
                Sidewalk r = ok[(int)Math.Floor(random() * ok.Count)];
                double s = random() * r.Per;
                WalkPoint q = RingAt(r, s);
                double d = Mathx.Hypot2(q.X - px, q.Z - pz);
                if (d < minR || d > maxR) continue;
                p.Ring = r;
                p.S = s;
                p.Dir = random() < 0.5 ? 1 : -1;
                p.Speed = 1.05 + random() * 0.6;
                p.State = "walk";
                p.T = 0;
                p.Pitch = 0;
                p.Roll = 0;
                p.Squash = 0;
                p.X = q.X;
                p.Z = q.Z;
                p.Y = Feet(q.X, q.Z);
                return true;
            }
            return false;
        }

        double Feet(double x, double z) =>
            layout.GroundAt(x,z).H + (z< -3900 && z> -4300 ? .21 : z< -5100 && z> -5220 ? .19 : 0) + (x>=CanyonRoute.First && !CanyonRoute.Road(x,z) ? .17 : 0) + (-x >= WestRoute.FirstStreet && !WestRoute.Street(-x,z) ? .19 : 0);

        // Is there a solid or the water at (x, z)? (peds.js's blockedAt)
        bool BlockedAt(double x, double z)
        {
            found.Clear();
            builder.Solid.Query(x, z, x, z, found);
            foreach (TownSolid o in found)
            {
                bool hit = o.Circle
                    ? (x - o.X) * (x - o.X) + (z - o.Z) * (z - o.Z) < o.R * o.R
                    : x > o.MinX && x < o.MaxX && z > o.MinZ && z < o.MaxZ;
                if (hit) return true;
            }
            return layout.GroundAt(x, z).Type == "water";
        }

        // The point at distance s round the loop, and the way it runs there. s wraps round the loop's length.
        static WalkPoint RingAt(Sidewalk r, double s)
        {
            double w = r.X1 - r.X0, h = r.Z1 - r.Z0;
            s = ((s % r.Per) + r.Per) % r.Per;
            if (s < w) return new WalkPoint(r.X0 + s, r.Z0, 1, 0);
            if (s < w + h) return new WalkPoint(r.X1, r.Z0 + (s - w), 0, 1);
            if (s < 2 * w + h) return new WalkPoint(r.X1 - (s - w - h), r.Z1, -1, 0);
            return new WalkPoint(r.X0, r.Z1 - (s - 2 * w - h), 0, -1);
        }

        // The distance round the loop of the side nearest (x, z). Where two sides are equally near, the first one wins (peds.js sorts
        // stably, so its first entry is the first side of least distance).
        static double RingS(Sidewalk r, double x, double z)
        {
            double w = r.X1 - r.X0, h = r.Z1 - r.Z0;
            double d0 = Math.Abs(z - r.Z0), s0 = Mathx.Clamp(x - r.X0, 0, w);
            double d1 = Math.Abs(x - r.X1), s1 = w + Mathx.Clamp(z - r.Z0, 0, h);
            double d2 = Math.Abs(z - r.Z1), s2 = w + h + Mathx.Clamp(r.X1 - x, 0, w);
            double d3 = Math.Abs(x - r.X0), s3 = 2 * w + h + Mathx.Clamp(r.Z1 - z, 0, h);
            double bestD = d0, bestS = s0;
            if (d1 < bestD) { bestD = d1; bestS = s1; }
            if (d2 < bestD) { bestD = d2; bestS = s2; }
            if (d3 < bestD) { bestD = d3; bestS = s3; }
            return bestS;
        }
    }
}
