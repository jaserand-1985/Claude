using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Driving;
using WackyTown.Plush;
using WackyTown.Town;

namespace WackyTown.Game
{
    // The town of Wacky Town Rampage, drawn in Unity. It builds the town as town.js does (TownBuilder, with the town's layout
    // and seed 7), then draws it every frame: each chunk at its level of detail, the chunks' contact shadows, the instanced trees,
    // lamps and traffic lights at full detail, the countryside, the ferris wheels with their gondolas, and the cars of traffic
    // (TrafficView). The town is in the
    // game's frame, so it is mirrored into Unity's as the stunt track is (see TownFrame).
    //
    // The chunks, the countryside and the wheels use the fabric material. The pieces and the gondolas use a second copy of it,
    // with instancing and the PLUSH_TINT keyword, which reads each copy's colour from _PlushInstanceColour.
    public sealed class TownView : MonoBehaviour
    {
        // The camera the level of detail follows (the main camera when this is empty), and the focus that keeps its shadow area
        // near it (the camera when this is empty; for a joyride, the car).
        public Camera viewCamera;
        public Transform focus;

        // The high detail tier of tiers.js: full detail within lod0Radius metres of the camera, and the shadow span. The level of
        // detail uses 1.5 times the span, as main.js does.
        public float lod0Radius = 160f;
        public float shadowSpan = 75f;

        // The town's seed in town.js.
        public const int Seed = 7;

        // Graphics.DrawMeshInstanced takes at most this many copies in one call.
        const int Batch = 1023;

        const string ColourName = "_PlushInstanceColour";

        // One instanced model, with each copy of it that the chunks place.
        sealed class PieceModel
        {
            public Mesh Mesh;
            public readonly List<PieceCopy> Copies = new List<PieceCopy>();
        }

        struct PieceCopy
        {
            public int Chunk;
            public Matrix4x4 Matrix;
            public Vector4 Colour;
        }

        // A ferris wheel's meshes, and the colours of its twelve gondolas.
        sealed class WheelView
        {
            public TownWheel Wheel;
            public Mesh Near, Far, Gondola;
            public readonly Vector4[] Colours = new Vector4[TownAnimated.Gondolas];
        }

        TownChunk[] chunks;
        Mesh[] chunkMeshes;
        bool[] castsShadow;
        double[][] boxes;
        int[] lods;
        TrafficView traffic;
        TownsfolkView people;
        Props props;
        Particles particles;
        PropsView propsView;
        Action<PropInstance, IPropHit, double> smashProp;
        readonly System.Random propRandom = new System.Random();
        readonly List<TrafficCar> looseCars = new List<TrafficCar>();

        readonly List<PieceModel> pieceModels = new List<PieceModel>();
        readonly List<WheelView> wheels = new List<WheelView>();
        Mesh countryside;
        Material plush, tinted;
        Texture2D contactShadows;
        MaterialPropertyBlock block;
        readonly Matrix4x4[] batchMatrices = new Matrix4x4[Batch];
        readonly Vector4[] batchColours = new Vector4[Batch];
        bool built;

        // How much of the town the view holds (the chunks, the instanced models and the ferris wheels), for the tests.
        public int ChunkCount { get { return chunkMeshes == null ? 0 : chunkMeshes.Length; } }
        public int ModelCount { get { return pieceModels.Count; } }
        public int WheelCount { get { return wheels.Count; } }
        public int TrafficCount { get { return traffic == null ? 0 : traffic.Count; } }
        public int PeopleCount { get { return people == null ? 0 : people.Count; } }

        void Start()
        {
            Build();
        }

        // Builds the town: its chunks, pieces, wheels, countryside and contact-shadow map. It runs once.
        public void Build()
        {
            if (built) return;
            built = true;

            plush = PlushCar.CreateMaterial();
            tinted = PlushCar.CreateMaterial();
            if (plush == null || tinted == null)
            {
                Debug.LogError("TownView: no plush material, so the town is not drawn.");
                return;
            }
            tinted.EnableKeyword("PLUSH_TINT");
            tinted.enableInstancing = true;
            block = new MaterialPropertyBlock();

            var layout = new TownLayout();
            var town = new TownBuilder(layout, Seed);
            town.Build();

            BuildChunks(town);
            BuildPieces(town);
            BuildWheels(town);
            countryside = TownFrame.ToMesh(town.Countryside, "Town countryside");
            BuildContactShadows(town);
            traffic = new TrafficView(layout, town, tinted);
            people = new TownsfolkView(layout, town, tinted);
            props = new Props(layout, town.Props, () => propRandom.NextDouble());
            particles = new Particles(() => propRandom.NextDouble());
            propsView = new PropsView(props, particles, tinted);
            smashProp = (p, car, sp) => Props.Smash(particles, p, sp);
        }

