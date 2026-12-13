using WackyTown.Driving;

namespace WackyTown.Town
{
    // three.js's Quaternion, for the turns of the props (props.js): the quaternion of a turn about the up axis, the quaternion of an
    // axis and an angle, and the product that premultiply makes. The sines and cosines are V8's (JsMath), and the products are written
    // in three.js's order, so the turns come out bit for bit.
    public struct Quat
    {
        public double X, Y, Z, W;

        public Quat(double x, double y, double z, double w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        // Quaternion.setFromEuler(new Euler(0, ry, 0)): a turn about the up axis. The other two angles are zero, so their
        // terms vanish and the order of the Euler angles does not matter.
        public static Quat YawTurn(double ry)
        {
            double half = ry / 2;
            return new Quat(0, JsMath.Sin(half), 0, JsMath.Cos(half));
        }

        // Quaternion.setFromAxisAngle(axis, angle) for a unit axis.
        public static Quat AxisAngle(double ax, double ay, double az, double angle)
        {
            double half = angle / 2;
            double s = JsMath.Sin(half);
            return new Quat(ax * s, ay * s, az * s, JsMath.Cos(half));
        }

        // this.premultiply(a): the turn a, then this one (three.js multiplyQuaternions(a, this)).
        public Quat PremultipliedBy(Quat a)
        {
            double qax = a.X, qay = a.Y, qaz = a.Z, qaw = a.W;
            double qbx = X, qby = Y, qbz = Z, qbw = W;
            return new Quat(
                qax * qbw + qaw * qbx + qay * qbz - qaz * qby,
                qay * qbw + qaw * qby + qaz * qbx - qax * qbz,
                qaz * qbw + qaw * qbz + qax * qby - qay * qbx,
                qaw * qbw - qax * qbx - qay * qby - qaz * qbz);
        }
    }
}
