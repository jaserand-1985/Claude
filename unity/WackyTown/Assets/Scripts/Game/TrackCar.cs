using System;
using System.Collections.Generic;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Plush;
using WackyTown.Tracks;

namespace WackyTown.Game
{
    // Drives one car round one stunt track. The physics is the same as the three.js game's (Car.Step with a TrackRider),
    // run at a fixed 1/60 s step, and the car is drawn where the ride has it, with its wheels on the road (Place). The jumper is drawn
    // from the game's plush geometry (CarModels); the other types keep a placeholder box until they are ported.
    // Arrow keys or WASD drive; Space or Shift is the handbrake; Q or N is the car's special.
    public sealed class TrackCar : MonoBehaviour
    {
        public string trackId = "loom";
        public string carType = "jumper";
        public float startMetres = 20f;  // how far along the track the car starts
        public float roofHeight = 2.0f;  // the harnesses use 2 m; the model's own height is not ported yet
        public bool autoDrive;           // true: the rivals' driver (TrackDriver) drives, so no keys are needed
        public bool rival;               // true for an AI rival, which does not shake the view; the player's car does
        public TouchControls touchControls; // the touch controls the player drives with beside the keys (null: none); set before the car starts
        public string bodyColour;        // the body's colour as hex, when the player has chosen one (null or empty: the car's own)

        public const double FixedStep = 1.0 / 60.0; // the step the parity checks use
        public const double HalfBase = 1.42;        // the wheel contacts, the same as PoseCheck

        public Car Vehicle { get; private set; }
        public TrackRider Rider { get; private set; }
        public TrackPath Path { get; private set; }

        TrackDriver driver;
        float wheelRest;
        readonly List<Transform> wheels = new List<Transform>(); // the plush wheels, turned by Place()
        readonly List<bool> wheelFront = new List<bool>();       // true for the front pair, which steer
        double accumulator;
        double steer; // -1 to 1, where +1 is right; smoothed the way input.js smooths it
        double pendingShake; // the knocks and landings the chase camera has yet to take up (see AddShakes)
        Transform bodyPart;                  // the body, posed from the car's springs by PoseBody
        Vector3 bodyRestPosition;            // where the body sits at rest
        Vector3 bodyRestScale = Vector3.one; // and its scale at rest
        bool attached;                       // true when another script steps the car (Attach), and this only draws it

        void Start()
        {
            if (attached) return; // Attach has set the car up already
            TrackFile file = TrackLibrary.LoadTracks();
            TrackData data = Array.Find(file.tracks, t => t.id == trackId);
            if (data == null)
            {
                Debug.LogError("TrackCar: no track called " + trackId);
                enabled = false;
                return;
            }

            Path = TrackBuilder.Build(data, TrackBuilder.DefaultGravity);
            Vehicle = new Car(carType, CarSpec.Stock(carType), roofHeight, () => (double)UnityEngine.Random.value);
            Rider = new TrackRider(Vehicle, Path, TrackBuilder.DefaultGravity);
            Rider.Place(startMetres, 0, 0);
            Rider.SafeS = startMetres;
            driver = new TrackDriver(Vehicle, Rider, 0.95, 0, () => 0.5);
            BuildBody();
            Place();
        }

        void Update()
        {
            if (attached || Vehicle == null) return;
            // The keys are read once a frame, so a press of the special counts even in a frame with no physics step.
            DriveKeys keys = autoDrive ? new DriveKeys() : DriveInput.Read(touchControls);
            // main.js's 'ability' action: the player's special goes off if it can; its event reaches AddShakes with the next step
            if (keys.Ability) Vehicle.UseAbility();
            // a long frame is cut short, so the car never jumps ahead
            accumulator += Math.Min((double)Time.deltaTime, 0.1);
            while (accumulator >= FixedStep)
            {
                if (autoDrive) driver.Update(FixedStep);
                else Controls(keys, FixedStep);
                Vehicle.Step(FixedStep);
                AddShakes();
                Vehicle.Events.Clear();
                accumulator -= FixedStep;
            }
            Place();
        }

        // The knocks, landings and specials of this step, as main.js hands them to the chase camera (camera.js bump). Only
        // the player's car shakes the view, so a rival does not. An Auto Drive test car is not a rival, so it shakes too.
        void AddShakes()
        {
            AddShakes(Vehicle.Events);
        }

