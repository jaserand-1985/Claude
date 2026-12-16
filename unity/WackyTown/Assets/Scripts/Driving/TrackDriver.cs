using System;
using WackyTown.Tracks;

namespace WackyTown.Driving
{
    // The rivals' driver (trackride.js TrackDriver). It follows a speed plan worked out from the road's bends (with
    // banking) and the braking distances, a racing line a little to the inside of each bend, and its own lane so the
    // rivals don't stack up.
    public sealed class TrackDriver
    {
        public readonly Car Car;
        public readonly TrackRider R;
        public readonly double Skill, Lane;
        public bool Hopeless;
        public readonly float[] Plan;  // the fastest sensible speed at each metre (Float32Array in trackride.js)
        public readonly float[] Need;  // the least speed each jump needs, up to it
        public readonly float[] Cap;   // the most speed each jump allows, up to it
        public readonly byte[] Fly;    // 1 where the car has to be straight and square (take-offs)
        double abT;
        public double Near;            // distance to the nearest car, set by the race (0 when not set)

        // skill and lane default to 0.95 and 0, as in trackride.js. random: the source of the first special's delay.
        public TrackDriver(Car car, TrackRider rider, double? skill, double? lane, Func<double> random)
        {
            Car = car;
            R = rider;
            Skill = skill ?? 0.95;
            Lane = lane ?? 0;
            Plan = SpeedPlan(rider.Tr, car.Spec, rider.G);
            TrackPath tr = rider.Tr;
            int n = tr.Count;
            Need = new float[n];
            Cap = new float[n];
            for (int i = 0; i < n; i++) Cap[i] = 1e9f;
            // up to each jump at no less than it was built for (whatever the rubber band says), so it never falls short,
            // and not so much faster that it sails past the landing
            foreach (GapInfo gp in tr.Gaps)
            {
                int from = Math.Max(0, (int)Math.Floor(gp.S) - 160);
                for (int i = from; i <= gp.S; i++)
                    if (i < n) Need[i] = (float)Math.Max(Need[i], gp.V * 1.06);
                // a jump's landing window is only a few m/s wide, and the throttle band holds the car about 1.5 m/s
                // above its target, so aim a metre under the design speed
                from = Math.Max(0, (int)Math.Floor(gp.S) - 70);
                for (int i = from; i <= gp.S; i++)
                    if (i < n) Cap[i] = (float)Math.Min(Cap[i], gp.V - 1);
            }
            // straight and square at each take-off (a jump's lip, or a crest it will fly off): in the air it can't steer
            Fly = new byte[n];
            foreach (GapInfo gp in tr.Gaps) TakeOff((int)Math.Floor(gp.S));
            for (int i = 0; i < n; i++)
            {
                double kn = tr.Kn[i];
                if (kn < -1e-4 && (tr.Flags[i] & TrackFlags.Surf) != 0 && (tr.Flags[i] & TrackFlags.Loop) == 0 &&
                    Plan[i] * 1.06 > Math.Sqrt((rider.G * Math.Max(0.1, tr.N[i * 3 + 1])) / -kn))
                    TakeOff(i);
            }
            abT = 1 + random() * 2;
        }

        void TakeOff(int e)
        {
            int end = Math.Min(e + 1, Fly.Length);
            for (int j = Math.Max(0, e - 70); j < end; j++) Fly[j] = 1;
        }

        bool physical;

