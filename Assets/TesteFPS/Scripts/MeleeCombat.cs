using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Armas corpo a corpo. Só trabalha quando a arma equipada é dessa família.
    // Segurar ATIRAR: combo de três golpes que puxa o mecha até o alvo e corta as balas do caminho.
    // Segurar MIRAR e soltar: técnica própria da arma.
    // Ímpeto: sobe acertando, desce parado. Cheio, o golpe fica mais rápido e forte, e a técnica solta uma descarga.
    [DefaultExecutionOrder(121)]
    public class MeleeCombat : MonoBehaviour
    {
        [SerializeField] private GameInput gameInput;
        [SerializeField] private AimSystem aim;
        [SerializeField] private PlayerWeapons weapons;

        [Header("Combo")]
        [Tooltip("Dano do terceiro golpe, em relação aos outros.")]
        [SerializeField] private float finisherDamage = 1.8f;
        [Tooltip("Parado por este tempo, o combo volta ao primeiro golpe (s).")]
        [SerializeField] private float comboWindow = 0.7f;
        [SerializeField] private float lungeSpeed = 42f;
        [Header("Ímpeto")]
        [SerializeField] private float gainPerHit = 0.05f;
        [Tooltip("Tempo sem acertar até começar a cair, e quanto cai por segundo.")]
        [SerializeField] private float holdTime = 2f;
        [SerializeField] private float lossPerSecond = 0.2f;
        [SerializeField] private float hasteAtFull = 0.3f;
        [SerializeField] private float damageAtFull = 0.4f;
        [Tooltip("Descarga da técnica com o ímpeto cheio: raio (m) e dano, em golpes normais.")]
        [SerializeField] private float burstRadius = 12f;
        [SerializeField] private float burstDamage = 3f;

        private static MeleeCombat instance;
        // Golpeando: encostar em inimigo não machuca.
        public static bool IsGuarding => instance != null && Time.time < instance.guardUntil;

        public float Momentum { get; private set; } // 0 a 1
        public float Charge { get; private set; }   // 0 a 1: técnica sendo preparada
        public bool IsEquipped => weapons.IsMelee;
        // Pose do braço, lida pelo PlayerAnimator.
        public float SwingPitch { get; private set; }
        public float SwingYaw { get; private set; }
        public float SwingRaise { get; private set; }

        private static readonly Vector3 Rest = new Vector3(-35f, 25f, 10f);
        private WeaponData Arm => weapons.Profile;
        private int combo;
        private float swing = 1f, swingTime = 1f; // 1 = parado
        private bool struck, busy, wasFull;
        private float lastSwing = float.NegativeInfinity, lastHit, guardUntil;
        private Vector3 direction, lungeDirection;
        private float lungeEnd;
        private readonly List<SlashView> slashes = new List<SlashView>();

        private static Vector3 Chest => Player.Instance.transform.position + Vector3.up * 1.8f;
        private float Reach => Arm.reach * (LoadoutPerks.Has(Perk.FioLongo) ? 1.25f : 1f) * (1f + 0.06f * RunStats.Pierce + 0.05f * RunStats.Bounces);
        private float Hit => weapons.Damage * (1f + damageAtFull * Momentum);

        private void Awake() => instance = this;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!IsEquipped || dt <= 0f) return;
            if (PlayerHealth.IsDead)
            {
                Charge = 0f;
                return;
            }
            UpdateMomentum(dt);
            StopLunge();
            if (!busy)
            {
                UpdateSwing(dt);
                UpdateCharge(dt);
                if (swing >= 1f && Charge <= 0f && gameInput.FireHeld) BeginSwing();
            }
            UpdatePose(dt);
        }

        private void UpdateMomentum(float dt)
        {
            if (RunStats.HeatPerShot <= 0f || Time.time - lastHit < holdTime) return; // com o Dissipador, o ímpeto não cai
            float loss = lossPerSecond * RunStats.HeatPerShot * (LoadoutPerks.Has(Perk.ImpetoConstante) ? 0.5f : 1f);
            Momentum = Mathf.Max(0f, Momentum - loss * dt);
        }

        // ---------- Combo ----------

        private void BeginSwing()
        {
            combo = Time.time - lastSwing > comboWindow ? 0 : (combo + 1) % 3;
            swing = 0f;
            struck = false;
            swingTime = weapons.FireInterval / (1f + hasteAtFull * Momentum) * (combo == 2 ? 1.25f : 1f);
            Enemy target = FindTarget(Arm.lunge);
            direction = target != null ? (target.Center - Chest).normalized : Forward();
            if (target != null) Lunge(target, Arm.lunge);
            guardUntil = Time.time + swingTime + 0.15f;
            HordeSounds.Instance.blade.Play(Chest, (combo == 2 ? 0.75f : 1f + 0.08f * combo) * Arm.pitch);
        }

        private void UpdateSwing(float dt)
        {
            if (swing >= 1f) return;
            swing = Mathf.Min(1f, swing + dt / swingTime);
            lastSwing = Time.time;
            if (struck || swing < 0.3f) return;
            struck = true;
            bool finisher = combo == 2;
            float roll = Arm.thrust ? 90f : combo == 0 ? 12f : combo == 1 ? -168f : 75f;
            Slash(direction, Reach * (finisher ? 1.15f : 1f), Arm.arc, roll, 0.2f);
            Strike(direction, Reach * (finisher ? 1.15f : 1f), Arm.arc, finisher ? finisherDamage : 1f, finisher);
            if (Random.value < RunStats.DoubleShot + (LoadoutPerks.Has(Perk.EcoDoGolpe) ? 0.3f : 0f)) StartCoroutine(Echo(direction, roll + 180f));
            weapons.NotifySwing(finisher ? 1.6f : 0.8f);
        }

        private IEnumerator Echo(Vector3 way, float roll)
        {
            yield return new WaitForSeconds(0.1f);
            Slash(way, Reach, Arm.arc, roll, 0.2f);
            Strike(way, Reach, Arm.arc, 0.8f, false);
        }

        // Atinge todos dentro do leque e apaga as balas que cruzarem o golpe.
        private int Strike(Vector3 way, float reach, float arc, float power, bool heavy)
        {
            Vector3 center = Chest;
            int hits = 0;
            Vector3 lastPoint = center;
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.Active.Count) continue; // uma morte pode levar outras junto
                Enemy enemy = Enemy.Active[i];
                Vector3 to = enemy.Center - center;
                float distance = to.magnitude;
                if (distance > reach + enemy.Radius) continue;
                float wide = arc * 0.5f + Mathf.Rad2Deg * Mathf.Atan2(enemy.Radius, Mathf.Max(0.5f, distance));
                if (distance > enemy.Radius + 1f && Vector3.Angle(way, to) > wide) continue;
                Vector3 away = distance > 0.1f ? to / distance : way;
                lastPoint = enemy.Center - away * (enemy.Radius * 0.7f);
                enemy.TakeDamage(Hit * power, lastPoint, DamageSource.Corte);
                hits++;
                if (!enemy.IsAlive) continue;
                enemy.Push(away * (heavy ? 17f : 6f));
                if (heavy) enemy.Stun(0.5f);
            }
            SupplyContainer.Blast(center + way * (reach * 0.6f), reach * 0.5f);
            int cut = Projectile.DestroyEnemyBullets(center + way * (reach * 0.45f), reach * 0.7f);
            if (cut > 0 && LoadoutPerks.Has(Perk.BalaDevolvida)) PlayerEnergy.Instance.Add(2f * cut);
            if (hits == 0) return 0;

            lastHit = Time.time;
            Momentum = Mathf.Min(1f, Momentum + gainPerHit * (1f + 0.25f * Mathf.Min(6, hits - 1)));
            bool furnace = RunStats.Furnace && (heavy || Momentum >= 1f);
            if (furnace || Random.value < RunStats.ExplosiveShot)
            {
                float radius = 4f * RunStats.BlastRadius;
                HordeVfx.Play(HordeVfx.Instance.blast, lastPoint, radius, 1f);
                TesteAssets.Instance.PlayExplosion(lastPoint, 0.4f);
                WeaponModule.Blast(lastPoint, radius, Hit * 0.8f, DamageSource.Corte);
            }
            if (heavy) CameraFeel.Instance.HitStop(0.04f);
            return hits;
        }

        private void Slash(Vector3 way, float reach, float arc, float roll, float life)
        {
            SlashView view = slashes.Find(item => !item.IsPlaying);
            if (view == null) slashes.Add(view = SlashView.Create());
            Quaternion facing = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.95f ? Player.Instance.transform.forward : Vector3.up);
            view.Play(Player.Instance.transform, Chest, facing * Quaternion.Euler(0f, 0f, roll), reach, arc, life, Momentum);
        }

        // ---------- Alvo e investida ----------

        private static Vector3 Forward() => Camera.main.transform.forward;

        // O alvo da mira vale mais. Sem ele, o mais perto que esteja na frente.
        private Enemy FindTarget(float range)
        {
            Enemy marked = aim.AutoTarget != null ? aim.AutoTarget : aim.AssistTarget;
            if (marked != null && marked.IsAlive && Vector3.Distance(marked.Center, Chest) < range + marked.Radius) return marked;
            Enemy best = null;
            float bestScore = float.MaxValue;
            Vector3 forward = Forward();
            foreach (Enemy enemy in Enemy.Active)
            {
                Vector3 to = enemy.Center - Chest;
                float distance = to.magnitude - enemy.Radius, angle = Vector3.Angle(forward, to);
                if (distance > range || (angle > 65f && distance > 4f)) continue;
                float score = distance + angle * 0.12f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = enemy;
            }
            return best;
        }

        private void Lunge(Enemy target, float range)
        {
            Vector3 to = target.Center - Chest;
            float gap = to.magnitude - target.Radius - Reach * 0.45f;
            if (gap < 0.5f || gap > range) return;
            Vector3 way = to.normalized;
            if (!ZeroGravity.Active) way = new Vector3(way.x, Mathf.Clamp(way.y, -0.4f, 0.75f), way.z).normalized;
            float speed = Mathf.Min(lungeSpeed, gap / 0.16f);
            float now = Vector3.Dot(Player.Instance.Velocity, way);
            if (speed <= now) return;
            Player.Instance.ApplyExternalImpulse(way * (speed - now), 0.16f);
            lungeDirection = way;
            lungeEnd = Time.time + 0.16f;
        }

        // Chegou: tira o excesso de velocidade, para o mecha não passar do alvo.
        private void StopLunge()
        {
            if (lungeEnd <= 0f || Time.time < lungeEnd) return;
            lungeEnd = 0f;
            float extra = Vector3.Dot(Player.Instance.Velocity, lungeDirection) - 10f;
            if (extra > 0f) Player.Instance.ApplyExternalImpulse(-lungeDirection * extra, 0f);
        }

        // ---------- Técnica ----------

        private void UpdateCharge(float dt)
        {
            if (gameInput.AimHeld && swing >= 1f)
            {
                Charge = Mathf.Min(1f, Charge + dt / (Arm.chargeTime * RunStats.FireInterval));
                if (Charge >= 1f && !wasFull) TesteAssets.Instance.Play2D(TesteAssets.Instance.weaponReady, 0.6f, 0f, 1.2f);
                wasFull = Charge >= 1f;
                return;
            }
            if (gameInput.AimHeld) return;
            if (Charge >= 1f) StartCoroutine(Perform());
            Charge = 0f;
            wasFull = false;
        }

        private IEnumerator Perform()
        {
            busy = true;
            swing = 1f;
            Enemy target = FindTarget(Arm.lunge * 1.6f);
            direction = target != null ? (target.Center - Chest).normalized : Forward();
            float reach = Reach, each = Arm.moveDamage;
            guardUntil = Time.time + 1.2f;
            HordeSounds.Instance.ring.Play(Chest, 0.8f * Arm.pitch);
            weapons.NotifySwing(2f);
            if (Momentum >= 0.98f) Discharge();
            switch (Arm.move)
            {
                case MeleeMove.Onda:
                    StartCoroutine(Swing(0.25f));
                    Slash(direction, reach * 1.2f, 150f, 8f, 0.25f);
                    yield return Wave(direction, each);
                    break;
                case MeleeMove.Moedor:
                    if (target != null) Lunge(target, Arm.lunge);
                    yield return Repeat(9, 0.1f, 70f, each / 9f, reach * 1.1f, false);
                    break;
                case MeleeMove.Rajada:
                    yield return Repeat(8, 0.075f, Arm.arc, each / 8f, reach, true);
                    break;
                case MeleeMove.Perfuracao:
                    yield return Pierce(each);
                    break;
                case MeleeMove.Impacto:
                    if (target != null) Lunge(target, Arm.lunge * 1.6f);
                    yield return Swing(0.2f);
                    Smash(target != null ? target.Center : Chest + direction * reach * 0.7f, 9f, each);
                    break;
                case MeleeMove.Giro:
                    for (int i = 0; i < 3; i++)
                    {
                        Slash(direction, reach * 1.35f, 359f, 6f - i * 12f, 0.3f);
                        Strike(direction, reach * 1.35f, 360f, each / 3f, i == 2);
                        yield return Swing(0.16f);
                    }
                    break;
                case MeleeMove.Estaca:
                    if (target != null) Lunge(target, Arm.lunge * 1.6f);
                    yield return Swing(0.18f);
                    if (target != null && target.IsAlive) direction = (target.Center - Chest).normalized;
                    Slash(direction, reach * 1.2f, 24f, 90f, 0.3f);
                    Strike(direction, reach * 1.2f, 24f, each, true);
                    CameraFeel.Instance.Shake(0.7f, -direction);
                    CameraFeel.Instance.HitStop(0.08f);
                    break;
                case MeleeMove.Reboque:
                    yield return Tow(each);
                    break;
            }
            busy = false;
        }

        private IEnumerator Swing(float time)
        {
            combo = 0;
            swingTime = time;
            for (swing = 0f; swing < 1f; swing += Time.deltaTime / time) yield return null;
            swing = 1f;
        }

        private IEnumerator Repeat(int count, float gap, float arc, float power, float reach, bool follow)
        {
            for (int i = 0; i < count; i++)
            {
                Enemy target = FindTarget(reach + 6f);
                if (target != null)
                {
                    direction = (target.Center - Chest).normalized;
                    if (follow) Lunge(target, 10f);
                }
                else direction = Forward();
                Slash(direction, reach, arc, Random.Range(-80f, 80f) + (i % 2) * 180f, 0.14f);
                Strike(direction, reach, arc, power, i == count - 1);
                HordeSounds.Instance.blade.Play(Chest, 1.1f + 0.05f * i);
                guardUntil = Time.time + 0.4f;
                yield return Swing(gap);
            }
        }

        // Corte que sai voando e atravessa todos.
        private IEnumerator Wave(Vector3 way, float power)
        {
            SlashView view = SlashView.Create();
            Vector3 point = Chest + way * 2f;
            Quaternion facing = Quaternion.LookRotation(way);
            List<Enemy> cut = new List<Enemy>();
            const float wide = 5f, speed = 55f;
            view.Fly(point, facing, wide, Momentum);
            for (float gone = 0f; gone < 45f;)
            {
                float step = speed * Time.deltaTime;
                gone += step;
                point += way * step;
                view.transform.position = point - way * wide * 0.6f;
                for (int i = Enemy.Active.Count - 1; i >= 0; i--)
                {
                    if (i >= Enemy.Active.Count) continue;
                    Enemy enemy = Enemy.Active[i];
                    if (cut.Contains(enemy) || (enemy.Center - point).sqrMagnitude > (wide + enemy.Radius) * (wide + enemy.Radius)) continue;
                    cut.Add(enemy);
                    enemy.TakeDamage(Hit * power, enemy.Center - way * enemy.Radius, DamageSource.Corte);
                }
                Projectile.DestroyEnemyBullets(point, wide);
                SupplyContainer.Blast(point, wide * 0.6f);
                if (gone > 6f) busy = false; // o mecha já pode voltar a golpear
                yield return null;
            }
            Destroy(view.gameObject);
        }

        private IEnumerator Pierce(float power)
        {
            CharacterController body = Player.Instance.GetComponent<CharacterController>();
            LayerMask before = body.excludeLayers;
            body.excludeLayers = LayerMask.GetMask("Enemy");
            if (!ZeroGravity.Active) direction = new Vector3(direction.x, Mathf.Clamp(direction.y, -0.1f, 0.5f), direction.z).normalized;
            Player.Instance.ApplyExternalImpulse(direction * 62f - Player.Instance.Velocity, 0.32f);
            List<Enemy> cut = new List<Enemy>();
            Slash(direction, Reach * 1.2f, 30f, 90f, 0.35f);
            for (float time = 0f; time < 0.32f; time += Time.deltaTime)
            {
                guardUntil = Time.time + 0.3f;
                swing = 0.45f;
                for (int i = Enemy.Active.Count - 1; i >= 0; i--)
                {
                    if (i >= Enemy.Active.Count) continue;
                    Enemy enemy = Enemy.Active[i];
                    if (cut.Contains(enemy) || Vector3.Distance(enemy.Center, Chest) > 4.5f + enemy.Radius) continue;
                    cut.Add(enemy);
                    lastHit = Time.time;
                    Momentum = Mathf.Min(1f, Momentum + gainPerHit);
                    enemy.TakeDamage(Hit * power, enemy.Center - direction * enemy.Radius, DamageSource.Corte);
                }
                Projectile.DestroyEnemyBullets(Chest, 5f);
                SupplyContainer.Blast(Chest, 3f);
                yield return null;
            }
            swing = 1f;
            Player.Instance.ApplyExternalImpulse(-Player.Instance.Velocity * 0.7f, 0f);
            body.excludeLayers = before;
        }

        private void Smash(Vector3 point, float radius, float power)
        {
            radius *= RunStats.BlastRadius;
            HordeVfx.Play(HordeVfx.Instance.pulse, point, radius, 0.7f);
            HordeVfx.Play(HordeVfx.Instance.blast, point, radius * 0.7f, 1f);
            TesteAssets.Instance.PlayExplosion(point, 0.7f);
            CameraFeel.Instance.Shake(0.8f);
            CameraFeel.Instance.HitStop(0.06f);
            foreach (Enemy enemy in Enemy.Active)
            {
                Vector3 to = enemy.Center - point;
                if (to.magnitude > radius + enemy.Radius) continue;
                enemy.Push(to.normalized * 20f);
                enemy.Stun(0.8f);
            }
            WeaponModule.Blast(point, radius, Hit * power, DamageSource.Corte);
            SupplyContainer.Blast(point, radius);
            Projectile.DestroyEnemyBullets(point, radius);
            lastHit = Time.time;
        }

        // Puxa todos em volta e fecha com um giro.
        private IEnumerator Tow(float power)
        {
            const float range = 24f;
            HordeVfx.Play(HordeVfx.Instance.vortex, Chest, 2.5f, 1f, Player.Instance.transform);
            for (float time = 0f; time < 0.45f; time += Time.deltaTime)
            {
                guardUntil = Time.time + 0.6f;
                swing = time;
                foreach (Enemy enemy in Enemy.Active)
                {
                    if (enemy.IsBoss) continue;
                    Vector3 to = Chest - enemy.Center;
                    float distance = to.magnitude;
                    if (distance > range || distance < 3.5f) continue;
                    enemy.transform.position += to / distance * (Mathf.Min(distance - 3.5f, 48f * Time.deltaTime));
                }
                yield return null;
            }
            Slash(direction, Reach * 1.3f, 359f, 0f, 0.3f);
            Strike(direction, Reach * 1.3f, 360f, power, true);
            CameraFeel.Instance.Shake(0.5f);
            yield return Swing(0.25f);
        }

        // Ímpeto cheio: gasta tudo numa descarga em volta.
        private void Discharge()
        {
            HordeVfx.Play(HordeVfx.Instance.pulse, Chest, burstRadius, 0.8f);
            HordeSounds.Instance.arc.Play(Chest, 0.7f);
            WeaponModule.Blast(Chest, burstRadius, Hit * burstDamage, DamageSource.Corte);
            Projectile.DestroyEnemyBullets(Chest, burstRadius);
            Momentum = 0f;
        }

        // ---------- Pose ----------

        // Guarda alta e um pouco para fora. O golpe cruza na frente do corpo; o terceiro desce de cima.
        private void UpdatePose(float dt)
        {
            Vector3 pose = Rest; // x = altura da ponta, y = lado, z = quanto o braço sobe (graus)
            float sharp = 14f;
            if (Charge > 0f)
            {
                pose = Arm.thrust ? new Vector3(-5f, 40f, 15f) : new Vector3(-50f, 95f, 45f);
                sharp = 10f;
            }
            else if (swing < 1f)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.62f, swing));
                if (Arm.thrust) pose = new Vector3(-4f, Mathf.Lerp(45f, -6f, t), Mathf.Lerp(0f, 55f, t));
                else if (combo == 0) pose = new Vector3(Mathf.Lerp(-20f, 12f, t), Mathf.Lerp(100f, -85f, t), 40f);
                else if (combo == 1) pose = new Vector3(Mathf.Lerp(5f, -12f, t), Mathf.Lerp(-85f, 95f, t), 40f);
                else pose = new Vector3(Mathf.Lerp(-120f, 55f, t), Mathf.Lerp(15f, -10f, t), Mathf.Lerp(95f, 25f, t));
                sharp = 40f;
            }
            float follow = 1f - Mathf.Exp(-sharp * dt);
            SwingPitch = Mathf.Lerp(SwingPitch, pose.x, follow);
            SwingYaw = Mathf.Lerp(SwingYaw, pose.y, follow);
            SwingRaise = Mathf.Lerp(SwingRaise, pose.z, follow);
        }
    }
}
