using UnityEngine;

namespace SOTR
{
    [RequireComponent(typeof(Camera))]
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.01f)] private float degreesPerPixel = 0.12f;
        private float yaw, pitch = 10f;
        private Camera view;
        private float baseFov;
        private bool aiming;
        public Quaternion PlanarRotation => Quaternion.Euler(0f, yaw, 0f);
        public Vector3 LookDirection => Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
        public void SetAiming(bool active) => aiming = active;

        public void Follow(Transform subject)
        {
            target = subject;
            yaw = target.eulerAngles.y;
            PlaceCamera();
        }

        public void Look(Vector2 mouseDelta)
        {
            yaw = Mathf.Repeat(yaw + mouseDelta.x * degreesPerPixel, 360f);
            pitch = Mathf.Clamp(pitch - mouseDelta.y * degreesPerPixel, -55f, 70f);
        }

        private void Awake()
        {
            view = GetComponent<Camera>();
            baseFov = view.fieldOfView;
            if (target != null) Follow(target);
        }

        private void LateUpdate()
        {
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, aiming ? baseFov * 0.85f : baseFov, 65f * Time.deltaTime);
            PlaceCamera();
        }

        private void PlaceCamera()
        {
            if (target == null) return;
            Vector3 pivot = target.position + Vector3.up * 1.52f;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = rotation * new Vector3(0.68f, 0.12f, -3.35f);
            float distance = offset.magnitude;
            Vector3 direction = offset / distance;
            if (Physics.SphereCast(pivot, 0.15f, direction, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(target))
                distance = Mathf.Max(0f, hit.distance - 0.04f);
            transform.SetPositionAndRotation(pivot + direction * distance, rotation);
        }
    }
}
