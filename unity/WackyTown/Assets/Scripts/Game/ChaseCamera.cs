using System;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Tracks;
using WackyTown.Town;

namespace WackyTown.Game
{
    // Follows a car from behind and above. A car on a stunt track (a target with a TrackCar on it) is followed by the rules of
    // camera.js (TrackChase): behind the car along the road and turning with it, banked with the road, easing into the air,
    // holding still while a car falls off, zooming with the speed, and shaking on knocks and landings. C cycles the three
    // modes. The joyride's car on the streets is followed by the town's rules (TownChase, camera.js ChaseCam on the streets)
    // when PlayerCar gives it. Any other target keeps the simple follow below.
    // Finish the seat pose before TownView submits the particle batches in LateUpdate.
    [DefaultExecutionOrder(-100)]
    public sealed class ChaseCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 9f;   // metres behind the car (the simple follow)
        public float height = 3.2f;   // metres above the car, along its up
        public float lookAhead = 3f;  // metres in front of the car that the camera looks at
        public float smooth = 6f;     // how quickly it catches up

        bool snapped;
        TrackCar trackCar;
        TrackChase chase;
        float baseFov;
        bool cameraTapped; // the HUD's CAM button on a stunt track (PressCamera), taken by the next frame

        // The town's camera (camera.js ChaseCam) for the joyride: it follows the car that PlayerCar gives, while that car is on the streets.
        // Held stands it still, as while the game is paused. Bump shakes it, as a knock does.
        public TownChase Town;
        public Func<Car> PlayerCar;
        public bool Held;
        public Func<Car, Matrix4x4> ChassisTilt;
        internal SwitchPanel Switches;
        DriverCabin cabin;
        internal bool DrawingCabin => cabin!=null;
        internal Func<string,string> CabinColour;
        void ReleaseCabin()
        {
            cabin?.Dispose();
            cabin=null;
        }
        public bool TrackDriver => chase != null && chase.ModeIndex == 3;
        Renderer[] hiddenBody;

        void RestoreBody()
        {
            if (hiddenBody == null) return;
            foreach (var r in hiddenBody) if (r != null) r.forceRenderingOff = false;
            hiddenBody = null;
        }

        void OnDisable() { parkedTime=lookoutBlend=0; RestoreBody(); ReleaseCabin(); cameraTapped = false; }

        void Drive(Camera cam, Car car, Vector3 origin, Vector3 forward, Vector3 up)
        {
            if (cabin == null || cabin.Type != car.Type)
            {
                cabin?.Dispose();
                string paint=car.Trk!=null && trackCar!=null ? trackCar.bodyColour : CabinColour?.Invoke(car.Type);
                cabin=new DriverCabin(car.Type,paint);
            }
            cam.fieldOfView = 64;
            transform.SetPositionAndRotation(origin + 1.56f * up + forward * .18f,
                Quaternion.LookRotation(forward, up) * Quaternion.Euler(3,0,0));
            cabin.Draw(cam, car.SteerVis, car.Speed, car.Abil?.Meter ?? 0, Switches);
        }

        void LateUpdate()
        {
            Follow();
            // Release the rear camera and its texture immediately on leaving the seat.
            if(cabin!=null && cabin.DrawnFrame!=Time.frameCount) ReleaseCabin();
        }

        void Follow()
        {
            if (Town != null && PlayerCar != null)
            {
                Car car = PlayerCar();
                if (car != null && car.Trk == null)
                {
                    FollowTown(car);
                    return;
                }
            }
            if (target == null) return;

            if (trackCar == null || trackCar.transform != target)
            {
                RestoreBody();
                trackCar = target.GetComponent<TrackCar>();
                chase = null;
            }
            if (trackCar != null && trackCar.Vehicle != null && trackCar.Rider != null)
            {
                FollowOnTrack();
                return;
            }

            Vector3 want = target.position - target.forward * distance + target.up * height;
            if (!snapped)
            {
                transform.position = want;
                snapped = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-smooth * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, want, k);
            }

