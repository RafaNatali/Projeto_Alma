using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Oficina: escolher o engrama, dizer se quer arma ou peça, pagar e ficar com um de dois resultados.
    public class WorkshopTab : BaseTab
    {
        private const int PerPage = 8;
        private Engram chosen;
        private List<ItemInstance> results;
        private int pageIndex;
        private bool confirmSell, focusReinforce;

        public override void Enter()
        {
            chosen = null;
            confirmSell = false;
        }
        public override bool Locked => results != null;

        protected override void DrawContent()
        {
            SaveData save = SaveSystem.Current;
            // A câmera da nave acompanha: oficina, bancada com o engrama e mecha com o resultado.
            bool choosing = results == null && chosen != null && save.engrams.Contains(chosen);
            screen.Ship.ShowEngram(choosing ? chosen.rarity : (Rarity?)null);
            screen.Ship.LookAt(results != null ? ShipInterior.View.Resultado : choosing ? ShipInterior.View.Bancada : ShipInterior.View.Oficina);
            if (results != null) DrawResults();
            else if (choosing) DrawChoice(save);
            else DrawEngrams(save);
        }

        private void DrawEngrams(SaveData save)
        {
            MenuKit kit = screen.Kit;
            screen.Panel("Engramas", new Vector2(0f, -284f), new Vector2(1820f, 252f));
            kit.NewText(screen.Content, "ENGRAMAS PARA DECODIFICAR", new Vector2(-890f, -186f), 26, TextAnchor.MiddleLeft, true);
            kit.NewText(screen.Content, "Cofre: " + save.items.Count + " de " + Economy.VaultSize, new Vector2(890f, -186f), 20, TextAnchor.MiddleRight).color = kit.Style.Label;
            if (save.engrams.Count == 0)
            {
                screen.Wrapped(screen.Content, "Nenhum engrama. O último chefe do contrato sempre solta um. Os outros, com sorte.\nSó chegam aqui os que você extrair.", new Vector2(-890f, -224f), new Vector2(1700f, 100f), 22).color = kit.Style.Label;
                return;
            }
            List<Engram> sorted = new List<Engram>(save.engrams);
            sorted.Sort((a, b) => b.rarity.CompareTo(a.rarity));
            int pageCount = Mathf.CeilToInt(sorted.Count / (float)PerPage);
            pageIndex = Mathf.Clamp(pageIndex, 0, pageCount - 1);
            for (int i = pageIndex * PerPage; i < Mathf.Min(sorted.Count, (pageIndex + 1) * PerPage); i++)
            {
                Engram engram = sorted[i];
                int place = i - pageIndex * PerPage;
                bool free = !save.freePartUsed;
                Button card = kit.NewCard(screen.Content, "Engrama", new Vector2(-796f + place * 198f, -308f), new Vector2(188f, 172f), () =>
                {
                    chosen = engram;
                    confirmSell = false;
                    screen.Redraw();
                });
                Color color = RarityStyle.ColorOf(engram.rarity);
                HudUI.AddStripe("Raridade", card.transform, color, new Vector2(188f, 172f), 8f, true);
                HudUI.NewImage("Ícone", card.transform, screen.EngramIcon, color, Vector2.one * 76f, new Vector2(0f, 30f)).preserveAspect = true;
                kit.NewText(card.transform, RarityStyle.NameOf(engram.rarity), new Vector2(0f, -30f), 20, TextAnchor.MiddleCenter, true);
                kit.NewText(card.transform, free ? "1ª PEÇA GRÁTIS" : Economy.DecodeCost(engram.rarity).ToString("N0", RunResultPanel.Culture), new Vector2(0f, -58f), 18, TextAnchor.MiddleCenter).color = kit.Style.Label;
                if (First == null) First = card;
            }
            if (pageCount > 1)
                kit.NewButton(screen.Content, "MAIS (" + (pageIndex + 1) + "/" + pageCount + ")", new Vector2(806f, -308f), new Vector2(176f, 172f), () =>
                {
                    pageIndex = (pageIndex + 1) % pageCount;
                    screen.Redraw();
                });
        }

        private void DrawChoice(SaveData save)
        {
            MenuKit kit = screen.Kit;
            Color color = RarityStyle.ColorOf(chosen.rarity);
            RectTransform panel = screen.Panel("Escolha", new Vector2(-610f, 60f), new Vector2(620f, 660f));
            HudUI.AddStripe("Raridade", panel, color, new Vector2(620f, 660f), 8f, true);
            HudUI.NewImage("Ícone", panel, screen.EngramIcon, color, Vector2.one * 150f, new Vector2(0f, 190f)).preserveAspect = true;
            kit.NewText(panel, "ENGRAMA " + RarityStyle.NameOf(chosen.rarity), new Vector2(0f, 84f), 32, TextAnchor.MiddleCenter, true);

            MenuFade.Play(panel);
            bool full = save.items.Count >= Economy.VaultSize;
            bool blocked = chosen.rarity == Rarity.Lendario && Economy.LegendaryBlocked;
            string note = full ? "O cofre está cheio. Venda algo no Hangar." : blocked ? "Dívida acima do limite: a Ponte bloqueou os lendários." : chosen.forcePart ? "A Oficina já reconheceu: este é de peça." : "O que a Oficina deve procurar aqui dentro?";
            kit.NewText(panel, note, new Vector2(0f, 38f), 22, TextAnchor.MiddleCenter).color = full || blocked ? kit.Style.DangerText : kit.Style.Label;

            string problem = full ? "O COFRE ESTÁ CHEIO. VENDA ALGO NO HANGAR" : blocked ? "DÍVIDA ACIMA DO LIMITE: ABATA NA PONTE" : "";
            First = Option(panel, "PEÇA", 0f, save.freePartUsed ? Economy.DecodeCost(chosen.rarity) : 0, false, problem);
            Option(panel, "ARMA", -92f, Economy.DecodeCost(chosen.rarity), true, problem == "" && chosen.forcePart ? "ESTE ENGRAMA SÓ TEM PEÇA" : problem);
            DrawReinforce(panel, save);
            DrawSell(panel, save);
            kit.NewButton(panel, "OUTRO ENGRAMA", new Vector2(0f, -278f), new Vector2(560f, 50f), () => Back());
        }

        // Paga para o engrama fechado subir uma raridade.
        private void DrawReinforce(Transform panel, SaveData save)
        {
            bool top = chosen.rarity == Rarity.Lendario;
            int cost = top ? 0 : Economy.ReinforceCost(chosen);
            Button button = screen.Kit.NewButton(panel, top ? "RARIDADE MÁXIMA" : "REFORÇAR PARA " + RarityStyle.NameOf(chosen.rarity + 1) + "\n" + cost.ToString("N0", RunResultPanel.Culture) + " NFS-0", new Vector2(-142f, -214f), new Vector2(276f, 62f), () =>
            {
                Economy.Reinforce(chosen);
                screen.PlayDecode();
                screen.Kit.Toast("AGORA É UM ENGRAMA " + RarityStyle.NameOf(chosen.rarity));
                focusReinforce = true;
                confirmSell = false;
                SaveSystem.Save();
                screen.Redraw();
            });
            button.GetComponentInChildren<Text>().fontSize = 20;
            if (top) screen.Kit.Block(button, "ESTE ENGRAMA JÁ É LENDÁRIO");
            else if (chosen.rarity == Rarity.Raro && Economy.LegendaryBlocked) screen.Kit.Block(button, "DÍVIDA ACIMA DO LIMITE: ABATA NA PONTE");
            else if (save.wallet < cost) screen.Kit.Block(button, "FALTAM " + RunResultPanel.Money(cost - save.wallet));
            if (focusReinforce) First = button;
            focusReinforce = false;
        }

        private void DrawSell(Transform panel, SaveData save)
        {
            string price = Economy.EngramPrice(chosen).ToString("N0", RunResultPanel.Culture) + " NFS-0";
            Button button = screen.Kit.NewButton(panel, (confirmSell ? "CONFIRMAR VENDA" : "VENDER FECHADO") + "\n+" + price, new Vector2(142f, -214f), new Vector2(276f, 62f), () =>
            {
                if (!confirmSell)
                {
                    confirmSell = true;
                    screen.Redraw();
                    return;
                }
                Economy.SellEngram(chosen);
                screen.Kit.Toast("ENGRAMA VENDIDO: +" + price);
                screen.PlayEquip();
                chosen = null;
                confirmSell = false;
                SaveSystem.Save();
                screen.Redraw();
            });
            Text label = button.GetComponentInChildren<Text>();
            label.fontSize = 20;
            if (!save.freePartUsed) screen.Kit.Block(button, "ABRA A SUA PRIMEIRA PEÇA ANTES: ELA É GRÁTIS");
            else if (confirmSell)
            {
                screen.Kit.Warn(button);
                First = button; // no controle, o segundo A confirma a venda, e não abre o engrama
            }
        }

        private Button Option(Transform panel, string label, float y, int cost, bool weapon, string problem)
        {
            bool canPay = SaveSystem.Current.wallet >= cost;
            string price = cost == 0 ? "GRÁTIS" : cost.ToString("N0", RunResultPanel.Culture) + " NFS-0";
            Button button = screen.Kit.NewButton(panel, label + "   " + price, new Vector2(0f, y - 50f), new Vector2(560f, 80f), () => Decode(cost, weapon));
            if (problem == "" && !canPay)
            {
                button.GetComponentInChildren<Text>().color = screen.Kit.Style.DangerText;
                problem = "FALTAM " + RunResultPanel.Money(cost - SaveSystem.Current.wallet);
            }
            if (problem != "") screen.Kit.Block(button, problem);
            return button;
        }

        private void Decode(int cost, bool weapon)
        {
            SaveData save = SaveSystem.Current;
            save.wallet -= cost;
            if (!weapon) save.freePartUsed = true;
            save.engrams.Remove(chosen);
            results = Economy.Decode(chosen, weapon);
            chosen = null;
            // Já guarda o primeiro no cofre: fechar o jogo nesta tela não faz perder o que foi pago.
            Economy.AddToVault(results[0]);
            SaveSystem.Save();
            screen.PlayDecode();
            if (results[0].rarity == Rarity.Lendario) screen.SayKey("DECODIFICOU_LENDARIO");
            else if (results.Exists(AlreadyHas)) screen.SayKey("REPETIDO");
            screen.Redraw();
        }

        private readonly Dictionary<GameObject, ItemInstance> cards = new Dictionary<GameObject, ItemInstance>();

        private void DrawResults()
        {
            MenuKit kit = screen.Kit;
            cards.Clear();
            screen.Panel("Título", new Vector2(-560f, 385f), new Vector2(720f, 56f));
            kit.NewText(screen.Content, "FIQUE COM UM", new Vector2(-560f, 385f), 30, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < results.Count; i++)
            {
                ItemInstance item = results[i];
                Button card = kit.NewCard(screen.Content, "Resultado", new Vector2(-745f + i * 370f, 50f), new Vector2(350f, 600f), () => Keep(item));
                kit.KeepColors(card, kit.SoftSelection);
                Color color = RarityStyle.ColorOf(item.rarity);
                HudUI.AddStripe("Raridade", card.transform, color, new Vector2(350f, 600f), 10f, true);
                HudUI.NewImage("Ícone", card.transform, ItemCatalog.Instance.IconOf(item), kit.Style.Neutral, Vector2.one * 110f, new Vector2(0f, 210f)).preserveAspect = true;
                kit.NewText(card.transform, ItemCatalog.Instance.TitleOf(item), new Vector2(0f, 124f), 25, TextAnchor.MiddleCenter, true);
                kit.NewText(card.transform, BaseScreen.Describe(item) + (AlreadyHas(item) ? "  REPETIDO" : ""), new Vector2(0f, 92f), 19, TextAnchor.MiddleCenter).color = kit.Style.Label;
                List<string> lines = new List<string>();
                if (!item.weapon)
                    for (int s = 0; s < item.points.Length; s++) if (item.points[s] > 0) lines.Add(PerkText.StatName((PartStat)s) + "  +" + item.points[s]);
                string perks = BaseScreen.PerkList(item);
                if (perks != "") lines.Add((lines.Count > 0 ? "\n" : "") + perks);
                screen.Wrapped(card.transform, string.Join("\n", lines), new Vector2(-160f, 66f), new Vector2(320f, 360f), 18);
                cards.Add(card.gameObject, item);
                float delay = 0.1f + i * 0.18f;
                MenuFade.Play((RectTransform)card.transform, delay, 60f);
                UIFlash.Play(card.transform, color, 0.85f, 0.55f, delay + 0.08f); // a peça chega com um clarão na cor da raridade
                if (item.rarity == Rarity.Lendario) UIFlash.Play(screen.Content, color, 0.35f, 0.7f, delay);
                if (First == null) First = card;
            }
        }

        private bool AlreadyHas(ItemInstance item) => SaveSystem.Current.items.Exists(other => !results.Contains(other) && other.id == item.id);

        // Mostra no mecha o resultado em que o cursor está.
        public override void Focus(GameObject selected)
        {
            if (results != null && cards.TryGetValue(selected, out ItemInstance item)) screen.Mecha.Show(item);
        }

        private void Keep(ItemInstance item)
        {
            SaveData save = SaveSystem.Current;
            if (item != results[0])
            {
                save.items.Remove(results[0]);
                Economy.AddToVault(item);
            }
            results = null;
            screen.Kit.Toast("NO COFRE: " + ItemCatalog.Instance.TitleOf(item));
            screen.Mecha.Show();
            screen.PlayEquip();
            SaveSystem.Save();
            screen.Redraw();
        }

        public override bool Back()
        {
            if (results != null) return true; // precisa escolher um
            if (chosen == null) return false;
            chosen = null;
            screen.Redraw();
            return true;
        }
    }
}
