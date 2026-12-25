using System;
using UnityEngine;

namespace TesteFPS
{
    [DefaultExecutionOrder(120)]
    public class PlayerWeapons : MonoBehaviour
    {
        public event Action OnFired;
        public event Action OnOverheated;

        [Header("Componentes")]
        [SerializeField] private GameInput gameInput;
        [SerializeField] private AimSystem aim;
        [SerializeField] private ThirdPersonCameraController look;
        [Tooltip("Ponta da arma na mão direita do mecha.")]
        [SerializeField] private Transform tpsMuzzle;

        [Header("Arma")]
        // Versão anterior, para comparar: 0.09 s, calor 0.029, dispersão em 0.8 s.
        [Tooltip("Tempo entre tiros (s).")]
        [SerializeField] private float fireInterval = 0.09f;
        [SerializeField] private float damage = 10f;
        [Tooltip("Velocidade da bala (m/s).")]
        [SerializeField] private float bulletSpeed = 150f;

        [Header("Dispersão (graus)")]
        [Tooltip("Sem mirar. Maior = mais tiros errados de longe.")]
        [SerializeField] private float hipSpread = 0.6f;
        [SerializeField] private float aimSpread = 0.15f;
        [Tooltip("Quanto a dispersão cresce segurando o gatilho.")]
        [SerializeField] private float spreadBloom = 0.4f;
        [Tooltip("Tempo atirando até a dispersão chegar ao máximo (s).")]
        [SerializeField] private float bloomTime = 1.6f;

        [Tooltip("Multiplica a dispersão enquanto a trava ainda não fechou.")]
        [SerializeField] private float preLockSpread = 1.4f;

        [Header("Superaquecimento")]
        [Tooltip("Calor por tiro. Em 1 a arma trava.")]
        [SerializeField] private float heatPerShot = 0.029f;
        [Tooltip("Resfriamento por segundo sem atirar.")]
        [SerializeField] private float coolPerSecond = 0.5f;
        [Tooltip("Espera depois do último tiro para começar a esfriar (s).")]
        [SerializeField] private float coolDelay = 0.3f;
        [Tooltip("Tempo travada depois de superaquecer (s).")]
        [SerializeField] private float overheatTime = 2f;

        [Tooltip("Evolução Fornalha: tempo de tiros explosivos ao chegar no limite (s) e raio da explosão (m).")]
        [SerializeField] private float furnaceTime = 3f;
        [SerializeField] private float furnaceRadius = 3f;

        [Header("Recoil (graus por tiro)")]
        [SerializeField] private float recoilPitch = 0.55f;
        [SerializeField] private float recoilYaw = 0.16f;

        // Arma fabricada que está na mão. O rifle padrão multiplica tudo por 1.
        private WeaponData profile;
        private float profilePower = 1f;
        private static PlayerWeapons instance;
        public static float Headshot => instance == null || instance.profile == null ? 1f : instance.profile.headshot;
        public WeaponData Profile => profile;
        public bool IsMelee => profile != null && profile.IsMelee;
        private MeleeCombat melee;
        private static Enemy streakTarget;
        private static int streakCount;

        // Acertos seguidos no mesmo alvo: cada um soma mais um pouco, até seis.
        public static float Streak(Enemy enemy, float bonus)
        {
            streakCount = enemy == streakTarget ? Mathf.Min(6, streakCount + 1) : 0;
            streakTarget = enemy;
            return 1f + bonus * streakCount;
        }

        public static bool PullsSouls => instance != null && instance.profile != null && instance.profile.pullsSouls;

        private void Awake()
        {
            instance = this;
            Loadout loadout = Loadout.Equipped;
            profile = GameSession.InTraining ? ItemCatalog.Instance.starter : loadout.WeaponData;
            profilePower = GameSession.InTraining ? 1f : loadout.WeaponPower;
            melee = GetComponent<MeleeCombat>();
            streakTarget = null;
        }

