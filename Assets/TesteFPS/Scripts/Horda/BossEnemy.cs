using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Miniboss e chefe: anda até o jogador, avisa, ataca e descansa.
    // Investida pede dash, chuva pede movimento e onda pede pulo.
    public class BossEnemy : TrainingDummy
    {
        public enum Attack { Investida, Leque, Chuva, Onda }
        private enum Step { Descanso, Aviso, Acao }

        [Header("Chefe")]
        [SerializeField] private Attack[] attacks = { Attack.Investida, Attack.Leque };
        [Tooltip("Tempo entre ataques (s).")]
        [SerializeField] private float rest = 2f;
        [Tooltip("Descanso com menos de 40% da vida (s).")]
        [SerializeField] private float angryRest = 2f;
        [Tooltip("Investidas em sequência.")]
        [SerializeField] private int charges = 1;
        [SerializeField] private LayerMask groundMask = 65; // Default + Ground

        [Header("Investida")]
        [SerializeField] private float chargeWarning = 0.8f;
        [SerializeField] private float chargeDistance = 25f;
        [SerializeField] private float chargeSpeed = 22f;
        [SerializeField] private float chargeWidth = 5f;
        [SerializeField] private float chargeDamage = 25f;

        [Header("Leque")]
        [SerializeField] private float fanWarning = 0.6f;
        [SerializeField] private int fanBullets = 5;
        [Tooltip("Ângulo entre as balas (graus).")]
        [SerializeField] private float fanAngle = 11f;
        [SerializeField] private float fanDamage = 10f;

        [Header("Chuva")]
        [SerializeField] private float rainWarning = 1.2f;
        [SerializeField] private int rainCount = 6;
        [SerializeField] private float rainRadius = 3.6f;
        [SerializeField] private float rainDamage = 20f;

        [Header("Onda")]
        [SerializeField] private float waveWarning = 0.8f;
        [SerializeField] private float waveSpeed = 17f;
        [SerializeField] private float waveRange = 32f;
        [Tooltip("Altura do pé do mecha que já escapa da onda (m).")]
        [SerializeField] private float waveHeight = 1.1f;
        [SerializeField] private float waveDamage = 20f;

        private Step step;
        private Attack attack;
        private int nextAttack, chargesLeft;
        private float timer, travelled, waveSize;
        private bool hitDone;
        private Vector3 direction;
        private DangerMark mark;
        private readonly List<Vector3> targets = new List<Vector3>();

        protected override void OnSpawned()
        {
            base.OnSpawned();
            step = Step.Descanso;
            timer = rest;
            nextAttack = 0;
        }

        protected override void Fight(float dt)
        {
            Vector3 toPlayer = Player.Instance.transform.position - transform.position;
            toPlayer.y = 0f;
            Vector3 forward = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : transform.forward;
            timer -= dt;

            if (PlayerHealth.IsDead) // terminou: para onde está
            {
                step = Step.Descanso;
                timer = rest;
                SetGlow(0f);
                Walk(Vector3.zero, dt);
            }
            else if (step == Step.Descanso)
            {
                Turn(forward, dt);
                Walk(toPlayer.magnitude > keepDistance ? forward * speed : Vector3.zero, dt);
                if (timer <= 0f) StartAttack(forward);
            }
            else if (step == Step.Aviso)
            {
                UpdateWarning(forward, dt);
            }
            else UpdateAction(dt);
        }

        private void StartAttack(Vector3 forward)
        {
            attack = attacks[nextAttack];
            nextAttack = (nextAttack + 1) % attacks.Length;
            chargesLeft = charges;
            Warn(forward);
        }

        private void Warn(Vector3 forward)
        {
            step = Step.Aviso;
            direction = forward;
            TesteAssets.Instance.PlayImportant(TesteAssets.Instance.bossWarning, 0.7f, 0f);
            Vector3 feet = Ground(transform.position);
            switch (attack)
            {
                case Attack.Investida:
                    timer = chargeWarning;
                    mark = DangerMark.Show(DangerMark.Shape.Faixa, feet + direction * (chargeDistance * 0.5f), Quaternion.LookRotation(direction), new Vector2(chargeWidth, chargeDistance), chargeWarning);
                    break;
                case Attack.Leque:
                    timer = fanWarning;
                    break;
                case Attack.Chuva:
                    timer = rainWarning;
                    targets.Clear();
                    Vector3 player = Player.Instance.transform.position;
                    Vector3 run = new Vector3(Player.Instance.Velocity.x, 0f, Player.Instance.Velocity.z);
                    for (int i = 0; i < rainCount; i++)
                    {
                        // Um em cima do jogador, um para onde ele vai, os outros em volta.
                        Vector2 around = Random.insideUnitCircle.normalized * Random.Range(6f, 13f);
                        Vector3 point = i == 0 ? player : i == 1 ? player + run : player + new Vector3(around.x, 0f, around.y);
                        targets.Add(Ground(point));
                        DangerMark.Show(DangerMark.Shape.Circulo, targets[i], Quaternion.identity, Vector2.one * (rainRadius * 2f), rainWarning);
                    }
                    break;
                case Attack.Onda:
                    timer = waveWarning;
                    DangerMark.Show(DangerMark.Shape.Circulo, feet, Quaternion.identity, Vector2.one * 9f, waveWarning);
                    break;
            }
            hitDone = false;
        }

        private void UpdateWarning(Vector3 forward, float dt)
        {
            float duration = attack == Attack.Investida ? chargeWarning : attack == Attack.Leque ? fanWarning : attack == Attack.Chuva ? rainWarning : waveWarning;
            SetGlow(1f - Mathf.Clamp01(timer / duration));
            Turn(attack == Attack.Investida ? direction : forward, dt); // a investida já escolheu o lado: dá para sair da faixa
            Walk(Vector3.zero, dt);
            if (timer > 0f) return;

            SetGlow(0f);
            step = Step.Acao;
            travelled = 0f;
            TesteAssets assets = TesteAssets.Instance;
            if (attack == Attack.Investida)
            {
                timer = chargeDistance / chargeSpeed;
                assets.Play3D(assets.dash, transform.position, 1f);
            }
            else if (attack == Attack.Leque) ShootFan();
            else if (attack == Attack.Chuva) DropRain();
            else
            {
                waveSize = 4f;
                mark = DangerMark.Show(DangerMark.Shape.Anel, Ground(transform.position), Quaternion.identity, Vector2.one * waveSize, 9f);
                assets.PlayExplosion(transform.position, 0.8f);
                CameraFeel.Instance.ShakeAt(transform.position, 0.6f, 60f);
            }
        }

        private void UpdateAction(float dt)
        {
            Vector3 toPlayer = Player.Instance.transform.position - transform.position;
            float flat = new Vector2(toPlayer.x, toPlayer.z).magnitude;

            if (attack == Attack.Investida)
            {
                Walk(direction * chargeSpeed, dt, 40f);
                if (!hitDone && flat < chargeWidth * 0.6f && Mathf.Abs(toPlayer.y) < 4f)
                {
                    hitDone = true;
                    PlayerHealth.Instance.TakeDamage(chargeDamage, transform.position, DamageSource.Inimigo);
                    Player.Instance.ApplyExternalImpulse(direction * 14f + Vector3.up * 5f, 0.3f);
                }
                if (timer > 0f) return;
                chargesLeft--;
                if (chargesLeft > 0)
                {
                    toPlayer.y = 0f;
                    Warn(toPlayer.normalized);
                    return;
                }
            }
            else if (attack == Attack.Onda)
            {
                Walk(Vector3.zero, dt);
                float before = waveSize * 0.5f;
                waveSize += waveSpeed * 2f * dt;
                float radius = waveSize * 0.5f;
                Vector3 center = mark.transform.position;
                mark.Resize(Vector2.one * waveSize);
                Vector3 fromCenter = Player.Instance.transform.position - center;
                float distance = new Vector2(fromCenter.x, fromCenter.z).magnitude;
                if (!hitDone && distance >= before - 0.8f && distance <= radius && fromCenter.y < waveHeight)
                {
                    hitDone = true;
                    PlayerHealth.Instance.TakeDamage(waveDamage, center, DamageSource.Inimigo);
                }
                if (radius < waveRange) return;
                mark.Hide();
            }
            else Walk(Vector3.zero, dt);

            step = Step.Descanso;
            timer = HealthNormalized < 0.4f ? angryRest : rest;
        }

        private void ShootFan()
        {
            TesteAssets assets = TesteAssets.Instance;
            Vector3 aim = (Player.Instance.transform.position + Vector3.up * 1.6f - Muzzle).normalized;
            for (int i = 0; i < fanBullets; i++)
            {
                Vector3 dir = Quaternion.AngleAxis((i - (fanBullets - 1) * 0.5f) * fanAngle, Vector3.up) * aim;
                Projectile orb = assets.Get(assets.enemyBullet, Muzzle + dir, Quaternion.LookRotation(dir));
                orb.Launch(assets.enemyBullet, dir * 22f, fanDamage, 0, DamageSource.Inimigo);
            }
            OnShoot(); // animação, clarão e som
        }

        private void DropRain()
        {
            TesteAssets assets = TesteAssets.Instance;
            Vector3 player = Player.Instance.transform.position;
            foreach (Vector3 point in targets)
            {
                assets.Vfx(assets.explosionSmall, point + Vector3.up * 0.5f, Quaternion.identity, 1.8f, 2f);
                assets.PlayExplosion(point, 0.7f);
                Vector3 offset = player - point;
                if (hitDone || new Vector2(offset.x, offset.z).magnitude > rainRadius || Mathf.Abs(offset.y) > 3f) continue;
                hitDone = true; // dois círculos juntos contam um golpe só
                PlayerHealth.Instance.TakeDamage(rainDamage, point, DamageSource.Inimigo);
            }
            CameraFeel.Instance.ShakeAt(player, 0.4f, 60f);
        }

        // Morto ou retirado no meio de uma onda: o aviso não pode ficar no chão.
        protected override void OnRemoved()
        {
            if (mark != null && mark.gameObject.activeSelf && step != Step.Descanso) mark.Hide();
            step = Step.Descanso;
        }

        private Vector3 Ground(Vector3 point) =>
            Physics.Raycast(point + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 40f, groundMask, QueryTriggerInteraction.Ignore) ? hit.point : new Vector3(point.x, 0f, point.z);
    }
}
