using System;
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
            public Sprite icon;
            [Tooltip("Quanto dura (s). 0 = acontece na hora.")]
            public float duration;
            [Tooltip("Cura, dano, almas ou proteção, conforme o tipo.")]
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
        [SerializeField] private float[] weights = { 62f, 25f, 10f, 3f };
        [Tooltip("Chance de um inimigo comum soltar um.")]
        [SerializeField, Range(0f, 0.05f)] private float dropChance = 0.002f;
        [SerializeField] private int maxActive = 3;
        [SerializeField] private float orbitalRadius = 40f;

        public List<Active> Current { get; } = new List<Active>();
        public List<Powerup> OnGround { get; } = new List<Powerup>();

        private void Awake() => Instance = this;
        private void OnEnable() => Enemy.OnAnyDamaged += Enemy_Damaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= Enemy_Damaged;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Enemy_Damaged(EnemyHit hit)
        {
            if (!hit.died || hit.enemy.IsBoss || hit.enemy.IsCopy || RunController.Instance.IsFinalBoss) return;
            if (hit.enemy.IsElite) Drop(hit.enemy.transform.position, Rarity.Incomum);
            else if (UnityEngine.Random.value < dropChance) Drop(hit.enemy.transform.position, Rarity.Comum);
        }

        // Solta um item no chão, desta raridade ou melhor.
        public void Drop(Vector3 position, Rarity minimum)
        {
            position.y = 0f;
            Info info = RunController.Instance.IsFinalBoss ? infos[UnityEngine.Random.Range(0, 2)] : Roll(minimum); // na luta final, só Reparo e Célula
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
            HordeSounds.Instance.cardChosen.Play();
            RunController.Instance.Notify(info.title);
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
                case PowerupKind.BlindagemDeFase:
                    PlayerHealth.Instance.IsPhased = true;
                    HordeVfx.Play(vfx.phaseShield, feet + Vector3.up * 0.3f, 1f, info.duration, Player.Instance.transform);
                    break;
            }
            if (info.duration > 0f) StartTimer(info);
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
        }

        private void Update()
        {
            bool changed = false;
            for (int i = Current.Count - 1; i >= 0; i--)
            {
                Active item = Current[i];
                item.left -= Time.deltaTime;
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
                    case PowerupKind.CargaPerfurante: RunStats.Pierce += 3; break;
                    case PowerupKind.Sincronia:
                        RunStats.HeatPerShot = 0f;
                        RunStats.FireInterval *= 0.5f;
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