        private void Start()
        {
            Player.Instance.AttackGate = IsAttacking;
            if (profile.shots.Length > 0) TesteAssets.Instance.AddWeaponSounds(profile.shots);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // Peça lendária de Asas: planando, a cadência sobe 15%.
        private static float GlideScale => LoadoutPerks.Has(Perk.PlaneioDeAssalto) && Player.Instance.IsHovering ? 1f / 1.15f : 1f;

        public float BulletSpeed => bulletSpeed;
        private const float ShortestInterval = 0.06f; // mais rápido que isto o jogo não acompanharia
        private float WantedInterval => fireInterval * profile.interval * GlideScale * RunStats.FireInterval * Protocols.IntervalScale / (1f + profile.heatHaste * (IsMelee ? 0f : Temperature));
        public float FireInterval => Mathf.Max(ShortestInterval, WantedInterval);
        // A cadência que passaria do limite vira dano, para nenhuma melhoria ser jogada fora.
        public float Damage => damage * profile.damage * profilePower * RunStats.Damage * RunStats.RifleDamage * (FireInterval / WantedInterval);
        public float HeatPerShot => heatPerShot * profile.heat * RunStats.HeatPerShot;
        public float Heat { get; private set; } // 0 a 1, usado pela retícula
        public float Temperature { get; private set; } // 0 a 1. Em 1 superaquece
        public bool IsOverheated { get; private set; }
        public bool IsFurnace => Time.time < furnaceUntil || (RunStats.Furnace && RunStats.NoOverheat && Temperature >= 1f);
        public float LastFireTime { get; private set; } = float.NegativeInfinity;

        private float cooldown;
        private int burstLeft; // armas de rajada: tiros que ainda vão sair deste aperto
        private const float BurstGap = 0.055f; // s
        private float alarmTimer;
        private float furnaceUntil = float.NegativeInfinity;
        private bool furnaceOn;

        private void LateUpdate()
        {
            if (IsMelee)
            {
                Temperature = melee.Momentum; // o mostrador da arma passa a contar o ímpeto
                return;
            }
            cooldown -= Time.deltaTime;
            bool firing = gameInput.FireHeld && !PlayerHealth.IsDead && !IsOverheated;
            UpdateTemperature();
            Heat = Mathf.MoveTowards(Heat, firing ? 1f : 0f, Time.deltaTime / (firing ? bloomTime : 0.3f));
            if (IsOverheated || PlayerHealth.IsDead) burstLeft = 0;
            if (cooldown > 0f || (!firing && burstLeft <= 0)) return;
            if (Mathf.Abs(Mathf.DeltaAngle(Player.Instance.transform.eulerAngles.y, Camera.main.transform.eulerAngles.y)) > MaxShotAngle) return; // ainda virando para a mira
            if (burstLeft <= 0) burstLeft = profile.burst;
            burstLeft--;
            cooldown = burstLeft > 0 ? BurstGap : FireInterval;
            Fire();
        }

        public void CoolDown()
        {
            if (IsMelee) return;
            Temperature = 0f;
            IsOverheated = false;
            furnaceOn = false;
            furnaceUntil = float.NegativeInfinity;
        }

        public void ReduceHeat(float amount)
        {
            if (!IsOverheated && !furnaceOn && !IsMelee) Temperature = Mathf.Max(0f, Temperature - amount);
        }

        private void UpdateTemperature()
        {
            if (furnaceOn) // três segundos no limite e só então a arma trava
            {
                if (Time.time < furnaceUntil) return;
                furnaceOn = false;
                Overheat();
                return;
            }
            if (IsOverheated)
            {
                Temperature -= Time.deltaTime / overheatTime;
                if (Temperature <= 0f)
                {
                    CoolDown();
                    TesteAssets.Instance.Play2D(TesteAssets.Instance.weaponReady, 0.6f, 0f);
                }
                return;
            }

            // Armas lentas só esfriam depois de passar da vez do próximo tiro. Sem isto elas nunca esquentariam.
            if (Time.time - LastFireTime > Mathf.Max(coolDelay, FireInterval + 0.1f)) Temperature = Mathf.Max(0f, Temperature - coolPerSecond * RunStats.Cooling * Time.deltaTime);

            // Bip cada vez mais rápido perto do limite.
            alarmTimer -= Time.deltaTime;
            if (Temperature < 0.7f || Time.time - LastFireTime > coolDelay || alarmTimer > 0f) return;
            alarmTimer = Mathf.Lerp(0.28f, 0.1f, Mathf.InverseLerp(0.7f, 1f, Temperature));
            TesteAssets.Instance.Play2D(TesteAssets.Instance.heatWarning, 0.5f, 0f);
        }

        private void AddHeat()
        {
            if (furnaceOn || HeatPerShot <= 0f) return; // powerup Dissipador
            Temperature += HeatPerShot;
            if (Temperature < 1f) return;
            Temperature = 1f;
            if (RunStats.NoOverheat)
            {
                PlayerHealth.Instance.Pay(0.5f);
                return;
            }
            if (RunStats.Furnace)
            {
                furnaceOn = true;
                furnaceUntil = Time.time + furnaceTime;
                TesteAssets.Instance.Play2D(TesteAssets.Instance.overheat, 0.5f, 0f, 1.4f);
                return;
            }
            Overheat();
        }

        private void Overheat()
        {
            Temperature = 1f;
            IsOverheated = true;
            TesteAssets.Instance.Play2D(TesteAssets.Instance.overheat, 0.8f, 0f);
            CameraFeel.Instance.Shake(0.35f);
            CameraFeel.Instance.Rumble(0.3f, 0.7f, 0.25f);
            OnOverheated?.Invoke();
        }

        private const float MaxShotAngle = 60f; // de costas para a mira, o tiro atravessaria o próprio mecha (graus)
        private const float FaceHold = 0.9f; // depois do último tiro, o mecha continua virado para a mira (s)

        // O Player pergunta se deve virar para onde a câmera olha.
        private bool IsAttacking() => !PlayerHealth.IsDead && (gameInput.FireHeld || gameInput.AimHeld || gameInput.MissileHeld || Time.time - LastFireTime < FaceHold);

        // Golpe corpo a corpo: tremor, mas sem cápsula nem clarão de cano.
        public void NotifySwing(float strength)
        {
            LastFireTime = Time.time;
            CameraFeel.Instance.Shake(0.12f * strength);
            CameraFeel.Instance.Rumble(0.15f * strength, 0.3f, 0.08f);
        }

        private void Fire()
        {
            Transform muzzle = tpsMuzzle;
            Vector3 origin = muzzle.position;

            // Antecipação: mira onde o inimigo vai estar quando a bala chegar.
            Vector3 point = aim.AimPoint;
            point += aim.TargetVelocity * (Vector3.Distance(origin, point) / bulletSpeed);

            float spread = aim.IsAiming ? aimSpread : hipSpread + spreadBloom * Heat;
            if (aim.AutoTarget != null && !aim.IsLocked) spread *= preLockSpread;
            Quaternion direction = Quaternion.LookRotation(point - origin), rotation = direction;

            TesteAssets assets = TesteAssets.Instance;
            bool twin = UnityEngine.Random.value < RunStats.DoubleShot;
            bool explosive = UnityEngine.Random.value < RunStats.ExplosiveShot;
            float cone = profile.cone + (twin ? 0.8f : 0f); // abre um pouco, para as duas balas não irem coladas
            bool rebound = RunController.IsRunning && RunController.Instance.Progress.Has(UpgradeKind.Rebote);
            for (int i = 0; i < profile.pellets * (twin ? 2 : 1); i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * (spread * profile.spread + cone);
                rotation = direction * Quaternion.Euler(offset.y, offset.x, 0f);
                Projectile bullet = assets.Get(assets.playerBullet, origin, rotation);
                bullet.Launch(assets.playerBullet, rotation * Vector3.forward * bulletSpeed, Damage, RunStats.Pierce + profile.pierce);
                bullet.SetTrail(profile.trailScale);
                if (profile.range > 0f) bullet.SetRange(profile.range);
                if (RunController.IsRunning)
                {
                    float blast = IsFurnace ? furnaceRadius : explosive && i == 0 ? 3f : 0f;
                    bullet.SetSpecial((rebound ? 1 : 0) + RunStats.Bounces + profile.bounces, Mathf.Max(blast, profile.blast) * RunStats.BlastRadius);
                    bullet.SetRules(profile.chain, profile.homing, profile.streak);
                }
            }

            GameObject flash = assets.Vfx(assets.muzzleFlash, muzzle.position, muzzle.rotation, 0.9f * profile.flashScale * Mathf.Lerp(0.5f, 1f, CameraFeel.Instance.EffectScale), 0.12f, muzzle);
            foreach (Transform part in flash.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = muzzle.gameObject.layer;
            // Quente, o som sobe um pouco de tom.
            assets.Play2D(profile.shots.Length > 0 ? profile.shots : assets.shot, profile.shotVolume, 0.05f, profile.pitch * (1f + 0.08f * Mathf.InverseLerp(0.7f, 1f, Temperature)));

            float steady = (aim.IsAiming ? 0.6f : 1f) * profile.recoil;
            look.AddRecoil(recoilPitch * steady, UnityEngine.Random.Range(-recoilYaw, recoilYaw) * steady);
            CameraFeel.Instance.Shake(0.06f, -(rotation * Vector3.forward));
            CameraFeel.Instance.Rumble(0.08f, 0.25f, 0.05f);
            LastFireTime = Time.time;
            OnFired?.Invoke();
            AddHeat();
        }
    }
}
