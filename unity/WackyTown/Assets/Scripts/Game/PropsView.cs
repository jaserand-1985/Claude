using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Plush;
using WackyTown.Town;
using Particle = WackyTown.Town.Particle;

namespace WackyTown.Game
{
    // The breakable props of props.js drawn in Unity: the lamp posts, hydrants, mailboxes, benches and the rest, one model a kind,
    // drawn instanced, and the particles (the stuffing puffs, the felt scraps and the stars). Props and Particles simulate them;
    // this draws them for the camera, in the game's frame mirrored into Unity's (TownFrame).
    public sealed class PropsView
    {
        // tiers.js's high tier draws the props within 160 m of the camera (propR)
        const double DrawRange = 160;

        // props.js: each kind has room for 420 props, and the particles for 320 puffs, 220 scraps and 80 stars (the instance buffers' sizes)
        const int KindCap = 420, PuffCap = 320, ChipCap = 220, StarCap = 80;

        const string ColourName = "_PlushInstanceColour";

        // props.js's kinds, in its order
        readonly string[] kinds = { "lamp", "hydrant", "mailbox", "bin", "news", "bench", "fence", "rail", "planter", "flower", "cone" };

        readonly Props props;
        readonly Particles particles;
        readonly Material material;             // the tinted fabric, with instancing
        readonly Mesh[] meshes;                 // one per kind
        readonly int[] kindOf;                  // each prop's kind, by its index in the list
        readonly int[] counts;                  // how many of each kind are drawn this frame
        readonly Matrix4x4[][] kindMatrices;    // each kind's copies this frame, at most KindCap
        readonly Vector4[] whites = new Vector4[KindCap]; // a prop's instance colour: white, so the fabric shows its own colours
        readonly Mesh puff, chip, star;
        readonly Matrix4x4[] puffMatrices = new Matrix4x4[PuffCap], chipMatrices = new Matrix4x4[ChipCap], starMatrices = new Matrix4x4[StarCap];
        readonly Vector4[] puffColours = new Vector4[PuffCap], chipColours = new Vector4[ChipCap], starColours = new Vector4[StarCap];
        readonly Dictionary<string, Vector4> colourCache = new Dictionary<string, Vector4>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly double[] pose = new double[16]; // one matrix at a time, sixteen elements, column by column (as PlushMath.TRS gives it)

        // main.js's shadows: the lamp posts always cast them, and the other props do where tiers.js's smallPropShadows is on
        public bool SmallShadows = true;

        public PropsView(Props props, Particles particles, Material tinted)
        {
            this.props = props;
            this.particles = particles;
            material = tinted;

            kindOf = new int[props.Items.Count];
            var perKind = new int[kinds.Length];
            for (int i = 0; i < props.Items.Count; i++)
            {
                kindOf[i] = Array.IndexOf(kinds, props.Items[i].Type);
                perKind[kindOf[i]]++;
            }
            meshes = new Mesh[kinds.Length];
            kindMatrices = new Matrix4x4[kinds.Length][];
            counts = new int[kinds.Length];
            for (int k = 0; k < kinds.Length; k++)
            {
                var b = new PlushBuilder();
                PropModels.Build(kinds[k], b);
                meshes[k] = TownFrame.ToMesh(b, "Prop " + kinds[k]);
                kindMatrices[k] = new Matrix4x4[Math.Min(perKind[k], KindCap)];
            }
            for (int k = 0; k < KindCap; k++) whites[k] = new Vector4(1f, 1f, 1f, 1f);

            // FX_MODELS.puff, a ball of fleece, and FX_MODELS.chip, a thin felt box; both take each particle's colour as their instance colour
            var puffBuilder = new PlushBuilder();
            puffBuilder.Sphere(new SphereOpts
            {
                R = 0.5, W = 8, H = 6,
                Style = PlushStyle.Make("#ffffff", FabKind.Fleece, PatKind.None, null, SeamKind.None, 0.4, 1),
            });
            puff = TownFrame.ToMesh(puffBuilder, "Prop stuffing");
            var chipBuilder = new PlushBuilder();
            chipBuilder.Box(new BoxOpts
            {
                W = 0.5, H = 0.12, D = 0.4, R = 0.05, Puff = 0, Seg = 1,
                Style = PlushStyle.Make("#ffffff", FabKind.Felt, PatKind.None, null, SeamKind.StitchOnly, 1, 1),
            });
            chip = TownFrame.ToMesh(chipBuilder, "Prop scrap");
            // FX_MODELS.star, an octahedron of radius 0.5 in vinyl with the lamp pattern
            var starBuilder = new PlushBuilder();
            starBuilder.Geometry(PlushBuilder.Octahedron(0.5), PlushStyle.Make("#ffffff", FabKind.Vinyl, PatKind.Lamp, new[] { 0.8, 0.5, 0, 0 }, SeamKind.None, 1, 1), null);
            star = TownFrame.ToMesh(starBuilder, "Prop sparkle");
        }