        // The same, for events another script has collected (the race's player car, see StuntRaceController).
        public void AddShakes(IReadOnlyList<CarEvent> events)
        {
            if (rival) return;
            foreach (CarEvent e in events)
            {
                switch (e.T)
                {
                    case "hit": pendingShake += Mathx.Clamp(e.S / 35, 0, 0.5); break;
                    case "land": pendingShake += Mathx.Clamp(e.S / 40, 0, 0.4); break;
                    case "wreck": pendingShake += 0.8; break;
                    case "pad": pendingShake += 0.12; break;
                    case "ability":
                        if (e.Kind == "jump") pendingShake += 0.15;
                        else if (e.Kind == "nitro") pendingShake += 0.2;
                        else if (e.Kind == "shock") pendingShake += 0.5;
                        break;
                }
            }
        }

        // The shake the chase camera has yet to take up. Reading it clears it.
        public double TakeShake()
        {
            double shake = pendingShake;
            pendingShake = 0;
            return shake;
        }

        // The keys and the gamepad to the car's controls, smoothed as input.js smooths them. main.js hands the car the opposite of the key's
        // steer (inside the car, +1 is left).
        void Controls(DriveKeys k, double dt)
        {
            steer = SteerSmoothing.FromInput(steer, k.Left, k.Right, k.PadSteer, dt);

            Vehicle.Steer = -steer;
            Vehicle.Throttle = k.GasAmount;
            Vehicle.Brake = k.BrakeAmount;
            Vehicle.Handbrake = k.Handbrake;
        }

        // Shows a car that another script drives: the race (StuntRaceController) steps the car and its rider, and this
        // component only draws them. Update leaves an attached car alone, and the owner calls Refresh after each step.
        public void Attach(TrackPath path, Car vehicle, TrackRider rider, bool isRival)
        {
            Path = path;
            Vehicle = vehicle;
            Rider = rider;
            rival = isRival;
            carType = vehicle.Type;
            attached = true;
            BuildBody();
            Place();
        }

        // Draws an attached car where its rider is now.
        public void Refresh()
        {
            if (Vehicle != null) Place();
        }

        // Draws the car where the ride has it, as vehicles.js sync() does: at the car's position, facing its nose with its up (the
        // rider's Nose and Up). So it moves across the road with the steering, turns with its yaw, flies off a fast crest, and tumbles
        // when it goes over the edge. On the road the body is also moved along its up by as much as the road rises into the wheels on
        // a bend (ChordLift), so the wheels sit on the road. The game's frame is mirrored into Unity's by TrackView.ToUnity.
        void Place()
        {
            Car c = Vehicle;
            double[] f = Rider.Nose, n = Rider.Up;
            double x = c.Pos.X, y = c.Pos.Y, z = c.Pos.Z;
            if (c.WheelTravel == null && Rider.Grounded && !Rider.Off)
            {
                double lift = ChordLift(Rider.S);
                x += n[0] * lift;
                y += n[1] * lift;
                z += n[2] * lift;
            }
            Vector3 origin = TrackView.ToUnity(x, y, z);
            Vector3 forward = TrackView.ToUnity(f[0], f[1], f[2]);
            Vector3 up = TrackView.ToUnity(n[0], n[1], n[2]);
            transform.SetPositionAndRotation(origin, Quaternion.LookRotation(forward, up));
            PoseBody();

            // The wheels roll with the distance covered (Spin) and the front pair turn with the steering (SteerVis), as
            // vehicles.js does: rotation.set(spin, front ? steer : 0, 0, 'YXZ'). The mirror in x keeps a roll's sign and
            // reverses a turn's, so the front pair turns by minus SteerVis here.
            for (int i = 0; i < wheels.Count; i++)
            {
                float roll = (float)(Math.IEEERemainder(Vehicle.Spin, 2 * Math.PI) * Mathf.Rad2Deg);
                float turn = wheelFront[i] ? (float)(-Vehicle.SteerVis * Mathf.Rad2Deg) : 0f;
                if (c.WheelTravel != null)
                {
                    Vector3 p = wheels[i].localPosition;
                    p.y = wheelRest + c.WheelTravel[i];
                    wheels[i].localPosition = p;
                }
                wheels[i].localRotation = Quaternion.Euler(roll, turn, 0f);
            }
        }

        // How far the road rises into the wheels at s: the midpoint of the two wheel contacts half a wheelbase either side
        // (CarPose.Chord) above the road's plane at s, along its up. Nought on a straight road; about 14 cm inside the loom loop,
        // where the three.js game lets the road rise into the wheels. Negative over a crest, where the wheels come down onto it.
        double ChordLift(double s)
        {
            CarPose pose = CarPose.Chord(Path, s, HalfBase);
            FrameInfo mid = TrackBuilder.FrameAt(Path, s);
            return (pose.Origin.X - mid.X) * mid.Nx + (pose.Origin.Y - mid.Y) * mid.Ny + (pose.Origin.Z - mid.Z) * mid.Nz;
        }

