using System;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Sorteia os engramas que caem e guarda os que o jogador pegou nesta partida.
    // Só vão para a base se ele extrair.
    public class EngramBag : MonoBehaviour
    {
        public static EngramBag Instance { get; private set; }

        public event Action OnChanged;

        [SerializeField] private EngramPickup prefab;
        [Tooltip("Comum, incomum, raro e lendário.")]
        [SerializeField] private Material[] rarityMaterials;
        [Tooltip("Chance de um inimigo comum soltar um.")]
        [SerializeField, Range(0f, 0.01f)] private float commonChance = 0f;
        [SerializeField, Range(0f, 1f)] private float eliteChance = 0.01f;
        [SerializeField, Range(0f, 1f)] private float minibossChance = 0.15f;
        [Tooltip("Chefes intermediários grandes. O último de cada contrato sempre solta um.")]
        [SerializeField, Range(0f, 1f)] private float bossChance = 0.45f;
        [Tooltip("Tantas partidas extraídas sem lendário garantem um no próximo chefe.")]
        [SerializeField] private int pityRuns = 5;

        public IReadOnlyList<Engram> Items => items;
        public IReadOnlyList<EngramPickup> OnGround => onGround;

        private readonly List<Engram> items = new List<Engram>();
        private readonly List<EngramPickup> onGround = new List<EngramPickup>();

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
            if (UnityEngine.Random.value < (hit.enemy.IsElite ? eliteChance : commonChance))
                Drop(hit.enemy.Center, new Engram { rarity = Economy.RollEngram(hit.enemy.IsElite ? Economy.Source.Elite : Economy.Source.Comum) });
        }

        // O último chefe sempre solta um. Os outros, só às vezes.
        // Enquanto a primeira peça não foi aberta, qualquer chefe solta um engrama de peça: é ele que apresenta o ciclo.
        public void BossKilled(Enemy enemy, RunDefinition.Boss boss)
        {
            Economy.Source source = boss.shadow ? Economy.Source.Sombra : boss.final || boss.bigCrate ? Economy.Source.Chefe : Economy.Source.Miniboss;
            SaveData save = SaveSystem.Current;
            bool first = !save.freePartUsed && save.engrams.Count + items.Count + onGround.Count == 0;
            float chance = first || boss.final || boss.shadow ? 1f : boss.bigCrate ? bossChance : minibossChance;
            if (UnityEngine.Random.value > chance) return;
            Engram engram = new Engram { rarity = Economy.RollEngram(source), forcePart = first };
            bool strong = source != Economy.Source.Miniboss;
            if (strong && save.runsWithoutLegendary >= pityRuns && !items.Exists(item => item.rarity == Rarity.Lendario)) engram.rarity = Rarity.Lendario;
            Drop(enemy.Center, engram);
        }

        public void Drop(Vector3 position, Engram engram)
        {
            EngramPickup pickup = Instantiate(prefab, position, Quaternion.identity);
            pickup.Setup(engram, rarityMaterials[(int)engram.rarity]);
            onGround.Add(pickup);
            HordeSounds.Instance.engramDrops.Play(position);
        }

        public void Collect(EngramPickup pickup)
        {
            onGround.Remove(pickup);
            Destroy(pickup.gameObject);
            HordeSounds.Instance.engramCollected.Play();
            Add(pickup.Engram);
        }

        private void Add(Engram engram)
        {
            items.Add(engram);
            string text = "ENGRAMA " + RarityStyle.NameOf(engram.rarity);
            if (items.Count > Economy.BackpackSize)
            {
                // Mochila cheia: sai o de menor raridade, que vira Neferium. O que garante a peça fica.
                Engram worst = null;
                foreach (Engram item in items) if (!item.forcePart && (worst == null || item.rarity < worst.rarity)) worst = item;
                items.Remove(worst);
                RunController.Instance.Progress.AddCargo(Economy.ExtraEngramValue);
                text = "MOCHILA CHEIA: UM ENGRAMA " + RarityStyle.NameOf(worst.rarity) + " VIROU " + Economy.ExtraEngramValue + " NFS-0";
            }
            RunController.Instance.Notify(text);
            OnChanged?.Invoke();
        }

        // Extração: o que ainda estava no chão também vem.
        public void CollectAll()
        {
            for (int i = onGround.Count - 1; i >= 0; i--) Collect(onGround[i]);
        }
    }
}