        // Plan before a bank changes. A suspended car can run out of tyre load while the road rolls away.
        public void PlanForSuspension()
        {
            physical = true;
            var tr = R.Tr;
            for (int i = 0; i < tr.Count; i++)
            {
                if ((tr.Flags[i] & TrackFlags.Loop) != 0) continue;
                double kg = Math.Abs(tr.Kg[i]);
                double bankRate = Math.Abs(tr.Bank[Math.Min(tr.Count - 1, i+2)] - tr.Bank[Math.Max(0, i-2)]) / 4;
                double turn = Math.Sqrt(15 / Math.Max(.001, kg));
                // Approach a sharp convex crest below launch speed when a turn follows the descent.
                if (tr.Kn[i] < -.003 && (tr.Flags[i] & TrackFlags.Surf) != 0)
                    for (int j = i; j < Math.Min(i + 240, tr.Count); j++)
                    {
                        if ((tr.Flags[j] & (TrackFlags.Gap | TrackFlags.Loop)) != 0) break;
                        if (Math.Abs(tr.Kg[j]) < .002) continue;
                        turn = Math.Min(turn, Math.Max(23, .92 * Math.Sqrt(R.G / -tr.Kn[i])));
                        break;
                    }
                double transition = Math.Max(16, 1.15 / Math.Max(.001, bankRate));
                if (transition < 24)
                    for (int j = Math.Max(0,i-6); j < Math.Min(i+10,tr.Count); ++j)
                        Plan[j] = (float)Math.Min(Plan[j], transition);
                Plan[i] = (float)Math.Min(Plan[i], Math.Min(turn, transition));
            }
            for (int i = tr.Count - 2; i >= 0; i--)
            {
                double next = Plan[i+1];
                Plan[i] = (float)Math.Min(Plan[i], Math.Sqrt(next*next + Car.Spec.Brake * TrackPath.Ds));
            }
        }

        public void Unstick()
        {
            R.Respawn(18);
        }

        public void Update(double dt)
        {
            Car c = Car;
            TrackRider r = R;
            TrackPath tr = r.Tr;
            if (r.Fell) { c.Throttle = 0; c.Brake = 0; c.Steer = 0; return; }
            if (!r.Grounded) { c.Throttle = 1; c.Brake = 0; c.Steer = Mathx.Clamp(-r.Alpha * 2, -1, 1); return; }
            FrameInfo F = r.Fr;
            double vt = c.Speed;
            int i = Math.Min(tr.Count - 1, (int)Math.Floor(r.S / TrackPath.Ds + 2 + Math.Max(0, vt) * 0.12));
            double want = Math.Min(Math.Max(Plan[i] * Skill * c.TopMul, Need[i]), Cap[i]);
            if (physical)
            {
                // Leave room to accelerate on a jump approach after braking for a preceding turn.
                want = Math.Min(want, Plan[i]);
                if (Need[i] > 0 && Math.Abs(F.Kg) < .0005 && Math.Abs(F.By) < .08)
                    want = Math.Min(Math.Max(want, Need[i]), Cap[i]);
            }
            // racing line: a little inside each bend coming up, plus this driver's lane
            double k = tr.Kg[Math.Min(tr.Count - 1, (int)Math.Floor(r.S / TrackPath.Ds + Math.Max(8, vt * 0.8)))];
            double hw = F.Hw - 2.2;
            double dWant = Mathx.Clamp(Lane + Mathx.Clamp(k * 260, -1, 1) * hw * 0.6, -hw, hw);
            if (physical) dWant = Lane * .45;
            double look = Math.Max(8, Math.Abs(vt) * (physical ? .46 : .7));
            double aWant = Fly[i] != 0 ? 0 : Mathx.Clamp(Math.Atan2(dWant - r.D, look), -0.3, 0.3);
            double yawNeed = F.Kg * vt + (aWant - r.Alpha) * 3.2;
            if (physical)
            {
                int ahead = Math.Min(tr.Count - 1, (int)(r.S + Math.Max(0, vt) * .11));
                yawNeed = tr.Kg[ahead] * vt + (aWant - r.Alpha) * 3.7;
            }
            c.Steer = Mathx.Clamp(yawNeed / YawCap(c, Math.Abs(vt)), -1, 1);
            if (vt < want - 0.5) { c.Throttle = 1; c.Brake = 0; }
            else if (vt > want + 1.5) { c.Throttle = 0; c.Brake = Mathx.Clamp((vt - want) / 8, 0.15, 1); }
            else { c.Throttle = 0.5; c.Brake = 0; }
            c.Handbrake = false;
            // specials: nitro on a long fast stretch, grip in a bend, a blast when someone is close
            abT -= dt;
            CarAbility A = c.Abil;
            if (A != null && A.Charge >= 1 && abT <= 0)
            {
                abT = 0.5;
                double ahead = Plan[Math.Min(tr.Count - 1, i + 60)];
                if (A.Kind == "nitro" && want >= c.Spec.Top * 0.98 && ahead >= c.Spec.Top * 0.98 && vt < c.Spec.Top * 0.9) c.UseAbility();
                else if (A.Kind == "grip" && Math.Abs(F.Kg) > 1.0 / 120 && vt > want - 2) c.UseAbility();
                else if (A.Kind == "shock" && Near != 0 && Near < 9) c.UseAbility();
            }
        }