            Vector3 look = target.position + target.forward * lookAhead;
            transform.rotation = Quaternion.LookRotation(look - transform.position, target.up);
        }

        // camera.js update() for a stunt track. The camera works in the game's frame, as the road and the car do, and
        // TrackView.ToUnity turns its positions and directions into Unity's.
        void FollowOnTrack()
        {
            Camera cam = GetComponent<Camera>();
            if (chase == null)
            {
                chase = new TrackChase();
                baseFov = cam.fieldOfView;
                chase.Reset(trackCar.Vehicle);
            }

            bool tapped = cameraTapped;
            cameraTapped = false;
            if (DriveInput.CameraPressed() || tapped)
            {
                int mode = chase.Cycle();
                Debug.Log("Camera: " + TrackChase.ModeName(mode));
            }
            double shake = trackCar.TakeShake();
            if (shake > 0) chase.Bump(shake);
            // a long frame is cut short, as the car's steps are
            chase.Update(Mathf.Min(Time.deltaTime, 0.1f), trackCar.Vehicle, baseFov);

            if (chase.ModeIndex == 3)
            {
                if (hiddenBody == null)
                {
                    hiddenBody = trackCar.GetComponentsInChildren<Renderer>(true);
                    foreach (var r in hiddenBody) r.forceRenderingOff = true;
                }
                Drive(cam, trackCar.Vehicle, target.position, target.forward, target.up);
                return;
            }
            RestoreBody();
            Vector3 pos = TrackView.ToUnity(chase.PosX, chase.PosY, chase.PosZ);
            Vector3 look = TrackView.ToUnity(chase.LookX, chase.LookY, chase.LookZ);
            Vector3 up = TrackView.ToUnity(chase.UpX, chase.UpY, chase.UpZ);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos, up);
            cam.fieldOfView = (float)chase.Fov;
        }

        // camera.js update for a car on the town's streets. TownChase works in the game's frame, so z is turned into Unity's here. The base
        // field of view is camera.js's, which narrows with the aspect ratio (render.js: 64 less 6 per unit past 1.6, kept to 52 to 64).
        float parkedTime,lookoutBlend;

        void FollowTown(Car car)
        {
            Camera cam = GetComponent<Camera>();
            double baseFov = Mathf.Clamp(64f - (cam.aspect - 1.6f) * 6f, 52f, 64f);
            Town.Update(Held ? 0f : Mathf.Min(Time.deltaTime, 0.1f), car, baseFov);
            RestoreBody();
            if (Town.DriverView)
            {
                parkedTime=lookoutBlend=0;
                var tilt = ChassisTilt != null ? ChassisTilt(car) : Matrix4x4.identity;
                var origin = new Vector3((float)car.Pos.X, (float)car.Pos.Y, -(float)car.Pos.Z);
                var forward = new Vector3((float)Math.Sin(car.Heading), 0, -(float)Math.Cos(car.Heading));
                Drive(cam, car, origin, tilt.MultiplyVector(forward), tilt.MultiplyVector(Vector3.up));
                return;
            }
            Vector3 pos = new Vector3((float)Town.PosX, (float)Town.PosY, (float)-Town.PosZ);
            Vector3 look = new Vector3((float)Town.LookX, (float)Town.LookY, (float)-Town.LookZ);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            cam.fieldOfView = (float)Town.Fov;

            // The two scenic stops share the parked camera. Never move a cockpit camera.
            // Town.Update still runs so the driving camera is ready immediately on departure.
            float dt=Held?0:Mathf.Min(Time.deltaTime,.1f);
            bool inBay=car.Pos.X>=-168 && car.Pos.X<=-122 && car.Pos.Z>=-3504 && car.Pos.Z<=-3490
                && car.Pos.Y>420 && Mathf.Cos((float)car.Heading)>.65f;
            bool onBridge=Math.Abs(-car.Pos.Z-HighRoute.NoelBridge)<84 && car.Pos.Y>488 &&
                Math.Abs(car.Pos.X-HighRoute.X(HighRoute.NoelBridge))<HighRoute.Rail;
            if(!inBay && !onBridge) { parkedTime=lookoutBlend=0; return; }
            parkedTime=car.OnGround && Mathf.Abs((float)car.Speed)<.5f && car.Throttle<.05 ? parkedTime+dt : 0;
            lookoutBlend=Mathf.MoveTowards(lookoutBlend,parkedTime>.48f?1:0,dt*(parkedTime>.48f?1.1f:4));
            if(lookoutBlend<=0) return;
            float t=Mathf.SmoothStep(0,1,lookoutBlend);
            Vector3 edge=onBridge?new Vector3(-72,506,4948):new Vector3((float)car.Pos.X,425,3491);
            transform.position=Vector3.Lerp(pos,edge,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*1.8f);
            var vista=Quaternion.LookRotation((onBridge?new Vector3(61,416,5111):new Vector3(-64,157,2390))-edge,Vector3.up);
            transform.rotation=Quaternion.Slerp(transform.rotation,vista,t);
            cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,59,t);
        }

        // main.js chase.bump(s): a knock shakes the town's camera for a moment.
        public void Bump(double s)
        {
            if (Town != null) Town.Bump(s);
        }

        // The HUD's CAM button on a stunt track (TownView): the next frame cycles the camera's mode, as the C key does.
        public void PressCamera()
        {
            cameraTapped = true;
        }
    }
}
