using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Piloto: melhorias permanentes, pagas com a mesma carteira que abate a dívida.
    public class PilotTab : BaseTab
    {
        private const int Columns = 3;
        private int last; // mantém o cursor na mesma melhoria depois de comprar
        private bool confirmRefund;

        public override void Enter()
        {
            last = 0;
            confirmRefund = false;
        }

        protected override void DrawContent()
        {
            MenuKit kit = screen.Kit;
            for (int i = 0; i < PilotUpgrades.Count; i++) DrawCard(i);

            int spent = PilotUpgrades.Spent();
            HudLabel note = new HudLabel("Aviso", screen.Content, kit.Style, new Vector2(-926f, -352f), 20, false);
            note.rect.pivot = new Vector2(0f, 0.5f);
            note.Set("Valem em todos os contratos. O que você gastar aqui não abate a dívida.", kit.Style.Label);
            Button refund = kit.NewButton(screen.Content, confirmRefund ? "CONFIRMAR: DEVOLVER TUDO" : "DEVOLVER TUDO  +" + spent.ToString("N0", RunResultPanel.Culture), new Vector2(5f, -352f), new Vector2(370f, 56f), () =>
            {
                if (confirmRefund)
                {
                    PilotUpgrades.Refund();
                    kit.Toast("DEVOLVIDO: " + RunResultPanel.Money(spent));
                    SaveSystem.Save();
                }
                confirmRefund = !confirmRefund;
                screen.Redraw();
            });
            refund.GetComponentInChildren<Text>().fontSize = 20;
            if (spent == 0) kit.Block(refund, "NENHUMA MELHORIA COMPRADA AINDA");
            if (!confirmRefund) return;
            refund.GetComponentInChildren<Text>().color = kit.Style.DangerText;
            First = refund;
        }

        private void DrawCard(int index)
        {
            MenuKit kit = screen.Kit;
            PilotUpgrade kind = (PilotUpgrade)index;
            PilotUpgrades.Info info = PilotUpgrades.Of(kind);
            int level = PilotUpgrades.Level(kind), cost = PilotUpgrades.NextCost(kind);
            bool full = level >= info.maxLevel, canPay = SaveSystem.Current.wallet >= cost;

            Button card = kit.NewCard(screen.Content, info.title, new Vector2(-745f + index % Columns * 375f, 338f - index / Columns * 168f), new Vector2(362f, 156f), () =>
            {
                last = index;
                confirmRefund = false;
                PilotUpgrades.Buy(kind);
                screen.PlayEquip();
                kit.Toast(info.title + ": " + PilotUpgrades.Effect(kind, PilotUpgrades.Level(kind)));
                SaveSystem.Save();
                screen.Redraw();
            });
            HudUI.NewImage("Ícone", card.transform, screen.PilotIcon(kind), level > 0 ? kit.Style.Attention : kit.Style.Neutral, Vector2.one * 52f, new Vector2(-142f, 38f)).preserveAspect = true;
            kit.NewText(card.transform, info.title, new Vector2(-104f, 52f), 22, TextAnchor.MiddleLeft, true);
            // Um traço por nível.
            for (int i = 0; i < info.maxLevel; i++)
                HudUI.NewImage("Nível", card.transform, null, i < level ? kit.Style.Attention : kit.Style.Track, new Vector2(36f, 6f), new Vector2(-86f + i * 42f, 26f));
            kit.NewText(card.transform, level == 0 ? "Ainda não comprado" : "Agora: " + PilotUpgrades.Effect(kind, level), new Vector2(-166f, -4f), 18, TextAnchor.MiddleLeft).color = kit.Style.Label;
            if (!full) kit.NewText(card.transform, "Próximo: " + PilotUpgrades.Effect(kind, level + 1), new Vector2(-166f, -28f), 18, TextAnchor.MiddleLeft);
            Text price = kit.NewText(card.transform, full ? "NO MÁXIMO" : RunResultPanel.Money(cost), new Vector2(166f, -58f), 20, TextAnchor.MiddleRight, true);
            price.color = full ? kit.Style.Attention : canPay ? kit.Style.Neutral : kit.Style.DangerText;
            if (full) kit.Block(card, "ESTA MELHORIA JÁ ESTÁ NO MÁXIMO");
            else if (!canPay) kit.Block(card, "FALTAM " + RunResultPanel.Money(cost - SaveSystem.Current.wallet));
            if (index == last) First = card;
        }
    }
}
