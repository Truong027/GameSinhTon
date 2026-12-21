using UnityEngine;
using UnityEngine.InputSystem;

namespace EmberIsle.Gameplay
{
    public sealed class PlayerInputReader : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool CrouchHeld { get; private set; }
        public bool SitTogglePressed { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool PrimaryPressed { get; private set; }
        public bool SecondaryPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool QuickEatPressed { get; private set; }
        public bool DropPressed { get; private set; }
        public bool ToggleInventoryPressed { get; private set; }
        public bool ToggleBuildPressed { get; private set; }
        public bool RotateBuildPressed { get; private set; }
        public bool ToggleMapPressed { get; private set; }
        public bool QuickSavePressed { get; private set; }
        public bool QuickLoadPressed { get; private set; }
        public bool ToggleCameraViewPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool RadialWheelHeld { get; private set; }
        public bool RadialSwitchRingPressed { get; private set; }
        public int HotbarNumberPressed { get; private set; } = -1;
        public float ScrollDelta { get; private set; }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;

            Vector2 move = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            }
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f) move = stick;
            }
            Move = Vector2.ClampMagnitude(move, 1f);

            Vector2 look = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            if (pad != null)
            {
                Vector2 rstick = pad.rightStick.ReadValue();
                if (rstick.sqrMagnitude > 0.02f) look += rstick * 14f;
            }
            LookDelta = look;

            SprintHeld = (kb != null && kb.leftShiftKey.isPressed) || (pad != null && pad.leftStickButton.isPressed);
            CrouchHeld = (kb != null && (kb.cKey.isPressed || kb.leftCtrlKey.isPressed)) || (pad != null && pad.buttonEast.isPressed);
            SitTogglePressed = kb != null && kb.xKey.wasPressedThisFrame;
            JumpPressed = (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            JumpHeld = (kb != null && kb.spaceKey.isPressed) || (pad != null && pad.buttonSouth.isPressed);
            PrimaryPressed = (mouse != null && mouse.leftButton.wasPressedThisFrame) || (pad != null && pad.rightTrigger.wasPressedThisFrame);
            SecondaryPressed = (mouse != null && mouse.rightButton.wasPressedThisFrame) || (pad != null && pad.leftTrigger.wasPressedThisFrame);
            InteractPressed = (kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame);
            QuickEatPressed = (kb != null && kb.fKey.wasPressedThisFrame) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            DropPressed = kb != null && kb.qKey.wasPressedThisFrame;
            ToggleInventoryPressed = (kb != null && kb.tabKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            ToggleBuildPressed = (kb != null && kb.bKey.wasPressedThisFrame) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            RotateBuildPressed = (kb != null && kb.rKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame);
            ToggleMapPressed = (kb != null && kb.mKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame);
            QuickSavePressed = kb != null && kb.f6Key.wasPressedThisFrame;
            QuickLoadPressed = kb != null && kb.f9Key.wasPressedThisFrame;
            ToggleCameraViewPressed = kb != null && kb.f5Key.wasPressedThisFrame;
            PausePressed = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            RadialWheelHeld = (kb != null && kb.vKey.isPressed) || (mouse != null && mouse.middleButton.isPressed) || (pad != null && pad.leftShoulder.isPressed);
            RadialSwitchRingPressed = RadialWheelHeld && ((mouse != null && mouse.rightButton.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame));
            float padScroll = 0f;
            if (pad != null)
            {
                if (pad.dpad.left.wasPressedThisFrame) padScroll = 1f;
                else if (pad.dpad.right.wasPressedThisFrame) padScroll = -1f;
            }
            ScrollDelta = (mouse != null ? mouse.scroll.ReadValue().y : 0f) + padScroll;

            HotbarNumberPressed = -1;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) HotbarNumberPressed = 0;
                else if (kb.digit2Key.wasPressedThisFrame) HotbarNumberPressed = 1;
                else if (kb.digit3Key.wasPressedThisFrame) HotbarNumberPressed = 2;
                else if (kb.digit4Key.wasPressedThisFrame) HotbarNumberPressed = 3;
                else if (kb.digit5Key.wasPressedThisFrame) HotbarNumberPressed = 4;
                else if (kb.digit6Key.wasPressedThisFrame) HotbarNumberPressed = 5;
                else if (kb.digit7Key.wasPressedThisFrame) HotbarNumberPressed = 6;
                else if (kb.digit8Key.wasPressedThisFrame) HotbarNumberPressed = 7;
            }
        }
    }
}
