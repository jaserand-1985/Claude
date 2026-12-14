using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Driving;
using WackyTown.Plush;

namespace WackyTown.Game
{
    // modes.js WorldMarks for a town race, drawn as RaceMode.updateMarks sets them: the checkpoint gate for the next checkpoint and the one
    // after it (the finish gate when that one is the last), the start gate for the first four seconds, the two balloons over the next
    // checkpoints, and the pointer that turns to the next one. The models are RaceModels; the balloons are instanced, tinted in their colours,
    // as they are in modes.js.
    // The pointer is drawn see-through over the scene, as modes.js draws it, in a material of its own (PlushCar.CreateSeeThroughMaterial).
    public sealed class RaceMarks
    {
        const double StartGateTime = 4;      // the start gate comes down after four seconds of race (RaceMode.update: t > 4)
        const double ArrowMaxHeight = 2.6;   // the pointer rises above the roof by at most this (updateArrow's min(H, 2.6))
        const string ColourName = "_PlushInstanceColour";
        public const float PointerOpacity = 0.7f;   // modes.js's arrowMat.opacity
        public const float EdgeOpacity = 0.6f;      // the ink edge round the pointer, drawn just before it
        const double EdgeGrow = 1.16;                // how much bigger the ink edge is than the pointer, across its face

        // One model in the marks: its mesh, where it is (a game-frame matrix), and whether it is drawn (the object's visible flag). The marks
        // receive no shadows, as in modes.js (mk sets only castShadow); the pointer casts none either.
        sealed class Piece
        {
            public Mesh Mesh;
            public Material Mat;        // the plush, or the pointer's own see-through material
            public double[] M = PlushMath.Identity();
            public bool Visible;
            public ShadowCastingMode Shadows = ShadowCastingMode.On;
        }

        readonly Material plush;     // the marks' plain material
        readonly Material tinted;    // the same plush, with the instance colour (PLUSH_TINT), for the balloons
        readonly List<Piece> pieces = new List<Piece>();
        readonly Piece checkpoint, next, finish, start, arrow, arrowEdge;
        readonly Mesh balloonMesh;
        readonly Matrix4x4[] balloonMatrices = new Matrix4x4[2];
        readonly Vector4[] balloonColours = new Vector4[2];   // instance 0 is yellow (the checkpoint being raced for), instance 1 white
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        int balloons;                // how many balloons are drawn: 0, 1 or 2
        double arrowYaw;             // the pointer's heading, smoothed towards the next checkpoint (kept from one race to the next, as WorldMarks is)

        // pointerEdge is the see-through material for the pointer's ink edge; it draws before the pointer (its render queue is one less).
        public RaceMarks(Material plush, Material tinted, Material pointer, Material pointerEdge)
        {
            this.plush = plush;
            this.tinted = tinted;
            // WorldMarks: gate and gate2 are both buildGate('CHECKPOINT'), finish is buildGate('FINISH', true) and start is buildGate('START', true)
            Mesh checkpointGate = TownFrame.ToMesh(RaceModels.Gate(RaceModels.CheckpointSign, false), "Race checkpoint gate");
            Mesh finishGate = TownFrame.ToMesh(RaceModels.Gate(RaceModels.FinishSign, true), "Race finish gate");
            Mesh startGate = TownFrame.ToMesh(RaceModels.Gate(RaceModels.StartSign, true), "Race start gate");
            checkpoint = Add(checkpointGate);
            next = Add(checkpointGate);
            finish = Add(finishGate);
            start = Add(startGate);
            // the ink edge first, so the orange pointer is drawn over it and reads against a busy street
            arrowEdge = Add(TownFrame.ToMesh(RaceModels.Arrow(RaceModels.Ink), "Race pointer edge"));
            arrowEdge.Mat = pointerEdge != null ? pointerEdge : pointer;
            arrowEdge.Shadows = ShadowCastingMode.Off;
            arrow = Add(TownFrame.ToMesh(RaceModels.Arrow(), "Race pointer"));
            arrow.Mat = pointer;
            arrow.Shadows = ShadowCastingMode.Off;
            balloonMesh = TownFrame.ToMesh(RaceModels.Balloon(), "Race balloon");
            balloonColours[0] = Colour("#ffd23f");
            balloonColours[1] = Vector4.one;
        }

