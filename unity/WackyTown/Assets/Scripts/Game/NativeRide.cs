using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WackyTown.Driving;
using WackyTown.Plush;
using WackyTown.Town;
using WackyTown.Tracks;
using static WackyTown.Game.RideSurface;

namespace WackyTown.Game
{
    // Private PhysX world. The host advances only its own game clock, including pausing and countdowns.
    public sealed class NativeRide : IDisposable
    {
        internal const int DeckLayer = 8;
        const float Droop = .16f, RayHeight = .82f;
        readonly Scene scene;
        readonly PhysicsScene physics;
        readonly Transform root;
        readonly PhysicsMaterial fabric;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Dictionary<Car, Chassis> bodies = new Dictionary<Car, Chassis>();
        readonly List<Car> remove = new List<Car>();
        readonly List<(Car a, Car b, float impulse, Vector3 point)> impacts =
            new List<(Car, Car, float, Vector3)>();
        readonly Action<Car, Car, double> crash;
        readonly Dictionary<string, Vector2> axles = new Dictionary<string, Vector2>();
        int nextOrder;
        bool disposed;

        sealed class Chassis
        {
            public Rigidbody Rb;
            public Vector2 Axles;
            public int Placement;
            public bool Active, Ground;
            public float RecoverTime, Release, Spray, Slide, RailCooldown, Landing;
            public int RailSide;
            public double Yaw;
            public Vector3 Position, Velocity;
            public readonly Vector3[] Points = new Vector3[4], Normals = new Vector3[4];
            public readonly float[] Loads = new float[4];
        }

        NativeRide(Action<Car, Car, double> onCrash)
        {
            crash = onCrash;
            scene = SceneManager.CreateScene("Ride " + Guid.NewGuid().ToString("N"),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            physics = scene.GetPhysicsScene();
            root = new GameObject("Racing physics").transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            fabric = new PhysicsMaterial("Plush bumpers")
            {
                dynamicFriction = .13f, staticFriction = .18f, bounciness = .16f,
                frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Maximum
            };
        }

        public NativeRide(TownLayout layout, TownBuilder builder, Action<Car, Car, double> onCrash) : this(onCrash)
        {
            var deck = new RideSurface();
            deck.Town(layout);
            AddMesh(deck, "Streets", DeckLayer);
            if (builder != null)
            {
                var walls = new RideSurface();
                walls.Buildings(builder);
                AddMesh(walls, "Buildings", 0);
            }
        }

        public NativeRide(TrackPath path, Action<Car, Car, double> onCrash) : this(onCrash)
        {
            var deck = new RideSurface();
            deck.Course(path);
            AddMesh(deck, "Course", DeckLayer);
        }

        // Terrain colliders in the main scene are invisible to these suspension rays.
        public void AddLandscape(TerrainData terrain)
        {
            var land = Child("East Valley ground");
            land.layer = DeckLayer;
            land.transform.position = EastValley.Origin;
            land.AddComponent<TerrainCollider>().terrainData = terrain;
        }

        public void AddCoast(TerrainData data)
        {
            var land=Child("Sunset Cove terrain");
            land.layer=DeckLayer;
            land.transform.position=EastValley.CoastOrigin;
            land.AddComponent<TerrainCollider>().terrainData=data;
            var spans=new RideSurface();
            var rails=new RideSurface();
            spans.CanyonCrossings(rails);
            AddMesh(spans,"Canyon span decks",DeckLayer);
            AddMesh(rails,"Canyon rails and tunnels",0);
        }

        public void AddHighPass(TerrainData[] tiles)
        {
            for(int i=0;i<tiles.Length;i++)
            {
                var land=Child("Skyline Pass "+i);
                land.layer=DeckLayer;
                land.transform.position=HighPass.Origin(i);
                land.AddComponent<TerrainCollider>().terrainData=tiles[i];
            }
            var decks=new RideSurface();
            var walls=new RideSurface();
            decks.Highland(walls);
            AddMesh(decks,"Skyline viaducts",DeckLayer);
            AddMesh(walls,"Skyline barriers",0);
        }

        public void AddWestPass(TerrainData data)
        {
            var land=Child("West Pass terrain");
            land.layer=DeckLayer;
            land.transform.position=WestPass.Origin;
            land.AddComponent<TerrainCollider>().terrainData=data;
            var spans=new RideSurface();
            var rails=new RideSurface();
            spans.WestCrossings(rails);
            AddMesh(spans,"Trestle bridge decks",DeckLayer);
            AddMesh(rails,"Mountain guardrails and tunnel liners",0);
        }

        GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root, false);
            return child;
        }

