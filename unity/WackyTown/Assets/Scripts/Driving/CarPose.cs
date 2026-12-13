using WackyTown.Tracks;

namespace WackyTown.Driving
{
    // Where a car's body sits on the road, with its wheels on it.
    //
    // The three.js game puts the car's origin on the road's centre line and the wheels on the plane through that
    // point. On a tight loop the road then rises into the front and rear wheels (up to 14 cm on the loom loop).
    // Here the origin is the midpoint between the two wheel contacts, the car points along the chord between them,
    // and its up is the road's up made square to that chord, so the wheels sit on the road and the body is lifted
    // clear of it. This is only how the car is drawn: the driving itself is unchanged.
    public struct CarPose
    {
        public Vec3 Origin;   // midpoint between the two wheel contacts, on the road
        public Vec3 Forward;  // unit length, from the rear contact towards the front one
        public Vec3 Up;       // unit length, square to Forward, on the road's up side

        // The pose for a car whose wheel contacts are halfBase metres either side of distance s along the road.
        public static CarPose Chord(TrackPath tr, double s, double halfBase)
        {
            FrameInfo front = TrackBuilder.FrameAt(tr, s + halfBase);
            FrameInfo rear = TrackBuilder.FrameAt(tr, s - halfBase);
            FrameInfo mid = TrackBuilder.FrameAt(tr, s);

            double fx = front.X - rear.X, fy = front.Y - rear.Y, fz = front.Z - rear.Z;
            double l = Mathx.Hypot3(fx, fy, fz);
            fx /= l; fy /= l; fz /= l;

            double d = mid.Nx * fx + mid.Ny * fy + mid.Nz * fz;
            double ux = mid.Nx - fx * d, uy = mid.Ny - fy * d, uz = mid.Nz - fz * d;
            double ul = Mathx.Hypot3(ux, uy, uz);
            ux /= ul; uy /= ul; uz /= ul;

            var pose = new CarPose();
            pose.Origin = new Vec3((front.X + rear.X) / 2, (front.Y + rear.Y) / 2, (front.Z + rear.Z) / 2);
            pose.Forward = new Vec3(fx, fy, fz);
            pose.Up = new Vec3(ux, uy, uz);
            return pose;
        }

        // How far a point sits above the car's ground plane (negative: below it).
        public double Height(double x, double y, double z)
        {
            return (x - Origin.X) * Up.X + (y - Origin.Y) * Up.Y + (z - Origin.Z) * Up.Z;
        }
    }
}
