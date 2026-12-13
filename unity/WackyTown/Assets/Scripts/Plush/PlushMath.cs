using System;

namespace WackyTown.Plush
{
    // The maths the plush models need, done the way three.js does it (plushgeo.js, vehicles.js), so the numbers match the
    // game's. A matrix is 16 numbers, one column after another, as three.js stores them. Pure C#: it builds without Unity,
    // so the TrackCheck program can compare it with the three.js numbers.
    public static class PlushMath
    {
        // plushgeo.js TRS(x, y, z, ry, rx, rz, s): a translation, then rotations about Y (ry), X (rx) and Z (rz) applied as
        // an Euler angle set in the YXZ order, then a uniform scale.
        public static double[] TRS(double x = 0, double y = 0, double z = 0, double ry = 0, double rx = 0, double rz = 0, double s = 1)
        {
            // three.js Quaternion.setFromEuler for Euler(rx, ry, rz) in order YXZ
            double c1 = Math.Cos(rx / 2), c2 = Math.Cos(ry / 2), c3 = Math.Cos(rz / 2);
            double s1 = Math.Sin(rx / 2), s2 = Math.Sin(ry / 2), s3 = Math.Sin(rz / 2);
            double qx = s1 * c2 * c3 + c1 * s2 * s3;
            double qy = c1 * s2 * c3 - s1 * c2 * s3;
            double qz = c1 * c2 * s3 - s1 * s2 * c3;
            double qw = c1 * c2 * c3 + s1 * s2 * s3;

            // three.js Matrix4.compose(position, quaternion, scale) with a uniform scale
            double x2 = qx + qx, y2 = qy + qy, z2 = qz + qz;
            double xx = qx * x2, xy = qx * y2, xz = qx * z2;
            double yy = qy * y2, yz = qy * z2, zz = qz * z2;
            double wx = qw * x2, wy = qw * y2, wz = qw * z2;
            var m = new double[16];
            m[0] = (1 - (yy + zz)) * s; m[1] = (xy + wz) * s; m[2] = (xz - wy) * s; m[3] = 0;
            m[4] = (xy - wz) * s; m[5] = (1 - (xx + zz)) * s; m[6] = (yz + wx) * s; m[7] = 0;
            m[8] = (xz + wy) * s; m[9] = (yz - wx) * s; m[10] = (1 - (xx + yy)) * s; m[11] = 0;
            m[12] = x; m[13] = y; m[14] = z; m[15] = 1;
            return m;
        }

        // A point through m. The bottom row is 0 0 0 1, so there is no divide.
        public static void Point(double[] m, double x, double y, double z, out double ox, out double oy, out double oz)
        {
            ox = m[0] * x + m[4] * y + m[8] * z + m[12];
            oy = m[1] * x + m[5] * y + m[9] * z + m[13];
            oz = m[2] * x + m[6] * y + m[10] * z + m[14];
        }

        // three.js Matrix3.getNormalMatrix: the inverse transpose of the upper-left 3x3 of m. For a 3x3 matrix that is the
        // cofactor matrix divided by the determinant. Returns the 9 numbers row by row.
        public static double[] NormalMatrix(double[] m)
        {
            double a = m[0], b = m[4], c = m[8];
            double d = m[1], e = m[5], f = m[9];
            double g = m[2], h = m[6], i = m[10];
            double det = a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g);
            double k = 1 / det;
            return new[]
            {
                (e * i - f * h) * k, -(d * i - f * g) * k, (d * h - e * g) * k,
                -(b * i - c * h) * k, (a * i - c * g) * k, -(a * h - b * g) * k,
                (b * f - c * e) * k, -(a * f - c * d) * k, (a * e - b * d) * k,
            };
        }

        // A normal through the normal matrix, then normalised the way three.js Vector3.normalize does it.
        public static void NormalPoint(double[] nm, double x, double y, double z, out double ox, out double oy, out double oz)
        {
            double rx = nm[0] * x + nm[1] * y + nm[2] * z;
            double ry = nm[3] * x + nm[4] * y + nm[5] * z;
            double rz = nm[6] * x + nm[7] * y + nm[8] * z;
            double len = Math.Sqrt(rx * rx + ry * ry + rz * rz);
            if (len == 0) len = 1;
            ox = rx / len; oy = ry / len; oz = rz / len;
        }

        // three.js reads a hex colour as sRGB and keeps it in linear light (its colour management is on). Returns r, g, b.
        public static double[] LinearFromHex(string hex)
        {
            int v = Convert.ToInt32(hex.TrimStart('#'), 16);
            return new[]
            {
                SrgbToLinear(((v >> 16) & 255) / 255.0),
                SrgbToLinear(((v >> 8) & 255) / 255.0),
                SrgbToLinear((v & 255) / 255.0),
            };
        }

        public static double SrgbToLinear(double c)
        {
            return c < 0.04045 ? c * 0.0773993808 : Math.Pow(c * 0.9478672986 + 0.0521327014, 2.4);
        }

        // plushgeo.js _colors: a linear value to the 8-bit sRGB the GPU gets. JavaScript's Math.round rounds halves up.
        public static int Encode8(double v)
        {
            double c = Math.Min(1, Math.Max(0, v));
            double s = c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055;
            return (int)Math.Floor(255 * s + 0.5);
        }
    }
}