        void AddMesh(RideSurface surface, string name, int layer)
        {
            var mesh = surface.Bake(name);
            if (mesh == null) return;
            meshes.Add(mesh);
            var go = Child(name);
            go.layer = layer;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        static void Release(UnityEngine.Object obj)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (Application.isPlaying && scene.IsValid() && scene.isLoaded)
                SceneManager.UnloadSceneAsync(scene);
            foreach (var m in meshes) Release(m);
            Release(fabric);
        }

        static Quaternion Yaw(Car c) => Quaternion.Euler(0, 180 - (float)c.Heading * Mathf.Rad2Deg, 0);

        public Matrix4x4 Tilt(Car c)
        {
            if (!bodies.TryGetValue(c, out var b)) return Matrix4x4.identity;
            Vector3 p = World(c.Pos.X, c.Pos.Y, c.Pos.Z);
            return Matrix4x4.TRS(p, b.Rb.rotation * Quaternion.Inverse(Yaw(c)), Vector3.one)
                * Matrix4x4.Translate(-p);
        }

        Chassis Create(Car c)
        {
            if (!axles.TryGetValue(c.Type, out var span))
            {
                var model = CarModels.Build(c.Type, CarModels.DefaultColour(c.Type), true, false);
                span = new Vector2((float)model.WheelX, (float)model.WheelZ);
                axles.Add(c.Type, span);
            }
            GameObject go = Child(c.Type);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3((float)c.W * .95f, 1.04f, (float)c.L * .88f);
            box.center = Vector3.up * 1.04f;
            box.sharedMaterial = fabric;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = (float)c.Mass * 1000;
            rb.centerOfMass = Vector3.up * .43f;
            rb.inertiaTensorRotation = Quaternion.identity;
            rb.inertiaTensor = rb.mass * new Vector3(1.55f, 1.85f, .88f);
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.useGravity = true;
            rb.sleepThreshold = 0;
            var listener = go.AddComponent<RideContact>();
            listener.Order = nextOrder++;
            listener.Ride = this;
            listener.Car = c;
            var b = new Chassis { Rb = rb, Axles = span, Placement = -1 };
            bodies.Add(c, b);
            c.WheelTravel = new float[4];
            return b;
        }

        internal void Queue(Car a, Car b, float impulse, Vector3 point) => impacts.Add((a, b, impulse, point));

        void ResolveImpacts()
        {
            foreach (var hit in impacts)
            {
                Car c = hit.a;
                double strength = hit.impulse / c.Mass;
                c.SquashV -= Math.Min(7, strength * .22);
                if (hit.b != null)
                {
                    hit.b.SquashV -= Math.Min(7, hit.impulse / hit.b.Mass * .22);
                    if (hit.impulse > 2.5) crash?.Invoke(c, hit.b, hit.impulse);
                }
                else if (strength > 2)
                    c.Events.Add(new CarEvent { T = "hit", Kind = c.Trk == null ? "wall" : "rail",
                        S = strength, X = hit.point.x, Y = hit.point.y, Z = -hit.point.z });
            }
            impacts.Clear();
        }

        public void Step(IReadOnlyList<Car> cars, double dt)
        {
            if (disposed || dt <= 0) return;
            int n = Math.Max(1, (int)Math.Ceiling(dt * 120 - .00001));
            for (int i = 0; i < n; ++i) Simulate(cars, (float)(dt / n));
        }

        void Simulate(IReadOnlyList<Car> cars, float h)
        {
            foreach (var b in bodies.Values) b.Active = false;
            for (int i = 0; i < cars.Count; ++i)
            {
                Car c = cars[i];
                if (c.SinkT > 0 || c.WreckT > 0 || c.Sunk) continue;
                if (!c.Finite()) c.Recover();
                if (!bodies.TryGetValue(c, out var b)) b = Create(c);
                b.Active = true;
                Prepare(c, b, h);
            }
            foreach (var pair in bodies)
                if (!pair.Value.Active) remove.Add(pair.Key);
            foreach (Car c in remove)
            {
                GameObject go = bodies[c].Rb.gameObject;
                go.SetActive(false);
                Release(go);
                bodies.Remove(c);
            }
            remove.Clear();
            physics.Simulate(h);
            foreach (var pair in bodies) Read(pair.Key, pair.Value, h);
            ResolveImpacts();
        }

