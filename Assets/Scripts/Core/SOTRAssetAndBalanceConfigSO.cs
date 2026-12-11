using UnityEngine;
namespace SOTR
{
    [CreateAssetMenu(menuName="SOTR/Arena assets and balance")]
    public sealed class SOTRAssetAndBalanceConfigSO : ScriptableObject
    {
        [Header("Tributes")]
        [SerializeField] public GameObject playerVisualPrefab, botVisualPrefab;
        [SerializeField] public RuntimeAnimatorController animatorController;
        [Header("Equipment models")]
        [SerializeField] public GameObject daggerVisualPrefab, tridentVisualPrefab, axeVisualPrefab, bowVisualPrefab, arrowVisualPrefab, medkitVisualPrefab;
        [Header("Arena sky (360 panorama)")]
        [SerializeField] public Material arenaSkybox;
        [SerializeField] public Texture2D panoramaTexture;
        [SerializeField] public Shader panoramaShader;
        [Header("Arena scenery")]
        [SerializeField] public GameObject cornucopiaPrefab;
        [SerializeField] public GameObject[] treePrefabs, rockPrefabs, pillarPrefabs, flowerPrefabs;
        [Header("Weapon balance assets (Dagger, Trident, Axe, Bow)")]
        [SerializeField] public WeaponConfigSO[] weapons = new WeaponConfigSO[4];
        [SerializeField,Min(1)] public int axeBundle=2;
        [Header("Health and stamina")]
        [SerializeField,Min(1)] public int playerHP=100, botHP=100, stamina=100;
        [SerializeField,Min(0)] public float dodgeCost=12f;
        [Header("Unarmed")]
        [SerializeField,Min(0)] public float unarmedSpeedBonus=0.1f;
        [SerializeField,Min(1)] public int punchMin=5, punchMax=15;
        [Header("Medicine")]
        [SerializeField,Min(0.1f)] public float healSeconds=2f;
        [SerializeField,Min(1)] public int healAmount=40;
        [Header("District personas")]
        [SerializeField,Range(0,1)] public float careerBerserkChance=0.78f, outerBerserkChance=0.28f;
        [Header("Audio")]
        [SerializeField] public SoundBankSO soundBank;
        public GameObject Model(WeaponKind kind) => kind switch {
            WeaponKind.Dagger=>daggerVisualPrefab, WeaponKind.Trident=>tridentVisualPrefab,
            WeaponKind.Axe=>axeVisualPrefab, _=>bowVisualPrefab };
    }
}
