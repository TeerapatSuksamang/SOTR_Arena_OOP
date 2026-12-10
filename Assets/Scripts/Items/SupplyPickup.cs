using UnityEngine;

namespace SOTR
{
    public sealed class SupplyPickup : PickupItemBase
    {
        [SerializeField] private bool arrowPack = true;
        [SerializeField, Min(1)] private int quantity = 6;

        private bool placedArrows;
        private int placedQuantity;

        protected override void CacheContents()
        {
            placedArrows = arrowPack;
            placedQuantity = quantity;
        }

        protected override void RestoreContents() => Configure(placedArrows, placedQuantity);

        public void Configure(bool arrows, int count)
        {
            arrowPack = arrows;
            quantity = Mathf.Max(1, count);
        }

        protected override bool Collect(TributeInventory inventory)
        {
            if (arrowPack) inventory.AddArrows(quantity);
            else inventory.AddMedkits(quantity);
            return true;
        }

        public bool IsArrows => arrowPack;
        private void Start()
        {
            BuildVisuals();
            LiftSpawnedVisuals();
        }

        private void BuildVisuals()
        {
            if (!arrowPack && MatchManager.Config?.medkitVisualPrefab != null) { WeaponVisuals.Attach(transform,MatchManager.Config.medkitVisualPrefab); return; }
            if (arrowPack)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Transform shaft = new GameObject("Arrow").transform;
                    shaft.SetParent(transform, false);
                    shaft.localPosition = Vector3.right * (0.08f * i);
                    WeaponVisuals.Arrow(shaft);
                }
                return;
            }
            WeaponVisuals.Box(transform, Vector3.zero, new Vector3(0.45f, 0.3f, 0.22f), new Color(0.78f, 0.18f, 0.13f));
            WeaponVisuals.Box(transform, Vector3.up * 0.16f, new Vector3(0.22f, 0.02f, 0.06f), Color.white);
            WeaponVisuals.Box(transform, Vector3.up * 0.16f, new Vector3(0.06f, 0.02f, 0.16f), Color.white);
        }
    }
}