        // Reconcile scripted spawns, traffic impacts and abilities. In between, PhysX owns the pose.
        static void Sync(Car c, Chassis b)
        {
            var rb = b.Rb;
            Vector3 position = World(c.Pos.X, c.Pos.Y, c.Pos.Z);
            Vector3 velocity = World(c.Vel.X, c.Trk == null ? c.Vy : c.Vel.Y, c.Vel.Z);
            if (b.Placement != c.Placement)
            {
                b.Placement = c.Placement;
                b.Release = b.RecoverTime = b.Slide = b.RailCooldown = b.Landing = 0;
                b.RailSide = 0;
                b.Ground = true;
                rb.position = position;
                var f = c.Trk?.Fr;
                rb.rotation = f.HasValue ? Quaternion.LookRotation(World(f.Value.Tx, f.Value.Ty, f.Value.Tz),
                    World(f.Value.Nx, f.Value.Ny, f.Value.Nz)) : Yaw(c);
                if (!c.OnGround && c.Trk == null) velocity.y = 0;
                rb.linearVelocity = velocity;
                rb.angularVelocity = Vector3.zero;
            }
            else
            {
                if (position != b.Position) rb.position += position - b.Position;
                if (velocity != b.Velocity)
                {
                    Vector3 change = velocity - b.Velocity;
                    if (b.Ground && !c.OnGround) change.y = 0;
                    rb.linearVelocity += change;
                }
                if (c.YawRate != b.Yaw)
                    rb.angularVelocity -= rb.rotation * Vector3.up * (float)(c.YawRate - b.Yaw);
            }
            if (b.Ground && !c.OnGround && c.Vy > 0)
            {
                Vector3 jumpAxis = c.Trk == null ? Vector3.up : rb.rotation * Vector3.up;
                rb.AddForce(jumpAxis * (float)c.Vy * .84f, ForceMode.VelocityChange);
                b.Release = .08f;
            }
        }

