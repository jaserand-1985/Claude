using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // Something traffic reports to the game: a honk, a thud (a car hit a wall hard), or a splash (a car went into the river).
    public sealed class TrafficEvent
    {
        public string T;
        public double X, Z;
        public double S;   // a thud's size, in m/s
        public int Kind;   // a honk's car kind (an index into TrafficKinds.All())
    }

    // traffic.js's Traffic: plush sedans, taxis, vans and buses that keep to the right, stop at red lights, queue behind each
    // other, honk when they are in the way, and slide and spin when they are shoved. They drive the town's own lanes and junctions.
    public sealed class Traffic
    {
        public bool PassClosed;
        readonly List<GroundPoint> west = new List<GroundPoint>(), east = new List<GroundPoint>();
        readonly List<GroundPoint> north=new List<GroundPoint>();
        readonly int localCount;
        List<GroundPoint> circuit;
        const int ThroughCount=18;
        const double LANE = 3; // the lane's offset from the road's centre line (traffic.js's LANE)

        public readonly TownLayout Layout;
        public readonly TownBuilder Builder;
        public readonly TrafficKind[] Kinds;
        public readonly List<TrafficCar> Cars = new List<TrafficCar>();
        public readonly List<TrafficEvent> Events = new List<TrafficEvent>();

        // Whether a point is in view: the camera's frustum (traffic.js's frustum.containsPoint). With no camera the frustum is the
        // default one, whose planes keep the points with x of at least 0, so that is the default here.
        public Func<double, double, double, bool> InView = (x, y, z) => x >= 0;

        readonly Func<double> random;
        readonly IReadOnlyList<TownSegment> segs;
        readonly DynamicGrid<Body> grid = new DynamicGrid<Body>(14);
        readonly List<Body> near = new List<Body>();
        readonly List<TownSolid> solidScratch = new List<TownSolid>();

        struct UnitDir
        {
            public double X, Z, L;
        }

        struct CurvePoint
        {
            public double X, Z, Tx, Tz;
        }

        public Traffic(TownLayout layout, TownBuilder builder, Func<double> random, int count)
        {
            Layout = layout;
            Builder = builder;
            this.random = random;
            segs = layout.Segments;
            Kinds = TrafficKinds.All();
            double wsum = 0;
            foreach (TrafficKind kd in Kinds) wsum += kd.Weight;
            if(layout.WestGround!=null && count>0) BuildCircuit(west);
            if(layout.EastRoad!=null && count>0) BuildCircuit(east);
            if(layout.HighGround!=null && count>0) BuildCircuit(north);
            localCount=count;
            circuit=west.Count>0?west:east;
            int through = circuit.Count > 0 ? ThroughCount : 0;
            for (int i = 0; i < count + through; i++)
            {
                double r = ((i * 0.6180339887) % 1) * wsum;
                int k = 0;
                while (r > Kinds[k].Weight)
                {
                    r -= Kinds[k].Weight;
                    k++;
                }
                var c = new TrafficCar(k, Kinds[k]);
                c.Colour = Kinds[k].Colours[i % Kinds[k].Colours.Length];
                if (i >= count)
                {
                    c.Phase = "pass";
                    c.S = (i-count+.31)*circuit.Count/through;
                }
                Cars.Add(c);
            }
        }

        // traffic.js's reset: every car starts off the road, and each is then spawned 30 to 200 m from the player.
        public void Reset(double px, double pz)
        {
            SelectCircuit(px,pz);
            foreach (TrafficCar c in Cars) c.State = "off";
            foreach (TrafficCar c in Cars)
            {
                if (c.Phase == "pass") Resume(c, px, pz);
                else if (!PassClosed) Spawn(c, px, pz, 30, 200, false);
            }
        }

        // traffic.js's update: dt seconds of driving at game time t, with the player at (px, pz). hasCamera: whether there is a camera,
        // so that spawns keep out of view (InView). dyn: the things traffic should stop for (the player's car, rivals and cops).
        public void Update(double dt, double t, double px, double pz, bool hasCamera, List<Body> dyn)
        {
            if (PassClosed) return;
            // Share a single fleet. Change loops only once the old loop is
            // completely beyond draw range, with hysteresis across Wacky Town.
            SelectCircuit(px,pz);
            grid.Clear();
            foreach (TrafficCar c in Cars)
            {
                if (c.State != "off") grid.Add(c, c.Pos.X, c.Pos.Z);
            }
            foreach (Body d in dyn) grid.Add(d, d.Pos.X, d.Pos.Z);
            int spawns = 0;
            foreach (TrafficCar c in Cars)
            {
                if (c.State == "off")
                {
                    if (c.Phase == "pass")
                    {
                        if ((c.T -= dt) <= 0) Resume(c, px, pz);
                        continue;
                    }
                    if (Math.Abs(pz)<=TownLayout.HALF+210 && Math.Abs(px) <= TownLayout.HALF+210 && spawns++ < 2) Spawn(c, px, pz, 90, 210, hasCamera);
                    continue;
                }
                c.T += dt;
                double dx = c.Pos.X - px, dz = c.Pos.Z - pz;
                double dist2 = dx * dx + dz * dz;
                // recycle cars that are far away (or long-parked wrecks out of sight)
                if ((dist2 > 235 * 235 && (c.Phase != "pass" || c.State != "drive")) || (c.State == "parked" && dist2 > 70 * 70 && !InView(c.Pos.X, c.Pos.Y, c.Pos.Z)))
                {
                    c.State = "off";
                    c.T = 0;
                    continue;
                }
                if (c.State == "drive") Drive(c, dt, t);
                else Loose(c, dt);
            }
        }

        void SelectCircuit(double x,double z)
        {
            var next=north.Count>0 && (z< -3510 || circuit==north && z< -3000) ? north :
                x>340 && east.Count>0 ? east : x< -340 && west.Count>0 ? west :
                circuit==north ? (west.Count>0?west:east) : circuit;
            if(next==circuit) return;
            bool changeRegion=next==north || circuit==north;
            circuit=next;
            // Reuse the city pool on the longer northern circuit, then return it
            // before a driver arrives back at the original street grid.
            int first=circuit==north?0:localCount;
            for(int i=changeRegion?0:first;i<Cars.Count;i++)
            {
                var car=Cars[i];
                car.State="off";
                car.T=0;
                car.Phase=i>=first?"pass":"lane";
                car.S=i>=first?(i-first+.31)*circuit.Count/(Cars.Count-first):0;
            }
        }

        // traffic.js's knock: a shove turns a driver into a passenger. The car slides, spins and bumps the walls, then sits there dazed.
        public void Knock(TrafficCar c)
        {
            if (c.State == "drive")
            {
                c.State = "loose";
                c.LastHeading = null;
                c.Events.Add(new CarEvent { T = "knock" });
            }
            else if (c.State == "dazed" || c.State == "parked") c.State = "loose";
            c.T = 0;
        }

        // traffic.js's drive: one car's step. The speed comes from the lane, the lights and the cars ahead; then the car moves along
        // its lane, or along its junction curve.
        // A stop line refers to the front bumper. Through traffic follows sampled
        // routes instead of lane nodes, but passes the same town intersections.
        double StopDistance(TrafficCar c, double t)
        {
            TownNode node;
            double remaining;
            string axis;
            if(c.Phase=="lane")
            {
                node=c.B;
                remaining=c.LaneLen-c.S;
                axis=c.A.I==node.I?"z":"x";
            }
            else if(c.Phase=="pass" && Math.Abs(c.Pos.X)<=TownLayout.HALF+30)
            {
                int i=TownLayout.JsRound(c.Pos.X/TownLayout.P)+TownLayout.N/2;
                int j=TownLayout.JsRound(c.Pos.Z/TownLayout.P)+TownLayout.N/2;
                if(i<0 || j<0 || i>TownLayout.N || j>TownLayout.N) return double.PositiveInfinity;
                node=Layout.NodeAt(i,j);
                if(node==null) return double.PositiveInfinity;
                double dx=node.X-c.Pos.X,dz=node.Z-c.Pos.Z;
                double fx=JsMath.Sin(c.Heading),fz=JsMath.Cos(c.Heading);
                if(Math.Abs(dx*fz-dz*fx)>TownLayout.HR) return double.PositiveInfinity;
                remaining=dx*fx+dz*fz-TownLayout.HR;
                axis=Math.Abs(fx)>.7?"x":"z";
            }
            else return double.PositiveInfinity;
            if(node.Deg<3 || remaining<=0) return double.PositiveInfinity;
            string light=TownLayout.Signal(node,axis,t);
            // PlushFabric paints the stop bar 3.5 to 4 metres before the junction.
            double gap=remaining-c.L*.5-4.55;
            if(gap<-.1 && c.Speed>.4) return double.PositiveInfinity; // already committed
            if(light=="g" || (light=="a" && gap<c.Speed*c.Speed/11+.15*c.Speed))
                return double.PositiveInfinity;
            return Math.Max(0,gap);
        }

        void Drive(TrafficCar c, double dt, double t)
        {
            double vt = c.Cruise;
            double turnV = c.Turn == "straight" ? c.Cruise : c.Turn == "right" ? 5 : c.Turn == "left" ? 6.5 : 3.5;
            if (c.Phase == "lane")
            {
                double rem = c.LaneLen - c.S;
                vt = Math.Min(vt, Math.Sqrt(turnV * turnV + 2 * 3.5 * Math.Max(0, rem)));
            }
            else if (c.Phase == "pass")
            {
                // Slow down into the two block loops before the tight turns.
                if(circuit==north)
                {
                    double s=-c.Pos.Z;
                    if(s<4230 || s>5740 || c.Pos.X>0 && s>5050 && s<5250) vt=6.5;
                }
                else if(circuit==east)
                {
                    if(c.Pos.X<265 || c.Pos.X>1750 || Math.Abs(c.Pos.Z)>6 && (c.Pos.X<307 || c.Pos.X>1580))
                        vt=6.5;
                }
                else if (-c.Pos.X < 265 || -c.Pos.X > 1225 || Math.Abs(c.Pos.Z) > 6 && (-c.Pos.X < 307 || -c.Pos.X > 1050))
                    vt = 6.5;
            }
            else vt = turnV;

            double stop=StopDistance(c,t);
            bool waiting=!double.IsPositiveInfinity(stop);
            if(waiting)
            {
                vt=Math.Min(vt,stop<.1?0:Math.Sqrt(9*stop));
                c.GhostT=0;
            }
            // queue behind whatever is ahead
            double fx = JsMath.Sin(c.Heading), fz = JsMath.Cos(c.Heading);
            double look = 7 + c.Speed * 1.3 + c.L * 0.5;
            near.Clear();
            grid.Query(c.Pos.X + fx * look * 0.5, c.Pos.Z + fz * look * 0.5, look * 0.6 + 3, near);
            double block = 1e9;
            Body by = null;
            if (c.GhostT > 0) c.GhostT -= dt;
            foreach (Body o in near)
            {
                if (o == c) continue;
                bool isTraffic = o is TrafficCar;
                if (isTraffic && c.GhostT > 0) continue;
                double dx = o.Pos.X - c.Pos.X, dz = o.Pos.Z - c.Pos.Z;
                double along = dx * fx + dz * fz;
                if (along <= 0 || along > look) continue;
                double lat = Math.Abs(dx * fz - dz * fx);
                double ow = o.W > 0 ? o.W : 2.2;
                if (lat > ow * 0.5 + 1.4) continue;
                double ol = o.L > 0 ? o.L : 4.4;
                double gap = along - c.L * 0.5 - ol * 0.5;
                if (gap < block)
                {
                    block = gap;
                    by = o;
                }
            }
            if (by != null) vt = Math.Min(vt, Math.Max(0, (block - 2.2) * 1.1));

            // stuck behind something for ages (a jam in a junction): honk at a parked thing, squeeze past traffic
            if (c.Speed < 0.4 && by != null)
            {
                c.WaitT += dt;
                if (!(by is TrafficCar))
                {
                    c.HonkT -= dt;
                    if (c.WaitT > 1.2 && c.HonkT <= 0)
                    {
                        Events.Add(new TrafficEvent { T = "honk", X = c.Pos.X, Z = c.Pos.Z, Kind = c.Kind });
                        c.HonkT = 3 + random() * 2;
                    }
                }
                else if (!waiting && c.WaitT > 5 && !(by is TrafficCar leader && leader.State=="drive"))
                {
                    c.GhostT = 2.5;
                    c.WaitT = 0;
                }
            }
            else c.WaitT = 0;

            double acc = vt > c.Speed ? 3.2 : (by != null && block < 6 ? 14 : 7.5);
            c.Speed = vt > c.Speed ? Math.Min(vt, c.Speed + acc * dt) : Math.Max(vt, c.Speed - acc * dt);
            double adv = c.Speed * dt;
            if(waiting && adv>=stop){adv=stop;c.Speed=0;}
            if(by!=null && block>=0 && adv>block){adv=block;c.Speed=0;}
            if (c.Phase == "pass")
            {
                MovePass(c, adv, dt);
                return;
            }
            if (c.Phase == "lane")
            {
                c.S += adv;
                if (c.S >= c.LaneLen)
                {
                    adv = c.S - c.LaneLen;
                    StartTurn(c);
                }
                else adv = 0;
            }
            if (c.Phase == "turn" && adv > 0)
            {
                CurvePoint cp = Bez(c, c.U);
                double hyp = Mathx.Hypot2(cp.Tx, cp.Tz);
                if (hyp == 0 || double.IsNaN(hyp)) hyp = 1;
                c.U += adv / hyp;
                if (c.U >= 1)
                {
                    TownNode nodeA = c.B, nodeB = c.C;
                    EnterLane(c, nodeA, nodeB);
                    c.S = 0;
                }
            }
            PlaceOnLane(c, dt);
            c.Roll = Mathx.Clamp(-c.YawRate * c.Speed * 0.004, -0.08, 0.08);
            c.Pitch = 0;
        }

        // A continuous right-hand circuit. Positions measured in game coordinates,
        // with one sample per metre on the straights and quadratic corner fillets.
        void BuildCircuit(List<GroundPoint> circuit)
        {
            void Line(double x, double z)
            {
                var a = circuit[circuit.Count-1];
                int n = (int)Math.Ceiling(Mathx.Hypot2(x-a.X, z-a.Z));
                for (int i=1; i<=n; i++) circuit.Add(new GroundPoint(a.X+(x-a.X)*i/n, a.Z+(z-a.Z)*i/n));
            }
            void Bend(double x, double z, double endX, double endZ)
            {
                var a = circuit[circuit.Count-1];
                for (int i=1; i<=10; i++)
                {
                    double t=i*.1, s=1-t;
                    circuit.Add(new GroundPoint(a.X*s*s+2*x*t*s+endX*t*t, a.Z*s*s+2*z*t*s+endZ*t*t));
                }
            }
            if(circuit==north)
            {
                // Keep right through the high pass, round the stalls, and return
                // on the other side. The two ends loop around separate blocks.
                const double lane=2.4;
                for(int s=4052;s<5796;s++) circuit.Add(new GroundPoint(HighRoute.X(s)+lane,-s));
                var route=MarketRoad.Line;
                void MarketPoint(int i,int dir)
                {
                    var a=route[Math.Max(0,i-1)];var b=route[Math.Min(route.Length-1,i+1)];
                    double dx=b.x-a.x,ds=b.s-a.s;
                    double scale=dir*lane/Mathx.Hypot2(dx,ds);
                    Line(route[i].x+ds*scale,-route[i].s+dx*scale);
                }
                int split=0;
                for(int i=0;i<route.Length;i++)
                {
                    if(split==0 && route[i].x==188 && route[i].s==5190) split=i;
                    MarketPoint(i,1);
                }
                for(int i=split-1;i>=0;i--) MarketPoint(i,-1);
                for(int s=5795;s>=4109;s--) circuit.Add(new GroundPoint(HighRoute.X(s)-lane,-s));
                Bend(9.6,-4102.4,3,-4102.4);
                Line(-37,-4102.4); Bend(-44.4,-4102.4,-44.4,-4095);
                Line(-44.4,-4051); Bend(-44.4,-4043.6,-37,-4043.6);
                Line(7,-4043.6); Bend(14.4,-4043.6,14.4,-4051);
                return;
            }
            if(circuit==east)
            {
                for(int x=307;x<=1767;x++) circuit.Add(new GroundPoint(x,Layout.EastRoad(x)+LANE));
                Bend(1773,3,1773,9);
                Line(1773,55); Bend(1773,61,1767,61);
                Line(1593,61); Bend(1587,61,1587,55);
                Line(1587,3); Bend(1587,-3,1581,-3);
                for(int x=1580;x>=249;x--) circuit.Add(new GroundPoint(x,Layout.EastRoad(x)-LANE));
                Bend(243,-3,243,-9);
                Line(243,-51); Bend(243,-57,249,-57);
                Line(291,-57); Bend(297,-57,297,-51);
                Line(297,-3); Bend(297,3,303,3);
                Line(306,3);
                return;
            }
            for (int u=307; u<=1239; u++) circuit.Add(new GroundPoint(-u, WestRoute.Center(u)-LANE));
            Bend(-1245,-3,-1245,-9);
            Line(-1245,-51); Bend(-1245,-57,-1239,-57);
            Line(-1065,-57); Bend(-1059,-57,-1059,-51);
            Line(-1059,-3); Bend(-1059,3,-1053,3);
            for (int u=1052; u>=249; u--) circuit.Add(new GroundPoint(-u, WestRoute.Center(u)+LANE));
            Bend(-243,3,-243,9);
            Line(-243,51); Bend(-243,57,-249,57);
            Line(-291,57); Bend(-297,57,-297,51);
            Line(-297,3); Bend(-297,-3,-303,-3);
            Line(-306,-3);
        }

        void Resume(TrafficCar c, double px, double pz)
        {
            if (PassClosed) return;
            c.Speed = c.Cruise = c.Kind == 3 ? 12 : 14;
            c.Roll = c.WaitT = c.GhostT = 0;
            c.Events.Clear();
            for (int n=0; n<24; n++)
            {
                MovePass(c, 0, 0);
                if (Mathx.Hypot2(c.Pos.X-px,c.Pos.Z-pz)>90 &&
                    !Cars.Exists(o => o!=c && o.State!="off" && Mathx.Hypot2(c.Pos.X-o.Pos.X,c.Pos.Z-o.Pos.Z)<20))
                {
                    c.State = "drive";
                    c.T = 0;
                    return;
                }
                c.S = (c.S+197)%circuit.Count;
            }
            c.T = 2;
        }

        void MovePass(TrafficCar c, double distance, double dt)
        {
            int i = (int)c.S;
            var a = circuit[i];
            var b = circuit[(i+1)%circuit.Count];
            double length = Mathx.Hypot2(b.X-a.X,b.Z-a.Z);
            c.S = (c.S + distance/length)%circuit.Count;
            i = (int)c.S;
            a = circuit[i];
            b = circuit[(i+1)%circuit.Count];
            double x = a.X+(b.X-a.X)*(c.S-i), z = a.Z+(b.Z-a.Z)*(c.S-i);
            double h = Math.Atan2(b.X-a.X,b.Z-a.Z);
            c.YawRate = dt>0 ? WrapAngle(h-c.Heading)/dt : 0;
            c.Heading = h;
            c.Pos.Set(x,Layout.GroundAt(x,z).H,z);
            c.Vel.Set(Math.Sin(h)*c.Speed,0,Math.Cos(h)*c.Speed);
            double rise = circuit==east || circuit==north ? Layout.GroundAt(a.X,a.Z).H-Layout.GroundAt(b.X,b.Z).H :
                WestRoute.Grade(-a.X)-WestRoute.Grade(-b.X);
            c.Pitch = Math.Atan2(rise, Mathx.Hypot2(b.X-a.X,b.Z-a.Z));
        }

        // traffic.js's loose: a shoved car slides and spins, bumps the walls (WallPush), and comes to rest, dazed, then parked.
        void Loose(TrafficCar c, double dt)
        {
            if (c.State == "loose")
            {
                double sp = Mathx.Hypot2(c.Vel.X, c.Vel.Z);
                double ns = Math.Max(0, sp - 7 * dt);
                if (sp > 1e-4)
                {
                    c.Vel.X *= ns / sp;
                    c.Vel.Z *= ns / sp;
                }
                c.YawRate *= JsMath.Exp(-2.2 * dt);
                c.Heading = WrapAngle(c.Heading + c.YawRate * dt);
                c.Pos.X += c.Vel.X * dt;
                c.Pos.Z += c.Vel.Z * dt;
                TownGround g = Layout.GroundAt(c.Pos.X, c.Pos.Z);
                c.Pos.Y = Math.Max(g.H, c.Pos.Y - 9 * dt);
                if (g.Type == "water" && c.Pos.Y < TownLayout.WaterY + 0.5)
                {
                    Events.Add(new TrafficEvent { T = "splash", X = c.Pos.X, Z = c.Pos.Z });
                    c.State = "off";
                    return;
                }
                WallPush.Collide(Builder.Solid, c.Circles(), c.R, c.Pos.Y, c.Bounce, ref c.Pos, ref c.Vel, ref c.YawRate,
                    ref c.SquashV, ref c.RollV, c.Events, solidScratch);
                c.Roll = JsMath.Sin(c.T * 9) * 0.1 * Math.Min(1, ns / 6);
                c.Pitch = JsMath.Cos(c.T * 7) * 0.06 * Math.Min(1, ns / 6);
                if (ns < 0.25 && Math.Abs(c.YawRate) < 0.2)
                {
                    c.State = "dazed";
                    c.T = 0;
                    c.Vel.Set(0, 0, 0);
                    c.YawRate = 0;
                }
                c.Speed = ns;
            }
            else if (c.State == "dazed")
            {
                c.Roll = 0;
                c.Pitch = 0;
                if (c.T > 6) c.State = "parked";
            }
            foreach (CarEvent e in c.Events)
            {
                if (e.T == "hit") Events.Add(new TrafficEvent { T = "thud", X = e.X, Z = e.Z, S = e.S });
            }
            c.Events.Clear();
        }

        // traffic.js's spawn: a car on a random stretch of a random road, minR to maxR from the player, out of view when there is a
        // camera, and clear of the other cars. It tries forty times at most.
        bool Spawn(TrafficCar c, double px, double pz, double minR, double maxR, bool hasCamera)
        {
            for (int tries = 0; tries < 40; tries++)
            {
                TownSegment seg = segs[(int)Math.Floor(random() * segs.Count)];
                bool fwd = random() < 0.5;
                TownNode a = fwd ? seg.A : seg.B, b = fwd ? seg.B : seg.A;
                double sx, sz;
                UnitDir dir = LaneStart(a, b, out sx, out sz);
                double s = 3 + random() * (seg.Len - 2 * TownLayout.HR - 12);
                double x = sx + dir.X * s, z = sz + dir.Z * s;
                double dist = Mathx.Hypot2(x - px, z - pz);
                if (dist < minR || dist > maxR) continue;
                if (hasCamera && dist < 150 && InView(x, 1, z)) continue;
                bool clash = false;
                foreach (TrafficCar o in Cars)
                {
                    double ox = o.Pos.X - x, oz = o.Pos.Z - z;
                    if (o != c && o.State != "off" && ox * ox + oz * oz < 15 * 15)
                    {
                        clash = true;
                        break;
                    }
                }
                if (clash) continue;
                EnterLane(c, a, b);
                c.S = s;
                c.State = "drive";
                c.Speed = 6 + random() * 4;
                c.Cruise = (c.Kind == 3 ? 10 : 11.5) + random() * 2.5;
                c.YawRate = 0;
                c.Pitch = 0;
                c.Roll = 0;
                c.T = 0;
                c.WaitT = 0;
                c.GhostT = 0;
                c.Colour = Kinds[c.Kind].Colours[(int)Math.Floor(random() * Kinds[c.Kind].Colours.Length)];
                PlaceOnLane(c, 0);
                return true;
            }
            return false;
        }

        // traffic.js's placeOnLane: puts the car where its lane or junction curve says, with its heading, yaw rate and velocity.
        void PlaceOnLane(TrafficCar c, double dt)
        {
            double x, z, hx, hz;
            if (c.Phase == "lane")
            {
                double sx, sz;
                UnitDir dir = LaneStart(c.A, c.B, out sx, out sz);
                x = sx + dir.X * c.S;
                z = sz + dir.Z * c.S;
                hx = dir.X;
                hz = dir.Z;
            }
            else
            {
                CurvePoint cp = Bez(c, c.U);
                x = cp.X;
                z = cp.Z;
                hx = cp.Tx;
                hz = cp.Tz;
            }
            double h = JsMath.Atan2(hx, hz);
            c.YawRate = c.LastHeading.HasValue && dt > 0 ? WrapAngle(h - c.LastHeading.Value) / dt : 0;
            c.Heading = h;
            c.LastHeading = h;
            c.Pos.Set(x, Layout.GroundAt(x, z).H, z);
            c.Vel.Set(JsMath.Sin(h) * c.Speed, 0, JsMath.Cos(h) * c.Speed);
        }

        // traffic.js's enterLane: the car is now on the lane from a to b, and it picks the road it takes after b
        void EnterLane(TrafficCar c, TownNode a, TownNode b)
        {
            c.A = a;
            c.B = b;
            c.C = PickNext(c);
            c.Phase = "lane";
            c.S = 0;
            UnitDir d = Direction(a.X, a.Z, b.X, b.Z), e = Direction(b.X, b.Z, c.C.X, c.C.Z);
            double cr = d.X * e.Z - d.Z * e.X; // above 0: the new direction is to the driver's right
            double dot = d.X * e.X + d.Z * e.Z;
            c.Turn = dot > 0.9 ? "straight" : dot < -0.9 ? "uturn" : cr > 0 ? "right" : "left";
            c.LaneLen = d.L - 2 * TownLayout.HR;
        }

        // traffic.js's pickNext: the road after the car's B. It goes straight on half the time when it can, and turns back at a dead end.
        TownNode PickNext(TrafficCar c)
        {
            TownNode a = c.A, b = c.B;
            var opts = new List<TownNode>();
            foreach (TownNode n in b.Adj)
            {
                if (n != a) opts.Add(n);
            }
            if (opts.Count == 0) return a;
            UnitDir d = Direction(a.X, a.Z, b.X, b.Z);
            TownNode straight = null;
            foreach (TownNode n in opts)
            {
                UnitDir e = Direction(b.X, b.Z, n.X, n.Z);
                if (e.X * d.X + e.Z * d.Z > 0.9)
                {
                    straight = n;
                    break;
                }
            }
            if (straight != null && random() < 0.5) return straight;
            return opts[(int)Math.Floor(random() * opts.Count)];
        }

        // traffic.js's startTurn: the car has reached the end of its lane, so it takes the junction curve to the next lane
        static void StartTurn(TrafficCar c)
        {
            TownNode b = c.B;
            UnitDir d = Direction(c.A.X, c.A.Z, b.X, b.Z), e = Direction(b.X, b.Z, c.C.X, c.C.Z);
            // entry and exit points on the right-hand lanes, and the control point where the lanes cross
            c.E = new GroundPoint(b.X - d.X * TownLayout.HR - d.Z * LANE, b.Z - d.Z * TownLayout.HR + d.X * LANE);
            c.X = new GroundPoint(b.X + e.X * TownLayout.HR - e.Z * LANE, b.Z + e.Z * TownLayout.HR + e.X * LANE);
            if (c.Turn == "uturn") c.Q = new GroundPoint(b.X + d.X * 2, b.Z + d.Z * 2);
            else if (c.Turn == "straight") c.Q = new GroundPoint((c.E.X + c.X.X) / 2, (c.E.Z + c.X.Z) / 2);
            else c.Q = new GroundPoint(b.X - d.Z * LANE - e.Z * LANE, b.Z + d.X * LANE + e.X * LANE);
            c.Phase = "turn";
            c.U = 0;
        }

        // traffic.js's bez: the point and the tangent on the junction curve at u (0 to 1)
        static CurvePoint Bez(TrafficCar c, double u)
        {
            double a = (1 - u) * (1 - u), b = 2 * (1 - u) * u, d = u * u;
            var p = new CurvePoint();
            p.X = a * c.E.X + b * c.Q.X + d * c.X.X;
            p.Z = a * c.E.Z + b * c.Q.Z + d * c.X.Z;
            p.Tx = 2 * (1 - u) * (c.Q.X - c.E.X) + 2 * u * (c.X.X - c.Q.X);
            p.Tz = 2 * (1 - u) * (c.Q.Z - c.E.Z) + 2 * u * (c.X.Z - c.Q.Z);
            return p;
        }

        // traffic.js's dir: the unit vector from (ax, az) to (bx, bz), and the distance between them (1 for the same point)
        static UnitDir Direction(double ax, double az, double bx, double bz)
        {
            double dx = bx - ax, dz = bz - az;
            double l = Mathx.Hypot2(dx, dz);
            if (l == 0 || double.IsNaN(l)) l = 1;
            return new UnitDir { X = dx / l, Z = dz / l, L = l };
        }

        // traffic.js's laneStart: where a car from a to b starts on its right-hand lane. Returns the unit vector along the road.
        static UnitDir LaneStart(TownNode a, TownNode b, out double x, out double z)
        {
            UnitDir d = Direction(a.X, a.Z, b.X, b.Z);
            x = a.X + d.X * TownLayout.HR - d.Z * LANE;
            z = a.Z + d.Z * TownLayout.HR + d.X * LANE;
            return d;
        }

        // util.js's wrapAngle: an angle brought into [-pi, pi)
        static double WrapAngle(double a)
        {
            double tau = Math.PI * 2;
            a = (a + Math.PI) % tau;
            if (a < 0) a += tau;
            return a - Math.PI;
        }
    }
}
