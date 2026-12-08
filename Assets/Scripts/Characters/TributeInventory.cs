using UnityEngine;

namespace SOTR
{
    [DisallowMultipleComponent]
    public sealed class TributeInventory : MonoBehaviour
    {
        private readonly WeaponBase[] slots = new WeaponBase[2];
        private readonly UnarmedFist fists = new UnarmedFist();
        private Transform held;
        private float thrustTime, thrustDistance;
        private const float ThrustDuration = 0.22f;

        public int ActiveSlot { get; private set; }
        public WeaponBase ActiveWeapon => slots[ActiveSlot] ?? fists;
        public int Arrows { get; private set; }
        public int Medkits { get; private set; }

        public WeaponBase InSlot(int index) => slots[index];
        public void AddArrows(int count) => Arrows += Mathf.Clamp(count, 0, int.MaxValue - Arrows);
        public void AddMedkits(int count) => Medkits += Mathf.Clamp(count, 0, int.MaxValue - Medkits);

        public bool UseArrow()
        {
            if (Arrows == 0) return false;
            Arrows--;
            return true;
        }

        public bool UseMedkit()
        {
            if (Medkits == 0) return false;
            Medkits--;
            return true;
        }

        public void ResetRound(int medkits)
        {
            System.Array.Clear(slots,0,slots.Length);
            ActiveSlot=Arrows=0;
            Medkits=medkits;
            RefreshHeld();
        }

        public void Select(int index)
        {
            if (index < 0 || index >= slots.Length || ActiveSlot == index) return;
            ActiveSlot = index;
            RefreshHeld();
        }

        public void PickUpNearest(TributeCharacter owner)
        {
            PickupItemBase nearest = null;
            float best = float.PositiveInfinity;
            foreach (Collider c in Physics.OverlapSphere(transform.position, PickupItemBase.Reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                PickupItemBase pickup = c.GetComponentInParent<PickupItemBase>();
                if (pickup == null || !pickup.CanInteract(owner)) continue;
                float distance = (pickup.transform.position - transform.position).sqrMagnitude;
                if (distance >= best) continue;
                nearest = pickup;
                best = distance;
            }
            nearest?.Interact(owner);
        }

        public void EquipPickup(WeaponBase weapon)
        {
            int slot = ActiveSlot;
            if (slots[slot] != null && slots[1 - slot] == null) slot = 1 - slot;
            if (slots[slot] != null) SpawnDrop(slots[slot]);
            slots[slot] = weapon;
            ActiveSlot = slot;
            RefreshHeld();
        }

        public void Drop()
        {
            if (slots[ActiveSlot] == null) return;
            SpatialAudioManager.Play(SoundCue.Drop,transform.position);
            SpawnDrop(slots[ActiveSlot]);
            slots[ActiveSlot] = null;
            RefreshHeld();
        }

        public void ClearSpent(WeaponBase weapon)
        {
            if (slots[ActiveSlot] != weapon || weapon.StackCount != 0) return;
            slots[ActiveSlot] = null;
            RefreshHeld();
        }

        private void SpawnDrop(WeaponBase weapon)
        {
            Vector3 chest = transform.position + Vector3.up;
            Vector3 forward = transform.forward;
            float distance = 1f;
            if (Physics.Raycast(chest, forward, out RaycastHit wall, distance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) distance = Mathf.Max(0f, wall.distance - 0.25f);
            Vector3 point = chest + forward * distance;
            Vector3 surface = Physics.Raycast(point, Vector3.down, out RaycastHit ground, 20f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? ground.point : point - Vector3.up;
            WeaponPickup.Spawn(weapon.Config, weapon.StackCount, surface);
        }

        private void RefreshHeld()
        {
            thrustTime = 0f;
            if (held != null)
            {
                held.gameObject.SetActive(false);
                Destroy(held.gameObject);
                held = null;
            }
            WeaponBase weapon = slots[ActiveSlot];
            if (weapon == null) return;
            var bridge = GetComponentInChildren<TributeVisualBridge>();
            if (bridge != null && bridge.RightHandSocket != null)
            {
                held = new GameObject("Equipped " + weapon.Config.Kind).transform;
                held.SetParent(bridge.RightHandSocket, false);
                WeaponVisuals.Make(held, weapon.Config);
            }
        }

        public void Thrust(float distance)
        {
            thrustDistance = distance;
            thrustTime = ThrustDuration;
        }

        private void LateUpdate()
        {
            if (held == null || thrustTime <= 0f) return;
            thrustTime = Mathf.Max(0f, thrustTime - Time.deltaTime);
            float phase = (ThrustDuration - thrustTime) / ThrustDuration;
            held.localPosition = thrustTime > 0f ? Vector3.forward * (thrustDistance * Mathf.Sin(Mathf.PI * phase)) : Vector3.zero;
        }
    }
}
