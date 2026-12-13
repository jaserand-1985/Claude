using System;

namespace WackyTown.Driving
{
    // input.js's pad(): the first gamepad's readings as the game uses them, with the standard layout's names. The left stick's x steers,
    // the right trigger or A is the throttle, the left trigger or B the brake, and X or the right bumper the handbrake. The stick is 0 inside
    // its dead zone of 0.12, and the triggers and buttons are 0 to 1, where a button counts as pressed past 0.5 (as input.js has it).
    public static class GamepadMap
    {
        public const double StickDeadZone = 0.12;
        public const double PressPoint = 0.5;

        // Adds one gamepad's readings to the frame's keys. The horn, the special and the pause are presses, which the caller reads.
        public static void Apply(ref DriveKeys k, double stickX, double leftTrigger, double rightTrigger, double a, double b, double x, double rightBumper)
        {
            k.PadSteer = Math.Abs(stickX) < StickDeadZone ? 0 : stickX;
            k.PadGas = Math.Max(rightTrigger, a);
            k.PadBrake = Math.Max(leftTrigger, b);
            if (x > PressPoint || rightBumper > PressPoint) k.Handbrake = true;
        }
    }
}