        // the car's yaw rate at full lock at this speed (the same sums as Car.Drive)
        static double YawCap(Car c, double spd)
        {
            CarSpec s = c.Spec;
            double steerScale = Mathx.Clamp(spd / 4, 0, 1) / (1 + spd * s.SteerFall);
            return Math.Max(0.2, Math.Min(s.Steer * steerScale, spd > 1 ? (3.2 * s.Grip * 9.8) / spd : 99));
        }

        // The fastest sensible speed at each metre: what the tyres (and the banking) hold in each bend, then braked for
        // in time (trackride.js speedPlan)
        public static float[] SpeedPlan(TrackPath tr, CarSpec spec, double g)
        {
            int n = tr.Count;
            var v = new float[n];
            double mu = (spec.Grip * CarConstants.Tyre * 9.8 * 0.8) / g, top = spec.Top * 1.3;
            for (int i = 0; i < n; i++)
            {
                double kg = Math.Abs(tr.Kg[i]), kn = tr.Kn[i], ny = tr.N[i * 3 + 1];
                double lim = top;
                if (kg > 1e-4 && (tr.Flags[i] & TrackFlags.Loop) == 0)
                {
                    // the tyres hold mu times the road's push (at most 1.6 g of it), less the pull down a banked slope
                    double by = tr.B[i * 3 + 1] * Mathx.Sign(tr.Kg[i]);
                    double den = kg - mu * kn;
                    if (den > 1e-5) lim = Math.Sqrt(Math.Max(25, (mu * g * ny - g * by) / den));
                    lim = Math.Min(lim, Math.Min(top, Math.Sqrt(Math.Max(25, (mu * 1.6 * g - g * by) / kg))));
                }
                v[i] = (float)lim;
            }
            // a crest that would throw the car into the air just before it has to slow down: in the air it can't brake,
            // so over the top it goes no faster than it stays on the road (or than it wants to be going once it's down)
            for (int i = 0; i < n; i++)
            {
                double kn = tr.Kn[i];
                if (kn >= -1e-4 || (tr.Flags[i] & TrackFlags.Surf) == 0 || (tr.Flags[i] & TrackFlags.Loop) != 0) continue;
                double vc = Math.Sqrt((g * Math.Max(0.1, tr.N[i * 3 + 1])) / -kn);
                if (v[i] <= vc) continue;
                double need = v[i];
                int e = Math.Min(n - 1, i + (int)Math.Ceiling(v[i] * 1.3) + 30);
                for (int j = i; j <= e; j++) need = Math.Min(need, v[j]);
                if (need < (double)v[i] - 3) v[i] = (float)Math.Max(vc * 0.97, need);
            }
            double dec = spec.Brake * 0.6;
            for (int i = n - 2; i >= 0; i--)
            {
                double next = v[i + 1];
                v[i] = (float)Math.Min(v[i], Math.Sqrt(next * next + 2 * dec * TrackPath.Ds));
            }
            return v;
        }
    }
}
