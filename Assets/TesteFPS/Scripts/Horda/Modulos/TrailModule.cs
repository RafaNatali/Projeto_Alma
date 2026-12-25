using System;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Rastro térmico: o dash deixa fogo no chão. REENTRADA: o fogo dura mais e o dash termina numa explosão.
    public class TrailModule : WeaponModule
    {
        [Header("Rastro")]
        [Tooltip("Chama no chão.")]
        [SerializeField] private GameObject firePrefab;
        [SerializeField] private float width = 2.5f;
        [Tooltip("Tempo aceso (s).")]
        [SerializeField] private float life = 3f;
        [SerializeField] private float evolvedLife = 5f;
        [Tooltip("Tempo de dash que deixa fogo (s).")]
        [SerializeField] private float dashTime = 0.5f;
        [SerializeField] private float blastDamage = 80f;
        [SerializeField] private float blastRadius = 6f;

        private struct Fire
        {
            public GameObject view;
            public Vector3 position;
            public float end;
        }

        private readonly List<Fire> fires = new List<Fire>();
        private Vector3 lastFire;
        private float dashing;
        private AudioSource sound;

        public override UpgradeKind Kind => UpgradeKind.Rastro;

        // No Start, porque o Player só existe depois do Awake dele.
        private void Start() => Player.Instance.OnDashExecuted += Player_Dash;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Player.Instance != null) Player.Instance.OnDashExecuted -= Player_Dash;
        }

        private void Player_Dash(object sender, EventArgs e)
        {
            if (Level == 0) return;
            dashing = dashTime;
            lastFire = PlayerPoint;
            AddFire(PlayerPoint);
        }

        protected override void Tick(float dt)
        {
            if (dashing > 0f)
            {
                dashing -= dt;
                Vector3 moved = PlayerPoint - lastFire;
                float step = width * 0.8f;
                while (moved.magnitude >= step)
                {
                    lastFire += moved.normalized * step;
                    AddFire(lastFire);
                    moved = PlayerPoint - lastFire;
                }
                if (dashing <= 0f && Evolved)
                {
                    HordeVfx.Play(HordeVfx.Instance.blast, PlayerPoint + Vector3.up, Area(blastRadius), 1f);
                    HordeVfx.Play(HordeVfx.Instance.pulse, PlayerPoint + Vector3.up * 0.3f, Area(blastRadius), 0.6f);
                    TesteAssets.Instance.PlayExplosion(PlayerPoint, 0.6f);
                    Blast(PlayerPoint + Vector3.up, Area(blastRadius), blastDamage * RunStats.Damage, DamageSource.Rastro);
                }
            }
            if (sound == null) sound = HordeSounds.Instance.NewLoop(HordeSounds.Instance.trailLoop, transform);
            if (fires.Count > 0) sound.transform.position = fires[fires.Count - 1].position;
            HordeSounds.Fade(sound, fires.Count > 0 ? HordeSounds.Instance.trailLoop.volume : 0f);
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                if (Time.time < fires[i].end) continue;
                TesteAssets.Instance.Release(firePrefab, fires[i].view);
                fires.RemoveAt(i);
            }
        }

        private void AddFire(Vector3 point)
        {
            if (ZeroGravity.Active) point += Vector3.up; // queima no próprio caminho do dash
            else if (Physics.Raycast(point + Vector3.up, Vector3.down, out RaycastHit hit, 30f, worldMask, QueryTriggerInteraction.Ignore)) point = hit.point;
            GameObject view = TesteAssets.Instance.Get(firePrefab, point, Quaternion.identity);
            view.transform.localScale = Vector3.one * Area(width) / 2.5f;
            fires.Add(new Fire { view = view, position = point, end = Time.time + (Evolved ? evolvedLife : life) });
        }

        // Cada inimigo queima uma vez por passada, mesmo em cima de duas chamas.
        protected override float AttackInterval => interval;

        protected override bool Attack()
        {
            if (fires.Count == 0) return true;
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.Active.Count) continue;
                Enemy enemy = Enemy.Active[i];
                foreach (Fire fire in fires)
                {
                    Vector3 offset = enemy.Center - fire.position;
                    float reach = Area(width) * 0.5f + enemy.Radius;
                    if (ZeroGravity.Active)
                    {
                        if (offset.magnitude > reach + 1.5f) continue;
                    }
                    else if (offset.x * offset.x + offset.z * offset.z > reach * reach || Mathf.Abs(offset.y) > 5f) continue;
                    enemy.TakeDamage(Damage * interval, enemy.Center, DamageSource.Rastro);
                    break;
                }
            }
            return true;
        }

        protected override void Stop()
        {
            foreach (Fire fire in fires) TesteAssets.Instance.Release(firePrefab, fire.view);
            fires.Clear();
            if (sound != null) sound.Stop();
        }

        public override string Preview(int level, float power, int nextLevel, float nextPower) =>
            RunProgress.Change("Dano por segundo", RunProgress.Number(DamageAt(power)), RunProgress.Number(DamageAt(nextPower)));
    }
}
