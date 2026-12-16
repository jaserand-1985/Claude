using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Driving;
using WackyTown.Plush;
using WackyTown.Town;

namespace WackyTown.Game
{
    // The town's traffic drawn in Unity: the cars of traffic.js (sedans, taxis, vans and buses) on the town's roads. The Traffic
    // class moves them in the game's frame; each kind is one model, drawn instanced, with each car's colour as its instance
    // colour. The cars are mirrored into Unity's frame the way the town is (TownFrame).
    public sealed class TrafficView
    {
        // tiers.js's high tier has 34 cars of traffic
        public const int CarCount = 34;

        // traffic.js draws the cars within this many metres of the camera
        const double DrawRange = 260;

        // Graphics.DrawMeshInstanced takes at most this many copies in one call
        const int Batch = 1023;

        const string ColourName = "_PlushInstanceColour";

        readonly Traffic traffic;
        readonly Mesh[] meshes;    // one per kind of traffic (Traffic.Kinds)
        readonly Material material; // the tinted fabric, with instancing
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Matrix4x4[] matrices = new Matrix4x4[Batch];
        readonly Vector4[] colours = new Vector4[Batch];
        readonly Dictionary<string, Vector4> colourCache = new Dictionary<string, Vector4>();
        readonly List<Body> stopFor = new List<Body>(); // what traffic stops for: nothing yet, until the player's car is in the town
        readonly System.Random rng = new System.Random();
        double clock;

        // Controlled player tour. Advance the same timer that drives the signal shader and AI.
        internal void JunctionPreview(double phase,bool reset)
        {
            var map=traffic.Layout;
            var light=map.NearestNode(0,0);
            clock=(phase+18-light.Phase)%18;
            if(!reset) return;
            for(int i=0;i<2;i++)
            {
                var car=traffic.Cars[i];
                car.State="drive"; car.Phase="lane"; car.Turn="straight";
                car.A=map.NearestNode(-60,0); car.B=light; car.C=map.NearestNode(60,0);
                car.S=31-i*14; car.LaneLen=48;
                car.Heading=Math.PI/2; car.LastHeading=null; car.Speed=10;
                car.GhostT=0; car.WaitT=0; car.Cruise=12;
                car.Pos.Set(-54+car.S,0,3);
            }
        }
        bool started;

        public TrafficView(TownLayout layout, TownBuilder town, Material tinted)
        {
            material = tinted;
            traffic = new Traffic(layout, town, () => rng.NextDouble(), CarCount);
            TrafficKind[] kinds = traffic.Kinds;
            meshes = new Mesh[kinds.Length];
            for (int k = 0; k < kinds.Length; k++)
            {
                CarModels.Built built = CarModels.Build(kinds[k].Model, "#ffffff", true, true, kinds[k].Taxi);
                meshes[k] = TownFrame.ToMesh(built.Body, "Traffic " + kinds[k].Model + (kinds[k].Taxi ? " taxi" : ""));
            }
        }

        // How many cars there are, and how many are on the road now, for the tests.
        public int Count { get { return traffic.Cars.Count; } }

        // The traffic itself, for the joyride's game (TownGame knocks the cars it bumps loose, and resets the traffic round the car).
        public Traffic Traffic { get { return traffic; } }

        public int OnRoad
        {
            get
            {
                int n = 0;
                foreach (TrafficCar c in traffic.Cars)
                {
                    if (c.State != "off") n++;
                }
                return n;
            }
        }

        // Adds the cars that are knocked loose to the list: the ones that can bonk a townsperson (main.js's dangers).
        public void AddLooseCars(List<IDanger> into)
        {
            foreach (TrafficCar c in traffic.Cars)
            {
                if (c.State == "loose") into.Add(c);
            }
        }

        // The same cars, for the ones that knock street furniture over (main.js collide).
        public void AddLooseCars(List<TrafficCar> into)
        {
            foreach (TrafficCar c in traffic.Cars)
            {
                if (c.State == "loose") into.Add(c);
            }
        }

