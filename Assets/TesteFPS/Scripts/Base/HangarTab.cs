using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Escolher arma e peças. Passar por um item mostra no mecha e compara; clicar equipa.
    public class HangarTab : BaseTab
    {
        private const int WeaponSlot = 4, PerPage = 7;

        private int slot = WeaponSlot;
        private int pageIndex;
        private int focusedUid; // 0 = o padrão
        private bool focusSlots = true;
        private bool focusMore;
        private readonly Dictionary<GameObject, ItemInstance> rows = new Dictionary<GameObject, ItemInstance>();
        private GameObject standardRow;
        private RectTransform details;
        private ItemInstance focused;
        private string confirming = ""; // botão que está esperando o segundo clique

        public override void Enter()
        {
            focusSlots = true;
            pageIndex = 0;
        }

        protected override void DrawContent()
        {
            MenuKit kit = screen.Kit;
            SaveData save = SaveSystem.Current;
            rows.Clear();

            // Espaços do mecha.
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                bool weapon = i == WeaponSlot;
                ItemInstance worn = weapon ? save.Weapon : save.Part((PartSlot)i);
                Sprite icon = worn != null ? ItemCatalog.Instance.IconOf(worn) : weapon ? ItemCatalog.Instance.starter.icon : screen.SlotIcon((PartSlot)i);
                string title = weapon ? "ARMA" : PerkText.SlotName((PartSlot)i);
                string name = worn != null ? ItemCatalog.Instance.TitleOf(worn) : weapon ? ItemCatalog.Instance.starter.title : "PADRÃO";
                Button button = screen.ItemRow(screen.Content, worn, title, name, icon, new Vector2(-770f, 350f - (weapon ? 0 : i + 1) * 84f), new Vector2(300f, 76f), () =>
                {
                    slot = index;
                    pageIndex = 0;
                    focusSlots = false;
                    screen.Redraw();
                });
                if (i == slot)
                {
                    HudUI.NewImage("Aberto", button.transform, null, kit.Style.Attention, new Vector2(6f, 76f), new Vector2(153f, 0f));
                    if (focusSlots) First = button;
                }
            }
            Button start = kit.NewButton(screen.Content, "INICIAR CONTRATO", new Vector2(-770f, -170f), new Vector2(300f, 70f), () => screen.StartContract(GameMode.Contrato));
            ColorBlock colors = start.colors; // a ação principal da base é a única placa clara
            colors.normalColor = new Color(0.82f, 0.85f, 0.87f);
            colors.highlightedColor = colors.selectedColor = Color.white;
            start.colors = colors;
            start.GetComponentInChildren<Text>().color = new Color(0.03f, 0.05f, 0.07f);
            kit.NewButton(screen.Content, "CONTRATO CURTO", new Vector2(-770f, -250f), new Vector2(300f, 70f), () => screen.StartContract(GameMode.ContratoCurto));

            DrawList(save);
            details = screen.Panel("Detalhes", new Vector2(30f, 30f), new Vector2(430f, 800f));
            focused = save.Find(focusedUid);
            DrawDetails();
        }

        private void DrawList(SaveData save)
        {
            MenuKit kit = screen.Kit;
            List<ItemInstance> items = save.items.FindAll(InSlot);
            items.Sort((a, b) => a.rarity != b.rarity ? b.rarity.CompareTo(a.rarity) : b.level != a.level ? b.level.CompareTo(a.level) : a.uid.CompareTo(b.uid));
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(items.Count / (float)PerPage));
            pageIndex = Mathf.Clamp(pageIndex, 0, pageCount - 1);

            bool weapon = slot == WeaponSlot;
            bool standardWorn = weapon ? save.equippedWeapon == 0 : save.equippedParts[slot] == 0;
            Button standard = screen.ItemRow(screen.Content, null, weapon ? ItemCatalog.Instance.starter.title : "PEÇA PADRÃO", standardWorn ? "EM USO" : "",
                weapon ? ItemCatalog.Instance.starter.icon : screen.SlotIcon((PartSlot)slot), new Vector2(-400f, 350f), new Vector2(400f, 76f), () =>
                {
                    if (weapon) save.equippedWeapon = 0;
                    else save.equippedParts[slot] = 0;
                    Changed(null);
                });
            standardRow = standard.gameObject;
            if (!focusSlots) First = standard;

            for (int i = pageIndex * PerPage; i < Mathf.Min(items.Count, (pageIndex + 1) * PerPage); i++)
            {
                ItemInstance item = items[i];
                string state = save.IsEquipped(item) ? "  EM USO" : item.isNew ? "  NOVO" : "";
                Button row = screen.ItemRow(screen.Content, item, ItemCatalog.Instance.TitleOf(item), BaseScreen.Describe(item) + state, ItemCatalog.Instance.IconOf(item),
                    new Vector2(-400f, 266f - (i - pageIndex * PerPage) * 84f), new Vector2(400f, 76f), () =>
                    {
                        Economy.Equip(item);
                        Changed(item);
                    });
                if (item.favorite) HudUI.NewImage("Favorito", row.transform, screen.FavoriteIcon, kit.Style.Attention, Vector2.one * 24f, new Vector2(178f, 0f)).preserveAspect = true;
                rows.Add(row.gameObject, item);
                if (!focusSlots && item.uid == focusedUid) First = row;
            }
            if (items.Count == 0)
            {
                screen.Panel("Vazio", new Vector2(-400f, 245f), new Vector2(400f, 130f));
                Text hint = screen.Wrapped(screen.Content, "Nenhum item deste tipo ainda.\nTraga engramas da horda e decodifique na Oficina.", new Vector2(-590f, 290f), new Vector2(380f, 120f), 20);
                hint.color = kit.Style.Label;
            }
            if (pageCount < 2) return;
            Button more = kit.NewButton(screen.Content, "MAIS (" + (pageIndex + 1) + "/" + pageCount + ")", new Vector2(-400f, -330f), new Vector2(400f, 54f), () =>
            {
                pageIndex = (pageIndex + 1) % pageCount;
                focusedUid = 0;
                focusMore = true;
                screen.Redraw();
            });
            if (focusMore) First = more; // folhear várias páginas sem equipar nada por engano
            focusMore = false;
        }

        private bool InSlot(ItemInstance item) =>
            slot == WeaponSlot ? item.weapon : !item.weapon && (int)ItemCatalog.Instance.Part(item.id).slot == slot;

        private void Changed(ItemInstance item)
        {
            focusedUid = item == null ? 0 : item.uid;
            screen.PlayEquip();
            screen.Mecha.Show();
            SaveSystem.Save();
            screen.Redraw();
        }

        public override void Focus(GameObject selected)
        {
            if (selected == standardRow) focused = null;
            else if (!rows.TryGetValue(selected, out focused))
            {
                focused = SaveSystem.Current.Find(focusedUid); // está nos botões: continua valendo o último item
                return;
            }
            focusedUid = focused == null ? 0 : focused.uid;
            if (focused != null) focused.isNew = false;
            confirming = "";
            screen.Mecha.Show(focused);
            DrawDetails();
        }

        private void DrawDetails()
        {
            for (int i = details.childCount - 1; i >= 0; i--)
            {
                details.GetChild(i).gameObject.SetActive(false);
                Object.Destroy(details.GetChild(i).gameObject);
            }
            MenuKit kit = screen.Kit;
            SaveData save = SaveSystem.Current;
            Loadout now = Loadout.From(save), next = focused != null ? Loadout.From(save, focused) : now;
            const float left = -195f;
            string title = focused != null ? ItemCatalog.Instance.TitleOf(focused) : "MONTAGEM ATUAL";
            Text heading = kit.NewText(details, title, new Vector2(left, 370f), 28, TextAnchor.MiddleLeft, true);
            if (focused != null)
            {
                heading.color = RarityStyle.ColorOf(focused.rarity);
                kit.NewText(details, BaseScreen.Describe(focused), new Vector2(left, 338f), 18, TextAnchor.MiddleLeft).color = kit.Style.Label;
            }

            float y = 292f;
            for (int i = 0; i < now.points.Length; i++) Stat(PerkText.StatName((PartStat)i), now.points[i], next.points[i], ref y, "", 1);
            Stat("Peso (" + ClassName(next.Class) + ")", now.weight, next.weight, ref y, "", 0);
            y -= 10f;
            Stat("Vida", screen.BaseHealth + now.Health, screen.BaseHealth + next.Health, ref y, "", 1);
            Stat("Custo do dash", now.DashCost, next.DashCost, ref y, "", -1);
            Stat("Velocidade", now.Speed * 100f, next.Speed * 100f, ref y, "%", 1);
            WeaponData a = now.WeaponData, b = next.WeaponData;
            Stat("Dano/s da arma", Dps(a, now.WeaponPower), Dps(b, next.WeaponPower), ref y, "%", 1);

            string perks = focused != null ? BaseScreen.PerkList(focused) : string.Join("\n", PerkLines(now));
            screen.Wrapped(details, perks, new Vector2(left, y - 6f), new Vector2(390f, 170f), 19);

            if (focused == null) return;
            ItemInstance item = focused, fodder = Economy.CalibrationFodder(item);
            kit.NewButton(details, item.favorite ? "SOLTAR FAVORITO" : "FAVORITO", new Vector2(0f, -248f), new Vector2(390f, 46f), () =>
            {
                item.favorite = !item.favorite;
                Refresh(item);
            });
            bool sure = confirming == "calibrar";
            string calibrate = sure ? "GASTAR " + ItemCatalog.Instance.TitleOf(fodder) + " " + BaseScreen.Describe(fodder) + "?" : item.level >= Economy.MaxLevel ? "CALIBRAGEM MÁXIMA" : fodder == null ? "CALIBRAR: FALTA OUTRO ITEM" : "CALIBRAR (GASTA 1 " + RarityStyle.NameOf(fodder.rarity) + ")";
            Button calibrateButton = kit.NewButton(details, "", new Vector2(0f, -300f), new Vector2(390f, 46f), () =>
            {
                if (!Confirm("calibrar", 1)) return;
                Economy.Calibrate(item, fodder);
                Refresh(item);
            });
            calibrateButton.GetComponentInChildren<Text>().text = calibrate;
            calibrateButton.GetComponentInChildren<Text>().fontSize = 17;
            if (sure && fodder != null) calibrateButton.GetComponentInChildren<Text>().color = RarityStyle.ColorOf(fodder.rarity);
            calibrateButton.interactable = fodder != null;
            string scrapText = !Economy.CanScrap(item) ? "DESMONTAR: EM USO OU FAVORITO" : confirming == "desmontar" ? "CONFIRMAR: DESMONTAR" : "DESMONTAR (+" + Economy.ScrapValue(item) + ")";
            Button scrap = kit.NewButton(details, scrapText, new Vector2(0f, -352f), new Vector2(390f, 46f), () =>
            {
                if (!Confirm("desmontar", 2)) return;
                Economy.Scrap(item);
                Refresh(null);
                screen.SelectTab(); // longe dos itens: um clique a mais não troca o equipamento
            });
            scrap.GetComponentInChildren<Text>().fontSize = 18;
            scrap.interactable = Economy.CanScrap(item);
        }

        // Desmontar e calibrar gastam um item: o primeiro clique só pergunta.
        private bool Confirm(string action, int button)
        {
            if (confirming == action)
            {
                confirming = "";
                return true;
            }
            confirming = action;
            DrawDetails();
            List<Button> buttons = new List<Button>(details.GetComponentsInChildren<Button>());
            MenuKit.Select(buttons[button]);
            return false;
        }

        private void Refresh(ItemInstance item)
        {
            confirming = "";
            focusedUid = item == null ? 0 : item.uid;
            screen.PlayEquip();
            screen.Mecha.Show(item);
            SaveSystem.Save();
            focusSlots = false;
            screen.Redraw();
        }

        private static float Dps(WeaponData weapon, float power) => 100f * weapon.damage * weapon.pellets * power / weapon.interval;

        private static List<string> PerkLines(Loadout loadout)
        {
            List<string> lines = new List<string>();
            foreach (Perk perk in loadout.perks) lines.Add(PerkText.Title(perk) + ": " + PerkText.Effect(perk));
            return lines;
        }

        private static string ClassName(WeightClass value) => value == WeightClass.Agil ? "ágil" : value == WeightClass.Pesada ? "pesada" : "equilibrada";

        // "Vida  100 > 121". better: 1 = maior é melhor, -1 = menor é melhor, 0 = depende do gosto.
        private void Stat(string label, float before, float after, ref float y, string unit, int better)
        {
            HudStyle style = screen.Kit.Style;
            screen.Kit.NewText(details, label, new Vector2(-195f, y), 20, TextAnchor.MiddleLeft).color = style.Label;
            int a = Mathf.RoundToInt(before), b = Mathf.RoundToInt(after);
            Text value = screen.Kit.NewText(details, a == b ? a + unit : a + unit + "  >  " + b + unit + "  (" + (b > a ? "+" : "") + (b - a) + ")", new Vector2(195f, y), 20, TextAnchor.MiddleRight, true);
            if (a == b) value.color = style.Label;
            else if (better != 0 && (b > a) != (better > 0)) value.color = style.DangerText;
            y -= 34f;
        }
    }
}
