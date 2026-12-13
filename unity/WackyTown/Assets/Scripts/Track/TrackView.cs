using System;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Game;
using WackyTown.Plush;

namespace WackyTown.Tracks
{
    // Draws one stunt track in Unity: the road, its speed pads and gap warnings, the cotton-reel pillars under it, and the
    // finish cushion at its end.
    //
    // The game's coordinates are right-handed and Unity's are left-handed, so z is mirrored here: positions and normals
    // get z negated, and each triangle's order is reversed so that its front face still points out. The picture then
    // matches the three.js game, left for left and right for right. The car and the camera must use ToUnity as well.
    //
    // The road is this object's own mesh. The other parts are child objects, so each one can have its own material: the
    // speed pads (yellow) and the gap warnings (red) are flat colours, and the pillars and the cushion use the plush
    // vertex-colour material.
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
            GetComponent<MeshFilter>().sharedMesh = ToMesh(RoadMesh.Build(path), "Road " + trackId);
            GetComponent<MeshRenderer>().sharedMaterial = roadMaterial != null
                ? roadMaterial
                : MakeColourMaterial("Road", new Color(0.37f, 0.36f, 0.40f));

            AddChevronMesh("Speed pads", RoadMesh.Chevrons(path, true), new Color(1f, 0.824f, 0.247f));      // #ffd23f
            AddChevronMesh("Gap warnings", RoadMesh.Chevrons(path, false), new Color(0.910f, 0.290f, 0.373f)); // #e84a5f

            // the cotton-reel pillars and the finish cushion, in this track's palette
            RoadDecor decor = RoadDecor.Build(path, data, StuntPalette.For(trackId));
            AddPlushMesh("Reel pillars", decor.ReelBuilder);
            AddPlushMesh("Finish cushion", decor.CushionBuilder);
        }

        // A child object by name, made the first time it is asked for.
        Transform ChildNamed(string name)
        {
            Transform child = transform.Find(name);
            if (child == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>();
                child = go.transform;
            }
            return child;
        }

        // One set of chevrons, in a flat colour. Rebuilt in place when the track is built again.
        void AddChevronMesh(string name, RoadMesh chevrons, Color colour)
        {
            Transform child = ChildNamed(name);
            child.GetComponent<MeshFilter>().sharedMesh = ToMesh(chevrons, name + " " + trackId);
            child.GetComponent<MeshRenderer>().sharedMaterial = MakeColourMaterial(name, colour);
        }

        // Plush geometry from RoadDecor, mirrored into Unity's frame and drawn with its vertex colours. An empty builder shows
        // nothing.
        void AddPlushMesh(string name, PlushBuilder builder)
        {
            Transform child = ChildNamed(name);
            child.GetComponent<MeshFilter>().sharedMesh = builder.VCount > 0
                ? PlushCar.ToMesh(PlushMesh.From(builder).MirrorZ(), name + " " + trackId)
                : null;
            child.GetComponent<MeshRenderer>().sharedMaterial = PlushCar.CreateMaterial();
        }

        // A Unity mesh from a RoadMesh: z mirrored, and each triangle's order reversed so that its front face points out.
        static Mesh ToMesh(RoadMesh road, string name)
        {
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
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material MakeColourMaterial(string name, Color colour)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader) { name = name };
            mat.SetColor("_BaseColor", colour);
            return mat;
        }
    }
}