        // What the marks read each frame, for a town race or a stunt track: the gates in order (the finish last), the start gate, the
        // player's next gate, whether the player is done, the race's clock, and the car the pointer turns from. A stunt track has no
        // pointer (modes.js sets arrow to false there), so its Pointer is null.
        public struct MarkState
        {
            public IList<TownCheckpoint> Gates;
            public TownCheckpoint Start;
            public int Cp;
            public bool Done, Started;
            public double T;
            public Car Pointer;
        }

        public static MarkState OfTown(TownRace race)
        {
            TownRacer me = race.Racers[0];
            return new MarkState { Gates = race.Checkpoints, Start = race.StartGate, Cp = me.Cp, Done = me.Done, Started = race.Started, T = race.T, Pointer = me.Car };
        }

        public static MarkState OfStunt(StuntRace race, IList<TownCheckpoint> gates, TownCheckpoint start)
        {
            RaceRacer me = race.Racers[0];
            return new MarkState { Gates = gates, Start = start, Cp = me.Cp, Done = me.Done, Started = race.Started, T = race.Time, Pointer = null };
        }

        // WorldMarks.placeGate on the start gate, and updateMarks(0), as RaceMode.start does. The game time and the camera are the frame's.
        public void Begin(MarkState state, double time, double cameraX, double cameraZ)
        {
            TownCheckpoint s = state.Start;
            start.M = PlushMath.TRS(s.X, s.Y, s.Z, s.Yaw);
            start.Visible = true;
            UpdateMarks(state, 0, time, cameraX, cameraZ);
            // the pointer waits for GO: over the grid it would lie across the rival beside the player
            if (!state.Started) arrow.Visible = arrowEdge.Visible = false;
        }

        // The marks for one frame, and their drawing. The marks follow the race once it has started (RaceMode.update does nothing with them
        // during the countdown, and they stay where Begin put them), and the start gate comes down when the race is four seconds old.
        public void Frame(MarkState state, double dt, double time, double cameraX, double cameraZ)
        {
            if (state.Started)
            {
                if (state.T > StartGateTime) start.Visible = false;
                UpdateMarks(state, dt, time, cameraX, cameraZ);
            }
            foreach (Piece p in pieces)
            {
                if (!p.Visible) continue;
                Graphics.DrawMesh(p.Mesh, TownFrame.ToMatrix(p.M), p.Mat, 0, null, 0, null, p.Shadows, false);
            }
            if (balloons > 0)
            {
                block.SetVectorArray(ColourName, balloonColours);
                Graphics.DrawMeshInstanced(balloonMesh, 0, tinted, balloonMatrices, balloons, block, ShadowCastingMode.Off, false, 0);
            }
        }

        // WorldMarks.hideAll, and the end of the race: nothing is drawn until the next race begins.
        public void HideAll()
        {
            foreach (Piece p in pieces) p.Visible = false;
            balloons = 0;
        }

        // modes.js RaceMode.updateMarks(dt): the gates and balloons for the next checkpoints, and the pointer, from the player's place in the race.
        void UpdateMarks(MarkState race, double dt, double time, double cameraX, double cameraZ)
        {
            IList<TownCheckpoint> gates = race.Gates;
            int n = gates.Count;
            int i = Math.Min(race.Cp, n - 1);
            TownCheckpoint cur = gates[i];
            bool hasNext = i + 1 < n;
            TownCheckpoint nxt = hasNext ? gates[i + 1] : cur;
            bool nextIsLast = hasNext && i + 1 == n - 1;
            bool last = i == n - 1;

            checkpoint.Visible = false;
            next.Visible = false;
            finish.Visible = false;
            if (race.Done)
            {
                arrow.Visible = arrowEdge.Visible = false;
                balloons = 0;
                return;
            }
            Place(last ? finish : checkpoint, cur);
            if (hasNext) Place(nextIsLast ? finish : next, nxt);
            SetBalloons(cur, hasNext ? (TownCheckpoint?)nxt : null, time);
            if (race.Pointer != null) UpdateArrow(dt, race.Pointer, cur.X, cur.Z, time, cameraX, cameraZ);
            else arrow.Visible = arrowEdge.Visible = false;
        }

