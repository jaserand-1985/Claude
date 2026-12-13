using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Driving;
using WackyTown.Plush;
using WackyTown.Town;

namespace WackyTown.Game
{
    // The town's townsfolk drawn in Unity: the bears, bunnies, cats, frogs and pigs of peds.js. The Townsfolk class walks them on
    // the sidewalks, has them leap out of the way of cars and bonks them into the air. Each species is one model, drawn instanced,
    // with each person's shirt colour as its instance colour. They are mirrored into Unity's frame the way the town is (TownFrame).
    public sealed class TownsfolkView
    {
        // tiers.js's high tier has 60 townsfolk
        public const int PeopleCount = 60;

        // peds.js draws the townsfolk within this many metres of the camera
        const double DrawRange = 130;

        // Graphics.DrawMeshInstanced takes at most this many copies in one call
        const int Batch = 1023;

        const string ColourName = "_PlushInstanceColour";

        readonly Townsfolk folk;
        readonly Mesh[] meshes;                     // one per species (TownsfolkModels)
        readonly Material material;                 // the tinted fabric, with instancing
        readonly Vector4[] shirts = ShirtColours(); // peds.js CLOTHES, as linear RGB
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Matrix4x4[] matrices = new Matrix4x4[Batch];
        readonly Vector4[] colours = new Vector4[Batch];
        readonly List<IDanger> dangers = new List<IDanger>(); // what can bonk them: the traffic cars that are knocked loose
        readonly System.Random rng = new System.Random();
        bool started;

        public TownsfolkView(TownLayout layout, TownBuilder town, Material tinted)
        {
            material = tinted;
            folk = new Townsfolk(layout, town, () => rng.NextDouble(), PeopleCount);
            meshes = new Mesh[TownsfolkModels.Count];
            for (int s = 0; s < meshes.Length; s++)
            {
                var b = new PlushBuilder();
                TownsfolkModels.Build(s, b);
                meshes[s] = TownFrame.ToMesh(b, "Townsfolk " + TownsfolkModels.NameOf(s));
            }
        }

        // How many townsfolk there are, and how many are out on the street now, for the tests.
        public int Count { get { return folk.People.Count; } }

        public int OnStreet
        {
            get
            {
                int n = 0;
                foreach (Townsperson p in folk.People)
                {
                    if (p.State != "off") n++;
                }
                return n;
            }
        }

        // Moves the townsfolk on by dt seconds (main.js caps the step at 0.1 s), then draws them for the camera. The cars that can
        // bonk them are the cars on the streets (cars: the player's car and the cops, in the joyride), then the traffic cars that are
        // knocked loose, in the order main.js has them.
        public void Frame(float dt, Camera camera, Vector3 focus, TrafficView traffic, IList<IDanger> cars = null)
        {
            double px = focus.x, pz = -focus.z; // the game's frame has z minus Unity's
            if (!started)
            {
                started = true;
                folk.Reset(px, pz);
            }
            double step = Math.Min(dt, 0.1);
            dangers.Clear();
            if (cars != null) dangers.AddRange(cars);
            traffic.AddLooseCars(dangers);
            folk.Update(step, px, pz, dangers);
            Draw(camera);
        }

        // The townsfolk's events since the last take (peds.js events: eeks, bonks and flops). The town takes them every frame, after the cars.
        public List<PedEvent> TakeEvents()
        {
            var list = new List<PedEvent>(folk.Events);
            folk.Events.Clear();
            return list;
        }

        // The townsfolk who are seeing stars (peds.js dizzy).
        public List<Townsperson> Dizzy()
        {
            return folk.Dizzy();
        }

        // main.js blast: the townsfolk within the blast's reach are bonked away from it.
        public void ShovePeople(double x, double z, double r, IDanger src)
        {
            folk.Shove(x, z, r, src);
        }

        // Each species' people within DrawRange of the camera and inside the camera's view, drawn a batch at a time.
        void Draw(Camera camera)
        {
            Vector3 eye = camera.transform.position;
            double cx = eye.x, cz = -eye.z;
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
            for (int s = 0; s < meshes.Length; s++)
            {
                int n = 0;
                for (int i = 0; i < folk.People.Count; i++)
                {
                    Townsperson p = folk.People[i];
                    if (p.Species != s || p.State == "off") continue;
                    double dx = p.X - cx, dz = p.Z - cz;
                    if (dx * dx + dz * dz > DrawRange * DrawRange) continue;
                    // a sphere around the person, wide enough for its squash and tumbles, must reach into the view
                    if (!Reaches(planes, new Vector3((float)p.X, (float)p.Y + 0.7f, (float)-p.Z), 1.2f)) continue;
                    matrices[n] = TownFrame.ToMatrix(Pose(p));
                    colours[n] = shirts[(i * 7) % shirts.Length];
                    n++;
                    if (n == Batch)
                    {
                        Flush(meshes[s], n);
                        n = 0;
                    }
                }
                if (n > 0) Flush(meshes[s], n);
            }
        }

        // peds.js render: a person turned by its yaw, pitch and roll (in YXZ order), squashed when it lands, and lifted by its hop
        // and by how far it has lain down. The squash is not even, so each column of the rotation is scaled on its own.
        static double[] Pose(Townsperson p)
        {
            double lying = Math.Min(1, Math.Abs(p.Pitch) / 1.4);
            double[] m = PlushMath.TRS(p.X, p.Y + p.Bob + lying * 0.42, p.Z, p.Yaw, p.Pitch, p.Roll);
            double sx = 1 + p.Squash * 0.4, sy = 1 - p.Squash, sz = 1 + p.Squash * 0.4;
            for (int k = 0; k < 4; k++)
            {
                m[k] *= sx;
                m[4 + k] *= sy;
                m[8 + k] *= sz;
            }
            return m;
        }

        void Flush(Mesh mesh, int count)
        {
            if (mesh == null || mesh.vertexCount == 0) return;
            block.SetVectorArray(ColourName, colours);
            Graphics.DrawMeshInstanced(mesh, 0, material, matrices, count, block, ShadowCastingMode.On, true, 0);
        }

        // peds.js CLOTHES: the shirt colours as instance colours (THREE.Color's linear RGB).
        static Vector4[] ShirtColours()
        {
            string[] hex = { "#e84a5f", "#3d7fd9", "#2a9d8f", "#f2c14e", "#6a4c93", "#ff8a3d", "#90be6d", "#f7a1c4", "#7fc8f0", "#c3aed6", "#fff3dc" };
            var v = new Vector4[hex.Length];
            for (int k = 0; k < hex.Length; k++)
            {
                double[] c = PlushMath.LinearFromHex(hex[k]);
                v[k] = new Vector4((float)c[0], (float)c[1], (float)c[2], 1f);
            }
            return v;
        }

        // Whether a sphere reaches inside every plane of the camera's frustum.
        static bool Reaches(Plane[] planes, Vector3 centre, float radius)
        {
            foreach (Plane plane in planes)
            {
                if (plane.GetDistanceToPoint(centre) < -radius) return false;
            }
            return true;
        }

        // Releases the species' models. Like TrafficView's, it destroys at once outside play mode (the editor tests) and later in play mode.
        public void Release()
        {
            foreach (Mesh mesh in meshes)
            {
                if (mesh == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(mesh);
                else UnityEngine.Object.DestroyImmediate(mesh);
            }
        }
    }
}
