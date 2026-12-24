using UnityEngine;

namespace TesteFPS
{
    // Níveis de ameaça: dificuldade opcional do contrato de 20 minutos. Vencer num nível abre o seguinte.
    // O nível 0 é o contrato de sempre. Todos os números ficam nesta tabela.
    public static class Threat
    {
        public class Level
        {
            public string name;
            public float commons, bosses, damage; // multiplicam a vida dos comuns, a dos chefes e o dano que o jogador leva
            public int group;                     // quantos entram de uma vez quando a arena está vazia demais
            public float eliteEvery;              // multiplica o intervalo entre as elites
            public int pay;                       // somado ao pagamento do contrato
            public int prize;                     // só na primeira vitória neste nível
            public bool prizeEngram;
            public Rarity engram;
        }

        private static readonly Level[] levels =
        {
            new Level { name = "0", commons = 1f, bosses = 1f, damage = 1f, group = 2, eliteEvery = 1f },
            new Level { name = "I", commons = 1.25f, bosses = 1.1f, damage = 1.3f, group = 3, eliteEvery = 0.93f, pay = 1000, prize = 1000 },
            new Level { name = "II", commons = 1.55f, bosses = 1.2f, damage = 1.6f, group = 4, eliteEvery = 0.87f, pay = 2000, prizeEngram = true, engram = Rarity.Raro },
            new Level { name = "III", commons = 1.9f, bosses = 1.3f, damage = 2f, group = 5, eliteEvery = 0.8f, pay = 3000, prize = 2500 },
            new Level { name = "IV", commons = 2.35f, bosses = 1.45f, damage = 2.5f, group = 6, eliteEvery = 0.73f, pay = 4000, prizeEngram = true, engram = Rarity.Raro },
            new Level { name = "V", commons = 2.9f, bosses = 1.6f, damage = 3f, group = 8, eliteEvery = 0.67f, pay = 5000, prizeEngram = true, engram = Rarity.Lendario }
        };

        public static int Max => levels.Length - 1;
        public static int Chosen => Mathf.Clamp(SaveSystem.Current.threat, 0, Mathf.Min(Max, SaveSystem.Current.threatMax));
        public static Level Of(int index) => levels[index];

        // O que vale agora. No treino e no contrato curto é sempre o nível 0.
        public static Level Now => RunController.IsRunning && GameSession.Mode == GameMode.Contrato ? levels[Chosen] : levels[0];

        // "INIMIGOS +25%   DANO +30%   PAGA +1.000". Inimigos = a vida deles.
        public static string Describe(int index)
        {
            Level level = levels[index];
            if (index == 0) return "O CONTRATO NORMAL";
            return "INIMIGOS +" + Mathf.RoundToInt((level.commons - 1f) * 100f) + "%   DANO +" + Mathf.RoundToInt((level.damage - 1f) * 100f) + "%   PAGA +" + level.pay.ToString("N0", RunResultPanel.Culture);
        }

        // Contrato longo vencido: abre o próximo nível e, na primeira vez, entrega o prêmio. Devolve o texto do prêmio.
        public static string Win(SaveData save)
        {
            int index = Chosen;
            Level level = levels[index];
            if (index == save.threatMax && save.threatMax < Max) save.threatMax++;
            if (index <= save.threatPaid) return "";
            save.threatPaid = index;
            save.wallet += level.prize;
            if (level.prizeEngram) save.engrams.Add(new Engram { rarity = level.engram });
            return level.prizeEngram ? "1 engrama " + RarityStyle.NameOf(level.engram).ToLowerInvariant() : RunResultPanel.Money(level.prize);
        }
    }
}
