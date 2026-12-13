namespace WackyTown.Driving
{
    // A position or a velocity. Changed in place (car.Pos.Set(...)), as THREE.Vector3 is in the three.js code.
    public struct Vec3
    {
        public double X, Y, Z;

        public Vec3(double x, double y, double z)
        {
            X = x; Y = y; Z = z;
        }

        public void Set(double x, double y, double z)
        {
            X = x; Y = y; Z = z;
        }

        public void MultiplyScalar(double k)
        {
            X *= k; Y *= k; Z *= k;
        }
    }
}
