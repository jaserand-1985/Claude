using System;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Tracks;

namespace WackyTown.Game
{
    // Follows a car from behind and above. A car on a stunt track (a target with a TrackCar on it) is followed by the rules of
    // camera.js (TrackChase): behind the car along the road and turning with it, banked with the road, easing into the air,
    // holding still while a car falls off, zooming with the speed, and shaking on knocks and landings. C cycles the three
    // modes. The joyride's car on the streets is followed by the town's rules (TownChase, camera.js ChaseCam on the streets)
    // when PlayerCar gives it. Any other target keeps the simple follow below.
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

        void LateUpdate()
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

            if (trackCar == null) trackCar = target.GetComponent<TrackCar>();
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

            Vector3 pos = TrackView.ToUnity(chase.PosX, chase.PosY, chase.PosZ);
            Vector3 look = TrackView.ToUnity(chase.LookX, chase.LookY, chase.LookZ);
            Vector3 up = TrackView.ToUnity(chase.UpX, chase.UpY, chase.UpZ);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos, up);
            cam.fieldOfView = (float)chase.Fov;
        }

        // camera.js update for a car on the town's streets. TownChase works in the game's frame, so z is turned into Unity's here. The base
        // field of view is camera.js's, which narrows with the aspect ratio (render.js: 64 less 6 per unit past 1.6, kept to 52 to 64).
        void FollowTown(Car car)
        {
            Camera cam = GetComponent<Camera>();
            double baseFov = Mathf.Clamp(64f - (cam.aspect - 1.6f) * 6f, 52f, 64f);
            Town.Update(Held ? 0f : Mathf.Min(Time.deltaTime, 0.1f), car, baseFov);
            Vector3 pos = new Vector3((float)Town.PosX, (float)Town.PosY, (float)-Town.PosZ);
            Vector3 look = new Vector3((float)Town.LookX, (float)Town.LookY, (float)-Town.LookZ);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            cam.fieldOfView = (float)Town.Fov;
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