        // The body's springs, drawn as vehicles.js sync() draws them: the body tilts with the pitch and roll, squashes and drops
        // with the squash, and rattles when battered. The car is mirrored in x, which leaves the pitch (about x) as it is and
        // reverses the roll (about z), the same as the wheels' turn.
        void PoseBody()
        {
            if (bodyPart == null) return;
            double squash = Vehicle.Squash;
            double pitch = BodyPose.Pitch(Vehicle);
            double roll = BodyPose.Roll(Vehicle);
            bodyPart.localRotation = Quaternion.Euler((float)(pitch * Mathf.Rad2Deg), 0f, (float)(-roll * Mathf.Rad2Deg));
            bodyPart.localScale = Vector3.Scale(bodyRestScale, new Vector3(
                (float)BodyPose.ScaleAcross(squash), (float)BodyPose.ScaleUp(squash), (float)BodyPose.ScaleAcross(squash)));
            bodyPart.localPosition = bodyRestPosition + new Vector3(0f, (float)BodyPose.Drop(squash), 0f);
        }

        // The plush body and wheels from the game's own geometry (CarModels.cs). The car's frame is the game's, with x
        // mirrored into Unity's (PlushMesh.InUnityFrame), so the nose stays on +z and Place() needs no change. The game's
        // wheel at (sx * WheelX, WheelR, sz * WheelZ) sits at x = -sx * WheelX here: right-hand wheels use the mirrored mesh.
        void BuildPlushBody()
        {
            // Unity stores an unset string field as "" in a scene, not null, so an empty colour is the car's own too
            string colour = string.IsNullOrEmpty(bodyColour) ? CarModels.DefaultColour(carType) : bodyColour;
            CarModels.Built car = CarModels.Build(carType, colour, true, false);
            Material material = PlushCar.CreateMaterial();

            var body = new GameObject("Body");
            body.transform.SetParent(transform, false);
            bodyPart = body.transform;
            PlushMesh bodyMesh = PlushMesh.From(car.Body, PlushMath.LinearFromHex(colour)).InUnityFrame(true);
            body.AddComponent<MeshFilter>().sharedMesh = PlushCar.ToMesh(bodyMesh, carType + " body");
            body.AddComponent<MeshRenderer>().sharedMaterial = material;

            PlushMesh wheelMesh = PlushMesh.From(CarModels.Wheel());
            Mesh mirrored = PlushCar.ToMesh(wheelMesh.InUnityFrame(true), carType + " wheel mirrored");
            Mesh plain = PlushCar.ToMesh(wheelMesh.InUnityFrame(false), carType + " wheel");
            foreach (int sx in new[] { 1, -1 })
            {
                foreach (int sz in new[] { 1, -1 })
                {
                    var wheel = new GameObject("Wheel");
                    wheel.transform.SetParent(transform, false);
                    wheel.transform.localPosition = new Vector3((float)(-sx * car.WheelX), (float)car.Wr, (float)(sz * car.WheelZ));
                    wheel.AddComponent<MeshFilter>().sharedMesh = sx > 0 ? mirrored : plain;
                    wheel.AddComponent<MeshRenderer>().sharedMaterial = material;
                    wheelRest = (float)car.Wr;
                    wheels.Add(wheel.transform);
                    wheelFront.Add(sz > 0);
                }
            }
        }

        // A placeholder body and four wheels, in the car's own frame (the origin is on the road, between the wheels).
        void BuildBody()
        {
            if (CarModels.IsPorted(carType))
            {
                BuildPlushBody();
                return;
            }

            CarSpec spec = Vehicle.Spec;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            // the underside sits 0.3 m above the origin and the body is 0.8 m tall, so the wheels show below it
            body.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            body.transform.localScale = new Vector3((float)spec.Width, 0.8f, (float)spec.Length);
            body.GetComponent<Renderer>().material.SetColor("_BaseColor", new Color(0.95f, 0.45f, 0.2f));
            bodyPart = body.transform;
            bodyRestPosition = body.transform.localPosition;
            bodyRestScale = body.transform.localScale;

            float wheelX = (float)(spec.Width * 0.5 - 0.1);
            for (int ix = -1; ix <= 1; ix += 2)
            {
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "Wheel";
                    wheel.transform.SetParent(transform, false);
                    // the wheel's centre is one wheel radius up, so its bottom touches the origin plane
                    wheel.transform.localPosition = new Vector3(ix * wheelX, (float)CarConstants.WheelR, iz * (float)HalfBase);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    wheel.transform.localScale = new Vector3(0.92f, 0.1f, 0.92f);
                    wheel.GetComponent<Renderer>().material.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.14f));
                }
            }
        }
    }
}
