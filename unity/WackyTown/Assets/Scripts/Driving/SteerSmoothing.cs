namespace WackyTown.Driving
{
    // How the steering follows the keys (input.js, and the same sums in TrackCar): it turns toward a held key at 4.2 a
    // second, at 9 a second when it has to swing across the middle, and comes back to the middle at 8 a second.
    public static class SteerSmoothing
    {
        public static double Smooth(double steer, double target, double dt)
        {
            if (target != 0)
            {
                double rate = Mathx.Sign(target) != Mathx.Sign(steer) && steer != 0 ? 9 : 4.2;
                return steer + Mathx.Clamp(target - steer, -rate * dt, rate * dt);
            }
            return steer + Mathx.Clamp(-steer, -8 * dt, 8 * dt);
        }

        // input.js's keyboard steering, exactly: a held left or right key sets the target (both held make it 0, and the steer still
        // ramps toward it), and with no key held the steer comes back to the middle at 8 a second. Smooth() is the same sum for a
        // target that is already known, but it does not give the both-keys case the same rate, so the keys go through FromInput.
        public static double FromKeys(double steer, bool left, bool right, double dt)
        {
            return FromInput(steer, left, right, 0, dt);
        }

        // input.js's update of the steer, exactly. The keys are as FromKeys has them. The gamepad's stick (padSteer, which is 0 inside its
        // dead zone and when there is no gamepad) is the target too: with no key held it sets the steer outright, and with a key held the
        // steer ramps toward it.
        public static double FromInput(double steer, bool left, bool right, double padSteer, double dt)
        {
            double target = 0;
            bool digital = false;
            if (left) { target -= 1; digital = true; }
            if (right) { target += 1; digital = true; }
            if (padSteer != 0) target = padSteer;
            if (digital)
            {
                double rate = Mathx.Sign(target) != Mathx.Sign(steer) && steer != 0 ? 9 : 4.2;
                return steer + Mathx.Clamp(target - steer, -rate * dt, rate * dt);
            }
            if (target == 0) return steer + Mathx.Clamp(-steer, -8 * dt, 8 * dt);
            return target;
        }
    }
}
