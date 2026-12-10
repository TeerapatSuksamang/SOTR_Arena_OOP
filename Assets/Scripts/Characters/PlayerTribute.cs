using UnityEngine;
using UnityEngine.InputSystem;

namespace SOTR
{
    public sealed class PlayerTribute : TributeCharacter
    {
        [SerializeField] private ThirdPersonCameraRig cameraRig;
        [Header("Melee target lock")]
        [SerializeField, Range(0,90)] private float meleeLockConeAngle=24f;
        private readonly Collider[] meleeCandidates=new Collider[64];
        private Collider meleeTarget;
        public bool HasMeleeLock => IsAlive && !IsRolling && meleeTarget && meleeTarget.GetComponentInParent<IDamageable>()?.IsAlive==true;
        private TrajectoryPreviewRenderer preview;

        public bool IsAiming {get; private set;}
        public ThirdPersonCameraRig CameraRig => cameraRig;
        public void SetCamera(ThirdPersonCameraRig rig) => cameraRig = rig;

        public override void ResetRound(Pose start,int hp,float stamina)
        {
            base.ResetRound(start,hp,stamina);
            meleeTarget=null;
            IsAiming=false;
            if(preview) preview.Hide();
            if(cameraRig) {cameraRig.SetAiming(false);cameraRig.Follow(transform);}
        }

        private void Update()
        {
            var match = MatchManager.Instance;
            if (match && !match.CountingDown && !match.AcceptsInput) return;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (!match && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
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
            WeaponBase active=Inventory.ActiveWeapon;
            bool melee=!(active is BowWeapon) && !(active is AxeWeapon && aimHeld);
            meleeTarget=melee && !IsRolling && locked ? FindLock(active.Config ? active.Config.MeleeRange : UnarmedFist.Reach) : null;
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

        public override BallisticPath GetShot(Vector3 direction,WeaponConfigSO weapon)
        {
            var shot=base.GetShot(direction,weapon);
            if(weapon.Kind!=WeaponKind.Bow || !cameraRig) return shot;
            // Converge the horizontal shot line on the camera sight; preserve the pitch-controlled lob.
            Vector3 sight=cameraRig.LookDirection;
            float distance=100f;
            foreach(var hit in Physics.RaycastAll(cameraRig.transform.position,sight,distance,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(transform) && hit.distance<distance) distance=hit.distance;
            Vector3 toPoint=cameraRig.transform.position+sight*distance-shot.Start;
            Vector3 horizontal=Vector3.ProjectOnPlane(toPoint,Vector3.up);
            if(Vector3.Dot(horizontal,sight)<=0f) return shot;
            float horizontalSpeed=Vector3.ProjectOnPlane(shot.Velocity,Vector3.up).magnitude;
            return new BallisticPath(shot.Start,horizontal.normalized*horizontalSpeed+Vector3.up*shot.Velocity.y,shot.Gravity);
        }

        private Collider FindLock(float range)
        {
            if(!cameraRig) return null;
            Vector3 chest=transform.position+Vector3.up*1.1f;
            int count=Physics.OverlapSphereNonAlloc(chest,range,meleeCandidates,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float best=float.PositiveInfinity;
            Collider selected=null;
            for(int i=0;i<count;i++)
            {
                Collider hit=meleeCandidates[i];
                if(hit.transform.IsChildOf(transform)) continue;
                IDamageable target=hit.GetComponentInParent<IDamageable>();
                if(target==null || !target.IsAlive) continue;
                Vector3 point=hit.bounds.center;
                Vector3 screenDirection=point-cameraRig.transform.position;
                float angle=Vector3.Angle(cameraRig.LookDirection,screenDirection);
                if(angle>meleeLockConeAngle || angle>=best) continue;
                if(!ClearTo(chest,point,target) || !ClearTo(cameraRig.transform.position,point,target)) continue;
                best=angle;
                selected=hit;
            }
            return selected;
        }

        private bool ClearTo(Vector3 from,Vector3 to,IDamageable target)
        {
            foreach(var hit in Physics.RaycastAll(from,(to-from).normalized,Vector3.Distance(from,to),
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                if(!hit.transform.IsChildOf(transform) && hit.collider.GetComponentInParent<IDamageable>()!=target) return false;
            }
            return true;
        }

        protected override Collider LockForStrike(float range)
        {
            if(!meleeTarget) return null;
            meleeTarget=FindLock(range);
            if(meleeTarget)
            {
                Vector3 point=meleeTarget.bounds.center;
                Vector3 flat=Vector3.ProjectOnPlane(point-transform.position,Vector3.up);
                if(flat.sqrMagnitude>0.0001f) transform.rotation=Quaternion.LookRotation(flat);
                cameraRig.AlignForStrike(point);
            }
            return meleeTarget;
        }

        private void OnDisable()
        {
            meleeTarget=null;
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
