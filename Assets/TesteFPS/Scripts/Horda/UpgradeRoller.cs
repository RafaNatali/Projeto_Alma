using System;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Único lugar que sorteia raridade e cartas. Com semente, repete sempre os mesmos sorteios: serve para os testes.
    public class UpgradeRoller
    {
        private const int PityLevels = 10;          // tantas escolhas sem raro garantem um
        private const float ProtocolChance = 0.2f;  // de uma carta incomum ou melhor virar Protocolo

        public const float LuckLimit = 0.5f;        // sorte acima disto não muda o sorteio

        private readonly System.Random random;
        private int withoutRare;

        public UpgradeRoller(int seed = 0) => random = seed == 0 ? new System.Random() : new System.Random(seed);

        // Sorte (0 a 0,5) empurra o sorteio para cima: 1x, 1+S, (1+S)² e (1+S)³.
        public Rarity RollRarity(float[] weights, float luck, Rarity minimum = Rarity.Comum)
        {
            float boost = 1f + Mathf.Clamp(luck, 0f, LuckLimit), total = 0f;
            for (int i = (int)minimum; i < weights.Length; i++) total += weights[i] * Mathf.Pow(boost, i);
            float roll = (float)random.NextDouble() * total;
            for (int i = (int)minimum; i < weights.Length; i++)
            {
                roll -= weights[i] * Mathf.Pow(boost, i);
                if (roll <= 0f) return (Rarity)i;
            }
            return Rarity.Lendario;
        }

        // options: upgrades com nível. protocols: os que ainda podem sair. forced entra com certeza, se não for null.
        // weightOf: chance de cada um, que depende do que o jogador já tem.
        public List<UpgradeCard> Roll(List<UpgradeData> options, List<UpgradeData> protocols, UpgradeData forced, int count, float[] weights, float luck, Rarity minimum, Func<UpgradeData, float> weightOf)
        {
            List<UpgradeData> left = new List<UpgradeData>(options);
            List<UpgradeData> rules = new List<UpgradeData>(protocols);
            List<UpgradeCard> cards = new List<UpgradeCard>();
            bool guaranteed = withoutRare >= PityLevels;
            while (cards.Count < count)
            {
                Rarity floor = guaranteed && cards.Count == 0 && minimum < Rarity.Raro ? Rarity.Raro : minimum;
                Rarity rarity = RollRarity(weights, luck, floor);
                UpgradeData data = null;
                if (forced != null)
                {
                    data = forced;
                    forced = null;
                }
                else if (rarity > Rarity.Comum && random.NextDouble() < ProtocolChance) data = PickProtocol(rules, rarity);
                if (data == null && left.Count > 0) data = PickByWeight(left, weightOf);
                if (data == null) break;
                left.Remove(data);
                rules.Remove(data);
                cards.Insert(random.Next(cards.Count + 1), new UpgradeCard { data = data, rarity = rarity, power = RarityStyle.PowerOf(rarity) });
            }
            withoutRare = cards.Exists(card => card.rarity >= Rarity.Raro) ? 0 : withoutRare + 1;
            return cards;
        }

        private UpgradeData PickProtocol(List<UpgradeData> protocols, Rarity rarity)
        {
            List<UpgradeData> same = protocols.FindAll(data => data.rarity == rarity);
            return same.Count == 0 ? null : same[random.Next(same.Count)];
        }

        private UpgradeData PickByWeight(List<UpgradeData> options, Func<UpgradeData, float> weightOf)
        {
            float total = 0f;
            foreach (UpgradeData data in options) total += weightOf(data);
            float roll = (float)random.NextDouble() * total;
            foreach (UpgradeData data in options)
            {
                roll -= weightOf(data);
                if (roll <= 0f) return data;
            }
            return options[options.Count - 1];
        }
    }
}
