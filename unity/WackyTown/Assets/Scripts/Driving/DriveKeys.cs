namespace WackyTown.Driving
{
    // The drive controls of one frame, as input.js reads them: the keys held, and the gamepad's readings (all 0 or false when there is no
    // gamepad). The game reads them in DriveInput (Game); the steering, throttle and brake that follow are the same whichever it read.
    public struct DriveKeys
    {
        public bool Gas, Brake, Left, Right;
        public bool Handbrake;     // Space or Shift, or the gamepad's X or right bumper (input.js's handbrake)
        public bool Ability;       // pressed this frame, not held: Q or N, or the gamepad's left bumper (input.js's 'ability' action)
        public bool Horn;          // pressed this frame, not held: H or E, or the gamepad's Y (input.js's 'horn' action)
        public double PadSteer;    // the gamepad's left stick past its dead zone, or 0: an analog steer, which sets the steer outright
        public double PadGas;      // the gamepad's right trigger or A, 0 to 1
        public double PadBrake;    // the gamepad's left trigger or B, 0 to 1

        // input.js: a key held is a full throttle or brake, and otherwise the gamepad's value is used
        public double GasAmount { get { return Gas ? 1 : PadGas; } }
        public double BrakeAmount { get { return Brake ? 1 : PadBrake; } }
    }
}
