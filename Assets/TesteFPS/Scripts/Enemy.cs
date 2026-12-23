using System;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // O que aconteceu em cada acerto. Quem mostra número, marcador ou som lê daqui.
    public struct EnemyHit
    {
        public Enemy enemy;
        public float amount;
        public Vector3 point;
        public bool critical;
        public DamageSource source;
        public bool fromMissile => source == DamageSource.Missil;
        public bool automatic => source >= DamageSource.Torreta;
        public bool died;
    }

    // Drone de teste: persegue o jogador; o tipo atirador para longe e dispara.
    public class Enemy : MonoBehaviour, IDamageable
    {
        public static readonly List<Enemy> Active = new List<Enemy>(); // vivos
        private static readonly List<Enemy> dyingNow = new List<Enemy>(); // caindo ou soltando faíscas
        public static event Action<EnemyHit> OnAnyDamaged;

        [SerializeField] private string displayName = "DRONE";
        [SerializeField] private Sprite icon;
        [SerializeField] protected float maxHealth = 40f;
        [Tooltip("Multiplicador do tiro na cabeça. 1 = sem crítico.")]
        [SerializeField] private float criticalMultiplier = 1f;
        [SerializeField] protected float speed = 9f;
        [SerializeField] private float hoverHeight = 2.5f;
        [Tooltip("Distância em que para de chegar perto (m). 0 = encosta no jogador.")]
        [SerializeField] protected float keepDistance;
        [SerializeField] private float contactDamage = 5f;
        [Tooltip("Tempo entre tiros (s). 0 = não atira.")]
        [SerializeField] private float shootInterval;
        [Tooltip("Aviso (brilho e som) antes de cada tiro (s).")]
        [SerializeField] private float shootWarning = 0.4f;
        [Tooltip("Tempo soltando faíscas antes de explodir (s). 0 = explode na hora.")]
        [SerializeField] private float dyingTime;
        [Tooltip("Neferium que solta ao morrer num contrato.")]
        [SerializeField] private int neferium = 1;
        [Tooltip("Chefe: não leva empurrão, não é reposicionado e tem barra própria.")]
        [SerializeField] private bool boss;
        [SerializeField] protected Collider body;
        [SerializeField] protected Transform visual;
        [SerializeField] private Renderer[] renderers;

        public virtual Vector3 Center => transform.position;
        public virtual Vector3 HeadPoint => transform.position + Vector3.up * 1.6f;
        protected virtual Vector3 BlastPoint => transform.position;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public float HealthNormalized => Mathf.Clamp01(health / fullHealth);
        public float HealthBeforeHit { get; private set; } = 1f;
        public int Neferium => neferium;
        public bool IsBoss => boss;
        public GameObject SourcePrefab => prefab;
        public virtual bool IsGrounded => false; // anda no chão?
        public float LastDamageTime { get; private set; } = float.NegativeInfinity;
        public int Spot { get; private set; } // ponto da arena; -1 = solto
        public Vector3 Velocity { get; protected set; }
        protected virtual Vector3 Muzzle => transform.position;
        // O ponto acertou a cabeça?
        public virtual bool IsCritical(Vector3 point) => false;
        public bool IsAlive { get; private set; }

        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock block;
        private GameObject prefab;
        private float health;
        private float fullHealth = 1f;
        private float flash;
        protected float dying = -1f; // tempo desde a morte; negativo = vivo
        private bool killedByMissile;
        private float punch;
        private float shootTimer;
        private float charge; // 0 a 1: aviso do tiro
        private float contactTimer;
        private float retreatTimer; // depois de bater, recua antes de tentar de novo
        private float phase;
        protected float strafe;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active.Clear();
            dyingNow.Clear();
            OnAnyDamaged = null;
        }

        public void Spawn(GameObject sourcePrefab, int spot = -1, float healthScale = 1f)
        {
            Spot = spot;
            LastDamageTime = float.NegativeInfinity;
            prefab = sourcePrefab;
            health = fullHealth = maxHealth * healthScale;
            IsAlive = true;
            dying = -1f;
            body.enabled = true;
            Velocity = Vector3.zero;
            flash = 1f;
            punch = 0f;
            charge = 0f;
            retreatTimer = 0f;
            phase = UnityEngine.Random.value * 10f;
            strafe = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            shootTimer = shootInterval * UnityEngine.Random.Range(0.6f, 1.4f);
            Active.Add(this);
            OnSpawned();
        }

        protected virtual void OnSpawned() { }

        private void OnDisable()
        {
            Active.Remove(this);
            dyingNow.Remove(this);
            OnRemoved();
        }

        protected virtual void OnRemoved() { }

        // Tira todos da arena sem explosão nem recompensa e guarda para reaproveitar.
        // keepDying: quem já está caindo termina a queda e explode.
        public static void RemoveAll(bool keepDying = false)
        {
            for (int i = Active.Count - 1; i >= 0; i--) Active[i].Remove();
            if (keepDying) return;
            for (int i = dyingNow.Count - 1; i >= 0; i--) dyingNow[i].Remove();
        }

        private void Remove()
        {
            IsAlive = false;
            visual.localPosition = Vector3.zero;
            TesteAssets.Instance.Release(prefab, gameObject);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Player.Instance == null) return;

            if (dying >= 0f)
            {
                UpdateDying(dt);
                return;
            }
            Tick(dt);
        }

        // Comportamento a cada frame enquanto está vivo.
        protected virtual void Tick(float dt)
        {
            Vector3 playerCenter = Player.Instance.transform.position + Vector3.up * 1.6f;
            Vector3 toPlayer = playerCenter - transform.position;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float distance = flat.magnitude;
            Vector3 forward = distance > 0.1f ? flat / distance : transform.forward;

            retreatTimer -= dt;
            Vector3 wanted = forward * (distance > keepDistance ? speed : -speed * 0.4f);
            if (retreatTimer > 0f || PlayerHealth.IsDead) wanted = distance < 16f ? forward * -speed : Vector3.zero;
            if (keepDistance > 0f && distance < keepDistance * 1.3f) wanted += Vector3.Cross(Vector3.up, forward) * (strafe * speed * 0.7f);
            wanted += Separation() * speed;

            float height = Player.Instance.transform.position.y + hoverHeight + Mathf.Sin(Time.time * 1.7f + phase) * 0.6f;
            wanted.y = Mathf.Clamp((height - transform.position.y) * 2f, -6f, 6f);
            Velocity = Vector3.Lerp(Velocity, wanted, 1f - Mathf.Exp(-3f * dt));
            transform.position += Velocity * dt;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), 1f - Mathf.Exp(-6f * dt));

            // Inclina na direção do movimento e dá um tranco quando leva tiro.
            Vector3 local = transform.InverseTransformDirection(Velocity);
            punch = Mathf.MoveTowards(punch, 0f, dt / 0.15f);
            visual.localRotation = Quaternion.Euler(local.z * 1.2f - punch * 14f, 0f, -local.x * 2f);
            visual.localScale = Vector3.one * (1f + punch * 0.18f);

            UpdateFlash(dt);
            HandleContact(toPlayer, dt);
            HandleShoot(toPlayer, dt);
        }

        protected Vector3 Separation() => EnemyGrid.Separation(transform.position);

        protected void UpdateFlash(float dt)
        {
            if (flash < 0f && charge <= 0f) return;
            flash -= dt / 0.12f;
            if (block == null) block = new MaterialPropertyBlock();
            float amount = Mathf.Clamp01(flash);
            block.SetColor(EmissionColor, Color.white * (amount * 2.5f) + new Color(2.6f, 0.5f, 3f) * charge);
            foreach (Renderer r in renderers) r.SetPropertyBlock(amount > 0f || charge > 0f ? block : null);
        }

        private void HandleContact(Vector3 toPlayer, float dt)
        {
            contactTimer -= dt;
            if (contactTimer > 0f || PlayerHealth.IsDead || toPlayer.magnitude > 2.6f) return;
            contactTimer = 1.2f;
            retreatTimer = 1.4f;
            PlayerHealth.Instance.TakeContact(contactDamage, transform.position);
            Velocity = -toPlayer.normalized * speed * 1.5f;
        }

        protected void HandleShoot(Vector3 toPlayer, float dt)
        {
            if (shootInterval <= 0f || PlayerHealth.IsDead) return;
            shootTimer -= dt;
            // Em 1ª pessoa, quem está fora da tela espera: nenhum tiro chega sem aviso.
            if (shootTimer > 0f || toPlayer.magnitude > 60f || (ViewModeController.Instance.IsFirstPerson && !IsOnScreen()))
            {
                if (charge <= 0f) return;
                charge = 0f;
                flash = 0f; // apaga o brilho no próximo frame
                return;
            }

            // Num contrato, no máximo 3 carregam tiro ao mesmo tempo: dá para ler e desviar.
            if (charge <= 0f && RunController.IsRunning && CountCharging() >= 3) return;
            TesteAssets assets = TesteAssets.Instance;
            if (charge <= 0f) assets.Play3D(assets.enemyCharge, transform.position, 0.6f);
            charge = Mathf.Min(1f, charge + dt / shootWarning);
            if (charge < 1f) return;
            charge = 0f;
            flash = 0f;
            shootTimer = shootInterval;
            Vector3 dir = (Player.Instance.transform.position + Vector3.up * 1.6f - Muzzle).normalized;
            OnShoot();
            Projectile orb = assets.Get(assets.enemyBullet, Muzzle + dir * 0.8f, Quaternion.LookRotation(dir));
            orb.Launch(assets.enemyBullet, dir * 22f, 10f, 0, DamageSource.Inimigo);
        }

        private static int CountCharging()
        {
            int count = 0;
            foreach (Enemy enemy in Active) if (enemy.charge > 0f) count++;
            return count;
        }

        protected virtual void OnShoot() { }

        protected bool IsCharging => charge > 0f;
        protected void SetGlow(float value) => charge = value; // mesmo brilho do aviso de tiro

        protected void StopCharging()
        {
            if (charge <= 0f) return;
            charge = 0f;
            flash = 0f;
        }

        private bool IsOnScreen()
        {
            Vector3 view = Camera.main.WorldToViewportPoint(transform.position);
            return view.z > 0f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
        }

        public void TakeDamage(float amount, Vector3 point, DamageSource source)
        {
            if (!IsAlive) return;
            bool fromMissile = source == DamageSource.Missil;
            bool critical = source == DamageSource.Rifle && criticalMultiplier > 1f && IsCritical(point);
            if (critical) amount *= criticalMultiplier;
            HealthBeforeHit = HealthNormalized;
            health -= amount;
            flash = 1f;
            LastDamageTime = Time.time;
            if (!boss) React(amount, point, fromMissile);
            TesteAssets assets = TesteAssets.Instance;
            assets.PlayHit(point);

            OnAnyDamaged?.Invoke(new EnemyHit { enemy = this, amount = amount, point = point, critical = critical, source = source, died = health <= 0f });
            if (health <= 0f) BeginDeath(fromMissile);
        }

        protected virtual void React(float amount, Vector3 point, bool fromMissile)
        {
            punch = 1f;
            Velocity += (transform.position - point).normalized * 1.5f;
        }

        private void BeginDeath(bool fromMissile)
        {
            IsAlive = false;
            killedByMissile = fromMissile;
            Active.Remove(this); // sai da mira e do radar já
            dyingNow.Add(this);
            body.enabled = false;
            StartDying(fromMissile);
        }

        protected virtual void StartDying(bool fromMissile)
        {
            if (dyingTime <= 0f) Explode();
            else dying = 0f;
        }

        // Morte em dois tempos do pesado: treme e solta faíscas, depois explode.
        protected virtual void UpdateDying(float dt)
        {
            float before = dying;
            dying += dt;
            flash = 1f;
            UpdateFlash(dt);
            visual.localPosition = UnityEngine.Random.insideUnitSphere * 0.18f;
            TesteAssets assets = TesteAssets.Instance;
            if (Mathf.FloorToInt(before / 0.08f) != Mathf.FloorToInt(dying / 0.08f))
                assets.Vfx(assets.impact, transform.position + UnityEngine.Random.insideUnitSphere * 1.4f, UnityEngine.Random.rotation, 1.2f, 0.8f);
            if (dying < dyingTime) return;
            visual.localPosition = Vector3.zero;
            Explode();
        }

        protected void Explode()
        {
            bool heavy = dyingTime > 0f;
            TesteAssets assets = TesteAssets.Instance;
            CameraFeel feel = CameraFeel.Instance;
            assets.Vfx(assets.explosionBig, BlastPoint, Quaternion.identity, heavy ? 1.6f : 1f, 2f);
            assets.Debris(BlastPoint, Velocity, (heavy ? 7 : 4) * (killedByMissile ? 2 : 1), heavy ? 1.5f : 1f);
            assets.PlayExplosion(transform.position, heavy ? 0.85f : killedByMissile ? 0.7f : 0.65f);
            feel.ShakeAt(transform.position, heavy ? 0.7f : killedByMissile ? 0.55f : 0.3f, heavy ? 70f : 45f);
            if (heavy) feel.HitStop(0.07f);
            else if (killedByMissile) feel.HitStop(0.05f);
            assets.Release(prefab, gameObject);
        }
    }
}
