using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TesteFPS
{
    // As três cartas. Param o jogo até o jogador escolher uma.
    public class UpgradePanel : MonoBehaviour
    {
        private class Card
        {
            public Button button;
            public Image icon, edge;
            public Image[] marks;
            public Outline border;
            public Text title, level, description, values;
        }

        [SerializeField] private RunProgress progress;
        [SerializeField] private Sprite repairIcon;
        [SerializeField] private Sprite neferiumIcon;
        [Tooltip("Dano, vida e sorte.")]
        [SerializeField] private Sprite[] depositIcons;
        [Tooltip("Tempo travado ao abrir, para o tiro em andamento não escolher sozinho (s).")]
        [SerializeField] private float lockTime = 0.35f;
        [SerializeField] private float repairAmount = 50f;

        private static readonly Vector2 CardSize = new Vector2(400f, 500f);
        private MenuKit kit;
        private RectTransform canvas;
        private CanvasGroup group;
        private Text header;
        private Button reroll, ban;
        private bool banning;    // a próxima carta clicada será banida
        private bool isDeposit;  // as cartas são os três bônus da jazida
        private readonly Card[] cards = new Card[3];
        private List<UpgradeCard> options;
        private float locked;
        private int rerolls = 2;
        private bool open;

        private void Start()
        {
            kit = MenuKit.Instance;
            canvas = kit.NewCanvas("Cartas", 60); // abaixo do pause
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            kit.NewShade(canvas, 0.6f);
            header = kit.NewText(canvas, "", new Vector2(0f, 350f), 44, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < cards.Length; i++) cards[i] = NewCard(i);
            reroll = kit.NewButton(canvas, "TROCAR CARTAS", new Vector2(-225f, -350f), new Vector2(420f, 64f), Reroll);
            ban = kit.NewButton(canvas, "BANIR UMA CARTA", new Vector2(225f, -350f), new Vector2(420f, 64f), ToggleBan);
            canvas.gameObject.SetActive(false);
        }

        private Card NewCard(int index)
        {
            Card card = new Card { button = kit.NewCard(canvas, "Carta " + (index + 1), new Vector2((index - 1) * (CardSize.x + 36f), 0f), CardSize, () => Choose(index)) };
            // Travada nos primeiros instantes, a carta continua legível.
            ColorBlock colors = card.button.colors;
            colors.highlightedColor = colors.selectedColor = new Color(0.18f, 0.24f, 0.3f, 0.96f); // escuro o bastante para o azul do raro aparecer
            colors.disabledColor = colors.normalColor;
            card.button.colors = colors;
            Transform parent = card.button.transform;
            HudStyle style = kit.Style;
            kit.NewText(parent, (index + 1).ToString(), new Vector2(-CardSize.x * 0.5f + 22f, CardSize.y * 0.5f - 30f), 26, TextAnchor.MiddleLeft, true).color = style.Label;
            card.level = kit.NewText(parent, "", new Vector2(CardSize.x * 0.5f - 22f, CardSize.y * 0.5f - 30f), 22, TextAnchor.MiddleRight, true);
            card.icon = HudUI.NewImage("Ícone", parent, null, style.Neutral, Vector2.one * 120f, new Vector2(0f, 125f));
            card.icon.preserveAspect = true;
            card.title = kit.NewText(parent, "", new Vector2(0f, 28f), 32, TextAnchor.MiddleCenter, true);
            card.description = kit.NewText(parent, "", new Vector2(0f, -52f), 21, TextAnchor.MiddleCenter);
            card.description.horizontalOverflow = HorizontalWrapMode.Wrap;
            card.description.rectTransform.sizeDelta = new Vector2(CardSize.x - 50f, 90f);
            card.description.color = style.Label;
            card.values = kit.NewText(parent, "", new Vector2(0f, -165f), 24, TextAnchor.MiddleCenter, true);
            card.values.lineSpacing = 1.25f;

            // Raridade: faixa de cor no topo e de uma a quatro marcas embaixo.
            card.edge = HudUI.NewImage("Raridade", parent, null, style.Neutral, new Vector2(CardSize.x, 10f), new Vector2(0f, CardSize.y * 0.5f - 5f));
            card.border = card.button.gameObject.AddComponent<Outline>(); // só a lendária tem
            card.border.effectColor = RarityStyle.ColorOf(Rarity.Lendario);
            card.border.effectDistance = new Vector2(3f, -3f);
            card.marks = new Image[4];
            for (int i = 0; i < card.marks.Length; i++)
                card.marks[i] = HudUI.NewImage("Marca", parent, null, style.Neutral, new Vector2(28f, 8f), new Vector2((i - 1.5f) * 36f, -CardSize.y * 0.5f + 22f));
            return card;
        }

        private void Update()
        {
            RunController run = RunController.Instance;
            if (!open)
            {
                if (progress.PendingChoices + progress.PendingDeposits > 0 && !PauseMenu.IsPaused && !PlayerHealth.IsDead && run.Current == RunController.State.EmCombate) Open();
                return;
            }

            locked -= Time.unscaledDeltaTime;
            // Com o pause por cima, as cartas não recebem nada.
            bool ready = locked <= 0f && !PauseMenu.IsPaused;
            if (group.interactable != ready) group.interactable = ready;
            group.alpha = PauseMenu.IsPaused ? 0.12f : 1f;
            if (!ready) return;
            if (EventSystem.current.currentSelectedGameObject == null || !EventSystem.current.currentSelectedGameObject.activeInHierarchy) MenuKit.Select(cards[0].button);

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) Press(0);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) Press(1);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) Press(2);
        }

        private void Press(int index)
        {
            if (cards[index].button.gameObject.activeSelf) cards[index].button.onClick.Invoke();
        }

        private void Open()
        {
            open = true;
            GameClock.Stop(this);
            canvas.gameObject.SetActive(true);
            if (!progress.NextIsCrate && progress.PendingChoices > 0)
            {
                HordeSounds.Instance.levelUp.Play();
                HordeVfx.Play(HordeVfx.Instance.levelUp, Player.Instance.transform.position + Vector3.up * 0.2f, 1f, 1f, Player.Instance.transform);
            }
            Deal();
        }

        private void Deal()
        {
            banning = false;
            isDeposit = progress.PendingChoices == 0;
            if (isDeposit)
            {
                DealDeposit();
                return;
            }
            header.text = progress.NextIsCrate ? "CAIXA DE CAMPO RECUPERADA" : "NÍVEL " + (progress.Level - progress.PendingChoices + 1);
            options = progress.Draw();
            bool maxed = options.Count == 0;
            for (int i = 0; i < cards.Length; i++)
            {
                Card card = cards[i];
                bool used = maxed ? i < 2 : i < options.Count;
                card.button.gameObject.SetActive(used);
                if (!used) continue;
                Place(card, i, maxed ? 2 : options.Count);
                if (maxed) FillSpare(card, i);
                else Fill(card, options[i]);
            }
            bool canChange = !maxed && !options[0].evolution;
            bool showReroll = canChange && rerolls > 0, showBan = canChange && progress.CanBan;
            reroll.gameObject.SetActive(showReroll);
            ban.gameObject.SetActive(showBan);
            // Sozinho, o botão vai para o centro.
            ((RectTransform)reroll.transform).anchoredPosition = new Vector2(showBan ? -225f : 0f, -350f);
            ((RectTransform)ban.transform).anchoredPosition = new Vector2(showReroll ? 225f : 0f, -350f);
            Lock();
        }

        private void DealDeposit()
        {
            header.text = "JAZIDA EXTRAÍDA";
            for (int i = 0; i < cards.Length; i++)
            {
                Card card = cards[i];
                card.button.gameObject.SetActive(true);
                Place(card, i, cards.Length);
                SetRarity(card, kit.Style.Track, 0);
                card.icon.sprite = depositIcons[i];
                card.level.text = "";
                card.title.text = i == 0 ? "FORÇA" : i == 1 ? "ESTRUTURA" : "SORTE";
                card.description.text = i == 0 ? "Todas as armas causam mais dano." : i == 1 ? "Mais vida, e conserta o mesmo tanto agora." : "Cartas raras aparecem mais.";
                card.values.text = i == 0 ? "Dano  +8%" : i == 1 ? "Vida  +15" : "Sorte  +10%";
            }
            reroll.gameObject.SetActive(false);
            ban.gameObject.SetActive(false);
            Lock();
        }

        // Uma, duas ou três cartas, sempre centralizadas.
        private static void Place(Card card, int index, int count) =>
            ((RectTransform)card.button.transform).anchoredPosition = new Vector2((index - (count - 1) * 0.5f) * (CardSize.x + 36f), 0f);

        private void Lock()
        {
            locked = lockTime;
            group.interactable = false;
            MenuKit.Select(null);
        }

        private void Fill(Card card, UpgradeCard offer)
        {
            UpgradeData data = offer.data;
            SetRarity(card, RarityStyle.ColorOf(offer.rarity), RarityStyle.MarksOf(offer.rarity));
            int now = progress.LevelOf(data.kind);
            card.icon.sprite = offer.evolution && data.evolvedIcon != null ? data.evolvedIcon : data.icon;
            card.title.text = offer.evolution ? data.evolvedTitle : data.title;
            card.level.text = offer.evolution ? "EVOLUÇÃO" : data.category == UpgradeCategory.Protocolo ? "PROTOCOLO" : now == 0 ? "NOVO" : "NÍVEL " + (now + 1);
            card.level.color = now == 0 || offer.evolution ? kit.Style.Attention : kit.Style.Neutral;
            card.description.text = (offer.evolution ? data.evolvedDescription : data.description) + PartnerHint(data, offer);
            card.values.text = progress.Preview(offer);
        }

        // Mostra com que sistema a arma evolui, e avisa quando o sistema fecha uma evolução.
        private string PartnerHint(UpgradeData data, UpgradeCard offer)
        {
            if (offer.evolution) return "";
            if (data.CanEvolve) return "\nEVOLUI COM " + data.partner.title;
            foreach (RunProgress.Owned item in progress.Upgrades)
                if (item.data.partner == data && !item.evolved) return "\nEVOLUI " + item.data.title;
            return "";
        }

        private static void SetRarity(Card card, Color color, int count)
        {
            card.edge.color = color;
            card.border.enabled = count == RarityStyle.MarksOf(Rarity.Lendario);
            for (int i = 0; i < card.marks.Length; i++)
            {
                card.marks[i].enabled = i < count;
                card.marks[i].color = color;
            }
        }

        // Tudo no máximo: reparo ou Neferium.
        private void FillSpare(Card card, int index)
        {
            SetRarity(card, kit.Style.Track, 0);
            card.icon.sprite = index == 0 ? repairIcon : neferiumIcon;
            card.title.text = index == 0 ? "REPARO" : "SOBRECARGA";
            card.level.text = "";
            card.description.text = index == 0 ? "Conserta a blindagem agora." : "Todas as armas ficam mais fortes, sem limite.";
            card.values.text = index == 0 ? "Vida  +" + repairAmount : "Dano  +2%";
        }

        private void ToggleBan()
        {
            if (!open || !group.interactable || !progress.CanBan) return;
            banning = !banning;
            header.text = banning ? "ESCOLHA A CARTA QUE NÃO VAI MAIS APARECER" : "NÍVEL " + (progress.Level - progress.PendingChoices + 1);
        }

        private void Reroll()
        {
            if (!open || !group.interactable || rerolls <= 0) return;
            rerolls--;
            Deal();
        }

        private void Choose(int index)
        {
            if (!open || !group.interactable) return;
            if (isDeposit)
            {
                HordeSounds.Instance.cardChosen.Play();
                progress.AddBonus(index == 0 ? 0.08f : 0f, index == 1 ? 15f : 0f, index == 2 ? 0.1f : 0f);
            }
            else if (banning)
            {
                HordeSounds.Instance.cardChosen.Play(default, 0.7f);
                progress.Ban(options[index]);
                Deal();
                return;
            }
            else if (options.Count > 0)
            {
                Sound sound = options[index].evolution ? HordeSounds.Instance.evolution : HordeSounds.Instance.cardChosen;
                sound.Play();
                if (options[index].evolution) HordeVfx.Play(HordeVfx.Instance.evolution, Player.Instance.transform.position + Vector3.up * 1.6f, 1f, 1.5f, Player.Instance.transform);
                progress.Choose(options[index]);
            }
            else
            {
                HordeSounds.Instance.cardChosen.Play();
                if (index == 1) progress.AddOverload();
                else
                {
                    PlayerHealth.Instance.Heal(repairAmount);
                    progress.FinishChoice();
                }
            }

            if (progress.PendingChoices + progress.PendingDeposits > 0)
            {
                Deal();
                return;
            }
            open = false;
            canvas.gameObject.SetActive(false);
            GameClock.Resume(this);
        }
    }
}
