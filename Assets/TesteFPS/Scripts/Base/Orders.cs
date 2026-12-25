using System;
using System.Collections.Generic;

namespace TesteFPS
{
    // Ordens: objetivos que se cumprem uma vez só e pagam um prêmio. Conferidas no fim de cada contrato.
    public static class Orders
    {
        public class Order
        {
            public string id;                        // gravado no arquivo salvo: não mudar
            public string title;
            public int prize;                        // 0 = o prêmio é um engrama raro
            public Func<RunController, bool, bool> done; // contrato que acabou, morreu?
            public Func<SaveData, string> progress;  // "12.000 de 25.000", se fizer sentido
        }

        public const int KillsGoal = 25000;

        public static readonly Order[] All =
        {
            new Order { id = "vanguarda", title = "Derrube uma VANGUARDA", prize = 500, done = (run, died) => run.Downed.Contains("VANGUARDA") },
            new Order { id = "evoluir", title = "Evolua uma arma ou um módulo", prize = 800, done = (run, died) => run.Progress.Evolutions >= 1 },
            new Order { id = "extrair", title = "Extraia antes do fim", prize = 800, done = (run, died) => !died && run.Pay < 1f },
            new Order { id = "curto", title = "Cumpra o contrato curto", prize = 1000, done = (run, died) => Won(run, died) && GameSession.Mode == GameMode.ContratoCurto },
            new Order { id = "dez", title = "Chegue a 10 minutos no contrato longo", prize = 1000, done = (run, died) => run.Elapsed >= 600f },
            new Order { id = "bastiao", title = "Derrube o BASTIÃO", prize = 1500, done = (run, died) => run.Downed.Contains("BASTIÃO") },
            new Order { id = "protocolos", title = "Junte 3 protocolos num contrato", prize = 1500, done = (run, died) => run.Progress.Count(UpgradeCategory.Protocolo) >= 3 },
            new Order { id = "quatro", title = "Faça 4 evoluções num contrato", prize = 2000, done = (run, died) => run.Progress.Evolutions >= 4 },
            new Order { id = "sem_modulo", title = "Cumpra o contrato curto sem nenhum módulo", prize = 2000, done = (run, died) => Won(run, died) && GameSession.Mode == GameMode.ContratoCurto && run.Progress.Count(UpgradeCategory.Modulo) == 0 },
            new Order { id = "abates", title = "Some 25.000 abates", prize = 3000, done = (run, died) => SaveSystem.Current.kills >= KillsGoal,
                progress = save => Math.Min(save.kills, KillsGoal).ToString("N0", RunResultPanel.Culture) + " de " + KillsGoal.ToString("N0", RunResultPanel.Culture) },
            new Order { id = "longo", title = "Cumpra o contrato de 20 minutos", done = (run, died) => Won(run, died) && GameSession.Mode == GameMode.Contrato },
            new Order { id = "familias", title = "Cumpra contratos com 4 tipos de arma", done = (run, died) => Families(SaveSystem.Current) >= 4, progress = save => Math.Min(Families(save), 4) + " de 4" }
        };

        public static bool IsDone(Order order) => SaveSystem.Current.orders.Contains(order.id);
        public static string PrizeText(Order order) => order.prize > 0 ? RunResultPanel.Money(order.prize) : "1 engrama raro";
        private static bool Won(RunController run, bool died) => !died && run.Pay >= 1f;

        private static int Families(SaveData save)
        {
            int count = 0;
            for (int i = 0; i < 5; i++) if ((save.familyWins & (1 << i)) != 0) count++;
            return count;
        }

        // Paga o que foi cumprido agora e devolve a lista, para a tela final mostrar.
        public static List<Order> Check(RunController run, bool died)
        {
            SaveData save = SaveSystem.Current;
            if (Won(run, died)) save.familyWins |= 1 << (int)Loadout.Equipped.WeaponData.family;
            List<Order> finished = new List<Order>();
            foreach (Order order in All)
            {
                if (IsDone(order) || !order.done(run, died)) continue;
                save.orders.Add(order.id);
                save.wallet += order.prize;
                if (order.prize == 0) save.engrams.Add(new Engram { rarity = Rarity.Raro });
                finished.Add(order);
            }
            return finished;
        }
    }
}
