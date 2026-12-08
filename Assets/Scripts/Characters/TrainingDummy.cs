using UnityEngine;

namespace SOTR
{
    [RequireComponent(typeof(TributeStats))]
    public sealed class TrainingDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] private TextMesh healthLabel;
        [SerializeField] private TextMesh damageLabel;
        [SerializeField] private string rangeLabel;
        private TributeStats stats;
        private TributeVisualBridge visuals;
        private Vector3 damageOrigin;
        private float damageTime;
        public bool IsAlive => stats.IsAlive;

        public void SetLabels(TextMesh health, TextMesh damage, string distance = "")
        {
            healthLabel = health;
            damageLabel = damage;
            rangeLabel = distance;
        }

        private void Awake()
        {
            stats = GetComponent<TributeStats>();
            visuals = GetComponentInChildren<TributeVisualBridge>();
            damageOrigin = damageLabel.transform.localPosition;
            damageLabel.gameObject.SetActive(false);
            ShowHealth(stats.Health);
        }

        private void OnEnable() => stats.HealthChanged += ShowHealth;
        private void OnDisable() => stats.HealthChanged -= ShowHealth;

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || !IsAlive) return;
            int before = stats.Health;
            stats.Damage(amount);
            damageLabel.text = $"-{before - stats.Health}";
            damageLabel.transform.localPosition = damageOrigin;
            damageLabel.gameObject.SetActive(true);
            damageTime = 0.8f;
            visuals?.FlashHit();
        }

        private void ShowHealth(int hp)
        {
            string prefix = string.IsNullOrEmpty(rangeLabel) ? "" : rangeLabel + "   ";
            healthLabel.text = $"{prefix}{hp} / {TributeStats.MaxHealth} HP";
        }

        private void LateUpdate()
        {
            Camera view = Camera.main;
            if (view != null) healthLabel.transform.rotation = view.transform.rotation;
            if (damageTime <= 0f) return;
            damageTime -= Time.deltaTime;
            damageLabel.transform.rotation = healthLabel.transform.rotation;
            damageLabel.transform.localPosition = damageOrigin + Vector3.up * (0.8f - damageTime) * 0.65f;
            if (damageTime <= 0f) damageLabel.gameObject.SetActive(false);
        }
    }
}
