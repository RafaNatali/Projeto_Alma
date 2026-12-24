using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TesteFPS
{
    // A base: Hangar (equipar), Oficina (decodificar engramas) e Ponte (dívida).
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
        [SerializeField] private AudioClip decodeSound;
        [SerializeField] private AudioClip equipSound;
        [SerializeField] private AudioClip deniedSound;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 0.45f;

        public MenuKit Kit { get; private set; }
        public MechaBody Mecha => mecha;
        public Sprite EngramIcon => engramIcon;
        public Sprite FavoriteIcon => favoriteIcon;
        public Sprite SlotIcon(PartSlot slot) => slotIcons[(int)slot];
        public RectTransform Content { get; private set; }
        public bool IsOpen => root != null && root.gameObject.activeSelf;

        private static readonly string[] TabNames = { "HANGAR", "OFICINA", "PONTE" };
        private RectTransform root;
        private readonly Button[] tabs = new Button[3];
        private readonly BaseTab[] pages = { new HangarTab(), new WorkshopTab(), new BridgeTab() };
        private int page;
        private Text wallet, debt, speaker, line;
        private CrewLines crew;
        private AudioSource source;
        [Tooltip("Vida do mecha sem peças, igual à do prefab do jogador.")]
        [SerializeField] private float baseHealth = 200f;
        public float BaseHealth => baseHealth;
        [Tooltip("Quanto o mecha vai para a direita para não ficar atrás dos painéis (m).")]
        [SerializeField] private float mechaShift = 0.9f;

        private float shift;
        private Action onClose;
        private Action<GameMode> onPlay;
        private GameObject lastSelected;

        public void Open(RectTransform canvas, Action whenClosed, Action<GameMode> play)
        {
            onClose = whenClosed;
            onPlay = play;
            Kit = MenuKit.Instance;
            if (root == null) Build(canvas);
            root.gameObject.SetActive(true);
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
                tabs[i] = Kit.NewButton(root, TabNames[i], new Vector2(-790f + i * 250f, 470f), new Vector2(236f, 60f), () => ShowPage(index));
            }
            RectTransform money = HudUI.NewImage("Dinheiro", root, null, Kit.Style.Plate, new Vector2(560f, 60f), new Vector2(660f, 470f)).rectTransform;
            HudUI.NewImage("Ícone", money, neferiumIcon, Kit.Style.Neutral, Vector2.one * 34f, new Vector2(-250f, 0f)).preserveAspect = true;
            wallet = Kit.NewText(money, "", new Vector2(-222f, 0f), 26, TextAnchor.MiddleLeft, true);
            debt = Kit.NewText(money, "", new Vector2(264f, 0f), 22, TextAnchor.MiddleRight);
            debt.color = Kit.Style.Label;

            RectTransform talk = HudUI.NewImage("Fala", root, null, Kit.Style.Plate, new Vector2(1000f, 96f), new Vector2(-410f, -470f)).rectTransform;
            speaker = Kit.NewText(talk, "", new Vector2(-476f, 26f), 20, TextAnchor.MiddleLeft, true);
            speaker.color = Kit.Style.Attention;
            line = Kit.NewText(talk, "", new Vector2(-476f, -12f), 22, TextAnchor.MiddleLeft);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.rectTransform.sizeDelta = new Vector2(952f, 60f);
            Kit.NewButton(root, "VOLTAR", new Vector2(250f, -470f), new Vector2(280f, 72f), Close);
        }

        public void Say(CrewLines.Line said)
        {
            speaker.text = said.speaker;
            line.text = said.text;
        }

        public void SayKey(string key) => Say(crew.Pick(key, SaveSystem.Current));

        private void ShowPage(int index)
        {
            if (root.gameObject.activeSelf && pages[page].Locked) return; // a Oficina espera a escolha de um dos dois
            page = index;
            mecha.Show();
            for (int i = 0; i < tabs.Length; i++) tabs[i].GetComponentInChildren<Text>().color = i == page ? Kit.Style.Attention : Kit.Style.Neutral;
            pages[page].Enter();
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
            wallet.text = RunResultPanel.Money(save.wallet);
            wallet.color = SaveSystem.Failed ? Kit.Style.DangerText : Kit.Style.Neutral;
            if (SaveSystem.Failed) wallet.text = "NÃO FOI POSSÍVEL SALVAR";
            debt.text = SaveSystem.Failed ? "" : "DÍVIDA  " + save.debt.ToString("N0", RunResultPanel.Culture);
            pages[page].Draw(this);
            Selectable first = pages[page].First;
            MenuKit.Select(first != null ? first : tabs[page]);
            lastSelected = null;
        }

        private void Update()
        {
            float target = IsOpen ? mechaShift : 0f;
            if (!Mathf.Approximately(shift, target))
            {
                shift = Mathf.MoveTowards(shift, target, Time.deltaTime * 4f);
                mecha.transform.localPosition = Vector3.right * shift;
            }
            if (!IsOpen || GameSession.IsLoading) return;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null) MenuKit.Select(pages[page].First != null ? pages[page].First : tabs[page]);
            else if (selected != lastSelected)
            {
                lastSelected = selected;
                pages[page].Focus(selected);
            }
            if (!MenuKit.CancelPressed) return;
            if (!pages[page].Back()) Close();
        }

        public void SelectTab() => MenuKit.Select(tabs[page]);
        public void PlayDecode() => source.PlayOneShot(decodeSound, soundVolume);
        public void PlayEquip() => source.PlayOneShot(equipSound, soundVolume);
        public void PlayDenied() => source.PlayOneShot(deniedSound, soundVolume);
        public void StartContract(GameMode mode) => onPlay(mode);

        private void Close()
        {
            if (pages[page].Locked) return;
            SaveSystem.Save();
            mecha.Show();
            root.gameObject.SetActive(false);
            onClose();
        }

        // ---------- Peças de tela usadas pelas abas ----------

        public RectTransform Panel(string label, Vector2 position, Vector2 size) =>
            HudUI.NewImage(label, Content, null, Kit.Style.Plate, size, position).rectTransform;

        // Linha de um item: faixa da raridade, ícone, nome e o que ele é.
        public Button ItemRow(Transform parent, ItemInstance item, string title, string detail, Sprite icon, Vector2 position, Vector2 size, Action onClick)
        {
            Button row = Kit.NewCard(parent, title, position, size, onClick);
            float left = -size.x * 0.5f;
            Color color = item == null ? Kit.Style.Track : RarityStyle.ColorOf(item.rarity);
            HudUI.NewImage("Raridade", row.transform, null, color, new Vector2(8f, size.y), new Vector2(left + 4f, 0f));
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
            if (!item.weapon)
            {
                PartData part = ItemCatalog.Instance.Part(item.id);
                text += "  " + PerkText.LineName(part.line);
            }
            return text + (item.level > 0 ? "  +" + item.level : "");
        }

        public static string PerkList(ItemInstance item)
        {
            List<string> parts = new List<string>();
            if (item.weapon) parts.Add(ItemCatalog.Instance.Weapon(item.id).description);
            foreach (Perk perk in item.perks) parts.Add(PerkText.Title(perk) + ": " + PerkText.Effect(perk));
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