        void Prepare(Car c, Chassis b, float h)
        {
            Sync(c, b);
            var rb = b.Rb;
            var r = c.Trk;
            Vector3 up = rb.rotation * Vector3.up, nose = rb.rotation * Vector3.forward;
            Vector3 right = rb.rotation * Vector3.right;
            // Keep the project's gravity active. Add world-down arcade weight, never track-normal downforce.
            float gravity = r == null ? 20 : (float)r.G;
            rb.AddForce(Vector3.down * (gravity - 9.81f), ForceMode.Acceleration);
            c.Wear(h);
            c.AbilityTick(h);
            if (r != null && r.PadT > 0)
            {
                r.PadT = Math.Max(0, r.PadT - h);
                c.Boost = Math.Max(c.Boost, 1.12);
                c.BoostAcc = Math.Max(c.BoostAcc, 2.4);
            }
            if (r == null) c.Surface = c.Town.GroundAt(c.Pos.X, c.Pos.Z).Type;
            float load = 0, impact = 0;
            // Short ripples should move the wheels before they throw the whole body.
            // Keep the deep bump stop on tight loops and hard landings.
            bool loop = r != null && (r.Fr.Fl & TrackFlags.Loop) != 0;
            b.Landing = c.Air > .075 ? .34f : Mathf.Max(0, b.Landing - h);
            bool absorb = !loop && b.Landing <= 0 && Vector3.Dot(rb.linearVelocity, up) > -5;
            c.WheelContacts = 0;
            b.Release -= h;
            b.Spray -= h;
            b.RailCooldown -= h;
            for (int i = 0; i < 4; ++i)
            {
                Vector3 hub = rb.position + right * (i < 2 ? -b.Axles.x : b.Axles.x)
                    + nose * ((i & 1) == 0 ? b.Axles.y : -b.Axles.y);
                b.Loads[i] = 0;
                c.WheelTravel[i] = -Droop;
                if (b.Release > 0 || !physics.Raycast(hub + up * RayHeight, -up, out var hit,
                    RayHeight + Droop, 1 << DeckLayer, QueryTriggerInteraction.Ignore)
                    || Vector3.Dot(hit.normal, up) < .42f) continue;

                float travel = RayHeight - hit.distance;
                float closing = -Vector3.Dot(rb.GetPointVelocity(hit.point), hit.normal);
                float bump = Mathf.Max(0, travel - .065f);
                // Preloaded spring and progressive bump stop. A wheel can push, never pull.
                float spring = gravity + travel * 170 + bump * bump * 7100;
                float force = Mathf.Clamp(spring + closing * (closing > 0 ? 15 + 75*bump : 19 + 120*bump), 0, 650);
                c.WheelTravel[i] = Mathf.Min(.32f, travel);
                if (force <= 0) continue;
                ++c.WheelContacts;
                impact = Mathf.Max(impact, closing);
                load += force;
                b.Points[i] = hit.point;
                b.Normals[i] = hit.normal;
                b.Loads[i] = force;
            }
            bool grounded = c.WheelContacts != 0;
            float vf = Vector3.Dot(rb.linearVelocity, nose);
            if (grounded)
            {
                // Limit the impulse from one raised edge without changing how the load is shared.
                // The road's normal can only push. Once airborne the trajectory is ballistic.
                float forceLimit = r == null ? 2.4f : 2.7f;
                if (absorb && load > 4 * gravity * forceLimit)
                {
                    float scale = 4 * gravity * forceLimit / load;
                    for (int i = 0; i < 4; i++) b.Loads[i] *= scale;
                    load *= scale;
                }
                for (int i = 0; i < 4; i++)
                    if (b.Loads[i] > 0)
                        rb.AddForceAtPosition(b.Normals[i] * (b.Loads[i] * rb.mass * .25f), b.Points[i]);
                if (!loop)
                {
                    float roll = Vector3.Dot(rb.angularVelocity, nose);
                    rb.AddTorque(-nose * (roll * 5.5f), ForceMode.Acceleration);
                }
                if (c.Air > .055)
                {
                    c.SquashV -= Mathf.Min(7, impact * .55f);
                    c.Events.Add(new CarEvent { T = "land", Air = c.Air, S = impact });
                }
                c.Air = 0;
                if (r != null && (r.Fr.Fl & TrackFlags.Pad) != 0 && r.PadT <= 0)
                {
                    r.PadT = 1.3;
                    c.Events.Add(new CarEvent { T = "pad" });
                }
                if (c.Surface == "pond" && Mathf.Abs(vf) > 4 && b.Spray <= 0)
                {
                    b.Spray = .1f;
                    c.Events.Add(new CarEvent { T = "splash", S = Mathf.Abs(vf), Small = true });
                }
                Tyres(c, b, h, nose, right, up, vf, load, gravity);
            }
            else { c.Slip = 0; c.Air += h; }
            rb.angularDamping = grounded ? .65f : 2.85f;
            b.Ground = c.OnGround = grounded;
        }

        public float Wetness { get; set; }

