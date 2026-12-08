using UnityEngine;
using UnityEngine.InputSystem;

namespace SOTR
{
    public sealed class PlayerTribute : TributeCharacter
    {
        [SerializeField] private ThirdPersonCameraRig cameraRig;
        private TrajectoryPreviewRenderer preview;

        public bool IsAiming {get; private set;}
        public void SetCamera(ThirdPersonCameraRig rig) => cameraRig = rig;

        public override void ResetRound(Pose start,int hp,float stamina)
        {
            base.ResetRound(start,hp,stamina);
            IsAiming=false;
            if(preview) preview.Hide();
            if(cameraRig) {cameraRig.SetAiming(false);cameraRig.Follow(transform);}
        }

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
            else if (click && !locked && Application.isFocused && !GameHUDController.PointerOnButtons(mouse.position.ReadValue()))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // Capture the first click without attacking or applying a stale mouse delta.
            if (locked && mouse != null) cameraRig?.Look(mouse.delta.ReadValue());
            if (MatchManager.Instance && MatchManager.Instance.CountingDown) return;
            Vector3 move = Vector3.zero;
            bool sprint = false, jump = false, medicine = false;
            if (keyboard != null && Application.isFocused)
            {
                move.x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                move.z = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
                sprint = keyboard.leftShiftKey.isPressed;
                jump = keyboard.spaceKey.wasPressedThisFrame;
                medicine = keyboard.qKey.wasPressedThisFrame;
                if (IsAlive)
                {
                    if (keyboard.digit1Key.wasPressedThisFrame) Inventory.Select(0);
                    else if (keyboard.digit2Key.wasPressedThisFrame) Inventory.Select(1);
                    else if (mouse != null && mouse.scroll.ReadValue().y != 0f) Inventory.Select(1 - Inventory.ActiveSlot);
                    if (keyboard.gKey.wasPressedThisFrame) Inventory.Drop();
                    else if (keyboard.eKey.wasPressedThisFrame) Inventory.PickUpNearest(this);
                }
            }
            Quaternion view = cameraRig != null ? cameraRig.PlanarRotation : transform.rotation;
            Vector3 direction = cameraRig != null ? cameraRig.LookDirection : view * Vector3.forward;
            bool aimHeld = locked && mouse != null && mouse.rightButton.isPressed && Application.isFocused;
            bool aiming = aimHeld && IsAlive && !IsRolling && Inventory.ActiveWeapon.CanAim(Inventory);
            TickCharacter(view * move.normalized, direction, sprint, jump, locked && click,
                medicine, Time.deltaTime, aiming);
            // A last throw or shot may have spent the selected stack or the last arrow.
            aiming = aiming && !IsRolling && Inventory.ActiveWeapon.CanAim(Inventory);
            IsAiming=aiming;
            cameraRig?.SetAiming(aiming);
            if (aiming)
            {
                if (preview == null)
                {
                    var root = new GameObject("Trajectory Preview");
                    root.transform.SetParent(transform, false);
                    preview = root.AddComponent<TrajectoryPreviewRenderer>();
                }
                preview.Show(GetShot(direction, Inventory.ActiveWeapon.Config), transform);
            }
            else preview?.Hide();
        }

        private void OnDisable()
        {
            IsAiming=false;
            if (cameraRig != null) cameraRig.SetAiming(false);
            if (preview != null) preview.Hide();
            ReleasePointer();
        }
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