        // Each chunk's mesh, its bounds for the level of detail, and whether its far-detail solids cast shadows.
        void BuildChunks(TownBuilder town)
        {
            IReadOnlyList<TownChunk> all = town.Chunks.All;
            chunks = new TownChunk[all.Count];
            chunkMeshes = new Mesh[all.Count];
            castsShadow = new bool[all.Count];
            boxes = new double[all.Count][];
            lods = new int[all.Count];
            for (int i = 0; i < all.Count; i++)
            {
                chunks[i] = all[i];
                TownSewn sewn = all[i].Sew();
                chunkMeshes[i] = TownChunkMesh.Build(sewn, "Town chunk " + all[i].Key);
                castsShadow[i] = chunkMeshes[i] != null && sewn.CastsShadow;
                boxes[i] = all[i].Bounds();
            }
        }

        // The instanced models, and every copy that a chunk places, with its matrix and colour in Unity's frame.
        void BuildPieces(TownBuilder town)
        {
            var byName = new Dictionary<string, PieceModel>();
            foreach (TownModel model in TownModels.Build())
            {
                var pieceModel = new PieceModel { Mesh = TownFrame.ToMesh(model.Geometry, "Town " + model.Name) };
                byName[model.Name] = pieceModel;
                pieceModels.Add(pieceModel);
            }
            for (int i = 0; i < chunks.Length; i++)
            {
                foreach (TownPiece piece in chunks[i].Pieces)
                {
                    PieceModel pieceModel;
                    if (!byName.TryGetValue(piece.Model, out pieceModel))
                    {
                        Debug.LogWarning("TownView: no instanced model called " + piece.Model);
                        continue;
                    }
                    pieceModel.Copies.Add(new PieceCopy
                    {
                        Chunk = i,
                        Matrix = TownFrame.ToMatrix(piece.M),
                        Colour = Colour(piece.C),
                    });
                }
            }
        }

        // The ferris wheels: their near and far shapes, and the gondolas' model and colours (town.js's six colours, in turn).
        void BuildWheels(TownBuilder town)
        {
            string[] hexes = TownAnimated.GondolaColours();
            foreach (TownWheel wheel in town.Wheels)
            {
                var view = new WheelView
                {
                    Wheel = wheel,
                    Near = TownFrame.ToMesh(wheel.Near, "Town ferris wheel"),
                    Far = TownFrame.ToMesh(wheel.Far, "Town ferris wheel far"),
                    Gondola = TownFrame.ToMesh(wheel.Gondola, "Town gondola"),
                };
                for (int k = 0; k < TownAnimated.Gondolas; k++)
                    view.Colours[k] = Colour(PlushMath.LinearFromHex(hexes[k % hexes.Length]));
                wheels.Add(view);
            }
        }

        // The contact-shadow map (fabric.js's uAOMap), with its origin and scale (uAOXform). The shader reads z as minus Unity's.
        void BuildContactShadows(TownBuilder town)
        {
            int size = TownAoMap.Size;
            contactShadows = new Texture2D(size, size, TextureFormat.R8, false, true)
            {
                name = "Town contact shadows",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            contactShadows.LoadRawTextureData(TownAoMap.Build(town.Ao));
            contactShadows.Apply(false, true);
            Shader.SetGlobalTexture("_TownAoMap", contactShadows);
            double off = TownAoMap.Offset;
            Shader.SetGlobalVector("_TownAoXform", new Vector4((float)off, (float)off, (float)(1.0 / TownAoMap.Span), 0f));
        }

        void Update()
        {
            if (chunkMeshes == null || plush == null) return;
            UpdateLevelOfDetail();
            DrawChunks();
            DrawPieces();
            DrawWheels();
            if (countryside != null && countryside.vertexCount > 0)
                Graphics.DrawMesh(countryside, Matrix4x4.identity, plush, 0, null, 0, null, ShadowCastingMode.Off, false);
            UpdateTraffic();
        }

        // The traffic moves on and is drawn for the camera, with its spawns kept away from the focus. The cars that have been knocked
        // loose knock props over before it moves on. Then the townsfolk walk on, the cars that have been knocked loose can bonk them,
        // and the props and their particles move on and are drawn, as main.js's update does.
        void UpdateTraffic()
        {
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            if (traffic == null || cam == null) return;
            Vector3 f = focus != null ? focus.position : cam.transform.position;
            CollideProps(Time.deltaTime);
            traffic.Frame(Time.deltaTime, cam, f);
            if (people != null) people.Frame(Time.deltaTime, cam, f, traffic);
            if (propsView != null) propsView.Frame(Time.deltaTime, cam);
        }

        // main.js update(): the physics runs in up to eight steps of at most 1/120 s, and each step collides the cars with the props
        // (collide). Only the cars that have been knocked loose knock props over. The player's car is not in the town yet.
        void CollideProps(float dt)
        {
            if (props == null) return;
            double step = Math.Min(dt, 0.1);
            int steps = (int)Math.Max(1, Math.Min(8, Math.Ceiling(step * 120 - 0.01)));
            looseCars.Clear();
            traffic.AddLooseCars(looseCars);
            for (int s = 0; s < steps; s++)
            {
                foreach (TrafficCar car in looseCars) props.Collide(car, smashProp);
            }
        }

        // updateLOD: which chunks show their full detail, and which wheels show their near shape, from the camera and the focus.
        // The game's frame has z minus Unity's, so the camera and focus z are negated.
        void UpdateLevelOfDetail()
        {
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam == null) return;
            Vector3 c = cam.transform.position;
            Vector3 f = focus != null ? focus.position : c;
            TownLod.UpdateChunks(boxes, lods, c.x, -c.z, f.x, -f.z, lod0Radius, shadowSpan * 1.5);
            foreach (WheelView view in wheels) TownLod.UpdateWheel(view.Wheel, c.x, -c.z, lod0Radius);
        }

