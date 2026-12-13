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
    }
}
