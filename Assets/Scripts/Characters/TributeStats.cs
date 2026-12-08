using System;
using UnityEngine;

namespace SOTR
{
    [DisallowMultipleComponent]
    public sealed class TributeStats : MonoBehaviour
    {
        public const int MaxHealth = 100;
        public const float MaxStamina = 100f;
        private const float SprintDrain = 20f;
        private const float StaminaRecovery = 16f;
        private const float ExhaustionRecoveryThreshold = 30f;

        [SerializeField, Range(1, MaxHealth)] private int health = MaxHealth;
        private float stamina = MaxStamina;

        public int HealthLimit { get; private set; } = MaxHealth;
        public float StaminaLimit { get; private set; } = MaxStamina;
        public void Initialize(int hp, float energy)
        {
            health = HealthLimit = hp;
            stamina = StaminaLimit = energy;
            IsExhausted=false;
            HealthChanged?.Invoke(health);
            StaminaChanged?.Invoke(stamina);
            ExhaustionChanged?.Invoke(false);
        }
        public bool Spend(float cost)
        {
            if (stamina < cost || IsExhausted) return false;
            stamina -= cost;
            if (stamina <= 0f) { IsExhausted = true; ExhaustionChanged?.Invoke(true); }
            StaminaChanged?.Invoke(stamina);
            return true;
        }
        public int Health => health;
        public float Stamina => stamina;
        public bool IsAlive => health > 0;
        public bool IsExhausted { get; private set; }

        public event Action<int> HealthChanged;
        public event Action<float> StaminaChanged;
        public event Action<bool> ExhaustionChanged;
        public event Action Died;

        public void Damage(int amount)
        {
            if (!IsAlive || amount <= 0) return;
            health -= Mathf.Min(amount, health);
            HealthChanged?.Invoke(health);
            if (!IsAlive) Died?.Invoke();
        }

        public void Heal(int amount)
        {
            if (!IsAlive || amount <= 0 || health == HealthLimit) return;
            health += Mathf.Min(amount, HealthLimit - health);
            HealthChanged?.Invoke(health);
        }

        public void TickStamina(bool sprinting, float deltaTime)
        {
            if (!IsAlive || deltaTime <= 0f) return;
            float rate = sprinting && !IsExhausted ? -SprintDrain : StaminaRecovery;
            float next = Mathf.Clamp(stamina + rate * deltaTime, 0f, StaminaLimit);
            if (next == stamina) return;
            stamina = next;
            bool exhausted = stamina <= 0f || (IsExhausted && stamina < Mathf.Min(StaminaLimit, ExhaustionRecoveryThreshold));
            bool changed = exhausted != IsExhausted;
            IsExhausted = exhausted;
            StaminaChanged?.Invoke(stamina);
            if (changed) ExhaustionChanged?.Invoke(exhausted);
        }
    }
}
