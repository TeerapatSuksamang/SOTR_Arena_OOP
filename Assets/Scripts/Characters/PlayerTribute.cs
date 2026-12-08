using UnityEngine;
using UnityEngine.InputSystem;

namespace SOTR
{
    public sealed class PlayerTribute : TributeCharacter
    {
        [SerializeField] private ThirdPersonCameraRig cameraRig;

        public void SetCamera(ThirdPersonCameraRig rig) => cameraRig = rig;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                ReleasePointer();
                locked = false;
            }
            else if (click && !locked && Application.isFocused)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // Capture the first click without attacking or applying a stale mouse delta.
            if (locked && mouse != null) cameraRig?.Look(mouse.delta.ReadValue());
            Vector3 move = Vector3.zero;
            bool sprint = false, jump = false, medicine = false;
            if (keyboard != null && Application.isFocused)
            {
                move.x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                move.z = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
                sprint = keyboard.leftShiftKey.isPressed;
                jump = keyboard.spaceKey.wasPressedThisFrame;
                medicine = keyboard.qKey.wasPressedThisFrame;
            }
            Quaternion view = cameraRig != null ? cameraRig.PlanarRotation : transform.rotation;
            TickCharacter(view * move.normalized, view * Vector3.forward, sprint, jump, locked && click,
                medicine, Time.deltaTime);
        }

        private void OnDisable() => ReleasePointer();
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ReleasePointer();
        }

        private static void ReleasePointer()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
