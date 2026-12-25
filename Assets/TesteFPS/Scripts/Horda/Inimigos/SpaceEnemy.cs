using UnityEngine;

namespace TesteFPS
{
    // Inimigos comuns da órbita. Só existem em gravidade zero: atacam de cima, de baixo e em linha reta.
    public class SpaceEnemy : Enemy
    {
        public enum Role { Enxame, Zenite, Esporao, Ourico, Faroleiro }

        [Header("Órbita")]
        [SerializeField] private Role role;
        [SerializeField] private float radius = 1.2f;
        [Tooltip("Distância que ele prefere: altura do Zênite, alcance do Esporão e do Faroleiro, gatilho do Ouriço (m).")]
        [SerializeField] private float range = 18f;
        [Tooltip("Aviso antes do ataque próprio (s) e espera depois dele (s).")]
        [SerializeField] private float warning = 0.9f;
        [SerializeField] private float rest = 3f;
        [SerializeField] private float attackDamage = 16f;
        [Tooltip("Raio da explosão do Ouriço ou grossura da linha (m).")]
        [SerializeField] private float size = 2.4f;
        [SerializeField] private float dashSpeed = 52f;

        private enum Step { Aproxima, Avisa, Ataca }
        private Step step;
        private float timer, side;
        private bool hitPlayer;
        private Vector3 aimed;
        private SpaceMark mark;

        public override float Radius => radius * transform.localScale.x;
        public override Vector3 HeadPoint => transform.position + Vector3.up * radius;

        protected override void OnSpawned()
        {
            step = Step.Aproxima;
            timer = Random.Range(0.4f, 1f) * rest;
            side = Random.value < 0.5f ? -1f : 1f; // de cima ou de baixo
            mark = null;
        }

        protected override void OnRemoved() => DropMark();

        private void DropMark()
        {
            if (mark != null && TesteAssets.Instance != null) mark.Hide();
            mark = null;
        }

        protected override void StartDying(bool fromMissile)
        {
            DropMark();
            if (role == Role.Ourico) Blast(false);
            base.StartDying(fromMissile);
        }

        protected override void Tick(float dt)
        {
            Vector3 toPlayer = PlayerCenter - transform.position;
            timer -= dt;
            switch (role)
            {
                case Role.Zenite: Hang(toPlayer, dt); break;
                case Role.Esporao: Charge(toPlayer, dt); break;
                case Role.Ourico: Mine(toPlayer, dt); break;
                case Role.Faroleiro: Snipe(toPlayer, dt); break;
                default: base.Tick(dt); break;
            }
        }

        // Fica bem acima ou bem abaixo e atira de lá.
        private void Hang(Vector3 toPlayer, float dt)
        {
            Vector3 place = PlayerCenter + Vector3.up * (side * range) + Sideways(Vector3.up * side) * 7f;
            if (ZeroGravity.EdgeOf(place) > 1.1f) side = -side;
            Vector3 way = place - transform.position;
            FlyStep(Vector3.ClampMagnitude(way, 1f) * Pace(way.magnitude) + Sideways(toPlayer.normalized) * (speed * 0.35f), toPlayer, dt);
            HandleContact(toPlayer, dt);
            HandleShoot(toPlayer, dt);
        }

        // Mostra a linha e investe nela.
        private void Charge(Vector3 toPlayer, float dt)
        {
            float distance = toPlayer.magnitude;
            Vector3 forward = toPlayer.normalized;
            if (step == Step.Ataca)
            {
                transform.position += aimed * (dashSpeed * dt);
                Velocity = aimed * speed;
                if (!hitPlayer && toPlayer.magnitude < size + 1.2f)
                {
                    hitPlayer = true;
                    PlayerHealth.Instance.TakeDamage(attackDamage, transform.position, DamageSource.Inimigo);
                    CameraFeel.Instance.Shake(0.4f, aimed);
                }
                bool wall = Physics.Raycast(transform.position, aimed, Radius + dashSpeed * dt, 65, QueryTriggerInteraction.Ignore);
                if (timer > 0f && !wall) return;
                step = Step.Aproxima;
                timer = rest;
                return;
            }
            if (step == Step.Avisa)
            {
                if (timer > 0.25f) aimed = Vector3.Slerp(aimed, forward, 1f - Mathf.Exp(-7f * dt)).normalized; // trava a direção no fim: é a hora de sair
                float reach = range * 1.7f;
                if (mark != null) mark.Aim(transform.position, aimed, reach, size);
                SetGlow(1f - timer / warning);
                FlyStep(-aimed * 2f, aimed, dt);
                if (timer > 0f) return;
                StopCharging();
                DropMark();
                step = Step.Ataca;
                timer = reach / dashSpeed;
                hitPlayer = false;
                HordeSounds.Instance.bossCharge.Play(transform.position, 1.5f);
                return;
            }
            Vector3 wanted = forward * (distance > range ? Pace(distance) : -speed * 0.3f) + Sideways(forward) * (speed * 0.5f);
            FlyStep(wanted, forward, dt);
            HandleContact(toPlayer, dt);
            if (timer > 0f || distance > range * 1.35f || PlayerHealth.IsDead || !CanWarn || Blocked(toPlayer)) return;
            StartWarning(forward, range * 1.7f, warning);
        }

