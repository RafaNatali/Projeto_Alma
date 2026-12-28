using System;
using UnityEngine;

namespace TesteFPS
{
    // Alerta da Sombra: só os erros do jogador enchem o medidor (0 a 100).
    // Cheio, o céu escurece e as Sombras atacam até ele abater a cota ou destruir a âncora.
    public class ShadowAlert : MonoBehaviour
    {
        public static ShadowAlert Instance { get; private set; }

        public event Action<string, int> OnMistake; // o que foi, pontos que somou

        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;
        [SerializeField] private CampDirector camps;
        [Tooltip("Violeta: cor reservada para as Sombras.")]
        [SerializeField] private Color color = new Color(0.68f, 0.42f, 1f);

        [Header("Pontos de cada erro (de 100)")]
        [Tooltip("Golpe com esta força ou mais conta. O contato de um drone tira 5 e não conta.")]
        [SerializeField] private float strongHit = 10f;
        [SerializeField] private int hitPoints = 8;
        [SerializeField] private int overheatPoints = 12;
        [Tooltip("Apertar mísseis ou dash sem ter.")]
        [SerializeField] private int deniedPoints = 4;
        [SerializeField] private int abandonPoints = 25;
        [Tooltip("Erro a menos disto do anterior vale o dobro (s).")]
        [SerializeField] private float doubleTime = 5f;
        [Tooltip("Sem errar, cai 1 ponto a cada tanto (s).")]
        [SerializeField] private float calmTime = 5f;

        [Header("Ataque")]
        [SerializeField] private Enemy[] shadows;
        [Tooltip("Abates que encerram o ataque.")]
        [SerializeField] private int quota = 30;
        [SerializeField] private int maxAlive = 24;
        [Tooltip("Quantas chegam juntas, e o tempo entre os grupos (s).")]
        [SerializeField] private int group = 4;
        [SerializeField] private float groupInterval = 1.5f;
        [Tooltip("Distância do jogador em que caem (m): mínima e máxima.")]
        [SerializeField] private Vector2 dropDistance = new Vector2(18f, 34f);
        [SerializeField] private ShadowAnchor anchorPrefab;
        [Tooltip("Distância do jogador em que a âncora aparece (m): mínima e máxima.")]
        [SerializeField] private Vector2 anchorDistance = new Vector2(45f, 90f);
        [Tooltip("Tempo para o céu escurecer e clarear (s).")]
        [SerializeField] private float skyTime = 3f;

        public Color Color => color;
        public float Value { get; private set; } // 0 a 100
        public bool IsAttacking { get; private set; }
        public int Killed { get; private set; }
        public int Quota => quota;
        public ShadowAnchor Anchor { get; private set; }

        private RunController run;
        private float lastMistake = float.NegativeInfinity;
        private float calmTimer, groupTimer;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (PlayerHealth.Instance != null) PlayerHealth.Instance.OnHit -= Player_Hit;
            if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.OnDenied -= Energy_Denied;
            if (missiles != null) missiles.OnNotReady -= Missiles_NotReady;
            if (weapons != null) weapons.OnOverheated -= Weapons_Overheated;
        }

        private void Start()
        {
            run = RunController.Instance;
            PlayerHealth.Instance.OnHit += Player_Hit;
            PlayerEnergy.Instance.OnDenied += Energy_Denied;
            missiles.OnNotReady += Missiles_NotReady;
            weapons.OnOverheated += Weapons_Overheated;
            foreach (Camp camp in camps.Camps) camp.OnAbandoned += Camp_Abandoned;
        }

        private void OnEnable() => Enemy.OnAnyDamaged += Enemy_Damaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= Enemy_Damaged;

        // ---- Erros ----

        private void Player_Hit(float force)
        {
            if (force >= strongHit) AddMistake("GOLPE FORTE", hitPoints);
        }

        private void Weapons_Overheated() => AddMistake("SUPERAQUECEU", overheatPoints);
        private void Missiles_NotReady() => AddMistake("SEM MÍSSEIS", deniedPoints);
        private void Energy_Denied() => AddMistake("SEM ENERGIA", deniedPoints);
        private void Camp_Abandoned(Camp camp) => AddMistake("ABANDONO", abandonPoints);

        private void AddMistake(string label, int points)
        {
            // Durante o ataque e na luta com o chefe final, errar não soma.
            if (IsAttacking || PlayerHealth.IsDead || run.IsFinalBoss || run.Current != RunController.State.EmCombate) return;
            if (Time.time - lastMistake < doubleTime) points *= 2;
            lastMistake = Time.time;
            calmTimer = 0f;
            Value = Mathf.Min(100f, Value + points);
            OnMistake?.Invoke(label, points);
            if (Value >= 100f) BeginAttack();
        }

        // ---- Ataque ----

        private void BeginAttack()
        {
            IsAttacking = true;
            Killed = 0;
            groupTimer = 0f;
            ArenaDirector.Instance.SetShadowSky(true, skyTime);
            HordeSounds.Instance.shadowArrives.Play();
            if (ArenaDirector.Instance.FindFreeSpot(anchorDistance.x, anchorDistance.y, out Vector3 point))
            {
                Anchor = TesteAssets.Instance.Get(anchorPrefab, point, Quaternion.identity);
                Anchor.Spawn(anchorPrefab.gameObject);
                Anchor.Squad = this;
                HordeVfx.Play(HordeVfx.Instance.shadowBorn, Anchor.Center, 2.5f, 1.4f);
            }
            run.Notify("ALERTA DA SOMBRA: ABATA " + quota + (Anchor != null ? " OU DESTRUA A ÂNCORA" : ""), true);
        }

        private void Update()
        {
            if (run.Current != RunController.State.EmCombate || PlayerHealth.IsDead) return;
            if (!IsAttacking)
            {
                calmTimer += Time.deltaTime;
                if (calmTimer < calmTime) return;
                calmTimer = 0f;
                Value = Mathf.Max(0f, Value - 1f);
                return;
            }
            groupTimer -= Time.deltaTime;
            if (groupTimer > 0f || Enemy.CountSquad(this) >= maxAlive) return;
            groupTimer = groupInterval;
            for (int i = 0; i < group; i++)
                run.Waves.SpawnAround(shadows[UnityEngine.Random.Range(0, shadows.Length)], Player.Instance.transform.position, dropDistance.x, dropDistance.y, this);
        }

        private void Enemy_Damaged(EnemyHit hit)
        {
            if (!IsAttacking || !hit.died || (object)this != hit.enemy.Squad) return;
            if (hit.enemy == Anchor) Solve("ÂNCORA DESTRUÍDA");
            else if (++Killed >= quota) Solve("SOMBRAS ABATIDAS");
        }

        private void Solve(string how)
        {
            IsAttacking = false;
            Value = 0f;
            calmTimer = 0f;
            Anchor = null;
            solved = true;
            ArenaDirector.Instance.SetShadowSky(false, skyTime);
            run.Notify(how + ": ESCOLHA UM BÔNUS");
            run.Progress.AddDeposit(); // a mesma escolha de bônus da jazida
        }

        private bool solved;

        // Quem sobrou some no fim do quadro: o golpe que encerrou o ataque ainda está sendo contado.
        private void LateUpdate()
        {
            if (!solved) return;
            solved = false;
            Enemy.DissolveSquad(this);
        }
    }
}
