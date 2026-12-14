using UnityEngine;
using WackyTown.Plush;

namespace WackyTown.Game
{
    // The town is built in the game's frame, which is right-handed, and Unity's frame is left-handed. The stunt track is drawn
    // mirrored in z (TrackView.ToUnity turns a point (x, y, z) into (x, y, -z)), and the town is mirrored the same way, so the
    // two line up. A mirror turns every triangle inside out, so the town's meshes are built with their triangles turned round
    // (PlushMesh.MirrorZ), and a game matrix M becomes S M S, where S mirrors z. A copy then stands where its game copy does.
    public static class TownFrame
    {
        // A mesh from a builder, in Unity's frame. Its triangles are turned round, as the game's culling needs. With a paint (linear
        // RGB), the panels that take a tint are painted with it, and the rest keep their colours.
        public static Mesh ToMesh(PlushBuilder builder, string name, double[] paint = null)
        {
            return PlushCar.ToMesh(PlushMesh.From(builder, paint).MirrorZ(false), name);
        }

        // A game matrix (sixteen elements, column by column) in Unity's frame: S M S. The mirror changes the sign of every entry
        // whose row or column is z, but not of the entry whose row and column are both z.
        public static Matrix4x4 ToMatrix(double[] m)
        {
            var u = new Matrix4x4();
            for (int col = 0; col < 4; col++)
            {
                for (int row = 0; row < 4; row++)
                {
                    bool flip = (row == 2) != (col == 2);
                    double e = m[col * 4 + row];
                    u[row, col] = (float)(flip ? -e : e);
                }
            }
            return u;
        }
    }
}
