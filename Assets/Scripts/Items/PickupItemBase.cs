using UnityEngine;

namespace SOTR
{
    [RequireComponent(typeof(SphereCollider))]
    public abstract class PickupItemBase : MonoBehaviour, IInteractable
    {
        public static readonly System.Collections.Generic.HashSet<PickupItemBase> Available = new System.Collections.Generic.HashSet<PickupItemBase>();
        private void OnEnable() => Available.Add(this);
        private void OnDisable() => Available.Remove(this);
        public bool IsRoundLoot {get; internal set;}
        public const float Reach = 2f;
        private bool collected;
        private float surfaceHeight;
        internal void SetDisplaySurface(Vector3 surface,float hover,Vector3 tilt)
        {
            surfaceHeight=surface.y;
            transform.SetPositionAndRotation(surface+Vector3.up*hover,Quaternion.Euler(tilt));
        }

        // Keep the trigger at the pickup point; long or off-center models can extend below their pivot.
        protected void LiftSpawnedVisuals()
        {
            if(!IsRoundLoot) return;
            float bottom=float.PositiveInfinity;
            foreach(var renderer in GetComponentsInChildren<Renderer>())
                bottom=Mathf.Min(bottom,renderer.bounds.min.y);
            float lift=surfaceHeight+0.025f-bottom;
            if(lift>0f) foreach(Transform visual in transform) visual.position+=Vector3.up*lift;
        }

        protected virtual void Awake()
        {
            SphereCollider trigger = GetComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.35f;
        }

        public bool CanInteract(TributeCharacter tribute)
        {
            return !collected && isActiveAndEnabled && tribute != null && tribute.IsAlive &&
                (tribute.transform.position - transform.position).sqrMagnitude <= Reach * Reach;
        }

        public void Interact(TributeCharacter tribute)
        {
            if (!CanInteract(tribute) || !Collect(tribute.Inventory)) return;
            collected = true;
            SpatialAudioManager.Play(SoundCue.Pickup,transform.position);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        protected abstract bool Collect(TributeInventory inventory);
    }
}
