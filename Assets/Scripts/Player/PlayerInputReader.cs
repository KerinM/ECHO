using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Player
{
    /// <summary>Shared keyboard/gamepad bindings; no device or scene is retained across reloads.</summary>
    public static class PlayerInputReader
    {
        private static int sampledFrame = -1;
        private static bool padLast;
        public static bool UsingGamepad
        {
            get
            {
                if (sampledFrame == Time.frameCount) return padLast && Gamepad.current != null;
                sampledFrame = Time.frameCount;
                Gamepad pad = Gamepad.current;
                if (pad == null) padLast = false;
                else if (pad.leftStick.ReadValue().sqrMagnitude > .02f || pad.rightStick.ReadValue().sqrMagnitude > .02f ||
                    pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame ||
                    pad.rightShoulder.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) padLast = true;
                if ((Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
                    (Mouse.current != null && (Mouse.current.delta.ReadValue().sqrMagnitude > 4 || Mouse.current.leftButton.wasPressedThisFrame))) padLast = false;
                return padLast;
            }
        }
        public static Vector2 Move
        {
            get
            {
                Vector2 stick=Gamepad.current!=null?Gamepad.current.leftStick.ReadValue():Vector2.zero;
                if(stick.sqrMagnitude>.001f)return stick;
                Vector2 keys = Vector2.zero;
                Keyboard k = Keyboard.current;
                if (k != null) keys = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                    (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                if (keys.sqrMagnitude > 0) return Vector2.ClampMagnitude(keys, 1);
                return Vector2.zero;
            }
        }
        public static bool Sprint => (Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)) ||
            (Gamepad.current != null && (Gamepad.current.leftShoulder.isPressed || Gamepad.current.leftStickButton.isPressed));
        public static bool Jump => (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
        public static bool Interact => (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
        public static bool Attack => (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame);
        public static bool Help => (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
    }
}
