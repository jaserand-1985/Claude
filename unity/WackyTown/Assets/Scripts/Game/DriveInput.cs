#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using UnityEngine;
using WackyTown.Driving;

namespace WackyTown.Game
{
    // The controls the drive uses, as input.js reads them: the arrow keys or WASD drive, and Space or Shift is the handbrake. Q or N is
    // the special, which counts once per press (input.js's 'ability' action). A gamepad steers with its left stick and drives with its
    // triggers and A and B, and it is read only with the new Input System. Works with the new Input System and with the old Input Manager,
    // whichever the project has switched on.
    public static class DriveInput
    {
        public static DriveKeys Read()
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
#endif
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
            return false;
#endif
        }

        // A key pressed this frame, for the keys the front end reads: F (full screen) and R (unstick the car). It reads them with the old
        // Input Manager or the new Input System, whichever the project has switched on.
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
                default: return false;
            }
#else
            return Input.GetKeyDown(key);
#endif
        }
    }
}
