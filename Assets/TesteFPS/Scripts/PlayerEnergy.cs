using System;
using UnityEngine;

namespace TesteFPS
{
    // Reserva única para o dash e os mísseis: gastar com um deixa menos para o outro.
    public class PlayerEnergy : MonoBehaviour
    {
        public static PlayerEnergy Instance { get; private set; }

        public event Action OnDenied; // tentou gastar sem ter

        [SerializeField] private Player player;
        [SerializeField] private float maxEnergy = 100f;
        [Tooltip("Gasto por dash.")]
        [SerializeField] private float dashCost = 25f;
        [Tooltip("Gasto por míssil disparado.")]
        [SerializeField] private float missileCost = 20f;
        [Tooltip("Recarga por segundo.")]
        [SerializeField] private float regenPerSecond = 18f;
        [Tooltip("Espera depois do último gasto para começar a recarregar (s).")]
        [SerializeField] private float regenDelay = 0.7f;

        public float MaxEnergy => maxEnergy + RunStats.ExtraEnergy;
        public float Normalized => energy / MaxEnergy;
        public float DashFraction => Mathf.Max(0.01f, DashCost) / MaxEnergy;
        private float DashCost => dashCost * RunStats.DashCost;
        public bool CanDash => energy >= DashCost;
        public int AffordableMissiles => Mathf.FloorToInt(energy / MissileCost + 0.001f);

        private float MissileCost => missileCost * RunStats.MissileCost;

        private float energy;
        private float lastSpendTime = float.NegativeInfinity;

        private void Awake()
        {
            Instance = this;
            Refill();
        }

        private void OnEnable() => player.DashGate = TryDash;
        private void OnDisable() => player.DashGate = null;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Time.time - lastSpendTime < regenDelay) return;
            bool couldDash = CanDash;
            energy = Mathf.Min(MaxEnergy, energy + regenPerSecond * RunStats.EnergyRegen * Time.deltaTime);
            if (!couldDash && CanDash) TesteAssets.Instance.Play2D(TesteAssets.Instance.weaponReady, 0.25f, 0f, 1.3f);
        }

        public void Refill() => energy = MaxEnergy;
        public void Add(float amount) => energy = Mathf.Min(MaxEnergy, energy + amount);
        public void SpendMissile() => Spend(MissileCost);

        public void Deny()
        {
            TesteAssets.Instance.Play2D(TesteAssets.Instance.denied, 0.5f);
            OnDenied?.Invoke();
        }

        private bool TryDash()
        {
            if (!CanDash)
            {
                Deny();
                return false;
            }
            if (DashCost > 0f) Spend(DashCost);
            return true;
        }

        private void Spend(float amount)
        {
            energy = Mathf.Max(0f, energy - amount);
            lastSpendTime = Time.time;
        }
    }
}
