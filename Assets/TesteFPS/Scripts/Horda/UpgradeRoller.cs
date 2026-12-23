using System.Collections.Generic;

namespace TesteFPS
{
    // Único lugar que sorteia cartas. Com semente, repete sempre os mesmos sorteios: serve para os testes.
    public class UpgradeRoller
    {
        private readonly System.Random random;

        public UpgradeRoller(int seed = 0) => random = seed == 0 ? new System.Random() : new System.Random(seed);

        // "forced" entra com certeza, se não for null.
        public List<UpgradeCard> Roll(List<UpgradeData> options, UpgradeData forced, int count)
        {
            List<UpgradeData> left = new List<UpgradeData>(options);
            List<UpgradeCard> cards = new List<UpgradeCard>();
            if (forced != null)
            {
                cards.Add(NewCard(forced));
                left.Remove(forced);
            }
            while (cards.Count < count && left.Count > 0)
            {
                UpgradeData pick = PickByWeight(left);
                left.Remove(pick);
                cards.Insert(random.Next(cards.Count + 1), NewCard(pick));
            }
            return cards;
        }

        // Por enquanto toda carta é comum e vale 1x. As chances por ato entram aqui.
        private UpgradeCard NewCard(UpgradeData data) => new UpgradeCard { data = data, rarity = Rarity.Comum, power = 1f };

        private UpgradeData PickByWeight(List<UpgradeData> options)
        {
            float total = 0f;
            foreach (UpgradeData data in options) total += data.weight;
            float roll = (float)random.NextDouble() * total;
            foreach (UpgradeData data in options)
            {
                roll -= data.weight;
                if (roll <= 0f) return data;
            }
            return options[options.Count - 1];
        }
    }
}