        // Moves the traffic on by dt seconds (main.js caps the step at 0.1 s), then draws it for the camera. The spawns keep out of
        // view and away from the focus, as traffic.js does. dyn: the cars the traffic stops for (the player's car and the cops, in the
        // joyride; see TownGame.StopFor). Without them, the traffic stops for nothing.
        public void Frame(float dt, Camera camera, Vector3 focus, List<Body> dyn = null)
        {
            double px = focus.x, pz = -focus.z; // the game's frame has z minus Unity's
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
            traffic.InView = (x, y, z) => Inside(planes, new Vector3((float)x, (float)y, (float)-z));
            if (!started)
            {
                started = true;
                traffic.Reset(px, pz);
            }
            double step = Math.Min(dt, 0.1);
            if(!traffic.PassClosed) clock=(clock+step)%(2*TownLayout.HalfCycle);
            Shader.SetGlobalVector("_TownSignal",new Vector4((float)clock,(float)TownLayout.GreenEnd,
                (float)TownLayout.AmberEnd,(float)TownLayout.HalfCycle));
            if(step>0) traffic.Update(step, clock, px, pz, true, dyn ?? stopFor);
            // a splash is the river's spray, which the town draws (main.js: F.splash); the honks and the thuds are for the sound
            foreach (TrafficEvent e in traffic.Events)
            {
                if (e.T == "splash" && Splashed != null) Splashed(e.X, e.Z);
                else if (e.T == "honk" && Honked != null) Honked(e.X, e.Z, e.Kind);
                else if (e.T == "thud" && Thudded != null) Thudded(e.X, e.Z, e.S);
            }
            traffic.Events.Clear();
            Draw(camera.transform.position);
        }

        // The splashes of the river, at the game's (x, z) for each car that went in. The town sets this to draw them.
        public Action<double, double> Splashed;

        // A car in a jam honks, at the game's (x, z), with its car kind (main.js: S.honk), and a car that hits something hard thuds, with its
        // size (main.js: S.thump). The town sets these to play them.
        public Action<double, double, int> Honked;
        public Action<double, double, double> Thudded;

        // Each kind's cars that are on the road and within DrawRange of the camera, drawn a batch at a time.
        void Draw(Vector3 camera)
        {
            double cx = camera.x, cz = -camera.z;
            for (int k = 0; k < meshes.Length; k++)
            {
                int n = 0;
                foreach (TrafficCar c in traffic.Cars)
                {
                    if (c.Kind != k || c.State == "off") continue;
                    double dx = c.Pos.X - cx, dz = c.Pos.Z - cz;
                    if (dx * dx + dz * dz > DrawRange * DrawRange) continue;
                    matrices[n] = TownFrame.ToMatrix(PlushMath.TRS(c.Pos.X, c.Pos.Y, c.Pos.Z, c.Heading, c.Pitch, c.Roll));
                    colours[n] = ColourOf(c.Colour);
                    n++;
                    if (n == Batch)
                    {
                        Flush(meshes[k], n);
                        n = 0;
                    }
                }
                if (n > 0) Flush(meshes[k], n);
            }
        }

        void Flush(Mesh mesh, int count)
        {
            if (mesh == null || mesh.vertexCount == 0) return;
            block.SetVectorArray(ColourName, colours);
            Graphics.DrawMeshInstanced(mesh, 0, material, matrices, count, block, ShadowCastingMode.On, true, 0);
        }

        // A hex colour in linear RGB, as the instance colour (traffic.js's THREE.Color.set).
        Vector4 ColourOf(string hex)
        {
            Vector4 v;
            if (!colourCache.TryGetValue(hex, out v))
            {
                double[] c = PlushMath.LinearFromHex(hex);
                v = new Vector4((float)c[0], (float)c[1], (float)c[2], 1f);
                colourCache[hex] = v;
            }
            return v;
        }

        // Whether a point is on the inside of every plane of the camera's frustum.
        static bool Inside(Plane[] planes, Vector3 p)
        {
            foreach (Plane plane in planes)
            {
                if (plane.GetDistanceToPoint(p) < 0) return false;
            }
            return true;
        }

        // Releases the car models. Like TownView's, it destroys at once outside play mode (the editor tests) and later in play mode.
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
