namespace WackyTown.Driving
{
    // A car that can run a townsperson over, as peds.js sees it: where it is, how fast it goes, its half width, and the circles
    // it is made of (vehicles.js's circles(), as x, z, x, z pairs). Traffic cars have it; the player's car will.
    public interface IDanger
    {
        Vec3 Position { get; }
        Vec3 Velocity { get; }
        double Radius { get; }
        double[] Circles();
    }
}
