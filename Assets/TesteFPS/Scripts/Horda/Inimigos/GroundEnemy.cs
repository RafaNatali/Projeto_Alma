using UnityEngine;

namespace TesteFPS
{
    // Inimigo que anda no chão, leve o bastante para existir às dezenas: um raio para o chão e um para a parede.
    // Rastejador e Blindado usam direto; a Artilharia acrescenta o bombardeio.
    public class GroundEnemy : Enemy
    {
        [Header("Chão")]
        [Tooltip("Altura do centro do corpo (m).")]
        [SerializeField] protected float bodyHeight = 0.7f;
        [Tooltip("Tamanho para lâminas e explosões (m).")]
        [SerializeField] private float radius = 1f;
        [Tooltip("Rapidez com que vira para o jogador. Baixa = dá para flanquear.")]
        [SerializeField] private float turnSpeed = 6f;
        [Tooltip("Parte do dano que passa pela frente. 1 = sem blindagem.")]
        [SerializeField] [Range(0f, 1f)] private float frontDamage = 1f;
        [SerializeField] private LayerMask worldMask = 65; // Default + Ground

        private float groundY, probeTimer;
        private float lastBlockSound;

        // Salto para a plataforma do jogador, quando chega a vez dele na fila.
        private const float LeapTime = 0.95f, LeapReach = 34f;
        private float leap = -1f; // 0 a 1; negativo = no chão
        private float leapRest;
        private Vector3 leapFrom, leapTo;

        public override bool IsGrounded => true;
        public override Vector3 Center => transform.position + Vector3.up * bodyHeight;
        public override float Radius => radius * transform.localScale.x;
        protected override Vector3 BlastPoint => Center;
        protected override Vector3 Muzzle => Center;

        protected override void OnSpawned()
        {
            base.OnSpawned();
            groundY = transform.position.y;
            probeTimer = Random.value * 0.15f;
            leap = -1f;
            leapRest = 0f;
        }

        protected override void Tick(float dt)
        {
            if (leap >= 0f)
            {
                Leap(dt);
                return;
            }
            Vector3 toPlayer = Player.Instance.transform.position + Vector3.up * 1.6f - Center;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float distance = flat.magnitude;
            Vector3 forward = distance > 0.1f ? flat / distance : transform.forward;

            leapRest -= dt;
            if (leapRest <= 0f && distance < LeapReach && Player.Instance.transform.position.y - transform.position.y > 3f && ClimbQueue.Has(this)) TryLeap(forward);

            Vector3 wanted = AroundWalls(Wanted(forward, distance), radius, dt) + Separation() * (speed * 1.2f);
            Probe(dt);
            Velocity = Vector3.Lerp(Velocity, Vector3.ClampMagnitude(wanted, Pace(distance)), 1f - Mathf.Exp(-5f * dt));

            Vector3 position = transform.position + Velocity * dt;
            position.y = Mathf.MoveTowards(position.y, groundY, 14f * dt);
            transform.position = position;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), 1f - Mathf.Exp(-turnSpeed * dt));
            UpdatePunch(dt);
            UpdateFlash(dt);
            HandleContact(toPlayer, dt);
            Attack(distance, dt);
        }

        protected virtual Vector3 Wanted(Vector3 forward, float distance)
        {
            if (PlayerHealth.IsDead || IsRetreating) return distance < 14f ? forward * -speed : Vector3.zero;
            return distance > keepDistance ? forward * Pace(distance) : Vector3.zero;
        }

        protected virtual void Attack(float distance, float dt) { }

        // Procura chão firme perto do jogador, no andar dele. Sem lugar, tenta de novo daqui a pouco.
        private void TryLeap(Vector3 forward)
        {
            leapRest = 1f;
            Vector3 player = Player.Instance.transform.position;
            Vector2 around = Random.insideUnitCircle * 5f;
            Vector3 above = player - forward * 6f + new Vector3(around.x, 6f, around.y);
            if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, 9f, worldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.8f) return;
            leapFrom = transform.position;
            leapTo = hit.point;
            leap = 0f;
        }

        private void Leap(float dt)
        {
            Vector3 before = transform.position;
            leap = Mathf.Min(1f, leap + dt / LeapTime);
            Vector3 position = Vector3.Lerp(leapFrom, leapTo, leap);
            // Sobe rápido e passa por cima da beirada antes de cair no lugar.
            float peak = Mathf.Max(leapFrom.y, leapTo.y) + 4f;
            float rise = 1f - (1f - leap) * (1f - leap);
            position.y = leap < 0.6f ? Mathf.Lerp(leapFrom.y, peak, Mathf.Sin(leap / 0.6f * Mathf.PI * 0.5f)) : Mathf.Lerp(peak, leapTo.y, Mathf.Pow((leap - 0.6f) / 0.4f, 2f));
            position = new Vector3(Mathf.Lerp(leapFrom.x, leapTo.x, rise * leap), position.y, Mathf.Lerp(leapFrom.z, leapTo.z, rise * leap));
            transform.position = position;
            if (dt > 0f) Velocity = (position - before) / dt;
            UpdatePunch(dt);
            UpdateFlash(dt);
            if (leap < 1f) return;
            leap = -1f;
            leapRest = 2.5f;
            groundY = leapTo.y;
            Velocity = Vector3.zero;
        }

        // Sete vezes por segundo já basta para achar o chão.
        private void Probe(float dt)
        {
            probeTimer -= dt;
            if (probeTimer > 0f) return;
            probeTimer = 0.14f;
            Vector3 origin = transform.position + Vector3.up * 2f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit ground, 40f, worldMask, QueryTriggerInteraction.Ignore)) groundY = ground.point.y;
        }

        protected override float DamageTaken(Vector3 point)
        {
            if (frontDamage >= 1f) return 1f;
            Vector3 side = Player.Instance.transform.position - transform.position;
            side.y = 0f;
            if (Vector3.Dot(side.normalized, transform.forward) < 0.35f) return 1f;
            if (Time.time - lastBlockSound > 0.15f)
            {
                lastBlockSound = Time.time;
                HordeSounds.Instance.armorBlock.Play(point);
            }
            return frontDamage;
        }

        protected override void React(float amount, Vector3 point, bool fromMissile)
        {
            base.React(amount, point, fromMissile);
            Velocity = new Vector3(Velocity.x, 0f, Velocity.z);
        }
    }
}
