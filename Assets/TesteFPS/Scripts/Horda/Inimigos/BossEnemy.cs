using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TesteFPS
{
    // Miniboss e chefe: anda até o jogador, avisa, ataca e descansa.
    // Investida pede dash, chuva pede movimento, onda e feixe pedem pulo.
    public class BossEnemy : TrainingDummy
    {
        // A ordem não pode mudar: os prefabs guardam o número.
        public enum Attack { Investida, Leque, Chuva, Onda, Sequencia, Feixe, DashLateral, Curva }
        private enum Step { Descanso, Aviso, Acao }

        [Serializable]
        public class Phase
        {
            [Tooltip("Esta fase vale até a vida chegar nesta fração.")]
            [Range(0f, 1f)] public float until;
            public Attack[] attacks;
            [Tooltip("Enfeite que só aparece nesta fase. Vazio = nenhum.")]
            public GameObject look;
        }

        [Header("Chefe")]
        [SerializeField] private Attack[] attacks = { Attack.Investida, Attack.Leque };
        [Tooltip("Fases do chefe final. Vazio = usa só os ataques de cima.")]
        [SerializeField] private Phase[] phases;
        [Tooltip("Tempo sem levar dano ao trocar de fase (s).")]
        [SerializeField] private float phaseShield = 2f;
        [Tooltip("Tempo entre ataques (s).")]
        [SerializeField] private float rest = 2f;
        [Tooltip("Descanso com menos de 40% da vida (s).")]
        [SerializeField] private float angryRest = 2f;
        [Tooltip("Tempo fugindo do jogador depois do descanso (s). 0 = não foge.")]
        [SerializeField] private float fleeTime;
        [Tooltip("Investidas em sequência.")]
        [SerializeField] private int charges = 1;
        [SerializeField] private LayerMask groundMask = 65; // Default + Ground

        [Header("Reforço aos 50% da vida")]
        [SerializeField] private Enemy reinforcement;
        [SerializeField] private int reinforcementCount = 8;

        [Header("Geradores")]
        [Tooltip("Enquanto existem, o chefe leva só parte do dano.")]
        [SerializeField] private BossPart partPrefab;
        [SerializeField] private Vector3[] partOffsets = { };
        [SerializeField] [Range(0f, 1f)] private float damageWithParts = 0.6f;
        [Tooltip("Vida de cada gerador, em fração da vida do chefe.")]
        [SerializeField] private float partHealth = 0.05f;

        [Header("Investida")]
        [SerializeField] private float chargeWarning = 0.8f;
        [SerializeField] private float chargeDistance = 25f;
        [SerializeField] private float chargeSpeed = 22f;
        [SerializeField] private float chargeWidth = 5f;
        [SerializeField] private float chargeDamage = 25f;
        [Tooltip("Cópia que refaz a investida depois de um tempo. Vazio = sem cópia.")]
        [SerializeField] private GameObject echoPrefab;
        [SerializeField] private float echoDelay = 1f;

        [Header("Leque")]
        [SerializeField] private float fanWarning = 0.6f;
        [SerializeField] private int fanBullets = 5;
        [Tooltip("Ângulo entre as balas (graus).")]
        [SerializeField] private float fanAngle = 11f;
        [SerializeField] private float fanDamage = 10f;
        [SerializeField] private float fanSpeed = 22f;

        [Header("Chuva e sequência")]
        [SerializeField] private float rainWarning = 1.2f;
        [SerializeField] private int rainCount = 6;
        [SerializeField] private float rainRadius = 3.6f;
        [SerializeField] private float rainDamage = 20f;
        [Tooltip("Tempo entre os círculos da sequência (s).")]
        [SerializeField] private float sequenceGap = 0.4f;

        [Header("Onda")]
        [SerializeField] private float waveWarning = 0.8f;
        [SerializeField] private float waveSpeed = 17f;
        [SerializeField] private float waveRange = 32f;
        [Tooltip("Altura do pé do mecha que já escapa da onda e do feixe (m).")]
        [SerializeField] private float waveHeight = 1.1f;
        [SerializeField] private float waveDamage = 20f;

        [Header("Feixe")]
        [Tooltip("Desenho do feixe: 1 m de comprimento para a frente.")]
        [SerializeField] private Transform beam;
        [SerializeField] private float beamWarning = 1f;
        [Tooltip("Quanto varre (graus) e em quanto tempo (s).")]
        [SerializeField] private float beamAngle = 90f;
        [SerializeField] private float beamTime = 1.6f;
        [SerializeField] private float beamLength = 40f;
        [SerializeField] private float beamWidth = 2.4f;
        [SerializeField] private float beamDamage = 30f;

        [Header("Curva")]
        [SerializeField] private float curveWarning = 1.2f;
        [SerializeField] private int curveBullets = 8;
        [SerializeField] private float curveDamage = 8f;

        private Step step;
        private Attack attack;
        private int nextAttack, chargesLeft, phase, shotsLeft;
        private float timer, waveSize, beamStart, shieldUntil, echoTimer;
        private bool hitDone, called, echoHit;
        private Vector3 direction, echoFrom, echoDirection;
        private Transform echo;
        private DangerMark mark;
        private readonly List<Vector3> targets = new List<Vector3>();
        private readonly List<BossPart> parts = new List<BossPart>();

        public override bool IsInvulnerable => Time.time < shieldUntil;
        private Attack[] CurrentAttacks => phases != null && phases.Length > 0 ? phases[phase].attacks : attacks;

        protected override void OnSpawned()
        {
            base.OnSpawned();
            step = Step.Descanso;
            timer = rest;
            nextAttack = phase = 0;
            called = false;
            shieldUntil = 0f;
            if (beam != null) beam.gameObject.SetActive(false);
            ShowPhaseLook();
            parts.Clear();
            foreach (Vector3 offset in partOffsets)
            {
                BossPart part = TesteAssets.Instance.Get(partPrefab, transform.position, transform.rotation);
                part.Spawn(partPrefab.gameObject, -1, FullHealth * partHealth / partPrefab.BaseHealth);
                part.Attach(transform, offset);
                parts.Add(part);
            }
        }

        protected override float DamageTaken(Vector3 point)
        {
            foreach (BossPart part in parts) if (part.IsAlive) return damageWithParts;
            return 1f;
        }

        protected override void Fight(float dt)
        {
            Vector3 toPlayer = Player.Instance.transform.position - transform.position;
            toPlayer.y = 0f;
            Vector3 forward = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : transform.forward;
            timer -= dt;
            UpdateEcho(dt);
            UpdateHealthEvents();

            if (PlayerHealth.IsDead) // terminou: para onde está
            {
                ClearAttack();
                timer = rest;
                Walk(Vector3.zero, dt);
            }
            else if (step == Step.Descanso) UpdateRest(toPlayer.magnitude, forward, dt);
            else if (step == Step.Aviso) UpdateWarning(forward, dt);
            else UpdateAction(dt);
        }

        private void UpdateHealthEvents()
        {
            if (!called && reinforcement != null && HealthNormalized <= 0.5f)
            {
                called = true;
                RunController.Instance.Waves.Summon(reinforcement, reinforcementCount, transform.position, 7f);
            }
            if (phases == null || phase >= phases.Length - 1 || HealthNormalized > phases[phase].until) return;
            phase++;
            ShowPhaseLook();
            nextAttack = 0;
            shieldUntil = Time.time + phaseShield;
            ClearAttack();
            timer = phaseShield;
            HordeSounds.Instance.shadowArrives.Play();
            CameraFeel.Instance.ShakeAt(transform.position, 0.8f, 80f);
            RunController.Instance.Waves.SummonRing(16);
        }

        private void ShowPhaseLook()
        {
            if (phases == null) return;
            for (int i = 0; i < phases.Length; i++)
                if (phases[i].look != null) phases[i].look.SetActive(i == phase);
        }

        private void UpdateRest(float distance, Vector3 forward, float dt)
        {
            Vector3 wanted = Vector3.zero;
            if (fleeTime > 0f)
            {
                // Recarrega parado e depois corre: a hora de bater é logo depois do ataque.
                if (timer < fleeTime && distance < 45f) wanted = (Quaternion.Euler(0f, strafe * 35f, 0f) * -forward) * speed;
            }
            else if (distance > keepDistance) wanted = AroundWalls(forward) * Pace(distance);
            Turn(wanted.sqrMagnitude > 0.1f ? wanted.normalized : forward, dt);
            Walk(wanted, dt);
            if (timer <= 0f) StartAttack(forward);
        }

        // Parede no caminho: anda ao longo dela até abrir. O Walk troca o lado se ficar preso num canto.
        private Vector3 AroundWalls(Vector3 forward)
        {
            if (!Physics.SphereCast(transform.position + Vector3.up * 2f, 1f, forward, out RaycastHit wall, 6f, WorldMask, QueryTriggerInteraction.Ignore) || wall.normal.y > 0.5f) return forward;
            return Vector3.Cross(Vector3.up, new Vector3(wall.normal.x, 0f, wall.normal.z).normalized) * (strafe >= 0f ? 1f : -1f);
        }

        private const int WorldMask = 65; // Default + Ground

        private void StartAttack(Vector3 forward)
        {
            Attack[] list = CurrentAttacks;
            attack = list[nextAttack % list.Length];
            nextAttack++;
            chargesLeft = charges;
            Warn(forward);
        }

        private float WarningTime()
        {
            switch (attack)
            {
                case Attack.Investida: return chargeWarning;
                case Attack.Leque: return fanWarning;
                case Attack.Chuva: return rainWarning;
                case Attack.Onda: return waveWarning;
                case Attack.Feixe: return beamWarning;
                case Attack.Curva: return curveWarning;
                case Attack.DashLateral: return 0.2f;
                default: return 0.5f;
            }
        }

        private void Warn(Vector3 forward)
        {
            step = Step.Aviso;
            direction = forward;
            timer = WarningTime();
            hitDone = false;
            if (attack != Attack.DashLateral) HordeSounds.Instance.bossWarning.Play();
            Vector3 feet = Ground(transform.position);
            switch (attack)
            {
                case Attack.Investida:
                    mark = DangerMark.Show(DangerMark.Shape.Faixa, feet + direction * (chargeDistance * 0.5f), Quaternion.LookRotation(direction), new Vector2(chargeWidth, chargeDistance), chargeWarning);
                    break;
                case Attack.Chuva:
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
                    DangerMark.Show(DangerMark.Shape.Circulo, feet, Quaternion.identity, Vector2.one * 9f, waveWarning);
                    break;
                case Attack.Feixe:
                    beamStart = -beamAngle * 0.5f * strafe;
                    direction = Quaternion.Euler(0f, beamStart, 0f) * forward;
                    mark = DangerMark.Show(DangerMark.Shape.Faixa, feet + direction * (beamLength * 0.5f), Quaternion.LookRotation(direction), new Vector2(beamWidth, beamLength), beamWarning + beamTime + 1f);
                    break;
            }
        }

        private void UpdateWarning(Vector3 forward, float dt)
        {
            SetGlow(1f - Mathf.Clamp01(timer / WarningTime()));
            // Investida e feixe já escolheram o lado: dá para sair da faixa.
            Turn(attack == Attack.Investida || attack == Attack.Feixe ? direction : forward, dt);
            Walk(Vector3.zero, dt);
            if (timer > 0f) return;

            SetGlow(0f);
            step = Step.Acao;
            switch (attack)
            {
                case Attack.Investida:
                    timer = chargeDistance / chargeSpeed;
                    HordeSounds.Instance.bossCharge.Play(transform.position);
                    if (echoPrefab != null) PrepareEcho();
                    break;
                case Attack.Leque: ShootFan(); break;
                case Attack.Chuva: DropRain(); break;
                case Attack.Onda:
                    waveSize = 4f;
                    mark = DangerMark.Show(DangerMark.Shape.Anel, Ground(transform.position), Quaternion.identity, Vector2.one * waveSize, 9f);
                    HordeSounds.Instance.bossWave.Play(transform.position);
                    CameraFeel.Instance.ShakeAt(transform.position, 0.6f, 60f);
                    break;
                case Attack.Sequencia:
                    shotsLeft = rainCount;
                    timer = 0f;
                    break;
                case Attack.Feixe:
                    timer = beamTime;
                    beam.gameObject.SetActive(true);
                    HordeSounds.Instance.shadowBeam.Play(transform.position);
                    break;
                case Attack.DashLateral:
                    strafe = -strafe;
                    timer = 0.4f;
                    direction = Vector3.Cross(Vector3.up, forward) * strafe;
                    TesteAssets.Instance.Vfx(TesteAssets.Instance.landingSmoke, transform.position, Quaternion.identity, 1.2f);
                    break;
                case Attack.Curva: ShootCurve(forward); break;
            }
        }

        private void UpdateAction(float dt)
        {
            Vector3 toPlayer = Player.Instance.transform.position - transform.position;
            float flat = new Vector2(toPlayer.x, toPlayer.z).magnitude;
            switch (attack)
            {
                case Attack.Investida:
                    Walk(direction * chargeSpeed, dt, 40f);
                    if (!hitDone && flat < chargeWidth * 0.6f && Mathf.Abs(toPlayer.y) < 4f)
                    {
                        hitDone = true;
                        HitWithCharge(direction, transform.position);
                    }
                    if (timer > 0f) return;
                    chargesLeft--;
                    if (chargesLeft > 0)
                    {
                        toPlayer.y = 0f;
                        Warn(toPlayer.normalized);
                        return;
                    }
                    break;
                case Attack.Onda:
                    Walk(Vector3.zero, dt);
                    if (!UpdateWave(dt)) return;
                    break;
                case Attack.Sequencia:
                    Walk(Vector3.zero, dt);
                    if (timer > 0f) return;
                    if (shotsLeft > 0)
                    {
                        shotsLeft--;
                        timer = shotsLeft > 0 ? sequenceGap : rainWarning;
                        Vector3 lead = new Vector3(Player.Instance.Velocity.x, 0f, Player.Instance.Velocity.z) * (rainWarning * 0.4f);
                        DangerMark.Strike(Player.Instance.transform.position + lead, rainRadius, rainWarning, rainDamage);
                        HordeSounds.Instance.artilleryShot.Play(transform.position);
                        return;
                    }
                    break;
                case Attack.Feixe:
                    Walk(Vector3.zero, dt);
                    UpdateBeam(dt);
                    if (timer > 0f) return;
                    beam.gameObject.SetActive(false);
                    HideMark();
                    break;
                case Attack.DashLateral:
                    Walk(direction * 26f, dt, 30f);
                    if (timer > 0f) return;
                    attack = Attack.Leque; // sai do dash atirando
                    toPlayer.y = 0f;
                    Warn(toPlayer.normalized);
                    return;
                default:
                    Walk(Vector3.zero, dt);
                    break;
            }
            step = Step.Descanso;
            timer = (HealthNormalized < 0.4f ? angryRest : rest) + fleeTime;
        }

        private void HitWithCharge(Vector3 push, Vector3 from)
        {
            PlayerHealth.Instance.TakeDamage(chargeDamage, from, DamageSource.Inimigo);
            Player.Instance.ApplyExternalImpulse(push * 14f + Vector3.up * 5f, 0.3f);
        }

        // Anel que cresce no chão. Devolve true quando acabou.
        private bool UpdateWave(float dt)
        {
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
            if (radius < waveRange) return false;
            HideMark();
            return true;
        }

        private void UpdateBeam(float dt)
        {
            float angle = beamAngle * strafe * dt / beamTime;
            direction = Quaternion.Euler(0f, angle, 0f) * direction;
            transform.rotation = Quaternion.LookRotation(direction);
            Vector3 feet = Ground(transform.position);
            mark.transform.SetPositionAndRotation(feet + direction * (beamLength * 0.5f) + Vector3.up * 0.08f, transform.rotation);
            beam.SetPositionAndRotation(feet + Vector3.up * 0.9f, transform.rotation);

            Vector3 offset = Player.Instance.transform.position - feet;
            float along = Vector3.Dot(offset, direction);
            float side = Vector3.Cross(direction, offset).y;
            if (hitDone || offset.y > waveHeight || along < 0f || along > beamLength || Mathf.Abs(side) > beamWidth * 0.5f + 0.6f) return;
            hitDone = true;
            PlayerHealth.Instance.TakeDamage(beamDamage, feet, DamageSource.Inimigo);
        }

        private void ShootFan()
        {
            Vector3 aim = (Player.Instance.transform.position + Vector3.up * 1.6f - Muzzle).normalized;
            for (int i = 0; i < fanBullets; i++) ShootOrb(Quaternion.AngleAxis((i - (fanBullets - 1) * 0.5f) * fanAngle, Vector3.up) * aim, fanSpeed, fanDamage);
            OnShoot(); // animação, clarão e som
        }

        // Saem abertos e curvam para o jogador por pouco tempo: um dash no fim da curva escapa.
        private void ShootCurve(Vector3 forward)
        {
            for (int i = 0; i < curveBullets; i++)
            {
                float angle = Mathf.Lerp(-110f, 110f, i / (curveBullets - 1f));
                ShootOrb(Quaternion.AngleAxis(angle, Vector3.up) * forward + Vector3.up * 0.35f, 17f, curveDamage).SetHoming(130f, 1.5f);
            }
            HordeSounds.Instance.shadowShot.Play(transform.position);
        }

        private Projectile ShootOrb(Vector3 aim, float orbSpeed, float damage)
        {
            aim.Normalize();
            TesteAssets assets = TesteAssets.Instance;
            Projectile orb = assets.Get(assets.enemyBullet, Muzzle + aim, Quaternion.LookRotation(aim));
            orb.Launch(assets.enemyBullet, aim * orbSpeed, damage, 0, DamageSource.Inimigo);
            return orb;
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

        // A cópia espera um segundo e refaz o mesmo caminho.
        private void PrepareEcho()
        {
            echoFrom = transform.position;
            echoDirection = direction;
            echoTimer = -echoDelay;
            echoHit = false;
            echo = TesteAssets.Instance.Get(echoPrefab, echoFrom, Quaternion.LookRotation(echoDirection)).transform;
            DangerMark.Show(DangerMark.Shape.Faixa, Ground(echoFrom) + echoDirection * (chargeDistance * 0.5f), Quaternion.LookRotation(echoDirection), new Vector2(chargeWidth, chargeDistance), echoDelay);
        }

        private void UpdateEcho(float dt)
        {
            if (echo == null) return;
            echoTimer += dt;
            if (echoTimer < 0f) return;
            echo.position = echoFrom + echoDirection * (chargeSpeed * echoTimer);
            Vector3 toPlayer = Player.Instance.transform.position - echo.position;
            if (!echoHit && new Vector2(toPlayer.x, toPlayer.z).magnitude < chargeWidth * 0.6f && Mathf.Abs(toPlayer.y) < 4f)
            {
                echoHit = true;
                HitWithCharge(echoDirection, echo.position);
            }
            if (echoTimer * chargeSpeed >= chargeDistance) RemoveEcho();
        }

        private void RemoveEcho()
        {
            if (echo == null) return;
            TesteAssets.Instance.Release(echoPrefab, echo.gameObject);
            echo = null;
        }

        private void HideMark()
        {
            if (mark != null && mark.gameObject.activeSelf) mark.Hide();
            mark = null;
        }

        private void ClearAttack()
        {
            // Os avisos curtos somem sozinhos; onda e feixe ficariam no chão.
            if (attack == Attack.Onda || attack == Attack.Feixe || attack == Attack.Investida) if (step != Step.Descanso) HideMark();
            if (beam != null) beam.gameObject.SetActive(false);
            step = Step.Descanso;
            SetGlow(0f);
        }

        protected override void StartDying(bool fromMissile)
        {
            ClearAttack();
            RemoveEcho();
            foreach (BossPart part in parts) part.Break();
            base.StartDying(false); // chefe sempre cai devagar
        }

        protected override void UpdateDying(float dt)
        {
            float before = dying;
            base.UpdateDying(dt);
            if (before == 0f) HordeSounds.Instance.bossExplosion.Play(transform.position);
        }

        // Morto ou retirado no meio de um ataque: nada pode ficar no chão.
        protected override void OnRemoved()
        {
            ClearAttack();
            RemoveEcho();
        }

        private Vector3 Ground(Vector3 point) =>
            Physics.Raycast(point + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 40f, groundMask, QueryTriggerInteraction.Ignore) ? hit.point : new Vector3(point.x, 0f, point.z);
    }
}