        // Mina lenta: chega perto, incha e explode. Machuca também os outros inimigos.
        private void Mine(Vector3 toPlayer, float dt)
        {
            if (step == Step.Avisa)
            {
                SetGlow(1f - timer / warning);
                FlyStep(Vector3.zero, toPlayer, dt, 6f);
                if (timer > 0f) return;
                StopCharging();
                mark = null; // já se apagou sozinha
                Blast(true);
                Leave();
                return;
            }
            FlyStep(toPlayer.normalized * Pace(toPlayer.magnitude), toPlayer, dt, 1.5f);
            if (toPlayer.magnitude > range || PlayerHealth.IsDead) return;
            step = Step.Avisa;
            timer = warning;
            mark = SpaceMark.Sphere(transform.position, size, warning);
            TesteAssets.Instance.Play3D(TesteAssets.Instance.enemyCharge, transform.position, 0.8f);
        }

        // Morto antes da hora, a explosão só pega a horda: vale a pena atirar nele no meio dos outros.
        private void Blast(bool hurtsPlayer)
        {
            HordeVfx.Play(HordeVfx.Instance.blast, transform.position, size, 1f);
            TesteAssets.Instance.PlayExplosion(transform.position, 0.5f);
            if (hurtsPlayer && Vector3.Distance(PlayerCenter, transform.position) < size + 0.6f) PlayerHealth.Instance.TakeDamage(attackDamage, transform.position, DamageSource.Inimigo);
            WeaponModule.Blast(transform.position, size, attackDamage * 5f, DamageSource.Protocolo, this);
        }

        // Atirador de longe: a linha segue o jogador, trava e então vem o tiro.
        private void Snipe(Vector3 toPlayer, float dt)
        {
            float distance = toPlayer.magnitude;
            Vector3 forward = toPlayer.normalized;
            if (step == Step.Avisa)
            {
                if (timer > 0.35f) aimed = Vector3.Slerp(aimed, forward, 1f - Mathf.Exp(-9f * dt)).normalized;
                const float reach = 90f;
                if (mark != null) mark.Aim(Muzzle, aimed, reach, 0.5f);
                SetGlow(1f - timer / warning);
                FlyStep(Vector3.zero, aimed, dt);
                if (timer > 0f) return;
                StopCharging();
                DropMark();
                step = Step.Aproxima;
                timer = rest;
                ShootLine(Muzzle, aimed, reach);
                return;
            }
            Vector3 wanted = Sideways(forward) * (speed * 0.6f) + forward * (distance > range * 1.15f ? Pace(distance) : distance < range * 0.8f ? -speed : 0f);
            FlyStep(wanted, forward, dt);
            if (timer > 0f || distance > range * 1.6f || PlayerHealth.IsDead || !CanWarn || Blocked(toPlayer)) return;
            StartWarning(forward, 90f, warning);
        }

        private void ShootLine(Vector3 from, Vector3 direction, float reach)
        {
            float length = Physics.Raycast(from, direction, out RaycastHit wall, reach, 65, QueryTriggerInteraction.Ignore) ? wall.distance : reach;
            HordeSounds.Instance.artilleryShot.Play(from, 1.3f);
            for (float d = 0f; d < length; d += 6f) TesteAssets.Instance.Vfx(TesteAssets.Instance.impact, from + direction * d, Quaternion.LookRotation(direction), 0.8f, 0.6f);
            Vector3 to = PlayerCenter - from;
            float along = Mathf.Clamp(Vector3.Dot(to, direction), 0f, length);
            if ((to - direction * along).magnitude < size) PlayerHealth.Instance.TakeDamage(attackDamage, from, DamageSource.Inimigo);
        }

        private void StartWarning(Vector3 direction, float reach, float time)
        {
            step = Step.Avisa;
            timer = time;
            aimed = direction;
            mark = SpaceMark.Line(transform.position, direction, reach, role == Role.Faroleiro ? 0.5f : size, time + 1f);
            TesteAssets.Instance.Play3D(TesteAssets.Instance.enemyCharge, transform.position, 0.8f);
        }

        private bool Blocked(Vector3 toPlayer) => Physics.Raycast(transform.position, toPlayer.normalized, toPlayer.magnitude, 65, QueryTriggerInteraction.Ignore);
    }
}
