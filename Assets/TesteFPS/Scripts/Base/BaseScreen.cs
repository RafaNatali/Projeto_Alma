using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TesteFPS
{
    // A base: Hangar (equipar), Oficina (engramas), Piloto (melhorias permanentes), Ponte (dívida) e Ordens (objetivos).
    // Cada aba é uma classe pequena que desenha o próprio conteúdo aqui dentro.
    public class BaseScreen : MonoBehaviour
    {
        [SerializeField] private TextAsset crewText;
        [SerializeField] private MechaBody mecha;
        [SerializeField] private Sprite engramIcon;
        [SerializeField] private Sprite neferiumIcon;
        [Tooltip("Sensores, Núcleo, Asas e Pernas.")]
        [SerializeField] private Sprite[] slotIcons;
        [SerializeField] private Sprite favoriteIcon;
        [Tooltip("Ícone de cada melhoria permanente, na ordem do enum PilotUpgrade.")]
        [SerializeField] private Sprite[] pilotIcons;
        [SerializeField] private AudioClip decodeSound;
        [SerializeField] private AudioClip equipSound;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 0.45f;

        public MenuKit Kit { get; private set; }
        public MechaBody Mecha => mecha;
        public Sprite EngramIcon => engramIcon;
        public Sprite FavoriteIcon => favoriteIcon;
        public Sprite PilotIcon(PilotUpgrade kind) => pilotIcons[(int)kind];
        public Sprite SlotIcon(PartSlot slot) => slotIcons[(int)slot];
        public RectTransform Content { get; private set; }
        public bool IsOpen => root != null && root.gameObject.activeSelf;

        private static readonly string[] TabNames = { "HANGAR", "OFICINA", "PILOTO", "PONTE", "ORDENS" };
        private static readonly string[] TabCodes = { "BAY-01", "WK-02", "PL-04", "BR-03", "OR-05" }; // salas da nave
        private readonly Image[] tabMarks = new Image[5];
        private RectTransform root;
        private readonly Button[] tabs = new Button[5];
        private readonly BaseTab[] pages = { new HangarTab(), new WorkshopTab(), new PilotTab(), new BridgeTab(), new OrdersTab() };
        private int page;
        private Text wallet, debt, speaker, line;
        private CrewLines crew;
        private AudioSource source;
        [Tooltip("Vida do mecha sem peças, igual à do prefab do jogador.")]
        [SerializeField] private float baseHealth = 200f;
        public float BaseHealth => baseHealth;
        private Action onClose;
        private Action<Action> openContracts;
        private int openedFrame; // o mesmo Esc que fecha a tela de contratos não pode fechar a base
        [Tooltip("Interior da nave que aparece atrás da base.")]
        [SerializeField] private ShipInterior ship;
        public ShipInterior Ship => ship;
        public bool ShowsShip => ship.IsShown;
        private GameObject lastSelected;
        private float shownWallet, shownDebt; // os números correm até o valor certo
        private bool enterAnimated;
        private bool saidPilot; // a fala da aba PILOTO sai uma vez por visita

        public void Open(RectTransform canvas, Action whenClosed, Action<Action> contracts)
        {
            onClose = whenClosed;
            openContracts = contracts;
            Kit = MenuKit.Instance;
            if (root == null) Build(canvas);
            root.gameObject.SetActive(true);
            saidPilot = false;
            Kit.PlaceToast(MenuToast.OverMecha);
            SaveData save = SaveSystem.Current;
            if (save.pendingWelcome || save.runs == 0) Say(crew.Welcome(save));
            else if (speaker.text == "") SayKey("COMUM");
            SaveSystem.Save();
            // Trouxe engrama? A Oficina é o que interessa.
            ShowPage(save.engrams.Count > 0 ? 1 : 0);
        }

        private void Build(RectTransform canvas)
        {
            crew = new CrewLines(crewText.text);
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = Kit.InterfaceGroup;

            root = HudUI.NewRect("Base", canvas);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = Kit.NewButton(root, TabNames[i], new Vector2(-800f + i * 232f, 470f), new Vector2(226f, 64f), () => ShowPage(index), TextAnchor.MiddleLeft);
                tabs[i].GetComponentInChildren<Text>().rectTransform.anchoredPosition = new Vector2(-22f, 0f);
                Kit.NewNumber(tabs[i].transform, TabCodes[i], new Vector2(-102f, 0f), 18, TextAnchor.MiddleLeft).color = Kit.Style.Label;
                tabMarks[i] = HudUI.NewImage("Aba aberta", tabs[i].transform, null, Kit.Style.Accent, new Vector2(204f, 6f), new Vector2(9f, -29f));
            }
            RectTransform money = HudUI.NewPlate("Dinheiro", root, Kit.Style, new Vector2(560f, 64f), new Vector2(660f, 470f)).rectTransform;
            HudUI.NewImage("Ícone", money, neferiumIcon, Kit.Style.Neutral, Vector2.one * 34f, new Vector2(-250f, 0f)).preserveAspect = true;
            wallet = Kit.NewNumber(money, "", new Vector2(-222f, 0f), 25, TextAnchor.MiddleLeft);
            debt = Kit.NewNumber(money, "", new Vector2(258f, 0f), 22, TextAnchor.MiddleRight);
            debt.color = Kit.Style.Accent;

            RectTransform talk = HudUI.NewPlate("Fala", root, Kit.Style, new Vector2(1000f, 100f), new Vector2(-410f, -470f)).rectTransform;
            speaker = Kit.NewText(talk, "", new Vector2(-476f, 32f), 20, TextAnchor.MiddleLeft, true);
            speaker.color = Kit.Style.Accent;
            line = Kit.NewText(talk, "", new Vector2(-476f, -14f), 20, TextAnchor.MiddleLeft);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.rectTransform.sizeDelta = new Vector2(952f, 60f);
            Kit.NewButton(root, "VOLTAR", new Vector2(250f, -452f), new Vector2(280f, 72f), Close);
            MenuHints.Create(root, new Vector2(670f, -452f), "Q  E|LB  RB|Aba", "ENTER|A|Confirmar", "ESC|B|Voltar");
            shownWallet = SaveSystem.Current.wallet;
            shownDebt = SaveSystem.Current.debt;
        }

        public void Say(CrewLines.Line said)
        {
            speaker.text = said.speaker;
            line.text = said.text;
        }

        public void SayKey(string key) => Say(crew.Pick(key, SaveSystem.Current));

        private void ShowPage(int index)
        {
            if (pages[page].Locked)
            {
                Kit.Deny("ESCOLHA UM DOS DOIS PRIMEIRO");
                return;
            }
            page = index;
            mecha.Show();
            for (int i = 0; i < tabs.Length; i++) tabMarks[i].enabled = i == page;
            ship.Show(true);
            Kit.PlaceToast(pages[page] is WorkshopTab ? MenuToast.Normal : MenuToast.OverMecha);
            pages[page].Enter();
            if (pages[page] is PilotTab && !saidPilot)
            {
                saidPilot = true;
                SayKey("PILOTO");
            }
            enterAnimated = true;
            Redraw();
        }

        // Apaga e desenha a aba de novo. Acontece só quando algo muda, então não pesa.
        public void Redraw()
        {
            if (Content != null)
            {
                Content.gameObject.SetActive(false); // some já: o Destroy só apaga no fim do quadro
                Destroy(Content.gameObject);
            }
            Content = HudUI.NewRect("Conteúdo", root);
            SaveData save = SaveSystem.Current;
            ShowMoney();
            wallet.color = SaveSystem.Failed ? Kit.Style.DangerText : Kit.Style.Neutral;
            int fresh = save.items.FindAll(item => item.isNew).Count;
            tabs[0].GetComponentInChildren<Text>().text = TabNames[0] + Badge(fresh);
            tabs[1].GetComponentInChildren<Text>().text = TabNames[1] + Badge(save.engrams.Count);
            pages[page].Draw(this);
            if (enterAnimated) MenuFade.Play(Content);
            enterAnimated = false;
            Selectable first = pages[page].First;
            MenuKit.Select(first != null ? first : tabs[page]);
            lastSelected = null;
        }

        private static string Badge(int count) => count == 0 ? "" : "  <size=22><color=#B4FFEE>" + count + "</color></size>";

        private void ShowMoney()
        {
            wallet.text = SaveSystem.Failed ? "NÃO FOI POSSÍVEL SALVAR" : RunResultPanel.Money(Mathf.RoundToInt(shownWallet));
            debt.text = SaveSystem.Failed ? "" : "DÍVIDA  " + Mathf.RoundToInt(shownDebt).ToString("N0", RunResultPanel.Culture);
        }

        private void CountMoney()
        {
            SaveData save = SaveSystem.Current;
            bool counting = shownWallet != save.wallet || shownDebt != save.debt;
            wallet.transform.localScale = Vector3.one * Mathf.MoveTowards(wallet.transform.localScale.x, counting ? 1.1f : 1f, Time.deltaTime * 1.2f); // incha enquanto conta
            if (!counting) return;
            float dt = Time.deltaTime;
            shownWallet = Mathf.MoveTowards(shownWallet, save.wallet, Mathf.Max(200f, Mathf.Abs(save.wallet - shownWallet) * 8f) * dt);
            shownDebt = Mathf.MoveTowards(shownDebt, save.debt, Mathf.Max(200f, Mathf.Abs(save.debt - shownDebt) * 8f) * dt);
            ShowMoney();
        }

        private void Update()
        {
            if (!IsOpen || GameSession.IsLoading || openedFrame == Time.frameCount) return;
            CountMoney();
            int step = MenuKit.TabStep;
            if (step != 0)
            {
                Kit.PlayConfirm();
                ShowPage((page + step + pages.Length) % pages.Length);
                return;
            }
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null) MenuKit.Select(pages[page].First != null ? pages[page].First : tabs[page]);
            else if (selected != lastSelected)
            {
                lastSelected = selected;
                pages[page].Focus(selected);
            }
            if (!MenuKit.CancelPressed) return;
            if (pages[page].Back()) Kit.PlayBack();
            else Close();
        }

        public void SelectTab() => MenuKit.Select(tabs[page]);
        public void PlayDecode() => source.PlayOneShot(decodeSound, soundVolume);
        public void PlayEquip() => source.PlayOneShot(equipSound, soundVolume);
        
        // Vai para a seleção de contrato. Voltar de lá cai na base de novo.
        public void ChooseContract()
        {
            root.gameObject.SetActive(false);
            Kit.PlaceToast(MenuToast.Normal);
            openContracts(() =>
            {
                openedFrame = Time.frameCount;
                Kit.PlaceToast(MenuToast.OverMecha);
                root.gameObject.SetActive(true);
                Redraw();
            });
        }


        private void Close()
        {
            if (pages[page].Locked)
            {
                Kit.Deny("ESCOLHA UM DOS DOIS PRIMEIRO");
                return;
            }
            Kit.PlayBack();
            SaveSystem.Save();
            ship.Show(false);
            mecha.Show();
            root.gameObject.SetActive(false);
            Kit.PlaceToast(MenuToast.Normal);
            onClose();
        }

        // ---------- Peças de tela usadas pelas abas ----------

        public RectTransform Panel(string label, Vector2 position, Vector2 size) =>
            HudUI.NewPlate(label, Content, Kit.Style, size, position).rectTransform;

        // Linha de um item: faixa da raridade, ícone, nome e o que ele é.
        public Button ItemRow(Transform parent, ItemInstance item, string title, string detail, Sprite icon, Vector2 position, Vector2 size, Action onClick)
        {
            Button row = Kit.NewCard(parent, title, position, size, onClick);
            float left = -size.x * 0.5f;
            Color color = item == null ? Kit.Style.Track : RarityStyle.ColorOf(item.rarity);
            HudUI.AddStripe("Raridade", row.transform, color, size, 8f, false);
            HudUI.NewImage("Ícone", row.transform, icon, Kit.Style.Neutral, Vector2.one * 42f, new Vector2(left + 42f, 0f)).preserveAspect = true;
            Kit.NewText(row.transform, title, new Vector2(left + 74f, 12f), 22, TextAnchor.MiddleLeft, true);
            Kit.NewText(row.transform, detail, new Vector2(left + 74f, -14f), 18, TextAnchor.MiddleLeft).color = Kit.Style.Label;
            return row;
        }

        public Text Wrapped(Transform parent, string content, Vector2 position, Vector2 size, int fontSize)
        {
            Text text = Kit.NewText(parent, content, position, fontSize, TextAnchor.UpperLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.rectTransform.pivot = new Vector2(0f, 1f);
            text.rectTransform.sizeDelta = size;
            text.rectTransform.anchoredPosition = position;
            return text;
        }

        // Raridade e linha ("RARO, PESADA, PESO 3").
        public static string Describe(ItemInstance item)
        {
            string text = RarityStyle.NameOf(item.rarity);
            if (item.weapon) text += "  " + PerkText.FamilyName(ItemCatalog.Instance.Weapon(item.id).family);
            else
            {
                PartData part = ItemCatalog.Instance.Part(item.id);
                text += "  " + PerkText.LineName(part.line) + (part.IsPrototype ? "  PROTÓTIPO" : "");
            }
            return text + (item.level > 0 ? "  +" + item.level : "");
        }

        // active: poderes que outro item em uso já dá.
        public static string PerkList(ItemInstance item, HashSet<Perk> active = null)
        {
            List<string> parts = new List<string>();
            if (item.weapon) parts.Add(ItemCatalog.Instance.Weapon(item.id).description);
            foreach (Perk perk in item.perks) parts.Add(PerkText.Title(perk) + ": " + PerkText.Effect(perk) + (active != null && active.Contains(perk) ? " (JÁ ATIVO: NÃO SOMA)" : ""));
            return string.Join("\n", parts);
        }
    }

    // O que toda aba da base sabe fazer.
    public abstract class BaseTab
    {
        protected BaseScreen screen;
        public Selectable First { get; protected set; }
        public virtual bool Locked => false; // true = não deixa trocar de aba nem sair

        public virtual void Enter() { }
        public void Draw(BaseScreen owner)
        {
            screen = owner;
            First = null;
            DrawContent();
        }
        protected abstract void DrawContent();
        public virtual void Focus(GameObject selected) { } // o cursor ou o direcional parou em outra coisa
        public virtual bool Back() => false;               // true = a aba tratou o Esc sozinha
    }
}
