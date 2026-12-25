using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Chefes da órbita: voam em volta do jogador em qualquer altura e repetem uma lista de ataques montada no Inspector.
    // Com metade da vida, entram na segunda fase: mais rápidos e com menos descanso.
    public class SpaceBoss : Enemy
    {
        public enum Attack { Leque, Casca, Investida, Bolas, Crias, Feixes }

        [Header("Órbita")]
        [SerializeField] private float radius = 4f;
        [Tooltip("Distância que mantém do jogador (m).")]
        [SerializeField] private float range = 30f;
        [Tooltip("Repete nesta ordem.")]
        [SerializeField] private Attack[] attacks = { Attack.Leque, Attack.Investida };
        [Tooltip("Descanso entre ataques (s). Na segunda fase cai para 60%.")]
        [SerializeField] private float rest = 2.4f;
        [SerializeField] private float bulletDamage = 9f;
        [SerializeField] private float heavyDamage = 22f;
        [SerializeField] private float chargeSpeed = 58f;
        [Tooltip("Quantas investidas seguidas.")]
        [SerializeField] private int charges = 1;
        [Tooltip("Quem ele chama no ataque Crias, e quantos.")]
        [SerializeField] private Enemy brood;
        [SerializeField] private int broodCount = 8;
        [Tooltip("Partes que giram sozinhas (graus por segundo).")]
        [SerializeField] private Transform spinner;
        [SerializeField] private Vector3 spin;

        private readonly List<SpaceMark> marks = new List<SpaceMark>();
        private float timer, turnTimer;
        private int next;
        private bool attacking, rushing, raged;
        private Vector3 rush;

        public override float Radius => radius;
        public override Vector3 HeadPoint => transform.position + Vector3.up * radius;
        protected override float ContactRange => radius + 1.6f;
        private float Haste => raged ? 0.6f : 1f;

        protected override void OnSpawned()
        {
            timer = 2.5f;
            next = 0;
            attacking = rushing = raged = false;
        }

        protected override void OnRemoved()
        {
            StopAllCoroutines();
            Clear();
        }

        protected override void StartDying(bool fromMissile)
        {
            StopAllCoroutines();
            Clear();
            base.StartDying(fromMissile);
        }

        private void Clear()
        {
            if (TesteAssets.Instance != null) foreach (SpaceMark mark in marks) if (mark != null) mark.Hide();
            marks.Clear();
        }

        protected override void Tick(float dt)
        {
            Vector3 toPlayer = PlayerCenter - transform.position;
            float distance = toPlayer.magnitude;
            Vector3 forward = toPlayer.normalized;
            if (spinner != null) spinner.Rotate(spin * (dt * (raged ? 1.8f : 1f)), Space.Self);
            if (!raged && HealthNormalized < 0.5f)
            {
                raged = true;
                HordeSounds.Instance.bossWave.Play(transform.position);
                HordeVfx.Play(HordeVfx.Instance.pulse, transform.position, radius * 3f, 0.8f);
            }
            if (rushing)
            {
                transform.position += rush * (chargeSpeed * dt);
                Velocity = rush * speed;
                HandleContact(toPlayer, dt);
                return;
            }
            // Troca de lado de tempos em tempos, para não girar sempre no mesmo plano.
            turnTimer -= dt;
            if (turnTimer <= 0f)
            {
                turnTimer = 5f;
                strafe = -strafe;
            }
            float pull = Mathf.Clamp((distance - range) / 8f, -1f, 1f);
            Vector3 wanted = forward * (pull * (distance > range * 2f ? Pace(distance) : speed)) + Sideways(forward) * (speed * (attacking ? 0.3f : 0.8f));
            wanted.y += Mathf.Sin(Time.time * 0.45f) * speed * 0.6f;
            FlyStep(wanted, forward, dt, 1.6f);
            HandleContact(toPlayer, dt);
            timer -= dt;
            if (timer > 0f || attacking || PlayerHealth.IsDead || RunController.IsSafe || distance > range * 2f) return;
            StartCoroutine(Perform(attacks[next++ % attacks.Length]));
        }

        private IEnumerator Perform(Attack attack)
        {
            attacking = true;
            switch (attack)
            {
                case Attack.Leque: yield return Fan(); break;
                case Attack.Casca: yield return Shell(); break;
                case Attack.Investida: yield return Charge(); break;
                case Attack.Bolas: yield return Spheres(); break;
                case Attack.Crias: yield return Brood(); break;
                case Attack.Feixes: yield return Beams(); break;
            }
            attacking = false;
            timer = rest * Haste;
        }

        // Brilho e som antes de qualquer ataque.
        private IEnumerator Warn(float time)
        {
            TesteAssets.Instance.Play3D(TesteAssets.Instance.enemyCharge, transform.position, 1f);
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                SetGlow(t / time);
                yield return null;
            }
            StopCharging();
        }

        private Vector3 ToPlayer(Vector3 from) => (PlayerCenter - from).normalized;

        // Leques de balas em pé e deitados, um de cada vez: um se passa pelo lado, o outro por cima.
        private IEnumerator Fan()
        {
            yield return Warn(0.6f * Haste);
            int waves = raged ? 5 : 3;
            for (int wave = 0; wave < waves; wave++)
            {
                Quaternion aim = Quaternion.LookRotation(ToPlayer(transform.position));
                bool flat = wave % 2 == 0;
                HordeSounds.Instance.soldierBurst.Play(transform.position);
                for (int i = -5; i <= 5; i++)
                {
                    Vector3 way = aim * Quaternion.Euler(flat ? 0f : i * 8f, flat ? i * 8f : 0f, 0f) * Vector3.forward;
                    FireBullet(transform.position + way * radius, way, bulletDamage, 24f);
                }
                yield return new WaitForSeconds(0.45f * Haste);
            }
        }

        // Bola de balas em todas as direções, com espaço entre elas.
        private IEnumerator Shell()
        {
            yield return Warn(0.8f * Haste);
            int waves = raged ? 3 : 2;
            for (int wave = 0; wave < waves; wave++)
            {
                Quaternion turn = Random.rotation;
                HordeSounds.Instance.bossWave.Play(transform.position, 1.2f);
                const int count = 54;
                for (int i = 0; i < count; i++)
                {
                    Vector3 way = turn * WaveDirector.OnSphere(i, count);
                    FireBullet(transform.position + way * radius, way, bulletDamage, 17f);
                }
                yield return new WaitForSeconds(0.8f * Haste);
            }
        }

        private IEnumerator Charge()
        {
            int count = charges + (raged ? 1 : 0);
            for (int i = 0; i < count; i++)
            {
                rush = ToPlayer(transform.position);
                float warning = (i == 0 ? 1.1f : 0.75f) * Haste, reach = Vector3.Distance(PlayerCenter, transform.position) + 22f;
                SpaceMark mark = SpaceMark.Line(transform.position, rush, reach, radius * 1.8f, warning + 1f);
                marks.Add(mark);
                TesteAssets.Instance.Play3D(TesteAssets.Instance.enemyCharge, transform.position, 1f);
                for (float t = 0f; t < warning; t += Time.deltaTime)
                {
                    if (t < warning - 0.35f) rush = Vector3.Slerp(rush, ToPlayer(transform.position), 1f - Mathf.Exp(-6f * Time.deltaTime)).normalized;
                    mark.Aim(transform.position, rush, reach, radius * 1.8f);
                    SetGlow(t / warning);
                    yield return null;
                }
                StopCharging();
                Clear();
                HordeSounds.Instance.bossCharge.Play(transform.position);
                rushing = true;
                bool hit = false;
                for (float gone = 0f; gone < reach; gone += chargeSpeed * Time.deltaTime)
                {
                    transform.rotation = Quaternion.LookRotation(rush);
                    if (!hit && Vector3.Distance(PlayerCenter, transform.position) < radius + 1.4f)
                    {
                        hit = true;
                        PlayerHealth.Instance.TakeDamage(heavyDamage, transform.position, DamageSource.Inimigo);
                        Player.Instance.ApplyExternalImpulse(rush * 26f, 0.3f);
                    }
                    if (Physics.Raycast(transform.position, rush, radius + 1f, 65, QueryTriggerInteraction.Ignore)) break; // bateu num destroço
                    yield return null;
                }
                rushing = false;
                yield return new WaitForSeconds(0.25f);
            }
        }

        // Bolas que explodem onde o jogador está e para onde ele vai.
        private IEnumerator Spheres()
        {
            int count = raged ? 9 : 6;
            for (int i = 0; i < count; i++)
            {
                Vector3 ahead = Player.Instance.Velocity * (i % 2 == 0 ? 0.9f : 0.3f);
                Vector3 point = ZeroGravity.Clamp(PlayerCenter + ahead + Random.insideUnitSphere * 5f, 1.05f);
                SpaceMark.Sphere(point, 7f, 1.25f, heavyDamage);
                HordeSounds.Instance.mortarShot.Play(transform.position);
                yield return new WaitForSeconds(0.3f * Haste);
            }
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator Brood()
        {
            yield return Warn(0.9f * Haste);
            if (brood != null && Enemy.Active.Count < RunController.Instance.Definition.maxAlive) RunController.Instance.Waves.Summon(brood, broodCount, transform.position, radius + 3f);
            HordeVfx.Play(HordeVfx.Instance.pulse, transform.position, radius * 2f, 0.6f);
        }

        // Cruz de feixes que gira devagar: primeiro só as linhas de aviso, depois o dano.
        private IEnumerator Beams()
        {
            const int count = 6;
            const float reach = 95f, warning = 1.3f, width = 2f;
            float burn = raged ? 3.2f : 2.2f;
            Quaternion pose = Quaternion.LookRotation(ToPlayer(transform.position)) * Quaternion.Euler(0f, 30f, Random.Range(0f, 90f));
            Vector3 axis = Random.onUnitSphere;
            for (int i = 0; i < count; i++) marks.Add(SpaceMark.Line(transform.position, Way(pose, i), reach, 0.7f, 99f));
            TesteAssets.Instance.Play3D(TesteAssets.Instance.enemyCharge, transform.position, 1f);
            bool firing = false;
            float hitTimer = 0f;
            for (float t = 0f; t < warning + burn; t += Time.deltaTime)
            {
                if (!firing && t >= warning)
                {
                    firing = true;
                    HordeSounds.Instance.shadowBeam.Play(transform.position);
                }
                if (firing) pose = Quaternion.AngleAxis((raged ? 30f : 20f) * Time.deltaTime, axis) * pose;
                hitTimer -= Time.deltaTime;
                for (int i = 0; i < count; i++)
                {
                    Vector3 way = Way(pose, i);
                    marks[i].Aim(transform.position, way, reach, firing ? width : 0.7f);
                    marks[i].Show(firing ? new Color(3f, 0.5f, 0.2f, 2f) : new Color(2.2f, 0.62f, 0.14f, 1f), firing ? 1f : t / warning);
                    if (!firing || hitTimer > 0f) continue;
                    Vector3 to = PlayerCenter - transform.position;
                    float along = Vector3.Dot(to, way);
                    if (along < 0f || along > reach || (to - way * along).magnitude > width * 0.5f + 0.9f) continue;
                    hitTimer = 0.5f;
                    PlayerHealth.Instance.TakeDamage(heavyDamage * 0.6f, transform.position, DamageSource.Inimigo);
                }
                yield return null;
            }
            Clear();
        }

        // Seis direções: frente, trás, lados, cima e baixo.
        private static Vector3 Way(Quaternion pose, int index) =>
            pose * (index == 0 ? Vector3.forward : index == 1 ? Vector3.back : index == 2 ? Vector3.right : index == 3 ? Vector3.left : index == 4 ? Vector3.up : Vector3.down);
    }
}
