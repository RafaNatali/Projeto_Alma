using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Ponte: dívida, abatimento e histórico das últimas partidas.
    public class BridgeTab : BaseTab
    {
        private bool confirmErase;
        private string lastPaid = ""; // mantém o cursor no mesmo botão depois de pagar

        public override void Enter()
        {
            confirmErase = false;
            lastPaid = "";
        }

        protected override void DrawContent()
        {
            MenuKit kit = screen.Kit;
            SaveData save = SaveSystem.Current;
            RectTransform panel = screen.Panel("Dívida", new Vector2(-560f, 230f), new Vector2(720f, 330f));
            kit.NewText(panel, "SALDO DEVEDOR", new Vector2(-335f, 130f), 20, TextAnchor.MiddleLeft).color = kit.Style.Label;
            kit.NewText(panel, RunResultPanel.Money(save.debt), new Vector2(-335f, 90f), 44, TextAnchor.MiddleLeft, true).color = save.debt > Economy.TotalDebt ? kit.Style.DangerText : kit.Style.Neutral;
            float paid = Economy.PaidFraction;
            kit.NewText(panel, (paid * 100f).ToString("0.0", RunResultPanel.Culture) + "% PAGO", new Vector2(335f, 90f), 26, TextAnchor.MiddleRight, true).color = kit.Style.Attention;
            Image fill = HudUI.NewBar("Dívida", panel, kit.Style.Track, kit.Style.Attention, new Vector2(670f, 14f), new Vector2(0f, 40f));
            fill.rectTransform.anchorMax = new Vector2(paid, 1f);
            HudUI.Divide(fill.transform.parent, 670f, 22f, 4, kit.Style.Plate); // marcos de 25%, 50% e 75%

            kit.NewText(panel, "NFS-0 É NEFERIUM: PAGA ITENS, MELHORIAS E A DÍVIDA. ABATER:", new Vector2(-335f, -12f), 20, TextAnchor.MiddleLeft).color = kit.Style.Label;
            PayButton(panel, "25%", -228f, save.wallet / 4);
            PayButton(panel, "50%", 0f, save.wallet / 2);
            PayButton(panel, "TUDO", 228f, save.wallet);

            RectTransform history = screen.Panel("Histórico", new Vector2(-560f, -165f), new Vector2(720f, 430f));
            kit.NewText(history, "CONTRATOS " + save.runs + "   CUMPRIDOS " + save.wins + "   ÓBITOS " + save.deaths + "   ABATES " + save.kills.ToString("N0", RunResultPanel.Culture), new Vector2(-335f, 184f), 20, TextAnchor.MiddleLeft).color = kit.Style.Label;
            string[] heads = { "RESULTADO", "TEMPO", "ABATES", "NFS-0" };
            float[] columns = { -335f, -60f, 110f, 335f };
            for (int c = 0; c < heads.Length; c++) kit.NewText(history, heads[c], new Vector2(columns[c], 144f), 18, c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true).color = kit.Style.Label;
            for (int i = 0; i < save.history.Count; i++)
            {
                string[] fields = save.history[i].Split('|');
                bool died = fields[0] == "ÓBITO";
                for (int c = 0; c < fields.Length; c++)
                {
                    string value = c == 3 ? int.Parse(fields[c]).ToString("N0", RunResultPanel.Culture) : fields[c];
                    kit.NewText(history, value, new Vector2(columns[c], 108f - i * 38f), 20, c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, c == 3).color = died ? kit.Style.DangerText : kit.Style.Neutral;
                }
            }
            DrawRewards(kit, save);

            // Dois cliques, para ninguém apagar sem querer.
            Button erase = screen.Kit.NewButton(screen.Content, confirmErase ? "CONFIRMAR: APAGA TUDO" : "APAGAR PROGRESSO", new Vector2(10f, 365f), new Vector2(320f, 60f), () =>
            {
                if (confirmErase)
                {
                    SaveSystem.Erase();
                    screen.Kit.Toast("PROGRESSO APAGADO");
                    screen.Mecha.Show();
                }
                confirmErase = !confirmErase;
                screen.Redraw();
            });
            if (confirmErase)
            {
                erase.GetComponentInChildren<Text>().color = kit.Style.DangerText;
                First = erase; // no controle, o segundo A cai aqui, e não em pagar a dívida
            }
            if (save.history.Count == 0) kit.NewText(history, "Nenhum contrato ainda.", new Vector2(-335f, 104f), 20, TextAnchor.MiddleLeft).color = kit.Style.Label;
        }

        // O que cada marco da dívida dá para sempre.
        private void DrawRewards(MenuKit kit, SaveData save)
        {
            string[] titles = { "25%  CAIXA INICIAL", "50%  SEGURO DE FROTA", "75%  LICENÇA DUPLA", "100%  QUITAÇÃO" };
            string[] effects = { "Todo contrato começa com uma carta incomum ou melhor.", "Morrer custa metade.", "Duas peças lendárias ao mesmo tempo.", "Um engrama lendário, uma vez só." };
            RectTransform panel = screen.Panel("Vantagens", new Vector2(25f, 55f), new Vector2(430f, 500f));
            kit.NewText(panel, "VANTAGENS DE QUEM PAGA", new Vector2(-195f, 220f), 20, TextAnchor.MiddleLeft).color = kit.Style.Label;
            for (int i = 0; i < titles.Length; i++)
            {
                bool reached = i < 3 ? save.milestone > i : save.debtCleared;
                float y = 172f - i * 98f;
                kit.NewText(panel, titles[i], new Vector2(-195f, y), 23, TextAnchor.MiddleLeft, true).color = reached ? kit.Style.Attention : kit.Style.Neutral;
                if (reached) kit.NewText(panel, "ATIVA", new Vector2(195f, y), 18, TextAnchor.MiddleRight, true).color = kit.Style.Attention;
                screen.Wrapped(panel, effects[i], new Vector2(-195f, y - 16f), new Vector2(390f, 56f), 19).color = kit.Style.Label;
            }
            screen.Wrapped(panel, "Não se perdem se a dívida subir de novo.", new Vector2(-195f, -212f), new Vector2(390f, 30f), 18).color = kit.Style.Label;
        }

        private void PayButton(Transform panel, string label, float x, int amount)
        {
            amount = Mathf.Min(amount, SaveSystem.Current.debt);
            Button button = screen.Kit.NewButton(panel, label + "  " + amount.ToString("N0", RunResultPanel.Culture), new Vector2(x, -78f), new Vector2(216f, 66f), () =>
            {
                Economy.PayDebt(amount);
                lastPaid = label;
                screen.PlayEquip();
                screen.Kit.Toast("DÍVIDA ABATIDA: " + RunResultPanel.Money(amount));
                if (CrewLines.CrossedMilestone(SaveSystem.Current)) screen.SayKey(SaveSystem.Current.milestone == 4 ? "QUITADA" : "MARCO");
                SaveSystem.Save();
                screen.Redraw();
            });
            if (amount <= 0) screen.Kit.Block(button, SaveSystem.Current.debt <= 0 ? "A DÍVIDA JÁ ESTÁ PAGA" : "A CARTEIRA ESTÁ VAZIA");
            if (First == null || label == lastPaid) First = button;
        }
    }
}
