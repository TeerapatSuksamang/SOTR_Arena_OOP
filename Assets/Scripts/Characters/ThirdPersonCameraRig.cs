using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SOTR
{
    [RequireComponent(typeof(Camera))]
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.01f)] private float degreesPerPixel = 0.12f;
        private float yaw, pitch = 10f;
        private Camera view;
        private Material runtimeSky, previousSky;
        private Skybox cameraSky;
        private Material previousCameraSky;
        [Header("Normal framing")]
        [SerializeField] private Vector3 normalShoulderOffset = new Vector3(.68f, .12f, 0f);
        [SerializeField, Min(.1f)] private float normalDistance = 3.35f;
        [SerializeField, Range(15, 110)] private float normalFov = 63f;
        [Header("Aim framing")]
        [SerializeField] private Vector3 aimShoulderOffset = new Vector3(.56f, .08f, 0f);
        [SerializeField, Min(.1f)] private float aimDistance = 2.1f;
        [SerializeField, Range(15, 110)] private float aimFov = 45f;
        [SerializeField, Min(.01f)] private float aimZoomLerpSpeed = 10f;
        [Header("Scenic menu")]
        [SerializeField] private Transform menuCameraAnchor;
        [SerializeField, Min(1)] private float menuFarClip = 2500f;
        [SerializeField, Min(0)] private float menuTerrainDetailDistance = 250f;
        [SerializeField, Min(0)] private float menuTerrainTreeDistance = 1000f;
        private float zoom, oldFarClip, oldDetail, oldTrees, oldFov;
        private bool scenic, oldFog;
        private Terrain scenicTerrain;
        public Transform MenuCameraAnchor { get => menuCameraAnchor; set => menuCameraAnchor = value; }
        public float Sensitivity { get => degreesPerPixel; set => degreesPerPixel = Mathf.Max(.01f, value); }

        public void SetScenicView(bool active)
        {
            if (isActiveAndEnabled && runtimeSky) ApplySky();
            if (scenic == active) return;
            scenic = active;
            if (active)
            {
                oldFog = RenderSettings.fog;
                oldFarClip = view.farClipPlane;
                oldFov = view.fieldOfView;
                scenicTerrain = Terrain.activeTerrain;
                if (scenicTerrain)
                {
                    oldDetail = scenicTerrain.detailObjectDistance;
                    oldTrees = scenicTerrain.treeDistance;
                    scenicTerrain.detailObjectDistance = menuTerrainDetailDistance;
                    scenicTerrain.treeDistance = menuTerrainTreeDistance;
                }
                RenderSettings.fog = false;
                view.farClipPlane = menuFarClip;
                view.fieldOfView = normalFov;
                HoldMenuView();
                return;
            }
            RenderSettings.fog = oldFog;
            if (view)
            {
                view.farClipPlane = oldFarClip;
                view.fieldOfView = oldFov;
            }
            if (scenicTerrain)
            {
                scenicTerrain.detailObjectDistance = oldDetail;
                scenicTerrain.treeDistance = oldTrees;
                scenicTerrain = null;
            }
        }

        private void HoldMenuView()
        {
            if (menuCameraAnchor)
                transform.SetPositionAndRotation(menuCameraAnchor.position, menuCameraAnchor.rotation);
        }

        private void OnDisable() => SetScenicView(false);

        private bool aiming;
        [Header("Melee strike camera")]
        [SerializeField, Min(0.01f)] private float meleeYawBlendTime=0.12f;
        private float strikeYaw,alignTime;
        public void AlignForStrike(Vector3 point)
        {
            Vector3 delta=point-transform.position;
            strikeYaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            alignTime=meleeYawBlendTime;
        }
        public Quaternion PlanarRotation => Quaternion.Euler(0f, yaw, 0f);
        public Vector3 LookDirection => Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
        public void SetAiming(bool active)
        {
            aiming=active;
            if(active) alignTime=0f;
        }

        public void Follow(Transform subject)
        {
            target = subject;
            alignTime=0f;
            yaw = target.eulerAngles.y;
            zoom = 0f;
            if (view && !scenic) view.fieldOfView = normalFov;
            PlaceCamera();
        }

        public void Look(Vector2 mouseDelta)
        {
            if(mouseDelta.sqrMagnitude>0f) alignTime=0f;
            yaw = Mathf.Repeat(yaw + mouseDelta.x * degreesPerPixel, 360f);
            pitch = Mathf.Clamp(pitch - mouseDelta.y * degreesPerPixel, -55f, 70f);
        }

        private void Awake()
        {
            view = GetComponent<Camera>();
            if (MatchManager.Instance) InitializeSky(MatchManager.Config);
            if (target != null) Follow(target);
        }

        private void InitializeSky(SOTRAssetAndBalanceConfigSO config)
        {
            previousSky = RenderSettings.skybox;
            cameraSky = view.GetComponent<Skybox>();
            if (cameraSky) previousCameraSky = cameraSky.material;
            var source = config && config.arenaSkybox ? config.arenaSkybox : previousSky;
            var shader = config && config.panoramaShader
                ? config.panoramaShader : Shader.Find("SOTR/WebGLPanoramicSkybox");
            Texture texture = config ? config.panoramaTexture : null;
            if (!texture && source && source.HasProperty("_MainTex")) texture = source.GetTexture("_MainTex");
            if (!texture && source && source.HasProperty("_Tex")) texture = source.GetTexture("_Tex");

            if (shader && shader.isSupported && texture is Texture2D)
            {
                runtimeSky = new Material(shader) { name = "Arena panorama (runtime)", mainTexture = texture };
                if (source && source.HasProperty("_Tint")) runtimeSky.SetColor("_Tint", source.GetColor("_Tint"));
                if (source && source.HasProperty("_Exposure")) runtimeSky.SetFloat("_Exposure", source.GetFloat("_Exposure"));
                if (source && source.HasProperty("_Rotation")) runtimeSky.SetFloat("_Rotation", source.GetFloat("_Rotation"));
            }
            else
            {
                Debug.LogWarning($"Arena panorama unavailable (shader: {shader}, texture: {texture}). Using scene skybox.", this);
                RenderSettings.skybox = source;
            }
            ApplySky();
        }

        private void ApplySky()
        {
            // URP exposes Background Type through the base Camera's clearFlags.
            var data = view.GetUniversalAdditionalCameraData();
            if (data.renderType != CameraRenderType.Base) data.renderType = CameraRenderType.Base;
            view.clearFlags = CameraClearFlags.Skybox;
            if (runtimeSky) RenderSettings.skybox = runtimeSky;
            if (cameraSky) cameraSky.material = RenderSettings.skybox;
        }

        private void OnDestroy()
        {
            if (cameraSky && cameraSky.material == runtimeSky) cameraSky.material = previousCameraSky;
            if (!runtimeSky) return;
            if (RenderSettings.skybox == runtimeSky) RenderSettings.skybox = previousSky;
            Destroy(runtimeSky);
        }

        private void LateUpdate()
        {
            if (scenic) { HoldMenuView(); return; }
            if (MatchManager.Instance && MatchManager.Instance.State == MatchState.Paused) return;
            if(alignTime>0f)
            {
                yaw=Mathf.LerpAngle(yaw,strikeYaw,Mathf.Clamp01(Time.deltaTime/alignTime));
                alignTime-=Time.deltaTime;
            }
            zoom = Mathf.Lerp(zoom, aiming ? 1f : 0f, 1f - Mathf.Exp(-aimZoomLerpSpeed * Time.deltaTime));
            view.fieldOfView = Mathf.Lerp(normalFov, aimFov, zoom);
            PlaceCamera();
        }

        private void PlaceCamera()
        {
            if (target == null) return;
            Vector3 pivot = target.position + Vector3.up * 1.52f;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 shoulder = Vector3.Lerp(normalShoulderOffset, aimShoulderOffset, zoom);
            Vector3 offset = rotation * (shoulder + Vector3.back * Mathf.Lerp(normalDistance, aimDistance, zoom));
            float distance = offset.magnitude;
            Vector3 direction = offset.normalized;
            if (Physics.SphereCast(pivot, 0.15f, direction, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(target))
                distance = Mathf.Max(0f, hit.distance - 0.04f);
            transform.SetPositionAndRotation(pivot + direction * distance, rotation);
        }
    }
}
