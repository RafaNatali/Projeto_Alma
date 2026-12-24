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

        public override void Enter() => chosen = null;
        public override bool Locked => results != null;

        protected override void DrawContent()
        {
            SaveData save = SaveSystem.Current;
            if (results != null) DrawResults();
            else if (chosen != null && save.engrams.Contains(chosen)) DrawChoice(save);
            else DrawEngrams(save);
        }

        private void DrawEngrams(SaveData save)
        {
            MenuKit kit = screen.Kit;
            screen.Panel("Engramas", new Vector2(-563f, 100f), new Vector2(730f, 630f));
            kit.NewText(screen.Content, "ENGRAMAS PARA DECODIFICAR", new Vector2(-905f, 380f), 26, TextAnchor.MiddleLeft, true);
            kit.NewText(screen.Content, "Cofre: " + save.items.Count + " de " + Economy.VaultSize, new Vector2(-220f, 380f), 20, TextAnchor.MiddleRight).color = kit.Style.Label;
            if (save.engrams.Count == 0)
            {
                screen.Wrapped(screen.Content, "Nenhum engrama. Chefes sempre soltam um; elites, de vez em quando.\nSó chegam aqui os que você extrair.", new Vector2(-905f, 330f), new Vector2(700f, 100f), 22).color = kit.Style.Label;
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
                Button card = kit.NewCard(screen.Content, "Engrama", new Vector2(-830f + place % 4 * 178f, 240f - place / 4 * 220f), new Vector2(166f, 206f), () =>
                {
                    chosen = engram;
                    screen.Redraw();
                });
                Color color = RarityStyle.ColorOf(engram.rarity);
                HudUI.NewImage("Raridade", card.transform, null, color, new Vector2(166f, 8f), new Vector2(0f, 99f));
                HudUI.NewImage("Ícone", card.transform, screen.EngramIcon, color, Vector2.one * 84f, new Vector2(0f, 24f)).preserveAspect = true;
                kit.NewText(card.transform, RarityStyle.NameOf(engram.rarity), new Vector2(0f, -46f), 20, TextAnchor.MiddleCenter, true);
                kit.NewText(card.transform, free ? "1ª PEÇA GRÁTIS" : Economy.DecodeCost(engram.rarity).ToString("N0", RunResultPanel.Culture), new Vector2(0f, -76f), 18, TextAnchor.MiddleCenter).color = kit.Style.Label;
                if (First == null) First = card;
            }
            if (pageCount > 1)
                kit.NewButton(screen.Content, "MAIS (" + (pageIndex + 1) + "/" + pageCount + ")", new Vector2(-563f, -180f), new Vector2(300f, 54f), () =>
                {
                    pageIndex = (pageIndex + 1) % pageCount;
                    screen.Redraw();
                });
        }

        private void DrawChoice(SaveData save)
        {
            MenuKit kit = screen.Kit;
            Color color = RarityStyle.ColorOf(chosen.rarity);
            RectTransform panel = screen.Panel("Escolha", new Vector2(-560f, 90f), new Vector2(700f, 620f));
            HudUI.NewImage("Raridade", panel, null, color, new Vector2(700f, 8f), new Vector2(0f, 306f));
            HudUI.NewImage("Ícone", panel, screen.EngramIcon, color, Vector2.one * 150f, new Vector2(0f, 190f)).preserveAspect = true;
            kit.NewText(panel, "ENGRAMA " + RarityStyle.NameOf(chosen.rarity), new Vector2(0f, 84f), 32, TextAnchor.MiddleCenter, true);

            bool full = save.items.Count >= Economy.VaultSize;
            bool blocked = chosen.rarity == Rarity.Lendario && Economy.LegendaryBlocked;
            string note = full ? "O cofre está cheio. Desmonte algo no Hangar." : blocked ? "Dívida acima do limite: a Ponte bloqueou os lendários." : chosen.forcePart ? "A Oficina já reconheceu: este é de peça." : "O que a Oficina deve procurar aqui dentro?";
            kit.NewText(panel, note, new Vector2(0f, 38f), 22, TextAnchor.MiddleCenter).color = full || blocked ? kit.Style.DangerText : kit.Style.Label;

            First = Option(panel, "PEÇA", 0f, save.freePartUsed ? Economy.DecodeCost(chosen.rarity) : 0, false, !full && !blocked);
            Button weapon = Option(panel, "ARMA", -92f, Economy.DecodeCost(chosen.rarity), true, !full && !blocked && !chosen.forcePart);
            if (!First.interactable) First = weapon.interactable ? weapon : null;
            Button back = kit.NewButton(panel, "OUTRO ENGRAMA", new Vector2(0f, -240f), new Vector2(560f, 60f), () => Back());
            if (First == null) First = back;
        }

        private Button Option(Transform panel, string label, float y, int cost, bool weapon, bool allowed)
        {
            bool canPay = SaveSystem.Current.wallet >= cost;
            string price = cost == 0 ? "GRÁTIS" : cost.ToString("N0", RunResultPanel.Culture) + " NFS-0";
            Button button = screen.Kit.NewButton(panel, label + "   " + price, new Vector2(0f, y - 50f), new Vector2(560f, 80f), () => Decode(cost, weapon));
            button.interactable = allowed && canPay;
            if (allowed && !canPay) button.GetComponentInChildren<Text>().color = screen.Kit.Style.DangerText;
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
                Color color = RarityStyle.ColorOf(item.rarity);
                HudUI.NewImage("Raridade", card.transform, null, color, new Vector2(350f, 10f), new Vector2(0f, 295f));
                HudUI.NewImage("Ícone", card.transform, ItemCatalog.Instance.IconOf(item), kit.Style.Neutral, Vector2.one * 110f, new Vector2(0f, 210f)).preserveAspect = true;
                kit.NewText(card.transform, ItemCatalog.Instance.TitleOf(item), new Vector2(0f, 124f), 25, TextAnchor.MiddleCenter, true);
                kit.NewText(card.transform, BaseScreen.Describe(item), new Vector2(0f, 92f), 19, TextAnchor.MiddleCenter).color = kit.Style.Label;
                List<string> lines = new List<string>();
                if (!item.weapon)
                    for (int s = 0; s < item.points.Length; s++) if (item.points[s] > 0) lines.Add(PerkText.StatName((PartStat)s) + "  +" + item.points[s]);
                string perks = BaseScreen.PerkList(item);
                if (perks != "") lines.Add((lines.Count > 0 ? "\n" : "") + perks);
                screen.Wrapped(card.transform, string.Join("\n", lines), new Vector2(-155f, 60f), new Vector2(310f, 340f), 20);
                cards.Add(card.gameObject, item);
                if (First == null) First = card;
            }
        }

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
