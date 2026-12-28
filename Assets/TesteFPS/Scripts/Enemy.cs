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
        public float dealt; // o que saiu da vida de verdade: sem o excesso do último golpe
        public Vector3 point;
        public bool critical;
        public DamageSource source;
        public bool fromMissile => source == DamageSource.Missil;
        public bool automatic => source >= DamageSource.Torreta && source != DamageSource.Corte;
        public bool died;
    }

    // Drone de teste: persegue o jogador; o tipo atirador para longe e dispara.
    public class Enemy : MonoBehaviour, IDamageable
    {
        public static readonly List<Enemy> Active = new List<Enemy>(); // vivos
        private static readonly List<Enemy> dyingNow = new List<Enemy>(); // caindo ou soltando faíscas
        public static event Action<EnemyHit> OnAnyDamaged;

        [Tooltip("Cor que o corpo ganha quando o inimigo avisa que vai atacar.")]
        [SerializeField, ColorUsage(false, true)] private Color warningGlow = new Color(3f, 0.6f, 0.15f);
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
        [Tooltip("Balas por rajada e dano de cada uma.")]
        [SerializeField] private int burst = 1;
        [SerializeField] private float shotDamage = 10f;
        [Tooltip("Sombra: chance de deixar uma cópia menor ao morrer.")]
        [SerializeField] [Range(0f, 1f)] private float splitChance;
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
        public int Neferium => IsCopy ? 0 : IsElite ? 25 : neferium;
        public float SplitChance => IsCopy ? 0f : splitChance;
        public bool IsElite { get; private set; }
        public object Squad { get; set; } // quem chamou: um acampamento ou o Alerta da Sombra. Vazio = horda comum
        public bool IsCopy { get; private set; }  // sobra de uma Sombra: não solta alma nem se divide
        public float BaseHealth => maxHealth;
        protected float FullHealth => fullHealth;
        public virtual bool IsInvulnerable => false;
        protected virtual float DamageTaken(Vector3 point) => 1f; // blindagem
        public static float FrozenUntil { get; set; } // powerup Interferência
        public static float SlowUntil { get; set; }   // powerup Tempo morto: todos bem mais lentos, e as balas deles também
        public static bool IsSlowed => Time.time < SlowUntil;
        private float stunnedUntil;                   // mísseis de Supressão: só este
        private bool IsFrozen => Time.time < FrozenUntil || Time.time < stunnedUntil;
        public void Stun(float seconds) => stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);
        protected bool IsRetreating => retreatTimer > 0f;
        public bool IsBoss => boss;
        public virtual float Radius => 1.2f; // tamanho para explosões e lâminas (m)
        public bool IsAboutToShoot => charge > 0f;
        public GameObject SourcePrefab => prefab;
        public virtual bool IsGrounded => false; // anda no chão?
        public virtual bool CanClimb => !boss;   // entra na fila para subir atrás do jogador?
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
        private int burstLeft;
        private float burstTimer;
        private Vector3 baseScale;
        private bool showsFrozen; // está azulado pela Interferência
        private static readonly Color FrozenGlow = new Color(0.15f, 0.35f, 0.9f);
        private static readonly int RimStrength = Shader.PropertyToID("_RimStrength");
        private static readonly int RimColor = Shader.PropertyToID("_RimColor");
        protected float strafe;

        // Paredes: um raio curto, sete vezes por segundo. Quem bate contorna sempre pelo mesmo lado.
        private const int WorldMask = 65; // Default + Ground
        private Vector3 wallNormal;
        private float wallTimer, wallMemory, wallSide;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active.Clear();
            dyingNow.Clear();
            OnAnyDamaged = null;
            FrozenUntil = SlowUntil = 0f;
        }

        public void Spawn(GameObject sourcePrefab, int spot = -1, float healthScale = 1f)
        {
            Spot = spot;
            Squad = null;
            LastDamageTime = float.NegativeInfinity;
            stunnedUntil = 0f;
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
            burstLeft = 0;
            if (baseScale == Vector3.zero) baseScale = transform.localScale;
            transform.localScale = baseScale;
            IsElite = IsCopy = false;
            showsFrozen = false;
            block?.Clear(); // quem voltou do pool não herda a borda de elite
            wallNormal = Vector3.zero;
            wallTimer = UnityEngine.Random.value * 0.14f;
            wallMemory = 0f;
            Active.Add(this);
            OnSpawned();
        }

        // Elite: mais vida, maior e com a borda acesa. Solta mais.
        public void MakeElite()
        {
            IsElite = true;
            health = fullHealth *= 4f;
            transform.localScale = baseScale * 1.3f;
        }

        // Sobra menor de uma Sombra.
        public void MakeCopy()
        {
            IsCopy = true;
            health = fullHealth *= 0.25f;
            transform.localScale = baseScale * 0.65f;
        }

        protected virtual void OnSpawned() { }

        private void OnDisable()
        {
            Active.Remove(this);
            dyingNow.Remove(this);
            ClimbQueue.Forget(this);
            OnRemoved();
        }

        protected virtual void OnRemoved() { }

        // Quantos de um grupo ainda estão vivos.
        public static int CountSquad(object squad)
        {
            int count = 0;
            foreach (Enemy enemy in Active) if (enemy.Squad == squad) count++;
            return count;
        }

        // O grupo inteiro some, com um clarão e sem recompensa.
        public static void DissolveSquad(object squad)
        {
            for (int i = Active.Count - 1; i >= 0; i--) if (Active[i].Squad == squad) Active[i].Dissolve();
        }

        // Tira todos da arena sem explosão nem recompensa e guarda para reaproveitar.
        // keepDying: quem já está caindo termina a queda e explode.
        public static void RemoveAll(bool keepDying = false)
        {
            for (int i = Active.Count - 1; i >= 0; i--) Active[i].Remove();
            if (keepDying) return;
            for (int i = dyingNow.Count - 1; i >= 0; i--) dyingNow[i].Remove();
        }

        // Some sem recompensa, com um clarão.
        public void Dissolve()
        {
            TesteAssets.Instance.Vfx(TesteAssets.Instance.explosionSmall, Center, Quaternion.identity, 0.8f, 1.5f);
            Active.Remove(this);
            Remove();
        }

        // Ficou para trás, longe e fora da tela: sai sem efeito nenhum, e outro entra pela regra normal.
        public void Leave()
        {
            Active.Remove(this);
            Remove();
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
            // Interferência: comuns param, chefes ficam 30% mais lentos.
            if (IsSlowed) dt *= boss ? 0.6f : 0.3f;
            if (IsFrozen)
            {
                if (!boss)
                {
                    UpdateFlash(dt);
                    return;
                }
                dt *= 0.7f;
            }
            UpdateBurst(dt);
            Tick(dt);
        }

        // Comportamento a cada frame enquanto está vivo.
        protected virtual void Tick(float dt)
        {
            if (ZeroGravity.Active)
            {
                Chase(dt);
                return;
            }
            Vector3 playerCenter = Player.Instance.transform.position + Vector3.up * 1.6f;
            Vector3 toPlayer = playerCenter - transform.position;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float distance = flat.magnitude;
            Vector3 forward = distance > 0.1f ? flat / distance : transform.forward;

            retreatTimer -= dt;
            Vector3 wanted = forward * (distance > keepDistance ? Pace(distance) : -speed * 0.4f);
            if (retreatTimer > 0f || PlayerHealth.IsDead) wanted = distance < 16f ? forward * -speed : Vector3.zero;
            if (keepDistance > 0f && distance < keepDistance * 1.3f) wanted += Vector3.Cross(Vector3.up, forward) * (strafe * speed * 0.7f);
            wanted = AroundWalls(wanted, 1.4f, dt);
            wanted += Separation() * speed;

            // Só quem recebeu a vez vai para a altura do jogador. Os outros cercam por baixo, cada um na sua altura.
            float ground = boss || ClimbQueue.Has(this) ? Player.Instance.transform.position.y : ClimbQueue.LowGround + phase * 0.25f;
            float height = ground + hoverHeight + Mathf.Sin(Time.time * 1.7f + phase) * 0.6f;
            wanted.y = Mathf.Clamp((height - transform.position.y) * 2f, -6f, 6f);
            Velocity = Vector3.Lerp(Velocity, wanted, 1f - Mathf.Exp(-3f * dt));
            transform.position += Velocity * dt;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), 1f - Mathf.Exp(-6f * dt));

            // Inclina na direção do movimento e dá um tranco quando leva tiro.
            Vector3 local = transform.InverseTransformDirection(Velocity);
            UpdatePunch(dt);
            visual.localRotation = Quaternion.Euler(local.z * 1.2f - punch * 14f, 0f, -local.x * 2f);

            UpdateFlash(dt);
            HandleContact(toPlayer, dt);
            HandleShoot(toPlayer, dt);
        }

        // ---- Gravidade zero ----

        protected static Vector3 PlayerCenter => Player.Instance.transform.position + Vector3.up * 1.6f;

        // Perseguição em 3D: chega de qualquer lado, sem fila nem altura fixa.
        private void Chase(float dt)
        {
            Vector3 toPlayer = PlayerCenter - transform.position;
            float distance = toPlayer.magnitude;
            Vector3 forward = distance > 0.1f ? toPlayer / distance : transform.forward;
            Vector3 wanted = forward * (distance > keepDistance ? Pace(distance) : -speed * 0.4f);
            if (IsRetreating || PlayerHealth.IsDead) wanted = distance < 16f ? forward * -speed : Vector3.zero;
            if (keepDistance > 0f && distance < keepDistance * 1.3f) wanted += Sideways(forward) * (speed * 0.7f);
            FlyStep(wanted, forward, dt);
            HandleContact(toPlayer, dt);
            HandleShoot(toPlayer, dt);
        }

        // Direção para rodear o alvo. Cada inimigo tem um plano próprio, então o grupo vira uma nuvem e não um anel.
        protected Vector3 Sideways(Vector3 forward)
        {
            Vector3 axis = Quaternion.AngleAxis(phase * 36f, Vector3.forward) * Vector3.up;
            Vector3 side = Vector3.Cross(axis, forward);
            return side.sqrMagnitude > 0.01f ? side.normalized * strafe : transform.right;
        }

        // Um passo de voo: desvia dos destroços, afasta dos vizinhos, anda, gira e balança.
        protected void FlyStep(Vector3 wanted, Vector3 look, float dt, float response = 3f, bool avoid = true)
        {
            retreatTimer -= dt;
            if (avoid) wanted = AroundDebris(wanted, dt) + Separation() * speed;
            Velocity = Vector3.Lerp(Velocity, wanted, 1f - Mathf.Exp(-response * dt));
            transform.position += Velocity * dt;
            if (look.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-6f * dt));
            Vector3 local = transform.InverseTransformDirection(Velocity);
            UpdatePunch(dt);
            visual.localRotation = Quaternion.Euler(local.z * 0.5f - punch * 14f, 0f, -local.x * 2f);
            UpdateFlash(dt);
        }

        // Destroço no caminho: escorrega pela superfície dele, para qualquer lado.
        private Vector3 AroundDebris(Vector3 wanted, float dt)
        {
            wallMemory -= dt;
            wallTimer -= dt;
            float pace = wanted.magnitude;
            if (pace < 0.3f) return wanted;
            if (wallTimer <= 0f)
            {
                wallTimer = 0.14f;
                float reach = Radius + 3f + pace * 0.35f;
                if (Physics.SphereCast(transform.position, Radius * 0.6f, wanted / pace, out RaycastHit hit, reach, WorldMask, QueryTriggerInteraction.Ignore))
                {
                    wallNormal = hit.normal;
                    wallMemory = 0.6f;
                }
            }
            if (wallMemory <= 0f || wallNormal == Vector3.zero) return wanted;
            Vector3 along = Vector3.ProjectOnPlane(wanted, wallNormal);
            if (along.magnitude < pace * 0.3f) along = Vector3.Cross(wallNormal, Vector3.up + Vector3.right * 0.3f) * (strafe * pace);
            return along.normalized * pace + wallNormal * (pace * 0.3f);
        }

        protected void UpdatePunch(float dt)
        {
            punch = Mathf.MoveTowards(punch, 0f, dt / 0.15f);
            visual.localRotation = Quaternion.Euler(-punch * 14f, 0f, 0f);
            visual.localScale = Vector3.one * (1f + punch * 0.18f);
        }

        // Longe do jogador, corre para alcançar. É o que substitui trazer o inimigo de volta de repente.
        private const float ChaseNear = 32f, ChaseFar = 55f; // onde a corrida começa e onde chega ao máximo (m)
        private const float ChaseSpeed = 30f;                // m/s, mais que o mecha correndo
        protected float Pace(float distance)
        {
            if (!RunController.IsRunning) return speed;
            return Mathf.Lerp(speed, Mathf.Max(speed, ChaseSpeed), Mathf.InverseLerp(ChaseNear, ChaseFar, distance));
        }

        // Se há uma parede no caminho, troca a direção por uma que corre ao longo dela.
        protected Vector3 AroundWalls(Vector3 wanted, float reach, float dt)
        {
            wallMemory -= dt;
            wallTimer -= dt;
            Vector3 flat = new Vector3(wanted.x, 0f, wanted.z);
            float pace = flat.magnitude;
            if (pace < 0.3f) return wanted;
            if (wallTimer <= 0f)
            {
                wallTimer = 0.14f;
                wallNormal = Vector3.zero;
                bool hitWall = Physics.Raycast(transform.position + Vector3.up, flat / pace, out RaycastHit wall, reach + 1.6f + pace * 0.2f, WorldMask, QueryTriggerInteraction.Ignore);
                if (hitWall && wall.normal.y < 0.5f)
                {
                    wallNormal = new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;
                    float side = Vector3.Dot(Vector3.Cross(Vector3.up, wallNormal), flat);
                    if (wallMemory <= 0f) wallSide = Mathf.Abs(side) < pace * 0.2f ? strafe : Mathf.Sign(side);
                    wallMemory = 1.5f;
                }
            }
            if (wallNormal == Vector3.zero) return wanted;
            Vector3 along = Vector3.Cross(Vector3.up, wallNormal) * (wallSide * pace) + wallNormal * (pace * 0.15f);
            return new Vector3(along.x, wanted.y, along.z);
        }

        protected Vector3 Separation() => EnemyGrid.Separation(transform.position);

        protected void UpdateFlash(float dt)
        {
            bool frozen = !boss && IsFrozen;
            if (flash < 0f && charge <= 0f && frozen == showsFrozen) return;
            showsFrozen = frozen;
            flash -= dt / 0.12f;
            if (block == null) block = new MaterialPropertyBlock();
            float amount = Mathf.Clamp01(flash);
            block.SetColor(EmissionColor, Color.white * (amount * 0.7f) + warningGlow * (boss ? charge * 0.18f : charge) + (frozen ? FrozenGlow : Color.clear)); // chefe é grande: brilho cheio esconde o modelo
            if (IsElite)
            {
                block.SetFloat(RimStrength, 1f);
                block.SetColor(RimColor, new Color(1.9f, 1.7f, 1.2f));
            }
            bool glows = amount > 0f || charge > 0f || IsElite || frozen;
            foreach (Renderer r in renderers) r.SetPropertyBlock(glows ? block : null);
        }

        protected void HandleContact(Vector3 toPlayer, float dt)
        {
            contactTimer -= dt;
            if (contactTimer > 0f || PlayerHealth.IsDead || toPlayer.magnitude > ContactRange) return;
            contactTimer = 1.2f;
            retreatTimer = 1.4f;
            PlayerHealth.Instance.TakeContact(contactDamage, transform.position);
            Velocity = -toPlayer.normalized * speed * 1.5f;
        }

        protected void HandleShoot(Vector3 toPlayer, float dt)
        {
            if (shootInterval <= 0f || PlayerHealth.IsDead) return;
            shootTimer -= dt;
            if (shootTimer > 0f || toPlayer.magnitude > 60f)
            {
                if (charge <= 0f) return;
                charge = 0f;
                flash = 0f; // apaga o brilho no próximo frame
                return;
            }

            // Num contrato, no máximo 3 carregam tiro ao mesmo tempo: dá para ler e desviar.
            if (charge <= 0f && !CanWarn) return;
            TesteAssets assets = TesteAssets.Instance;
            if (charge <= 0f) assets.Play3D(assets.enemyCharge, transform.position, 0.6f);
            charge = Mathf.Min(1f, charge + dt / shootWarning);
            if (charge < 1f) return;
            charge = 0f;
            flash = 0f;
            shootTimer = shootInterval;
            OnShoot();
            ShootBullet();
            burstLeft = burst - 1;
            burstTimer = 0.11f;
        }

        private void ShootBullet()
        {
            TesteAssets assets = TesteAssets.Instance;
            Vector3 dir = (Player.Instance.transform.position + Vector3.up * 1.6f - Muzzle).normalized;
            Projectile orb = assets.Get(assets.enemyBullet, Muzzle + dir * 0.8f, Quaternion.LookRotation(dir));
            orb.Launch(assets.enemyBullet, dir * 22f, shotDamage, 0, DamageSource.Inimigo);
        }

        // As outras balas da rajada.
        private void UpdateBurst(float dt)
        {
            if (burstLeft <= 0) return;
            burstTimer -= dt;
            if (burstTimer > 0f) return;
            burstTimer = 0.11f;
            burstLeft--;
            ShootBullet();
        }

        protected bool HasBurst => burst > 1;

        protected static bool CanWarn => !RunController.IsRunning || CountCharging() < RunController.Instance.Definition.maxWarnings;

        private static int CountCharging()
        {
            int count = 0;
            foreach (Enemy enemy in Active) if (enemy.charge > 0f) count++;
            return count;
        }

        protected virtual void OnShoot() { }
        protected virtual float ContactRange => 2.6f * Mathf.Max(1f, transform.localScale.x);

        // Bala solta por um ataque próprio, em qualquer direção.
        protected static void FireBullet(Vector3 from, Vector3 direction, float damage, float bulletSpeed = 22f)
        {
            TesteAssets assets = TesteAssets.Instance;
            Projectile orb = assets.Get(assets.enemyBullet, from, Quaternion.LookRotation(direction));
            orb.Launch(assets.enemyBullet, direction * bulletSpeed, damage, 0, DamageSource.Inimigo);
        }

        protected bool IsCharging => charge > 0f;
        protected void SetGlow(float value) => charge = value; // mesmo brilho do aviso de tiro

        protected void StopCharging()
        {
            if (charge <= 0f) return;
            charge = 0f;
            flash = 0f;
        }

        public bool IsOnScreen()
        {
            Vector3 view = Camera.main.WorldToViewportPoint(transform.position);
            return view.z > 0f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
        }

        void IDamageable.TakeDamage(float amount, Vector3 point, DamageSource source) => TakeDamage(amount, point, source);

        // Empurrão que não machuca.
        public virtual void Push(Vector3 velocity)
        {
            if (!boss) Velocity += velocity;
        }

        // Devolve se foi crítico.
        public bool TakeDamage(float amount, Vector3 point, DamageSource source)
        {
            if (!IsAlive || IsInvulnerable) return false;
            bool fromMissile = source == DamageSource.Missil;
            bool critical = source == DamageSource.Rifle && criticalMultiplier > 1f && IsCritical(point);
            if (critical) amount *= Mathf.Max(criticalMultiplier, PlayerWeapons.Headshot);
            amount = Protocols.ModifyDamage(this, amount, source, ref critical) * DamageTaken(point);
            HealthBeforeHit = HealthNormalized;
            float dealt = Mathf.Min(amount, Mathf.Max(0f, health));
            health -= amount;
            flash = 1f;
            LastDamageTime = Time.time;
            if (!boss) React(amount, point, fromMissile);
            TesteAssets assets = TesteAssets.Instance;
            assets.PlayHit(point);

            OnAnyDamaged?.Invoke(new EnemyHit { enemy = this, amount = amount, dealt = dealt, point = point, critical = critical, source = source, died = health <= 0f });
            if (health <= 0f) BeginDeath(fromMissile);
            return critical;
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

        // Num contrato morrem dezenas por segundo: efeito leve para o comum e grande para elite e chefe.
        private void ExplodeInContract()
        {
            TesteAssets assets = TesteAssets.Instance;
            CameraFeel feel = CameraFeel.Instance;
            HordeVfx vfx = HordeVfx.Instance;
            if (splitChance > 0f || IsCopy) HordeVfx.Play(vfx.shadowBorn, BlastPoint, boss ? 2.5f : 1f, 1.4f);
            else HordeVfx.Play(boss ? vfx.deathBoss : IsElite ? vfx.deathElite : vfx.death, BlastPoint, boss ? 1f : transform.localScale.x, boss ? 3.2f : 1.1f);
            assets.Debris(BlastPoint, Velocity, boss ? 10 : IsElite ? 5 : 2, boss ? 1.6f : 0.8f);
            if (boss) assets.PlayExplosion(transform.position, 0.85f);
            else assets.PlayKillBlast(transform.position, IsElite ? 1.6f : 1f);
            feel.ShakeAt(transform.position, boss ? 0.9f : IsElite ? 0.4f : 0.12f, boss ? 90f : 35f);
            if (boss) feel.HitStop(0.1f);
            else if (IsElite) feel.HitStop(0.04f);
            assets.Release(prefab, gameObject);
        }

        protected void Explode()
        {
            if (RunController.IsRunning)
            {
                ExplodeInContract();
                return;
            }
            bool heavy = dyingTime > 0f;
            TesteAssets assets = TesteAssets.Instance;
            CameraFeel feel = CameraFeel.Instance;
            assets.Vfx(assets.explosionBig, BlastPoint, Quaternion.identity, heavy ? 1.6f : 1f, 2f);
            assets.Debris(BlastPoint, Velocity, (heavy ? 7 : 4) * (killedByMissile ? 2 : 1), heavy ? 1.5f : 1f);
            assets.PlayKillBlast(transform.position, heavy ? 1.6f : 1f);
            feel.ShakeAt(transform.position, heavy ? 0.7f : killedByMissile ? 0.55f : 0.3f, heavy ? 70f : 45f);
            if (heavy) feel.HitStop(0.07f);
            else if (killedByMissile) feel.HitStop(0.05f);
            assets.Release(prefab, gameObject);
        }
    }
}
