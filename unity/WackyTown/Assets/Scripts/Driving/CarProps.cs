using WackyTown.Town;

namespace WackyTown.Driving
{
    // The parts of a car that the streets need beyond Car.cs and CarTown.cs. What a prop sees of the car when the car knocks the prop
    // over is IPropHit, the same as a traffic car's (TrafficCar.cs). The rest is the game's bookkeeping for a car on the streets:
    // the repair (vehicles.js repair), who last hit the car and when (main.js's lastHitBy and lastHitAt), and how long the car has
    // left to sink (main.js's _sinkT).
    public sealed partial class Car : IPropHit
    {
        public Car LastHitBy;     // the car that last knocked this one about, or null for town traffic (which does not take hits)
        public double LastHitAt;  // the game time of that knock
        public double SinkT;      // seconds left to sink after a splash (1.3 at the splash), 0 when the car is not sinking

        double IPropHit.Mass { get { return Mass; } }
        double IPropHit.Height { get { return Pos.Y; } }
        double IPropHit.VelX { get { return Vel.X; } }
        double IPropHit.VelZ { get { return Vel.Z; } }
        void IPropHit.Nudge(double dx, double dz) { Pos.X -= dx; Pos.Z -= dz; }
        void IPropHit.Slow(double factor) { Vel.X *= factor; Vel.Z *= factor; }
        void IPropHit.AddSquash(double dv) { SquashV += dv; }

        // vehicles.js's repair: the damage is mended, and the car is ready to drive again.
        public void Repair()
        {
            Dmg = 0;
            DmgMul = 1;
            WreckT = 0;
            HitT = 99;
        }
    }
}
