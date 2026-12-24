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
        private bool focusMore, focusSell, focusThreat;
        private int focusDetail = -1; // botão dos detalhes que continua escolhido depois de usado
        private GameObject sellRepeated;
        private readonly Dictionary<GameObject, ItemInstance> rows = new Dictionary<GameObject, ItemInstance>();
        private GameObject standardRow;
        private RectTransform details;
        private ItemInstance focused;
        private string confirming = ""; // botão que está esperando o segundo clique

        public override void Enter()
        {
            focusSlots = true;
            pageIndex = 0;
            confirming = "";
            focusDetail = -1;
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
            DrawThreat(save);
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
            if (focusDetail >= 0 && focused != null) First = details.GetComponentsInChildren<Button>()[focusDetail];
            focusDetail = -1;
        }

        // Dificuldade do contrato de 20 minutos. Cada vitória abre mais um nível.
        private void DrawThreat(SaveData save)
        {
            bool closed = save.threatMax == 0;
            Button threat = screen.Kit.NewButton(screen.Content, "AMEAÇA: " + Threat.Of(Threat.Chosen).name, new Vector2(-770f, -95f), new Vector2(300f, 52f), () =>
            {
                save.threat = (Threat.Chosen + 1) % (save.threatMax + 1);
                screen.Kit.Toast(Threat.Describe(save.threat));
                SaveSystem.Save();
                focusThreat = true;
                screen.Redraw();
            });
            if (Threat.Chosen > 0) threat.GetComponentInChildren<Text>().color = screen.Kit.Style.Attention;
            if (closed) screen.Kit.Block(threat, "VENÇA O CONTRATO DE 20 MINUTOS PARA LIBERAR");
            if (focusThreat) First = threat;
            focusThreat = false;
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
                        bool swapped = Economy.Displaced(save, item) >= 0;
                        Economy.Equip(item);
                        Changed(item);
                        if (swapped) screen.Kit.Toast("LIMITE DE LENDÁRIAS: A OUTRA VOLTOU AO COFRE");
                    });
                if (item.favorite) HudUI.NewImage("Favorito", row.transform, screen.FavoriteIcon, kit.Style.Attention, Vector2.one * 24f, new Vector2(178f, 0f)).preserveAspect = true;
                if (item.weapon && !save.IsEquipped(item)) ShowDifference(row.transform, item, save);
                rows.Add(row.gameObject, item);
                if (!focusSlots && item.uid == focusedUid) First = row;
            }
            if (items.Count == 0)
            {
                screen.Panel("Vazio", new Vector2(-400f, 245f), new Vector2(400f, 130f));
                Text hint = screen.Wrapped(screen.Content, "Nenhum item deste tipo ainda.\nChefes soltam engramas. Extraia e abra na Oficina.", new Vector2(-590f, 290f), new Vector2(380f, 120f), 20);
                hint.color = kit.Style.Label;
            }
            List<ItemInstance> repeated = Economy.Repeated();
            int total = 0;
            foreach (ItemInstance item in repeated) total += Economy.SellPrice(item);
            bool sure = confirming == "repetidos";
            string price = total.ToString("N0", RunResultPanel.Culture);
            Button sell = kit.NewButton(screen.Content, sure ? "CONFIRMAR: VENDER " + repeated.Count + " POR " + price : "VENDER REPETIDOS (" + repeated.Count + ")", new Vector2(-400f, -376f), new Vector2(400f, 50f), () =>
            {
                if (confirming != "repetidos")
                {
                    confirming = "repetidos";
                    focusSell = true;
                    screen.Redraw();
                    return;
                }
                foreach (ItemInstance item in repeated) Economy.Sell(item);
                screen.Kit.Toast("VENDIDOS " + repeated.Count + " ITENS: +" + RunResultPanel.Money(total));
                Refresh(null);
            });
            sellRepeated = sell.gameObject;
            sell.GetComponentInChildren<Text>().fontSize = 20;
            if (repeated.Count == 0) kit.Block(sell, "VOCÊ NÃO TEM ITENS REPETIDOS");
            if (sure) sell.GetComponentInChildren<Text>().color = kit.Style.DangerText;
            if (focusSell) First = sell;
            focusSell = false;
            if (pageCount < 2) return;
            Button more = kit.NewButton(screen.Content, "MAIS (" + (pageIndex + 1) + "/" + pageCount + ")", new Vector2(-400f, -314f), new Vector2(400f, 50f), () =>
            {
                pageIndex = (pageIndex + 1) % pageCount;
                focusedUid = 0;
                focusMore = true;
                screen.Redraw();
            });
            if (focusMore) First = more; // folhear várias páginas sem equipar nada por engano
            focusMore = false;
        }

        // Dano por segundo desta arma contra a que está em uso.
        private void ShowDifference(Transform row, ItemInstance item, SaveData save)
        {
            Loadout now = Loadout.From(save), next = Loadout.From(save, item);
            int change = Mathf.RoundToInt(Dps(next.WeaponData, next.WeaponPower) - Dps(now.WeaponData, now.WeaponPower));
            screen.Kit.NewText(row, (change >= 0 ? "+" : "") + change + "%", new Vector2(156f, -14f), 19, TextAnchor.MiddleRight, true).color = change >= 0 ? screen.Kit.Style.Neutral : screen.Kit.Style.DangerText;
        }

        private bool InSlot(ItemInstance item) =>
            slot == WeaponSlot ? item.weapon : !item.weapon && (int)ItemCatalog.Instance.Part(item.id).slot == slot;

        private void Changed(ItemInstance item)
        {
            focusedUid = item == null ? 0 : item.uid;
            screen.PlayEquip();
            screen.Kit.Toast("EQUIPADO: " + (item != null ? ItemCatalog.Instance.TitleOf(item) : slot == WeaponSlot ? ItemCatalog.Instance.starter.title : "PEÇA PADRÃO"));
            screen.Mecha.Show();
            SaveSystem.Save();
            screen.Redraw();
        }

        // Um nível de cada vez: botões do item, lista de itens, espaços do mecha e só então o menu.
        public override bool Back()
        {
            GameObject selected = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(details))
            {
                GameObject row = standardRow;
                foreach (KeyValuePair<GameObject, ItemInstance> pair in rows) if (pair.Value.uid == focusedUid) row = pair.Key;
                confirming = "";
                MenuKit.Select(row.GetComponent<Button>());
                return true;
            }
            if (focusSlots) return false;
            focusSlots = true;
            screen.Mecha.Show();
            screen.Redraw();
            return true;
        }

        public override void Focus(GameObject selected)
        {
            if (selected == sellRepeated) return;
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
            if (focused != null && focused.weapon) WeaponStats(now, next, ref y);
            else BodyStats(now, next, ref y);

            string perks = focused != null ? BaseScreen.PerkList(focused, ActiveElsewhere(save)) : string.Join("\n", PerkLines(now));
            screen.Wrapped(details, perks, new Vector2(left, y - 2f), new Vector2(390f, 190f), 17);

            if (focused == null) return;
            DrawButtons(kit, save);
        }

        // Poderes que os outros itens em uso já dão: repetidos não somam.
        private HashSet<Perk> ActiveElsewhere(SaveData save)
        {
            HashSet<Perk> active = new HashSet<Perk>();
            int slotOf = focused.weapon ? -1 : (int)ItemCatalog.Instance.Part(focused.id).slot;
            if (!focused.weapon && save.Weapon != null) active.UnionWith(save.Weapon.perks);
            for (int i = 0; i < save.equippedParts.Length; i++)
            {
                ItemInstance part = save.Find(save.equippedParts[i]);
                if (part != null && i != slotOf && i != Economy.Displaced(save, focused)) active.UnionWith(part.perks);
            }
            return active;
        }

        private void WeaponStats(Loadout now, Loadout next, ref float y)
        {
            WeaponData a = now.WeaponData, b = next.WeaponData;
            Text note = screen.Kit.NewText(details, "RIFLE PADRÃO = 100%", new Vector2(-195f, y + 6f), 17, TextAnchor.MiddleLeft);
            note.color = screen.Kit.Style.Label;
            y -= 26f;
            Stat("Dano por segundo", Dps(a, now.WeaponPower), Dps(b, next.WeaponPower), ref y, "%", 1);
            Stat("Dano por bala", 100f * a.damage * now.WeaponPower, 100f * b.damage * next.WeaponPower, ref y, "%", 1);
            Stat("Balas por disparo", a.pellets, b.pellets, ref y, "", 1);
            Stat("Cadência", 100f / a.interval, 100f / b.interval, ref y, "%", 1);
            Stat("Calor por tiro", 100f * a.heat, 100f * b.heat, ref y, "%", -1);
            Stat("Inimigos atravessados", a.pierce, b.pierce, ref y, "", 1);
            y -= 8f;
        }

        private void BodyStats(Loadout now, Loadout next, ref float y)
        {
            for (int i = 0; i < now.points.Length; i++) Stat(PerkText.StatName((PartStat)i), now.points[i], next.points[i], ref y, "", 1);
            Stat("Peso (" + ClassName(next.Class) + ")", now.weight, next.weight, ref y, "", 0);
            y -= 10f;
            float health = screen.BaseHealth + PilotUpgrades.Amount(PilotUpgrade.Casco);
            Stat("Vida", health + now.Health, health + next.Health, ref y, "", 1);
            Stat("Custo do dash", now.DashCost, next.DashCost, ref y, "", -1);
            Stat("Velocidade", now.Speed * 100f, next.Speed * 100f, ref y, "%", 1);
            Stat("Dano/s da arma", Dps(now.WeaponData, now.WeaponPower), Dps(next.WeaponData, next.WeaponPower), ref y, "%", 1);
        }

        private void DrawButtons(MenuKit kit, SaveData save)
        {
            ItemInstance item = focused;
            kit.NewButton(details, item.favorite ? "SOLTAR FAVORITO" : "FAVORITO", new Vector2(0f, -248f), new Vector2(390f, 46f), () =>
            {
                item.favorite = !item.favorite;
                screen.Kit.Toast(item.favorite ? "MARCADO COMO FAVORITO" : "NÃO É MAIS FAVORITO");
                focusDetail = 0;
                Refresh(item);
            });
            bool full = item.level >= Economy.MaxLevel;
            int cost = full ? 0 : Economy.UpgradeCost(item);
            string upgradeText = full ? "APRIMORAMENTO MÁXIMO" : confirming == "aprimorar" ? "CONFIRMAR: GASTAR " + cost.ToString("N0", RunResultPanel.Culture)
                : "APRIMORAR PARA +" + (item.level + 1) + "  (" + cost.ToString("N0", RunResultPanel.Culture) + ")" + (Economy.WakesPerk(item.level + 1) ? "  NOVO PODER" : "");
            Button upgrade = kit.NewButton(details, upgradeText, new Vector2(0f, -300f), new Vector2(390f, 46f), () =>
            {
                if (!Confirm("aprimorar", 1)) return;
                int perksBefore = item.perks.Count;
                Economy.Upgrade(item);
                bool woke = item.perks.Count > perksBefore;
                screen.Kit.Toast(woke ? "NOVO PODER: " + PerkText.Title(item.perks[item.perks.Count - 1]) : ItemCatalog.Instance.TitleOf(item) + " +" + item.level);
                if (woke) screen.SayKey("APRIMOROU");
                focusDetail = 1;
                Refresh(item);
            });
            upgrade.GetComponentInChildren<Text>().fontSize = 17;
            if (full) kit.Block(upgrade, "ESTE ITEM JÁ ESTÁ NO MÁXIMO");
            else if (save.wallet < cost) kit.Block(upgrade, "FALTAM " + RunResultPanel.Money(cost - save.wallet));
            string price = Economy.SellPrice(item).ToString("N0", RunResultPanel.Culture);
            string sellText = !Economy.CanSell(item) ? "VENDER: EM USO OU FAVORITO" : confirming == "vender" ? "CONFIRMAR: VENDER POR " + price : "VENDER (+" + price + ")";
            Button sell = kit.NewButton(details, sellText, new Vector2(0f, -352f), new Vector2(390f, 46f), () =>
            {
                if (!Confirm("vender", 2)) return;
                screen.Kit.Toast("VENDIDO: +" + RunResultPanel.Money(Economy.SellPrice(item)));
                Economy.Sell(item);
                Refresh(null);
                screen.SelectTab(); // longe dos itens: um clique a mais não troca o equipamento
            });
            sell.GetComponentInChildren<Text>().fontSize = 18;
            if (!Economy.CanSell(item)) kit.Block(sell, item.favorite ? "SOLTE O FAVORITO ANTES DE VENDER" : "TROQUE O ITEM EM USO ANTES DE VENDER");
        }

        // Vender e aprimorar não têm volta: o primeiro clique só pergunta.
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
            y -= 31f;
        }
    }
}
