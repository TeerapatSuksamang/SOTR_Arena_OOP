using System.Collections.Generic;
using UnityEngine;

namespace SOTR
{
    public sealed class ArenaLootSpawner : MonoBehaviour
    {
        [Header("Runtime ground pickups")]
        [SerializeField, Min(0f)] private float pickupHoverHeight = 0.35f;
        [SerializeField, Min(1f)] private float pickupProbeHeight = 150f;
        [SerializeField] private LayerMask pickupSurfaceLayers = Physics.DefaultRaycastLayers;
        [SerializeField] private Vector3 pickupDisplayTilt = new Vector3(12f, 20f, 8f);

        [Header("Pickup & Projectile Scales")]
        [SerializeField, Min(0.1f)] private float weaponPickupScale = 1.3f;
        [SerializeField, Min(0.1f)] private float medkitPickupScale = 1.25f;
        [SerializeField, Min(0.1f)] private float arrowPickupScale = 1.85f;
        [SerializeField, Min(0.1f)] private float shotArrowScale = 1.75f;
        [SerializeField, Min(0.1f)] private float thrownAxeScale = 1.25f;

        public float ShotArrowScale => shotArrowScale;
        public float ThrownAxeScale => thrownAxeScale;

        private readonly List<PickupItemBase> sceneItems = new List<PickupItemBase>();

        private void Awake()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var item in root.GetComponentsInChildren<PickupItemBase>(true))
                    if (!item.IsRoundLoot && (item.IsManualScenePickup || item.isActiveAndEnabled)) sceneItems.Add(item);
        }

        internal void HidePickups()
        {
            foreach (var item in new List<PickupItemBase>(PickupItemBase.Available))
            {
                if (!item || item.gameObject.scene != gameObject.scene) continue;
                item.gameObject.SetActive(false);
                if (item.IsRoundLoot && !item.IsManualScenePickup) Destroy(item.gameObject);
            }
        }

        internal void ResetPickups(SOTRAssetAndBalanceConfigSO config)
        {
            HidePickups();
            foreach (var item in sceneItems)
            {
                if (!item) continue;
                if (item.IsManualScenePickup) item.RestorePlacement();
                else item.gameObject.SetActive(true);
            }
            Populate(config);
        }

        public static void PlacePickup(PickupItemBase item, Vector3 requested)
        {
            var settings = MatchManager.Instance ? MatchManager.Instance.GetComponent<ArenaLootSpawner>() : null;
            float height = settings ? settings.pickupProbeHeight : 150f;
            int mask = settings ? settings.pickupSurfaceLayers.value : Physics.DefaultRaycastLayers;
            Vector3 origin = requested + Vector3.up * height;
            Vector3 surface = requested;
            float nearest = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(origin, Vector3.down, height * 2f, mask, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= nearest || hit.normal.y <= 0f || hit.collider.GetComponentInParent<TributeCharacter>() ||
                    hit.collider.GetComponentInParent<PickupItemBase>()) continue;
                nearest = hit.distance;
                surface = hit.point;
            }
            item.IsRoundLoot = !item.IsManualScenePickup;
            if (item.IsManualScenePickup)
            {
                item.transform.position = surface + Vector3.up * (settings ? settings.pickupHoverHeight : .35f);
                return;
            }
            item.SetDisplaySurface(surface, settings ? settings.pickupHoverHeight : 0.35f,
                settings ? settings.pickupDisplayTilt : new Vector3(12f, 20f, 8f));

            if (!(item is SupplyPickup))
            {
                float wScale = settings ? settings.weaponPickupScale : 1.3f;
                item.transform.localScale = Vector3.one * wScale;
            }
        }

        public static void Supply(Vector3 position, bool arrows, int count)
        {
            if (count <= 0) return;
            var settings = MatchManager.Instance ? MatchManager.Instance.GetComponent<ArenaLootSpawner>() : null;
            var obj = new GameObject(arrows ? "Arrow pack" : "Medkit");
            var pickup = obj.AddComponent<SupplyPickup>();
            PlacePickup(pickup, position);
            pickup.Configure(arrows, count);

            float sScale = arrows
                ? (settings ? settings.arrowPickupScale : 1.85f)
                : (settings ? settings.medkitPickupScale : 1.25f);
            obj.transform.localScale = Vector3.one * sScale;
        }

        public void Populate(SOTRAssetAndBalanceConfigSO config)
        {
            for (int zone = 0; zone < 3; zone++)
            {
                int count = zone == 0 ? 28 : zone == 1 ? 20 : 12;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + Random.value) * 360f / count;
                    float radius = zone == 0 ? Random.Range(5f, 15f) : zone == 1 ? Random.Range(20f, 55f) : Random.Range(60f, 100f);
                    Vector3 spot = Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
                    int pick = zone == 0 ? 1 + i % 5 : zone == 1 ? Random.Range(0, 6) : i % 3 == 0 ? 0 : 4 + i % 2;
                    if (pick >= 4) { Supply(spot, pick == 4, pick == 4 ? 8 : 1); continue; }
                    var weapon = config.weapons[pick];
                    WeaponPickup.Spawn(weapon, pick == 2 ? config.axeBundle : 1, spot);
                    if (pick == 3) Supply(spot + Vector3.right * 0.65f, true, 8);
                }
            }
        }
    }
}
