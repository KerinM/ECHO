using System;
using UnityEngine;

namespace Echo.Player
{
    [DisallowMultipleComponent, DefaultExecutionOrder(-30)]
    public sealed class PlayerVitals : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(1f)] private float maxStamina = 100f;
        [SerializeField, Min(0f)] private float sprintDrain = 18f;
        [SerializeField, Min(0f)] private float staminaRecovery = 22f;
        [SerializeField, Min(0f)] private float recoveryDelay = 1f;
        [SerializeField, Min(0f)] private float damageGrace = 0.8f;
        [SerializeField, Min(0f)] private float healthRecoveryDelay = 2f;
        [SerializeField, Min(0f)] private float healthRecoveryRate = 12f;
        public event Action<float, float> HealthChanged;
        public event Action<float, float> StaminaChanged;
        public event Action Died;
        public float Health { get; private set; }
        public float Stamina { get; private set; }
        public float MaxHealth => maxHealth;
        public float MaxStamina => maxStamina;
        public bool IsDead => Health <= 0f;
        public bool CanSprint => !IsDead && !exhausted && Stamina > 0f;
        public float HealthRecoveryRemaining => Mathf.Max(0f, lastDamageTime + healthRecoveryDelay - Time.time);
        public bool IsRegeneratingHealth => !IsDead && Health < maxHealth && HealthRecoveryRemaining <= 0f;
        private bool sprinting;
        private bool exhausted;
        private bool invulnerable;
        private float nextRecovery;
        private float nextDamage;
        private float lastDamageTime = float.NegativeInfinity;

        private void Awake()
        {
            if (player == null)
            {
                Debug.LogError("PlayerVitals: falta PlayerController.", this);
                enabled = false;
                return;
            }
            Health = maxHealth;
            Stamina = maxStamina;
        }

        private void Update()
        {
            if (IsDead) return;
            if (sprinting && player.IsControlEnabled) SpendSprint(Time.deltaTime);
            else if (Time.time >= nextRecovery)
                SetStamina(Mathf.Min(maxStamina, Stamina + staminaRecovery * Time.deltaTime));
            if (IsRegeneratingHealth) Heal(healthRecoveryRate * Time.deltaTime);
        }

        private void SpendSprint(float delta)
        {
            SetStamina(Mathf.Max(0f, Stamina - sprintDrain * delta));
            nextRecovery = Time.time + recoveryDelay;
            if (Stamina <= 0f) exhausted = true;
        }

        public void SetSprinting(bool value) => sprinting = value;
        public bool CollectHealth(float amount)
        {
            if(IsDead || amount<=0 || Health>=maxHealth || !player.IsControlEnabled)return false;
            Health=Mathf.Min(maxHealth,Health+amount);HealthChanged?.Invoke(Health,maxHealth);return true;
        }
        public bool CollectEnergy(float amount)
        {
            if(IsDead || amount<=0 || Stamina>=maxStamina || !player.IsControlEnabled)return false;
            SetStamina(Mathf.Min(maxStamina,Stamina+amount));return true;
        }
        public void SetInvulnerable(bool value) => invulnerable = value;

        public bool TrySpendStamina(float amount)
        {
            if (!enabled || IsDead || amount < 0f || Stamina < amount) return false;
            SetStamina(Stamina - amount);
            if (Stamina <= 0f) exhausted = true;
            nextRecovery = Time.time + recoveryDelay;
            return true;
        }

        public bool ApplyDamage(float amount)
        {
            if (!enabled || IsDead || invulnerable || !player.IsControlEnabled ||
                amount <= 0f || Time.time < nextDamage) return false;
            nextDamage = Time.time + damageGrace;
            lastDamageTime = Time.time;
            Health = Mathf.Max(0f, Health - amount);
            HealthChanged?.Invoke(Health, maxHealth);
            if (IsDead)
            {
                sprinting = false;
                Died?.Invoke();
            }
            return true;
        }

        public void Heal(float amount)
        {
            if (!enabled || IsDead || invulnerable || !player.IsControlEnabled ||
                amount <= 0f || Health >= maxHealth || HealthRecoveryRemaining > 0f) return;
            Health = Mathf.Min(maxHealth, Health + amount);
            HealthChanged?.Invoke(Health, maxHealth);
        }

        public void RestoreAll()
        {
            Health = maxHealth;
            sprinting = false;
            exhausted = false;
            SetStamina(maxStamina);
            nextDamage = Time.time + 1.5f;
            nextRecovery = Time.time;
            lastDamageTime = float.NegativeInfinity;
            HealthChanged?.Invoke(Health, maxHealth);
        }

        private void SetStamina(float value)
        {
            if (Mathf.Approximately(value, Stamina)) return;
            Stamina = value;
            if (Stamina >= maxStamina * 0.25f) exhausted = false;
            StaminaChanged?.Invoke(Stamina, maxStamina);
        }
    }
}
