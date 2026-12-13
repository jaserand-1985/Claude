using System;

namespace WackyTown.Town
{
    // updateLOD (town.js): which chunks show their full detail (and their instanced copies), and which ferris wheels show their
    // near shape. A chunk shows its full detail while the camera is within r0 metres of its box, with 10 m of hysteresis once it
    // is full, or while the focus is within span metres of it; otherwise its far detail shows. A wheel shows its near shape
    // while the camera is within r0 metres of its hub, with the same 10 m of hysteresis.
    public static class TownLod
    {
        public const double Hysteresis = 10;

        // Each chunk's level in place (0 full detail, 1 far detail), from its box (min x, y, z, then max x, y, z). The chunks
        // start at 0. Returns true when any of them changed, as updateLOD does.
        public static bool UpdateChunks(double[][] boxes, int[] lods, double camX, double camZ, double focusX, double focusZ,
            double r0, double span)
        {
            bool changed = false;
            for (int i = 0; i < boxes.Length; i++)
            {
                double dc = Distance(boxes[i], camX, camZ);
                double df = Distance(boxes[i], focusX, focusZ);
                int lod = (dc < r0 + (lods[i] == 0 ? Hysteresis : 0) || df < span) ? 0 : 1;
                if (lod != lods[i])
                {
                    lods[i] = lod;
                    changed = true;
                }
            }
            return changed;
        }

        // The ground-plane distance from (x, z) to a box: to its nearest point, which is the point itself inside the box.
        static double Distance(double[] box, double x, double z)
        {
            double dx = Math.Max(Math.Max(box[0] - x, 0), x - box[3]);
            double dz = Math.Max(Math.Max(box[2] - z, 0), z - box[5]);
            return Math.Sqrt(dx * dx + dz * dz);
        }

        // updateLOD's wheel step: the near shape shows while the camera is within r0 of the hub, with hysteresis while it shows.
        public static void UpdateWheel(TownWheel wheel, double camX, double camZ, double r0)
        {
            double dx = wheel.X - camX, dz = wheel.Z - camZ;
            bool far = Math.Sqrt(dx * dx + dz * dz) > r0 + (wheel.NearShown ? Hysteresis : 0);
            wheel.NearShown = !far;
            wheel.FarShown = far;
        }
    }
}