        void Tyres(Car c, Chassis b, float h, Vector3 nose, Vector3 right, Vector3 up,
            float vf, float load, float gravity)
        {
            Rigidbody rb = b.Rb;
            float side = Vector3.Dot(rb.linearVelocity, right);
            float grip = c.Surface == "pond" ? .6f : c.Surface == "grass" ? .85f : 1;
            double drag = c.Surface == "pond" ? 1.6 : c.Surface == "grass" ? .35 : 0;
            bool track = c.Trk != null;
            float surface=track || Wetness<=0 || DriveWeather.InTunnel(rb.position.x,rb.position.z)
                ? 1 : DriveWeather.Grip(Wetness,rb.position.y);
            grip*=surface;
            float speed = Mathf.Abs(vf);
            bool brakeTurn = c.Brake > .12 && c.Throttle > .15 && Mathf.Abs((float)c.Steer) > .2f;
            float request = c.Handbrake ? 1 : brakeTurn ? (track ? .86f : .72f) : 0;
            request *= Mathf.InverseLerp(4, 13, speed);
            float release = track ? 2.9f : 2.2f;
            b.Slide = Mathf.MoveTowards(b.Slide, request, h * (request > b.Slide ? 10 : release));
            float yaw = Vector3.Dot(rb.angularVelocity, up);
            c.YawRate = -yaw;
            // Use stock engines, steering curves, upgrades, damage and handbrake as input requests.
            c.Drive(h, vf, side, grip, drag);
            float traction = Mathf.Min(1, load / (4 * gravity));
            float drive = ((float)c.Vf - vf) / h * traction;
            // A brief handbrake tap breaks the rear loose without immediately killing speed.
            if (c.Handbrake) drive += vf * traction * (track ? .68f : .60f);
            else if (brakeTurn && vf > 0) drive += (float)(c.Spec.Brake * c.Brake) * traction * .55f;
            // Braking and cornering share less available traction on a wet or snowy road.
            if(drive*vf<0 && (c.Brake>.01 || c.Handbrake)) drive*=surface;
            float turn = (-(float)c.YawRate - yaw) / h * traction;
            float gripLimit = (float)(c.Spec.Grip * CarConstants.Tyre * c.GripBoost) * grip * Mathf.Lerp(1, track ? .55f : .43f, b.Slide);
            // Reduce both lateral damping and steering assistance during a slide. Ramp them
            // back in on release, allowing countersteer to catch the slide.
            float response = Mathf.Lerp(track ? 12 : 7, track ? 2.4f : 1.75f, b.Slide);
            float follow = Mathf.Lerp(track ? 1 : .83f, track ? .28f : .18f, b.Slide);
            response*=surface;
            float lateral = -side * response + yaw * vf * follow;
            c.Slip = Mathf.Abs(side);
            float limit = gripLimit * Mathf.Min(load * .25f, 24);
            lateral = Mathf.Clamp(lateral, -limit, limit);
            for (int i = 0; i < 4; ++i)
            {
                if (b.Loads[i] <= 0) continue;
                Vector3 longitudinal = Vector3.ProjectOnPlane(nose, b.Normals[i]).normalized;
                Vector3 across = Vector3.Cross(b.Normals[i], longitudinal);
                Vector3 force = (longitudinal * drive + across * lateral) * (rb.mass * b.Loads[i] / load);
                rb.AddForceAtPosition(force, b.Points[i]);
            }
            rb.AddTorque(up * turn, ForceMode.Acceleration);
        }

        static void Read(Car c, Chassis b, float h)
        {
            var rb = b.Rb;
            LocateInfo location = default;
            if (c.Trk != null)
            {
                Vector3 current = rb.position;
                location = TrackBuilder.Locate(c.Trk.Tr, current.x, current.y, -current.z, c.Trk.Hint, 40, 90);
                Rail(c, b, ref location);
            }
            Vector3 p = rb.position, v = rb.linearVelocity;
            Vector3 forward = rb.rotation * Vector3.forward, up = rb.rotation * Vector3.up;
            c.Pos.Set(p.x, p.y, -p.z);
            c.Vel.Set(v.x, c.Trk == null ? 0 : v.y, -v.z);
            c.Vy = v.y;
            if (forward.x * forward.x + forward.z * forward.z > .0001f)
                c.Heading = Math.Atan2(forward.x, -forward.z);
            c.YawRate = -Vector3.Dot(rb.angularVelocity, up);
            c.Speed = Vector3.Dot(v, forward);
            c.Springs(h, c.Speed);
            b.Position = p; b.Velocity = v; b.Yaw = c.YawRate;
            if (c.Trk != null) Course(c, b, forward, up, h, location);
            else
            {
                if(p.z>HighRoute.End || (p.z>512 && Mathf.Abs(p.x)>344) ||
                   p.x < -1368 || p.x>1880 || p.z < -512 ||
                   (p.x>344 && p.x<856 && Mathf.Abs(p.z)>256))
                {
                    c.Recover();
                    return;
                }
                c.SafeT += h;
                if (c.OnGround && c.Surface == "road" && c.SafeT > 1 && up.y > .85f)
                {
                    c.SafeX = p.x; c.SafeZ = -p.z; c.SafeH = c.Heading; c.SafeT = 0;
                }
                if (p.y < TownLayout.WaterY + .4)
                {
                    c.Sunk = true;
                    c.Events.Add(new CarEvent { T = "splash", S = 10 });
                }
                b.RecoverTime = up.y < .3f ? b.RecoverTime + h : 0;
                if (b.RecoverTime > 1.7f) c.Recover();
            }
            if (!c.Finite()) c.Recover();
        }

