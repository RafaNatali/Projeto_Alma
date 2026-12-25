using UnityEngine;

namespace TesteFPS
{
    // Campo térmico: queima quem chega perto, e quanto mais quente a arma, mais forte.
    // COLAPSO: quando a arma trava, solta um pulso enorme.
    public class HeatFieldModule : WeaponModule
    {
        [Header("Campo")]
        [SerializeField] private PlayerWeapons weapons;
        [Tooltip("Desenho do campo no chão, com 1 m de raio.")]
        [SerializeField] private Transform view;
        [Tooltip("Dano por segundo com a arma fria.")]
        [SerializeField] private float coldDamage = 6f;
        [SerializeField] private float radius = 6f;
        [SerializeField] private float radiusPerLevel = 0.5f;
        [SerializeField] private float pulseDamage = 120f;
        [SerializeField] private float pulseRadius = 12f;

        private static readonly int HeatId = Shader.PropertyToID("_Heat");
        private MaterialPropertyBlock block;
        private Renderer viewRenderer;
        private AudioSource sound;

        public override UpgradeKind Kind => UpgradeKind.Campo;
        private float Radius => Area(radius + radiusPerLevel * (Level - 1));

        protected override void Awake()
        {
            base.Awake();
            block = new MaterialPropertyBlock();
            viewRenderer = view.GetComponentInChildren<Renderer>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            weapons.OnOverheated += Weapons_Overheated;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            weapons.OnOverheated -= Weapons_Overheated;
        }

        protected override void OnRefreshed() => view.gameObject.SetActive(Level > 0);
        protected override void Stop()
        {
            view.gameObject.SetActive(false);
            if (sound != null) sound.Stop();
        }

        protected override void Tick(float dt)
        {
            Vector3 ground = PlayerPoint;
            if (ZeroGravity.Active) ground += Vector3.up * 1.6f; // sem chão, o anel fica na cintura
            else if (Physics.Raycast(ground + Vector3.up, Vector3.down, out RaycastHit hit, 30f, worldMask, QueryTriggerInteraction.Ignore)) ground = hit.point;
            view.position = ground + Vector3.up * 0.06f;
            view.localScale = Vector3.one * Radius;
            if (sound == null) sound = HordeSounds.Instance.NewLoop(HordeSounds.Instance.fieldLoop, view);
            HordeSounds.Fade(sound, HordeSounds.Instance.fieldLoop.volume * Mathf.Lerp(0.4f, 1f, weapons.Temperature));
            block.SetFloat(HeatId, weapons.Temperature);
            viewRenderer.SetPropertyBlock(block);
        }

        protected override float AttackInterval => interval;

        protected override bool Attack()
        {
            float perSecond = Mathf.Lerp(coldDamage * RunStats.Damage, Damage, weapons.Temperature);
            Blast(PlayerPoint + Vector3.up * 1.6f, Radius, perSecond * interval, DamageSource.Campo);
            return true;
        }

        private void Weapons_Overheated()
        {
            if (!Evolved) return;
            HordeVfx.Play(HordeVfx.Instance.pulse, PlayerPoint + Vector3.up * 0.3f, Area(pulseRadius), 0.6f);
            HordeVfx.Play(HordeVfx.Instance.blast, PlayerPoint + Vector3.up, Area(pulseRadius) * 0.6f, 1f);
            TesteAssets.Instance.PlayExplosion(PlayerPoint, 0.8f);
            CameraFeel.Instance.Shake(0.6f);
            Blast(PlayerPoint + Vector3.up, Area(pulseRadius), pulseDamage * RunStats.Damage, DamageSource.Campo);
        }

        public override string Preview(int level, float power, int nextLevel, float nextPower) =>
            RunProgress.Change("Dano por segundo", RunProgress.Number(DamageAt(power)), RunProgress.Number(DamageAt(nextPower)))
            + "\n" + RunProgress.Change("Raio (m)", level == 0 ? "0" : (radius + radiusPerLevel * (level - 1)).ToString("0.0"), (radius + radiusPerLevel * (nextLevel - 1)).ToString("0.0"));
    }
}