        // Keep simulation in Update. Particle drawing waits for the current frame's camera pose.
        int particleFrame=-1;
        internal int Hidden { get; private set; }
        internal int Reduced { get; private set; }
        internal int Submitted { get; private set; }

        public void Frame(float dt, Camera camera)
        {
            double step = Math.Min(dt, 0.1);
            Vector3 eye = camera.transform.position;
            props.Update(step, eye.x, -eye.z); // the game's frame has z minus Unity's
            particles.Update(step);
            Draw(camera);
        }

        // Stunt races share the particle meshes, but never draw the town props.
        public void EffectsOnly(float dt)
        {
            particles.Update(Math.Min(dt, .1));
            particleFrame=Time.frameCount;
        }

        // Draw standing and airborne props immediately, one batch per kind.
        void Draw(Camera camera)
        {
            Vector3 eye = camera.transform.position;
            double cx = eye.x, cz = -eye.z;
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
            Array.Clear(counts, 0, counts.Length);
            foreach (PropInstance p in props.Items)
            {
                if (p.State != 0) continue;
                double dx = p.X - cx, dz = p.Z - cz;
                if (dx * dx + dz * dz > DrawRange * DrawRange) continue;
                AddProp(p, planes);
            }
            foreach (PropInstance p in props.Flying) AddProp(p, planes);
            for (int k = 0; k < kinds.Length; k++)
            {
                bool shadows = SmallShadows || kinds[k] == "lamp";
                Flush(meshes[k], kindMatrices[k], whites, counts[k], shadows, true);
            }
            particleFrame=Time.frameCount;
        }

        // Adds a prop to its kind's batch, if it is in the view and its kind has room (props.js's cap). The shadow box is not checked yet.
        void AddProp(PropInstance p, Plane[] planes)
        {
            int k = kindOf[p.Index];
            if (counts[k] >= kindMatrices[k].Length) return;
            // a sphere around the prop, a little wider than it, must reach into the view
            if (!Reaches(planes, new Vector3((float)p.X, (float)p.Y + 0.5f, (float)-p.Z), 1.5f)) return;
            Compose(pose, p.X, p.Y, p.Z, p.Q.X, p.Q.Y, p.Q.Z, p.Q.W, 1);
            kindMatrices[k][counts[k]] = TownFrame.ToMatrix(pose);
            counts[k]++;
        }