        // Resolve against the side of the ribbon rather than the ends of individual mesh
        // triangles. Preserve the along-track and vertical components on a glancing hit.
        static void Rail(Car c, Chassis b, ref LocateInfo loc)
        {
            TrackRider r = c.Trk;
            FrameInfo f = loc.Frame;
            if (r.Off || loc.S < 0 || (f.Fl & TrackFlags.Rail) == 0 ||
                (f.Fl & TrackFlags.Surf) == 0 || loc.H < -1 || loc.Dist > 40)
            {
                b.RailSide = 0;
                return;
            }
            Rigidbody rb = b.Rb;
            int side = loc.D < 0 ? -1 : 1;
            Vector3 outward = World(f.Bx, f.By, f.Bz).normalized * side;
            Vector3 along = World(f.Tx, f.Ty, f.Tz).normalized;
            Vector3 up = World(f.Nx, f.Ny, f.Nz).normalized;
            Vector3 nose = rb.rotation * Vector3.forward;
            // Rounded bumpers prevent the corners hooking a rail when the body is yawed.
            float radius = (float)c.W * .47f + (float)c.Half * Mathf.Abs(Vector3.Dot(nose, outward));
            float depth = (float)(Math.Abs(loc.D) - f.Hw) + radius;
            if (depth <= 0) { b.RailSide = 0; r.Over = false; return; }
            if (!c.OnGround && loc.H > 1.15) r.Over = true;
            if (r.Over && loc.H <= 1.15 && depth < radius) r.Over = false;
            if (r.Over || depth > radius + .15f) return;

            rb.position -= outward * depth;
            loc.D -= depth * side;
            Vector3 velocity = rb.linearVelocity;
            float speedOut = Vector3.Dot(velocity, outward);
            bool entering = b.RailSide != side && b.RailCooldown <= 0;
            b.RailSide = side;
            if (speedOut > 0)
            {
                float bounce = entering ? Mathf.Min(5.5f, speedOut * .35f) : 0;
                rb.linearVelocity = velocity - outward * (speedOut + bounce);
                if (entering && speedOut > 2)
                {
                    b.RailCooldown = .18f;
                    Vector3 point = rb.position + outward * radius;
                    c.Events.Add(new CarEvent { T = "hit", Kind = "rail", S = speedOut,
                        X = point.x, Y = point.y + .6, Z = -point.z });
                    c.SquashV -= Mathf.Min(3, speedOut * .14f);
                }
            }
            if (Vector3.Dot(velocity, along) < 0) along = -along;
            float spin = Vector3.Dot(rb.angularVelocity, up);
            if (Vector3.Dot(Vector3.Cross(up, nose) * spin, outward) > 0)
                rb.angularVelocity -= up * spin;
            if (Vector3.Dot(nose, outward) > 0 && velocity.sqrMagnitude > 4)
            {
                float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(nose, up), along, up);
                rb.rotation = Quaternion.AngleAxis(Mathf.Clamp(angle, -18, 18), up) * rb.rotation;
            }
        }

        static void Course(Car c, Chassis b, Vector3 forward, Vector3 up, float h, LocateInfo loc)
        {
            TrackRider r = c.Trk;
            r.Nose[0] = forward.x; r.Nose[1] = forward.y; r.Nose[2] = -forward.z;
            r.Up[0] = up.x; r.Up[1] = up.y; r.Up[2] = -up.z;
            r.Grounded = c.OnGround;
            var f = loc.Frame;
            // Projection is telemetry for the HUD, AI and gates. It never sets a physical pose.
            if (loc.S >= 0 && loc.Dist < 45 && !r.Off)
            {
                r.Hint = r.S = loc.S;
                r.D = loc.D;
                r.Fr = f;
                r.PrevH = loc.H;
                r.Alpha = Math.Atan2(Vector3.Dot(forward, World(f.Bx, f.By, f.Bz)),
                    Vector3.Dot(forward, World(f.Tx, f.Ty, f.Tz)));
            }
            if (!r.Off && (loc.Dist >= 45 || loc.H < -3 || Math.Abs(loc.D) > f.Hw + 2))
                r.Off = r.WentOff = true;
            bool inverted = Vector3.Dot(up, World(f.Nx, f.Ny, f.Nz)) < .2f;
            bool stranded = !c.OnGround && c.Air > 1 && b.Rb.linearVelocity.sqrMagnitude < 1;
            b.RecoverTime = r.Off || inverted || stranded ? b.RecoverTime + h : 0;
            if (c.Pos.Y < TrackRider.Floor || b.RecoverTime > TrackRider.FallMax)
                r.Respawn();
        }
    }
}
