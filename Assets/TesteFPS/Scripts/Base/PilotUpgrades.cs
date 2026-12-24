using UnityEngine;

namespace TesteFPS
{
    // Ordem gravada no arquivo salvo: novos sempre no fim.
    public enum PilotUpgrade { Casco, Calibre, Cadencia, Dissipador, Reator, Atuadores, Captacao, Sorte, Reparo, Ogivas, Trocas, CorpoReserva }

    // Melhorias permanentes, compradas com o Neferium da carteira na aba PILOTO.
    // Valem em todo contrato. O treino não muda.
    public static class PilotUpgrades
    {
        public class Info
        {
            public string title, effect; // {0} = valor total no nível mostrado
            public int maxLevel, baseCost;
            public float amount;         // por nível
        }

        private const float CostGrowth = 1.6f; // cada nível custa 60% a mais que o anterior

        // Na ordem do enum.
        private static readonly Info[] infos =
        {
            new Info { title = "CASCO REFORÇADO", effect = "+{0} de vida", maxLevel = 5, baseCost = 400, amount = 20f },
            new Info { title = "CALIBRE", effect = "+{0}% de dano em tudo", maxLevel = 5, baseCost = 600, amount = 6f },
            new Info { title = "CADÊNCIA", effect = "+{0}% de cadência em tudo", maxLevel = 5, baseCost = 600, amount = 4f },
            new Info { title = "ARREFECIMENTO", effect = "-{0}% de calor por tiro", maxLevel = 5, baseCost = 300, amount = 6f },
            new Info { title = "REATOR", effect = "+{0} de energia", maxLevel = 5, baseCost = 300, amount = 15f },
            new Info { title = "ATUADORES", effect = "+{0}% de velocidade", maxLevel = 3, baseCost = 400, amount = 4f },
            new Info { title = "CAPTAÇÃO", effect = "+{0}% de alcance das almas", maxLevel = 5, baseCost = 300, amount = 12f },
            new Info { title = "SORTE", effect = "+{0}% de sorte nas cartas", maxLevel = 5, baseCost = 500, amount = 6f },
            new Info { title = "AUTORREPARO", effect = "+{0} de vida por segundo", maxLevel = 3, baseCost = 800, amount = 0.5f },
            new Info { title = "OGIVAS", effect = "+{0}% de dano dos mísseis", maxLevel = 5, baseCost = 400, amount = 8f },
            new Info { title = "SEGUNDA OPINIÃO", effect = "+{0} troca de cartas", maxLevel = 3, baseCost = 1000, amount = 1f },
            new Info { title = "CORPO RESERVA", effect = "começa com {0} vida extra", maxLevel = 1, baseCost = 12000, amount = 1f }
        };

        public static int Count => infos.Length;
        public static Info Of(PilotUpgrade kind) => infos[(int)kind];

        public static int Level(PilotUpgrade kind)
        {
            int[] levels = SaveSystem.Current.pilot;
            return (int)kind < levels.Length ? Mathf.Clamp(levels[(int)kind], 0, Of(kind).maxLevel) : 0;
        }

        public static float Amount(PilotUpgrade kind) => Of(kind).amount * Level(kind);

        // Preço para sair deste nível, arredondado de 50 em 50.
        private static int CostAt(PilotUpgrade kind, int level) => Mathf.RoundToInt(Of(kind).baseCost * Mathf.Pow(CostGrowth, level) / 50f) * 50;
        public static int NextCost(PilotUpgrade kind) => CostAt(kind, Level(kind));

        public static string Effect(PilotUpgrade kind, int level) =>
            string.Format(Of(kind).effect, (Of(kind).amount * level).ToString("0.#", RunResultPanel.Culture));

        public static void Buy(PilotUpgrade kind)
        {
            SaveData save = SaveSystem.Current;
            int cost = NextCost(kind);
            if (Level(kind) >= Of(kind).maxLevel || save.wallet < cost) return;
            if (save.pilot.Length < Count) System.Array.Resize(ref save.pilot, Count);
            save.wallet -= cost;
            save.pilot[(int)kind]++;
        }

        // Tudo o que já foi gasto aqui.
        public static int Spent()
        {
            int total = 0;
            for (int i = 0; i < Count; i++)
                for (int level = 0; level < Level((PilotUpgrade)i); level++) total += CostAt((PilotUpgrade)i, level);
            return total;
        }

        // Devolve 100%: errar uma compra não pode estragar o jogo salvo.
        public static void Refund()
        {
            SaveSystem.Current.wallet += Spent();
            SaveSystem.Current.pilot = new int[Count];
        }

        // Chamado pelo RunProgress junto com as peças.
        public static void Apply()
        {
            RunStats.ExtraHealth += Amount(PilotUpgrade.Casco);
            RunStats.Damage *= 1f + Amount(PilotUpgrade.Calibre) / 100f;
            RunStats.FireInterval /= 1f + Amount(PilotUpgrade.Cadencia) / 100f;
            RunStats.HeatPerShot *= 1f - Amount(PilotUpgrade.Dissipador) / 100f;
            RunStats.ExtraEnergy += Amount(PilotUpgrade.Reator);
            RunStats.Speed *= 1f + Amount(PilotUpgrade.Atuadores) / 100f;
            RunStats.SoulRange *= 1f + Amount(PilotUpgrade.Captacao) / 100f;
            RunStats.Luck += Amount(PilotUpgrade.Sorte) / 100f;
            RunStats.HealPerSecond += Amount(PilotUpgrade.Reparo);
            RunStats.MissileDamage *= 1f + Amount(PilotUpgrade.Ogivas) / 100f;
        }
    }
}
