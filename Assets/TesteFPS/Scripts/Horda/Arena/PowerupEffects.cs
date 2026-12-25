using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Sorteia, solta e aplica os powerups. Os que duram mudam o RunStats enquanto estão ativos.
    public class PowerupEffects : MonoBehaviour
    {
        [Serializable]
        public class Info
        {
            public PowerupKind kind;
            public Rarity rarity;
            public string title;
            [Tooltip("O que ele faz, em poucas palavras. Aparece ao pegar.")]
            public string effect;
            public Sprite icon;
            [Tooltip("Quanto dura (s). 0 = acontece na hora.")]
            public float duration;
            [Tooltip("Cura, dano, almas ou proteção, conforme o tipo. Nos bônus, 0,4 = 40%.")]
            public float amount;
        }

        public class Active
        {
            public Info info;
            public float left; // s
        }

        public static PowerupEffects Instance { get; private set; }

        [SerializeField] private RunProgress progress;
        [SerializeField] private SoulOrbs souls;
        [SerializeField] private Powerup prefab;
        [SerializeField] private Info[] infos;
        [Tooltip("Chance de cada raridade, do comum ao lendário.")]
        [SerializeField] private float[] weights = { 50f, 28f, 16f, 6f };
        [Tooltip("Chance de um inimigo comum soltar um.")]
        [SerializeField, Range(0f, 0.05f)] private float dropChance = 0.002f;
        [SerializeField] private int maxActive = 3;
        [SerializeField] private float orbitalRadius = 40f;

        public List<Active> Current { get; } = new List<Active>();
        public int SpareBodies { get; private set; } // vidas extras guardadas
        public List<Powerup> OnGround { get; } = new List<Powerup>();

        private void Awake()
        {
            Instance = this;
            if (!GameSession.InTraining) SpareBodies = PilotUpgrades.Level(PilotUpgrade.CorpoReserva);
        }
        private void OnEnable() => Enemy.OnAnyDamaged += Enemy_Damaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= Enemy_Damaged;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Enemy_Damaged(EnemyHit hit)
        {
            if (!hit.died) return;
            if (RunStats.HealOnKill > 0f) PlayerHealth.Instance.Heal(RunStats.HealOnKill);
            if (hit.enemy.IsCopy || RunController.Instance.IsFinalBoss) return;
            if (hit.enemy.IsBoss) Drop(hit.enemy.transform.position + Vector3.right * 5f, Rarity.Raro); // ao lado da caixa
            else if (hit.enemy.IsElite) Drop(hit.enemy.transform.position, Rarity.Incomum);
            else if (UnityEngine.Random.value < dropChance) Drop(hit.enemy.transform.position, Rarity.Comum);
        }

        // Solta um item no chão, desta raridade ou melhor.
        public void Drop(Vector3 position, Rarity minimum)
        {
            if (!ZeroGravity.Active) position.y = 0f; // sem gravidade, flutua onde caiu
            // Na luta final, metade é Reparo ou Célula e a outra metade ajuda de verdade.
            bool final = RunController.Instance.IsFinalBoss;
            Info info = final && UnityEngine.Random.value < 0.5f ? infos[UnityEngine.Random.Range(0, 2)] : Roll(final ? Rarity.Incomum : minimum);
            if (final && info.kind == PowerupKind.Succao) info = infos[0]; // não há almas para puxar
            Powerup item = Instantiate(prefab, position, Quaternion.identity);
            item.Setup(info);
            OnGround.Add(item);
            HordeSounds.Instance.crateAppears.Play(position, 1.3f);
        }

        private Info Roll(Rarity minimum)
        {
            float total = 0f;
            for (int i = (int)minimum; i < weights.Length; i++) total += weights[i];
            float value = UnityEngine.Random.value * total;
            int rarity = (int)minimum;
            while (rarity < weights.Length - 1 && value >= weights[rarity]) value -= weights[rarity++];
            List<Info> options = new List<Info>();
            foreach (Info info in infos) if ((int)info.rarity == rarity) options.Add(info);
            return options[UnityEngine.Random.Range(0, options.Count)];
        }

        public void Remove(Powerup item)
        {
            OnGround.Remove(item);
            Destroy(item.gameObject);
        }

        public void Use(Info info)
        {
            Vector3 feet = Player.Instance.transform.position;
            HordeVfx vfx = HordeVfx.Instance;
            (info.rarity == Rarity.Lendario ? HordeSounds.Instance.crateOpened : info.kind == PowerupKind.PulsoOrbital ? HordeSounds.Instance.bossExplosion : HordeSounds.Instance.cardChosen).Play();
            RunController.Instance.Notify(string.IsNullOrEmpty(info.effect) ? info.title : info.title + ": " + info.effect);
            switch (info.kind)
            {
                case PowerupKind.Reparo:
                    PlayerHealth.Instance.Heal(info.amount);
                    HordeVfx.Play(vfx.repair, feet, 1f, 1f, Player.Instance.transform);
                    break;
                case PowerupKind.Celula:
                    PlayerEnergy.Instance.Refill();
                    Player.Instance.RefillFuel();
                    HordeVfx.Play(vfx.cell, feet + Vector3.up * 2f, 1f, 1f, Player.Instance.transform);
                    break;
                case PowerupKind.Fragmento:
                    souls.Add(feet + Vector3.up * 2f, Mathf.RoundToInt(info.amount));
                    break;
                case PowerupKind.Succao:
                    souls.PullNow();
                    HordeVfx.Play(vfx.vortex, feet + Vector3.up * 0.3f, 2f, 1f, Player.Instance.transform);
                    break;
                case PowerupKind.Interferencia:
                    Enemy.FrozenUntil = Time.time + info.duration;
                    HordeVfx.Play(vfx.freeze, feet + Vector3.up * 0.3f, 1f, 1f);
                    break;
                case PowerupKind.PlacaExtra:
                    PlayerHealth.Instance.Shield = info.amount;
                    HordeVfx.Play(vfx.plate, feet + Vector3.up * 2f, 1f, 1f, Player.Instance.transform);
                    break;
                case PowerupKind.PulsoOrbital:
                    HordeVfx.Play(vfx.orbitalBeam, feet, 1f, 1f);
                    CameraFeel.Instance.Shake(1f);
                    Orbital(feet, info.amount);
                    break;
                case PowerupKind.PacoteDeMelhoria:
                    progress.AddCrate(Rarity.Raro);
                    break;
                case PowerupKind.NucleoDeMelhoria:
                    progress.AddPermanent(info.amount, 25f);
                    HordeVfx.Play(vfx.evolution, feet + Vector3.up * 1.6f, 1f, 1.5f, Player.Instance.transform);
                    break;
                case PowerupKind.CorpoReserva:
                    SpareBodies++;
                    HordeVfx.Play(vfx.plate, feet + Vector3.up * 2f, 1f, 1f, Player.Instance.transform);
                    break;
                case PowerupKind.Nanorreparo:
                case PowerupKind.DrenoVital:
                    HordeVfx.Play(vfx.repair, feet, 1f, 1f, Player.Instance.transform);
                    break;
                case PowerupKind.ModoTita:
                    CameraFeel.Instance.Shake(0.8f);
                    HordeVfx.Play(vfx.evolution, feet + Vector3.up * 1.6f, 1f, 1.5f, Player.Instance.transform);
                    break;
                case PowerupKind.BlindagemDeFase:
                    PlayerHealth.Instance.IsPhased = true;
                    HordeVfx.Play(vfx.phaseShield, feet + Vector3.up * 0.3f, 1f, info.duration, Player.Instance.transform);
                    break;
                case PowerupKind.SucataBoa:
                    progress.AddCargo(Mathf.RoundToInt(info.amount));
                    break;
                case PowerupKind.OndaDeChoque:
                    foreach (Enemy enemy in Enemy.Active)
                        if ((enemy.Center - feet).magnitude < 18f) enemy.Push((enemy.Center - feet).normalized * 26f);
                    Protocols.Burst(18f, info.amount, 2.4f);
                    Projectile.DestroyEnemyBullets(feet, 30f);
                    break;
                case PowerupKind.TempoMorto:
                    Enemy.SlowUntil = Time.time + info.duration;
                    HordeVfx.Play(vfx.freeze, feet + Vector3.up * 0.3f, 1f, 1f);
                    break;
                case PowerupKind.OficinaDeCampo:
                    PlayerHealth.Instance.Heal(info.amount);
                    PlayerEnergy.Instance.Refill();
                    PlayerWeapons weapons = Player.Instance.GetComponentInChildren<PlayerWeapons>();
                    if (weapons != null) weapons.CoolDown();
                    HordeVfx.Play(vfx.repair, feet, 1f, 1f, Player.Instance.transform);
                    break;
                case PowerupKind.TrevoDeMetal:
                    progress.AddPermanent(0f, 0f, info.amount);
                    break;
                case PowerupKind.PacoteDuplo:
                    progress.AddCrate(Rarity.Raro, 2);
                    break;
                case PowerupKind.ChuvaDeMorteiros:
                    StartCoroutine(Shells(info.amount));
                    break;
                case PowerupKind.BuracoNegro:
                    StartCoroutine(BlackHole(info.amount));
                    break;
            }
            if (info.duration > 0f) StartTimer(info);
        }

        // Golpe fatal: gasta uma vida extra, se houver, e afasta quem estava em cima.
        public bool UseSpareBody()
        {
            if (SpareBodies <= 0) return false;
            SpareBodies--;
            RunController.Instance.Notify("CORPO RESERVA ATIVADO", true);
            HordeSounds.Instance.evolution.Play();
            HordeVfx.Play(HordeVfx.Instance.pulse, Player.Instance.transform.position + Vector3.up * 0.3f, 14f, 0.8f);
            WeaponModule.Blast(Player.Instance.transform.position + Vector3.up * 1.6f, 14f, 150f, DamageSource.Protocolo);
            return true;
        }

        // Pegar um igual reinicia o tempo. Com três ativos, o que está mais perto de acabar dá lugar.
        private void StartTimer(Info info)
        {
            Active same = Current.Find(item => item.info.kind == info.kind);
            if (same != null) same.left = info.duration;
            else
            {
                if (Current.Count >= maxActive)
                {
                    Current.Sort((a, b) => a.left.CompareTo(b.left));
                    Finish(Current[0]);
                }
                Current.Add(new Active { info = info, left = info.duration });
            }
            progress.Recalculate();
        }

        private void Finish(Active item)
        {
            Current.Remove(item);
            if (item.info.kind == PowerupKind.PlacaExtra) PlayerHealth.Instance.Shield = 0f;
            if (item.info.kind == PowerupKind.BlindagemDeFase) PlayerHealth.Instance.IsPhased = false;
            if (item.info.kind == PowerupKind.Interferencia) Enemy.FrozenUntil = 0f;
            if (item.info.kind == PowerupKind.TempoMorto) Enemy.SlowUntil = 0f;
        }

        // Doze explosões em cima dos grupos mais próximos.
        private IEnumerator Shells(float damage)
        {
            for (int i = 0; i < 12 && !PlayerHealth.IsDead; i++)
            {
                Vector3 player = Player.Instance.transform.position;
                List<Enemy> near = Enemy.Active.FindAll(enemy => (enemy.Center - player).sqrMagnitude < 45f * 45f);
                if (near.Count > 0)
                {
                    Vector3 point = near[UnityEngine.Random.Range(0, near.Count)].Center;
                    HordeVfx.Play(HordeVfx.Instance.blast, point, 7f, 1f);
                    HordeSounds.Instance.mortarBlast.Play(point);
                    CameraFeel.Instance.ShakeAt(point, 0.3f, 50f);
                    WeaponModule.Blast(point, 7f, damage * RunStats.Damage, DamageSource.Protocolo);
                }
                yield return new WaitForSeconds(0.3f);
            }
        }

        // Puxa a horda para um ponto por três segundos e estoura.
        private IEnumerator BlackHole(float damage)
        {
            Vector3 forward = Camera.main.transform.forward;
            if (!ZeroGravity.Active) forward = new Vector3(forward.x, 0f, forward.z).normalized;
            Vector3 point = Player.Instance.transform.position + Vector3.up * 3f + forward * 16f;
            HordeVfx.Play(HordeVfx.Instance.vortex, point, 5f, 3f);
            for (float time = 0f; time < 3f; time += Time.deltaTime)
            {
                foreach (Enemy enemy in Enemy.Active)
                {
                    Vector3 to = point - enemy.transform.position;
                    if (enemy.IsBoss || to.magnitude > 38f || to.magnitude < 1.5f) continue;
                    if (enemy.IsGrounded) to.y = 0f;
                    enemy.transform.position += to.normalized * (22f * Time.deltaTime);
                }
                yield return null;
            }
            HordeVfx.Play(HordeVfx.Instance.blast, point, 14f, 1f);
            TesteAssets.Instance.PlayExplosion(point, 0.9f);
            CameraFeel.Instance.Shake(0.9f);
            WeaponModule.Blast(point, 14f, damage * RunStats.Damage, DamageSource.Protocolo);
        }

        // Adrenalina: quanto menos vida, mais dano.
        public float Adrenaline
        {
            get
            {
                foreach (Active item in Current) if (item.info.kind == PowerupKind.Adrenalina) return 1f + item.info.amount * (1f - PlayerHealth.Instance.Normalized);
                return 1f;
            }
        }

        private float stormTimer;

        // Os que agem o tempo todo enquanto duram.
        private void TickActive(PowerupKind kind, float amount)
        {
            Vector3 chest = Player.Instance.transform.position + Vector3.up * 2f;
            if (kind == PowerupKind.RedomaCortaBalas) Projectile.DestroyEnemyBullets(chest, amount);
            if (kind != PowerupKind.Tempestade) return;
            stormTimer -= Time.deltaTime;
            if (stormTimer > 0f) return;
            stormTimer = 0.45f;
            if (ChainArc.Strike(chest, null, 4, amount * RunStats.Damage, DamageSource.Protocolo, 24f) > 0) HordeSounds.Instance.arc.Play(chest);
        }

        private void Update()
        {
            bool changed = false;
            for (int i = Current.Count - 1; i >= 0; i--)
            {
                Active item = Current[i];
                item.left -= Time.deltaTime;
                if (!PlayerHealth.IsDead) TickActive(item.info.kind, item.info.amount);
                if (item.left > 0f && !(item.info.kind == PowerupKind.PlacaExtra && PlayerHealth.Instance.Shield <= 0f)) continue;
                Finish(item);
                changed = true;
            }
            if (changed) progress.Recalculate();
        }

        // Chamado pelo RunProgress depois de somar as cartas.
        public void ModifyStats()
        {
            foreach (Active item in Current)
            {
                switch (item.info.kind)
                {
                    case PowerupKind.Dissipador: RunStats.HeatPerShot = 0f; break;
                    case PowerupKind.PropulsaoLivre:
                        RunStats.DashCost = 0f;
                        RunStats.Speed *= 1.2f;
                        break;
                    case PowerupKind.MunicaoTermica: RunStats.Damage *= 1f + item.info.amount; break;
                    case PowerupKind.Nanorreparo: RunStats.HealPerSecond += item.info.amount; break;
                    case PowerupKind.OlhoClinico: RunStats.CritChance += item.info.amount; break;
                    case PowerupKind.SobrecargaDeModulos:
                        RunStats.ModuleInterval *= 0.5f;
                        RunStats.ModuleReach *= 1.2f;
                        break;
                    case PowerupKind.SalvaLivre:
                        RunStats.MissileCost *= 0.05f; // quase nada: com zero, a conta de quantos mísseis cabem na energia não fecha
                        RunStats.MissileCooldown *= 0.15f; // salva atrás de salva
                        RunStats.LockInterval *= 0.35f;
                        break;
                    case PowerupKind.DrenoVital: RunStats.HealOnKill += item.info.amount; break;
                    case PowerupKind.ModoTita:
                        RunStats.Damage *= 1f + item.info.amount;
                        RunStats.DamageTaken *= 0.5f;
                        break;
                    case PowerupKind.CargaPerfurante: RunStats.Pierce += 3; break;
                    case PowerupKind.Sincronia:
                        RunStats.HeatPerShot = 0f;
                        RunStats.FireInterval *= 0.5f;
                        break;
                    case PowerupKind.Lubrificante: RunStats.Speed *= 1f + item.info.amount; break;
                    case PowerupKind.BateriaDeBolso: RunStats.EnergyRegen *= 1f + item.info.amount; break;
                    case PowerupKind.LenteDeAumento:
                        RunStats.AimCircle *= 1.3f;
                        RunStats.LockInterval *= 0.5f;
                        break;
                    case PowerupKind.PolvoraSeca: RunStats.ExplosiveShot += item.info.amount; break;
                    case PowerupKind.GatilhoDuplo: RunStats.DoubleShot += item.info.amount; break;
                    case PowerupKind.Elastico: RunStats.Bounces += 2; break;
                    case PowerupKind.CascaGrossa: RunStats.DamageTaken *= 1f - item.info.amount; break;
                    case PowerupKind.ImaPotente: RunStats.SoulRange *= 1f + item.info.amount; break;
                    case PowerupKind.Refluxo:
                        RunStats.HeatPerShot *= 0.5f;
                        RunStats.Cooling *= 2.5f;
                        break;
                    case PowerupKind.SalvaExtra: RunStats.MissilesPerLock++; break;
                    case PowerupKind.Frenesi:
                        RunStats.FireInterval *= 0.6f;
                        RunStats.Speed *= 1.3f;
                        RunStats.HealOnKill += item.info.amount;
                        break;
                }
            }
        }

        private void Orbital(Vector3 center, float bossDamage)
        {
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.Active.Count) continue;
                Enemy enemy = Enemy.Active[i];
                if ((enemy.Center - center).sqrMagnitude > orbitalRadius * orbitalRadius) continue;
                enemy.TakeDamage(enemy.IsBoss || enemy.IsElite ? bossDamage : 99999f, enemy.Center, DamageSource.Protocolo);
            }
        }
    }
}