        // A chunk draws its full-detail run or its far-detail run. Its far-detail solids cast shadows at either level, as the
        // shadow pass of town.js draws them.
        void DrawChunks()
        {
            for (int i = 0; i < chunkMeshes.Length; i++)
            {
                Mesh mesh = chunkMeshes[i];
                if (mesh == null) continue;
                int run = lods[i] == 0 ? TownChunkMesh.Lod0 : TownChunkMesh.Lod1;
                Graphics.DrawMesh(mesh, Matrix4x4.identity, plush, 0, null, run, null, ShadowCastingMode.Off, true);
                if (castsShadow[i])
                    Graphics.DrawMesh(mesh, Matrix4x4.identity, plush, 0, null, TownChunkMesh.Shadow, null, ShadowCastingMode.ShadowsOnly, false);
            }
        }

        // The copies in chunks at full detail, drawn by instancing a batch at a time.
        void DrawPieces()
        {
            foreach (PieceModel model in pieceModels)
            {
                int n = 0;
                foreach (PieceCopy copy in model.Copies)
                {
                    if (lods[copy.Chunk] != 0) continue;
                    batchMatrices[n] = copy.Matrix;
                    batchColours[n] = copy.Colour;
                    n++;
                    if (n == Batch)
                    {
                        DrawBatch(model.Mesh, n, ShadowCastingMode.On, true);
                        n = 0;
                    }
                }
                if (n > 0) DrawBatch(model.Mesh, n, ShadowCastingMode.On, true);
            }
        }

        // Each wheel shows its near or far shape, turned by the clock (town.js's update), and its twelve gondolas, which always show.
        void DrawWheels()
        {
            double clock = Time.time;
            foreach (WheelView view in wheels)
            {
                TownWheel wheel = view.Wheel;
                Matrix4x4 at = TownFrame.ToMatrix(WheelMatrix(wheel, TownAnimated.WheelTurn(clock)));
                if (wheel.NearShown) Graphics.DrawMesh(view.Near, at, plush, 0, null, 0, null, ShadowCastingMode.On, false);
                if (wheel.FarShown) Graphics.DrawMesh(view.Far, at, plush, 0, null, 0, null, ShadowCastingMode.On, false);
                for (int k = 0; k < TownAnimated.Gondolas; k++)
                {
                    batchMatrices[k] = TownFrame.ToMatrix(TownAnimated.GondolaMatrix(wheel, k, clock));
                    batchColours[k] = view.Colours[k];
                }
                DrawBatch(view.Gondola, TownAnimated.Gondolas, ShadowCastingMode.On, false);
            }
        }

        // One instanced draw of the first count copies in the batch arrays.
        void DrawBatch(Mesh mesh, int count, ShadowCastingMode shadows, bool receive)
        {
            block.SetVectorArray(ColourName, batchColours);
            Graphics.DrawMeshInstanced(mesh, 0, tinted, batchMatrices, count, block, shadows, receive, 0);
        }

        // A wheel's game matrix: turned about z by the angle, then moved to its hub (sixteen elements, column by column).
        static double[] WheelMatrix(TownWheel wheel, double turn)
        {
            double c = Math.Cos(turn), s = Math.Sin(turn);
            return new double[] { c, s, 0, 0, -s, c, 0, 0, 0, 0, 1, 0, wheel.X, wheel.Y, wheel.Z, 1 };
        }

        // An instance colour in linear RGB, or white where a copy has none (plushchunks.js sets every piece's colour).
        static Vector4 Colour(double[] c)
        {
            return c == null ? Vector4.one : new Vector4((float)c[0], (float)c[1], (float)c[2], 1f);
        }

        // Releases the meshes and materials, and clears the contact shadows so the other plush shows none.
        void OnDestroy()
        {
            Shader.SetGlobalVector("_TownAoXform", Vector4.zero);
            Discard(contactShadows);
            Discard(plush);
            Discard(tinted);
            Discard(countryside);
            if (traffic != null) traffic.Release();
            if (people != null) people.Release();
            if (propsView != null) propsView.Release();
            if (chunkMeshes != null)
                foreach (Mesh mesh in chunkMeshes) Discard(mesh);
            foreach (PieceModel model in pieceModels) Discard(model.Mesh);
            foreach (WheelView view in wheels)
            {
                Discard(view.Near);
                Discard(view.Far);
                Discard(view.Gondola);
            }
        }

        // Destroys an asset: at once when play mode is not running (the editor tests build the view that way), and later in play
        // mode. A missing asset is skipped.
        static void Discard(UnityEngine.Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(asset);
            else UnityEngine.Object.DestroyImmediate(asset);
        }
    }
}
