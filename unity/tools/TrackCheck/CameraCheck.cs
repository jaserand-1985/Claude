using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using WackyTown.Driving;
using WackyTown.Tracks;

// Runs the stunt-track camera (Driving/TrackChase.cs, camera.js ChaseCam) through a fixed run of car states on one track, and
// writes the camera each frame as CSV. compare_camera.mjs checks the file against the three.js camera on the same states
// (dump_camera_js.mjs). The states are formulas of the frame number, so both sides build the same run:
//   - 0..239: on the road, the car 20 m/s along it, a little to one side and turned, with a boost from frame 100 to 129;
//   - 240..299: in the air, rising and falling;
//   - 300..419: on the road again;
//   - 420..469: off the edge, falling away (the camera watches);
//   - 470..519: back on the road.
// The camera is reset at frame 0, a bump of 0.8 is added at frame 150, and the mode is cycled at frames 200 (far cam),
// 330 (bumper cam) and 480 (back to the chase cam), so all three modes are checked.
public static class CameraCheck
{
    const double Gravity = 15;   // GRAV
    const double Height = 2.0;   // the roof height the harnesses use
    const int Frames = 520;
    const double Dt = 1.0 / 60.0;

    public static int Run(string dataDir, string trackId, string outFile, TextWriter o)
    {
        var options = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
        TrackFile file = JsonSerializer.Deserialize<TrackFile>(File.ReadAllText(Path.Combine(dataDir, "stunt_tracks.json")), options);
        TrackData def = Array.Find(file.tracks, t => t.id == trackId);
        if (def == null)
        {
            o.WriteLine($"{trackId}: not in stunt_tracks.json");
            return 1;
        }
        TrackPath tr = TrackBuilder.Build(def, Gravity);

        var car = new Car("jumper", CarSpec.Stock("jumper"), Height, () => 0.5);
        var rider = new TrackRider(car, tr, Gravity);
        var chase = new TrackChase();
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("k,px,py,pz,ux,uy,uz,lx,ly,lz,fov\n");

        for (int k = 0; k < Frames; k++)
        {
            double s = 60 + k * 20.0 / 60.0;
            bool air = k >= 240 && k < 300;
            bool fell = k >= 420 && k < 470;
            double d = 0.8 * Math.Sin(0.02 * k);
            double alpha = 0.15 * Math.Sin(0.02 * k + 0.5);
            FrameInfo F = rider.FrameAt(s);
            double hAir = air ? 3 * Math.Sin(Math.PI * (k - 240) / 60.0) : 0;
            double vy = air ? 2 * Math.Cos(Math.PI * (k - 240) / 60.0) : 0;
            double h = fell ? 0.6 - 0.01 * (k - 420) * (k - 420) : 0.6 + hAir;

            car.Pos = new Vec3(F.X + F.Bx * d + F.Nx * h, F.Y + F.By * d + F.Ny * h, F.Z + F.Bz * d + F.Nz * h);
            car.Vel = new Vec3(F.Tx * 20 + F.Nx * vy, F.Ty * 20 + F.Ny * vy, F.Tz * 20 + F.Nz * vy);
            car.Speed = 20;
            car.Boost = k >= 100 && k < 130 ? 1.5 : 1;
            rider.Grounded = !air;
            rider.Fell = fell;
            rider.Off = false;
            rider.Alpha = alpha;
            rider.D = d;
            rider.S = s;
            double ca = Math.Cos(alpha), sa = Math.Sin(alpha);
            rider.Nose[0] = F.Tx * ca + F.Bx * sa;
            rider.Nose[1] = F.Ty * ca + F.By * sa;
            rider.Nose[2] = F.Tz * ca + F.Bz * sa;
            rider.Up[0] = F.Nx;
            rider.Up[1] = F.Ny;
            rider.Up[2] = F.Nz;

            if (k == 0) chase.Reset(car);
            if (k == 150) chase.Bump(0.8);
            if (k == 200 || k == 330 || k == 480) chase.Cycle();
            chase.Update(Dt, car, 60);

            sb.Append(k.ToString(inv));
            foreach (double v in new[] { chase.PosX, chase.PosY, chase.PosZ, chase.UpX, chase.UpY, chase.UpZ, chase.LookX, chase.LookY, chase.LookZ, chase.Fov })
                sb.Append(',').Append(v.ToString("R", inv));
            sb.Append('\n');
        }

        File.WriteAllText(outFile, sb.ToString());
        o.WriteLine($"{trackId}: {Frames} frames -> {outFile}");
        return 0;
    }
}
