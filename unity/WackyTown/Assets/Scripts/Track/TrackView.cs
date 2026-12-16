using System;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Game;
using WackyTown.Plush;

namespace WackyTown.Tracks
{
    // Draws one stunt track in Unity: the road with its coloured sides, shoulders, rails and piping, the speed pads and gap
    // warnings, the cotton-reel pillars under the road, the finish cushion at its end, the park's giant toys, and the park's ground
    // (a themed park's hills, tunnels and props, or the quilted mat and its toys).
    //
    // The game's coordinates are right-handed and Unity's are left-handed, so z is mirrored here: positions and normals
    // get z negated, and each triangle's order is reversed so that its front face still points out. The picture then
    // matches the three.js game, left for left and right for right. The car and the camera must use ToUnity as well.
    //
    // The road is this object's own mesh, drawn with the plush fabric material from the panel data RoadMesh carries. The
    // other parts are child objects: the speed pads (yellow) and gap warnings (red) have flat colours, and the pillars and
    // the cushion are drawn with the plush fabric material.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class TrackView : MonoBehaviour
    {
        public string trackId = "loom";
        public Material roadMaterial; // optional; the plush vertex-colour material is made when this is empty

        // The park's theme (null for a park with none), and whether the road is built. A stunt park's sky takes its tint from the theme.
        public string Theme { get; private set; }
        public bool Built { get; private set; }
        Texture2D groundShade;
        Mesh scenery;
        Material sceneryMaterial;

        void ReleaseScenery()
        {
            EastValley.Free(groundShade);
            EastValley.Free(scenery);
            EastValley.Free(sceneryMaterial);
        }
        void OnDestroy() => ReleaseScenery();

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

            Theme = data.theme;
            TrackPath path = TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
            StuntPalette pal = StuntPalette.For(trackId);
            GetComponent<MeshFilter>().sharedMesh = ToMesh(RoadMesh.Build(path, pal), "Road " + trackId);
            GetComponent<MeshRenderer>().sharedMaterial = roadMaterial != null
                ? roadMaterial
                : PlushCar.CreateMaterial();

            AddChevronMesh("Speed pads", RoadMesh.Chevrons(path, true), new Color(1f, 0.824f, 0.247f));      // #ffd23f
            AddChevronMesh("Gap warnings", RoadMesh.Chevrons(path, false), new Color(0.910f, 0.290f, 0.373f)); // #e84a5f

            // the cotton-reel pillars and the finish cushion, in this track's palette
            RoadDecor decor = RoadDecor.Build(path, data, pal);
            AddPlushMesh("Reel pillars", decor.ReelBuilder);
            AddPlushMesh("Finish cushion", decor.CushionBuilder);

            // the park's scenery (stuntPark() in stuntpark.js): the landmarks first, then the ground with a themed park's hills, tunnels and
            // props, or the quilted mat and its toys
            StuntLandmarks landmarks = StuntLandmarks.Build(path, data, pal);
            AddPlushMesh("Landmarks", landmarks.Builder);
            AddPlushMesh("Park ground", StuntScenery.Ground(path, data, file.park, trackId, landmarks.Footprints));
            ReleaseScenery();
            var garden=new CourseGarden(path,data,file.park,landmarks.Footprints);
            var parkMaterial=ChildNamed("Park ground").GetComponent<MeshRenderer>().sharedMaterial;
            groundShade=garden.Shade.Bake(parkMaterial);
            var detail=ChildNamed("Circuit surroundings");
            scenery=PlushCar.ToMesh(PlushMesh.From(garden.Mesh).MirrorZ(),"Circuit surroundings "+trackId);
            sceneryMaterial=PlushCar.CreateMaterial();
            detail.GetComponent<MeshFilter>().sharedMesh=scenery;
            detail.GetComponent<MeshRenderer>().sharedMaterial=sceneryMaterial;
            Built = true;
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
            // The standalone build strips URP/Lit. Use the vertex-colour shader already kept by GameBuildSetup.
            child.GetComponent<MeshFilter>().sharedMesh = ToMesh(chevrons, name + " " + trackId, colour.linear);
            child.GetComponent<MeshRenderer>().sharedMaterial = PlushCar.CreateVertexColourMaterial();
        }

        // Plush geometry from RoadDecor, mirrored into Unity's frame and drawn with the plush fabric material. An empty builder
        // shows nothing.
        void AddPlushMesh(string name, PlushBuilder builder)
        {
            Transform child = ChildNamed(name);
            child.GetComponent<MeshFilter>().sharedMesh = builder.VCount > 0
                ? PlushCar.ToMesh(PlushMesh.From(builder).MirrorZ(), name + " " + trackId)
                : null;
            child.GetComponent<MeshRenderer>().sharedMaterial = PlushCar.CreateMaterial();
        }

        // A Unity mesh from a RoadMesh: z mirrored, each triangle's order reversed so that its front face points out, the
        // vertex colours of its parts when it has them, and their panel data for the fabric shader.
        static Mesh ToMesh(RoadMesh road, string name, Color? flatColour = null)
        {
            int count = road.VertexCount;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            bool coloured = flatColour.HasValue || road.Colours.Count == count * 3;
            var colours = coloured ? new Color[count] : null;
            for (int v = 0; v < count; v++)
            {
                vertices[v] = ToUnity(road.Positions[v * 3], road.Positions[v * 3 + 1], road.Positions[v * 3 + 2]);
                normals[v] = ToUnity(road.Normals[v * 3], road.Normals[v * 3 + 1], road.Normals[v * 3 + 2]);
                if (coloured)
                    colours[v] = flatColour ?? new Color((float)road.Colours[v * 3], (float)road.Colours[v * 3 + 1], (float)road.Colours[v * 3 + 2], 1f);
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
            if (coloured) mesh.colors = colours;
            PlushCar.SetPanelData(mesh, road.St.ToArray(), road.Pan.ToArray(), road.Fab.ToArray(), road.Pat.ToArray());
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
