using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using WackyTown.Driving;
using WackyTown.Tracks;
using WackyTown.Town;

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

    // --camera-town <out.csv>: the town's chase camera (TownChase, camera.js ChaseCam on the streets) through a fixed run of car
    // states, written as CSV for compare_camera.mjs (dump_town_camera_js.mjs runs the same states). The states are formulas of
    // the frame number:
    //   - the car drives along the town at 8 to 52 m/s, its heading swinging a little and its velocity slipping off it, and it
    //     stops from frame 440 to 469 (the yaw follows the car only while it is moving);
    //   - it is in the air from frame 240 to 289, and sunk in a dip from 380 to 419 (the camera must stay above the ground);
    //   - frames 60 and 61 are paused (dt 0);
    //   - it boosts from 100 to 129; the camera is reset at frame 0, bumped by 0.8 at 150, and cycled at 200, 330 and 480.
    // The solids: a wall the car drives past (the camera pulls in behind it), a low fence (the camera passes over its top), a
    // house, a hedge the camera passes under, and a pole and a tree on the car's way, which the camera sees past.
    public static int RunTown(string outFile, TextWriter o)
    {
        var solids = new List<TownSolid>
        {
            new TownSolid { Circle = false, MinX = 12, MaxX = 14, MinZ = -30, MaxZ = 30, Top = 8, Kind = "building" },
            new TownSolid { Circle = false, MinX = -40, MaxX = -30, MinZ = -1.5, MaxZ = 1.5, Top = 3, Kind = "fence" },
            new TownSolid { Circle = true, X = 20, Z = 0, R = 3, Top = 10, Kind = "building" },
            new TownSolid { Circle = true, X = 0, Z = 0.5, R = 1.5, Top = 9, Kind = "pole" },
            new TownSolid { Circle = true, X = -10, Z = 0, R = 2, Top = 6, Kind = "tree" },
            new TownSolid { Circle = true, X = 40, Z = 3, R = 4, Top = 1.5, Kind = "hedge" },
        };
        int hits = 0;
        var chase = new TownChase(
            (x, y, z) => { bool b = TownChase.IsBlocked(solids, x, y, z); if (b) hits++; return b; },
            (x, z) => 0.6 * Math.Sin(0.02 * x) + 0.4 * Math.Cos(0.03 * z));
        var car = new Car("jumper", CarSpec.Stock("jumper"), Height, () => 0.5);
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("k,px,py,pz,ux,uy,uz,lx,ly,lz,fov\n");

        for (int k = 0; k < Frames; k++)
        {
            bool stopped = k >= 440 && k < 470;
            double sp = stopped ? 2 : 30 + 22 * Math.Sin(0.01 * k);
            double heading = Math.PI / 2 + 0.5 * Math.Sin(0.015 * k);
            double slip = 0.25 * Math.Sin(0.03 * k);
            bool air = k >= 240 && k < 290;
            bool dip = k >= 380 && k < 420;
            double hAir = air ? 2.5 * Math.Sin(Math.PI * (k - 240) / 50.0) : 0;
            double vy = air ? 2.5 * Math.PI / 50.0 * Math.Cos(Math.PI * (k - 240) / 50.0) : 0;

            car.Pos = new Vec3(-50 + 0.4 * k + 3 * Math.Sin(0.02 * k), dip ? -4.0 : 0.3 + 0.15 * Math.Sin(0.05 * k) + hAir, 2 * Math.Sin(0.011 * k));
            car.Vel = new Vec3(sp * Math.Sin(heading + slip), vy, sp * Math.Cos(heading + slip));
            car.Speed = sp;
            car.Heading = heading;
            car.Boost = k >= 100 && k < 130 ? 1.5 : 1.0;
            car.OnGround = !air;

            if (k == 0) chase.Reset(car);
            if (k == 150) chase.Bump(0.8);
            if (k == 200 || k == 330 || k == 480) chase.Cycle();
            chase.Update(k == 60 || k == 61 ? 0.0 : Dt, car, 60);

            sb.Append(k.ToString(inv));
            foreach (double v in new[] { chase.PosX, chase.PosY, chase.PosZ, 0.0, 1.0, 0.0, chase.LookX, chase.LookY, chase.LookZ, chase.Fov })
                sb.Append(',').Append(v.ToString("R", inv));
            sb.Append('\n');
        }

        File.WriteAllText(outFile, sb.ToString());
        o.WriteLine($"town: {Frames} frames, {hits} blocked probes -> {outFile}");
        return 0;
    }
}
