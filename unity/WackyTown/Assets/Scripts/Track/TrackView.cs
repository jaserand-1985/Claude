using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace WackyTown.Tracks
{
    // Draws one stunt track's road in Unity.
    //
    // The game's coordinates are right-handed and Unity's are left-handed, so z is mirrored here: positions and normals
    // get z negated, and each triangle's order is reversed so that its front face still points out. The picture then
    // matches the three.js game, left for left and right for right. The car and the camera must use ToUnity as well.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class TrackView : MonoBehaviour
    {
        public string trackId = "loom";
        public Material roadMaterial; // optional; a plain grey URP material is made when this is empty

        // A game point or direction (right-handed) in Unity's left-handed world.
        public static Vector3 ToUnity(double x, double y, double z) =>
            new Vector3((float)x, (float)y, (float)(-z));

        void Start()
        {
            Build();
        }

        [ContextMenu("Rebuild road")]
        public void Build()
        {
            TrackFile file = TrackLibrary.LoadTracks();
            TrackData data = Array.Find(file.tracks, t => t.id == trackId);
            if (data == null)
            {
                Debug.LogError("TrackView: no track called " + trackId);
                return;
            }

            TrackPath path = TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
            RoadMesh road = RoadMesh.Build(path);

            int count = road.VertexCount;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            for (int v = 0; v < count; v++)
            {
                vertices[v] = ToUnity(road.Positions[v * 3], road.Positions[v * 3 + 1], road.Positions[v * 3 + 2]);
                normals[v] = ToUnity(road.Normals[v * 3], road.Normals[v * 3 + 1], road.Normals[v * 3 + 2]);
            }

            int tcount = road.TriangleCount;
            var triangles = new int[tcount * 3];
            for (int t = 0; t < tcount; t++)
            {
                // mirrored, so the order is reversed to keep the front faces pointing out
                triangles[t * 3] = road.Triangles[t * 3];
                triangles[t * 3 + 1] = road.Triangles[t * 3 + 2];
                triangles[t * 3 + 2] = road.Triangles[t * 3 + 1];
            }

            // more than 65,535 vertices on the bigger tracks, so 32-bit indices are needed
            var mesh = new Mesh { name = "Road " + trackId, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = mesh;
            GetComponent<MeshRenderer>().sharedMaterial = roadMaterial != null ? roadMaterial : MakeRoadMaterial();
        }

        static Material MakeRoadMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader) { name = "Road" };
            mat.SetColor("_BaseColor", new Color(0.37f, 0.36f, 0.40f));
            return mat;
        }
    }
}