        // WorldMarks.placeGate: a gate stands at the checkpoint, turned to its road.
        static void Place(Piece p, TownCheckpoint cp)
        {
            p.Visible = true;
            p.M = PlushMath.TRS(cp.X, cp.Y, cp.Z, cp.Yaw);
        }

        // WorldMarks.setBalloons: the balloon over the checkpoint being raced for (yellow, full size), and the one over the next (white, smaller).
        // Each one bobs and turns on its own time.
        void SetBalloons(TownCheckpoint first, TownCheckpoint? second, double t)
        {
            balloons = second.HasValue ? 2 : 1;
            PlaceBalloon(0, first, 1, t);
            if (second.HasValue) PlaceBalloon(1, second.Value, 0.6, t);
        }

        void PlaceBalloon(int k, TownCheckpoint cp, double scale, double t)
        {
            double height = cp.Y + 24 * (k == 0 ? 1 : 0.8) + Math.Sin(t * 1.3 + k) * 0.6;
            double ex = Math.Sin(t * 0.9 + k) * 0.06, ey = t * 0.2, ez = Math.Cos(t * 1.1) * 0.06;
            // three.js Euler order XYZ: the rotation is Rx * Ry * Rz, then the scale, then the translation
            double[] turn = PlushMath.Mul(PlushMath.RotationX(ex), PlushMath.Mul(PlushMath.RotationY(ey), PlushMath.RotationZ(ez)));
            double[] m = PlushMath.Mul(PlushMath.Translation(cp.X, height, cp.Z), PlushMath.Mul(turn, Scale(scale, scale, scale)));
            balloonMatrices[k] = TownFrame.ToMatrix(m);
        }

        // WorldMarks.updateArrow: the pointer floats above the car and turns smoothly towards the checkpoint. It lies flat, and it turns to the
        // camera's side so that it shows its face.
        void UpdateArrow(double dt, Car car, double tx, double tz, double t, double cameraX, double cameraZ)
        {
            arrow.Visible = true;
            double want = Math.Atan2(tx - car.Pos.X, tz - car.Pos.Z);
            arrowYaw = Mathx.WrapAngle(arrowYaw + Mathx.WrapAngle(want - arrowYaw) * Math.Min(1, dt * 8));
            double roof = car.H > 0 ? car.H : 2.4;
            double px = car.Pos.X, py = car.Pos.Y + Math.Min(roof, ArrowMaxHeight) + 0.8 + Math.Sin(t * 3) * 0.12, pz = car.Pos.Z;
            double view = Math.Atan2(car.Pos.X - cameraX, car.Pos.Z - cameraZ);
            // the quaternion product in modes.js: Ry(view) * Rx(-0.6) * Ry(arrowYaw - view), then the scale
            double[] turn = PlushMath.Mul(PlushMath.RotationY(view),
                PlushMath.Mul(PlushMath.RotationX(-0.6), PlushMath.RotationY(Mathx.WrapAngle(arrowYaw - view))));
            arrow.M = PlushMath.Mul(PlushMath.Translation(px, py, pz), PlushMath.Mul(turn, Scale(0.6, 0.42, 0.82)));
            // the edge: the same arrow, a little larger across its face (the model lies flat, so its face is x and z) and as thick
            arrowEdge.Visible = true;
            arrowEdge.M = PlushMath.Mul(PlushMath.Translation(px, py, pz), PlushMath.Mul(turn, Scale(0.6 * EdgeGrow, 0.42, 0.82 * EdgeGrow)));
        }

        Piece Add(Mesh mesh)
        {
            var p = new Piece { Mesh = mesh, Mat = plush };
            pieces.Add(p);
            return p;
        }

        static double[] Scale(double sx, double sy, double sz)
        {
            double[] m = PlushMath.Identity();
            m[0] = sx;
            m[5] = sy;
            m[10] = sz;
            return m;
        }

        // An instance colour from a hex colour, in linear RGB (as TownView's colours are).
        static Vector4 Colour(string hex)
        {
            double[] c = PlushMath.LinearFromHex(hex);
            return new Vector4((float)c[0], (float)c[1], (float)c[2], 1f);
        }
    }
}