        // The puffs, the scraps and the stars, newest first, as props.js's FX draws them: a full buffer draws no more of its kind.
        internal void DrawParticles(Camera seat)
        {
            Hidden=Reduced=Submitted=0;
            if(particleFrame!=Time.frameCount) return;
            particleFrame=-1;
            var visibility=seat!=null ? new Windshield(seat.transform.worldToLocalMatrix, seat.fieldOfView, seat.aspect)
                                      : default;

            int puffs = 0, chips = 0, stars = 0;
            for (int i = particles.Parts.Count - 1; i >= 0; i--)
            {
                Particle p = particles.Parts[i];
                double scale=p.Scale;
                if(seat!=null)
                {
                    float factor=visibility.Factor(new Vector3((float)p.X,(float)p.Y,-(float)p.Z),(float)scale);
                    if(factor<=0) { Hidden++; continue; }
                    if(factor<1) { Reduced++; scale*=factor; }
                }
                if (p.Kind == "puff" && puffs < PuffCap)
                {
                    ParticlePose(p, pose, scale);
                    puffMatrices[puffs] = TownFrame.ToMatrix(pose);
                    puffColours[puffs] = ColourOf(p.Colour);
                    puffs++;
                }
                else if (p.Kind == "chip" && chips < ChipCap)
                {
                    ParticlePose(p, pose, scale);
                    chipMatrices[chips] = TownFrame.ToMatrix(pose);
                    chipColours[chips] = ColourOf(p.Colour);
                    chips++;
                }
                else if (p.Kind == "star" && stars < StarCap)
                {
                    ParticlePose(p, pose, scale);
                    starMatrices[stars] = TownFrame.ToMatrix(pose);
                    starColours[stars] = ColourOf(p.Colour);
                    stars++;
                }
            }
            Submitted=puffs+chips+stars;
            Flush(puff, puffMatrices, puffColours, puffs, true, false);
            Flush(chip, chipMatrices, chipColours, chips, false, false);
            Flush(star, starMatrices, starColours, stars, false, false);
        }

        // One instanced draw of the first count copies, with their instance colours.
        void Flush(Mesh mesh, Matrix4x4[] matrices, Vector4[] colours, int count, bool castShadows, bool receiveShadows)
        {
            if (mesh == null || count == 0 || mesh.vertexCount == 0) return;
            block.SetVectorArray(ColourName, colours);
            Graphics.DrawMeshInstanced(mesh, 0, material, matrices, count, block,
                castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows, 0);
        }

        // A particle's matrix: where it is, turned by its spin (the Euler angles rx and ry, with no third one, as FX.update sets them),
        // and scaled by its size this frame.
        static void ParticlePose(Particle p, double[] te, double scale)
        {
            double s1 = Math.Sin(p.Rx / 2), c1 = Math.Cos(p.Rx / 2), s2 = Math.Sin(p.Ry / 2), c2 = Math.Cos(p.Ry / 2);
            Compose(te, p.X, p.Y, p.Z, s1 * c2, c1 * s2, s1 * s2, c1 * c2, scale);
        }

        // Matrix4x4.compose(position, quaternion, a uniform scale), from three.js, into sixteen elements, column by column.
        static void Compose(double[] te, double x, double y, double z, double qx, double qy, double qz, double qw, double s)
        {
            double x2 = qx + qx, y2 = qy + qy, z2 = qz + qz;
            double xx = qx * x2, xy = qx * y2, xz = qx * z2;
            double yy = qy * y2, yz = qy * z2, zz = qz * z2;
            double wx = qw * x2, wy = qw * y2, wz = qw * z2;
            te[0] = (1 - (yy + zz)) * s;
            te[1] = (xy + wz) * s;
            te[2] = (xz - wy) * s;
            te[3] = 0;
            te[4] = (xy - wz) * s;
            te[5] = (1 - (xx + zz)) * s;
            te[6] = (yz + wx) * s;
            te[7] = 0;
            te[8] = (xz + wy) * s;
            te[9] = (yz - wx) * s;
            te[10] = (1 - (xx + yy)) * s;
            te[11] = 0;
            te[12] = x;
            te[13] = y;
            te[14] = z;
            te[15] = 1;
        }

        // A hex colour in linear RGB, as the instance colour (THREE.Color's), cached.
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

        // Whether a sphere reaches inside every plane of the camera's frustum.
        static bool Reaches(Plane[] planes, Vector3 centre, float radius)
        {
            foreach (Plane plane in planes)
            {
                if (plane.GetDistanceToPoint(centre) < -radius) return false;
            }
            return true;
        }

        // Releases the models, as the other views do: at once outside play mode (the editor tests), and later in play mode.
        public void Release()
        {
            foreach (Mesh mesh in meshes) Discard(mesh);
            Discard(puff);
            Discard(chip);
            Discard(star);
        }

        static void Discard(Mesh mesh)
        {
            if (mesh == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(mesh);
            else UnityEngine.Object.DestroyImmediate(mesh);
        }
    }
}
