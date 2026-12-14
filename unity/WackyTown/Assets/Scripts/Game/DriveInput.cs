#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using UnityEngine;
using WackyTown.Driving;

namespace WackyTown.Game
{
    // The controls the drive uses, as input.js reads them: the arrow keys or WASD drive, and Space or Shift is the handbrake. Q or N is
    // the special, which counts once per press (input.js's 'ability' action). A gamepad steers with its left stick and drives with A and B,
    // and with its triggers too when the new Input System is on (the old Input Manager has no triggers). Works with the new Input System
    // and with the old Input Manager, whichever the project has switched on.
    public static class DriveInput
    {
        // The drive's keys for this frame: the keyboard, the gamepad and the touch controls (touch may be null, for none).
        public static DriveKeys Read(TouchControls touch)
        {
            var k = new DriveKeys();
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                k.Gas = kb.upArrowKey.isPressed || kb.wKey.isPressed;
                k.Brake = kb.downArrowKey.isPressed || kb.sKey.isPressed;
                k.Left = kb.leftArrowKey.isPressed || kb.aKey.isPressed;
                k.Right = kb.rightArrowKey.isPressed || kb.dKey.isPressed;
                k.Handbrake = kb.spaceKey.isPressed || kb.leftShiftKey.isPressed;
                k.Ability = kb.qKey.wasPressedThisFrame || kb.nKey.wasPressedThisFrame;
                k.Horn = kb.hKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                GamepadMap.Apply(ref k, pad.leftStick.x.ReadValue(), pad.leftTrigger.ReadValue(), pad.rightTrigger.ReadValue(),
                                 pad.buttonSouth.ReadValue(), pad.buttonEast.ReadValue(), pad.buttonWest.ReadValue(), pad.rightShoulder.ReadValue());
                if (pad.leftShoulder.wasPressedThisFrame) k.Ability = true;
                if (pad.buttonNorth.wasPressedThisFrame) k.Horn = true;
            }
#else
            k.Gas = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
            k.Brake = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
            k.Left = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            k.Right = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            k.Handbrake = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.LeftShift);
            k.Ability = Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.N);
            k.Horn = Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.E);
            // A gamepad through the old Input Manager: the stick is the Horizontal axis (Unity's own dead zone applies first), and the buttons
            // are numbered as Windows has them: A and B drive, X and the right bumper hand-brake, Y is the horn and the left bumper the special.
            // The triggers need the new Input System.
            GamepadMap.Apply(ref k, Input.GetAxisRaw("Horizontal"), 0, 0,
                             Input.GetKey(KeyCode.JoystickButton0) ? 1 : 0, Input.GetKey(KeyCode.JoystickButton1) ? 1 : 0,
                             Input.GetKey(KeyCode.JoystickButton2) ? 1 : 0, Input.GetKey(KeyCode.JoystickButton5) ? 1 : 0);
            if (Input.GetKeyDown(KeyCode.JoystickButton3)) k.Horn = true;
            if (Input.GetKeyDown(KeyCode.JoystickButton4)) k.Ability = true;
#endif
            // the touch controls: the pads and the pedals are held, the drift is the handbrake, and the horn and the special are presses
            if (touch != null)
            {
                TouchPads pads = touch.Pads;
                k.Left |= pads.Left;
                k.Right |= pads.Right;
                k.Gas |= pads.Gas;
                k.Brake |= pads.Brake;
                k.Handbrake |= pads.Drift;
                k.Horn |= pads.HornPressed;
                k.Ability |= pads.AbilityPressed;
            }
            return k;
        }

        // The camera key (C), pressed this frame: input.js's 'camera' action, which cycles the chase camera's modes.
        public static bool CameraPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && kb.cKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.C);
#endif
        }

        // The pause: Escape or P, or the gamepad's Start, pressed this frame (input.js's 'pause' action).
        public static bool PauseRequested()
        {
            if (PressedThisFrame(KeyCode.Escape) || PressedThisFrame(KeyCode.P)) return true;
#if ENABLE_INPUT_SYSTEM
            Gamepad pad = Gamepad.current;
            return pad != null && pad.startButton.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.JoystickButton7);
#endif
        }

        // A key pressed this frame, for the keys the front end reads: F (full screen), R (unstick the car), P and Escape (pause) and F12
        // (a picture of the screen). It reads them with the old Input Manager or the new Input System, whichever the project has switched on.
        public static bool PressedThisFrame(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            switch (key)
            {
                case KeyCode.F: return kb.fKey.wasPressedThisFrame;
                case KeyCode.R: return kb.rKey.wasPressedThisFrame;
                case KeyCode.P: return kb.pKey.wasPressedThisFrame;
                case KeyCode.Escape: return kb.escapeKey.wasPressedThisFrame;
                case KeyCode.F12: return kb.f12Key.wasPressedThisFrame;
                default: return false;
            }
#else
            return Input.GetKeyDown(key);
#endif
        }
    }
}
