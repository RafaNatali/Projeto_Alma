using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Relógio, nível, Neferium, barra do chefe e avisos do contrato. No treino não aparece.
    [DefaultExecutionOrder(201)]
    public class RunHud : MonoBehaviour
    {
        [SerializeField] private HudStyle style;
        [SerializeField] private Sprite neferiumIcon;
        [SerializeField] private Sprite engramIcon;
        [SerializeField] private float noticeTime = 2.6f;
        [SerializeField] private Sprite extractionIcon;
        [SerializeField] private Sprite spareIcon;

        private RunController run;
        private Text clock, level, neferium, bossName;
        private Image levelFill, bossFill, bossTrail;
        private RectTransform bossRoot, counter, bag;
        private Text bagText;
        private HudLabel notice;
        private ExtractionMarker extraction;
        private RectTransform spare;
        private Text spareText;
        private struct Notice
        {
            public string text;
            public bool urgent;
        }
        private const int CommonLimit = 2; // avisos comuns esperando; o mais velho sai
        private readonly List<Notice> waiting = new List<Notice>();
        private Notice current;
        private float noticeTimer, noticeAge;
        private float shownNeferium, pop, bossShown = 1f;

        // Powerup ativo: ícone, nome e barra do tempo que falta.
        private class Chip
        {
            public RectTransform root;
            public Image icon, fill;
            public Text title;
        }
        private readonly Chip[] chips = new Chip[3];
        private RectTransform placeRoot;
        private Text placeName;
        private Image placeFill;

        private void Start()
        {
            run = RunController.Instance;
            if (run == null)
            {
                enabled = false;
                return;
            }
            RectTransform root = HudUI.NewRect("Contrato", transform);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;

            // Barra de nível: fina, na borda de cima, de ponta a ponta.
            RectTransform bar = HudUI.NewImage("Nível", root, null, style.Plate, new Vector2(0f, 8f)).rectTransform;
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = Vector2.one;
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero;
            levelFill = HudUI.NewFill(bar, style.Accent);

            RectTransform clockPlate = HudUI.NewPlate("Relógio", root, style, new Vector2(300f, 66f), new Vector2(0f, 477f)).rectTransform;
            clock = HudUI.NewText(clockPlate, style.Mono, "", new Vector2(-40f, 0f), 42, TextAnchor.MiddleCenter, style.Neutral);
            level = HudUI.NewText(clockPlate, style.Bold, "", new Vector2(126f, 0f), 28, TextAnchor.MiddleRight, style.Neutral);

            counter = Corner(HudUI.NewPlate("Neferium", root, style, new Vector2(308f, 94f)), 198f);
            HudUI.NewImage("Ícone", counter, neferiumIcon, style.Neutral, Vector2.one * 46f, new Vector2(-112f, 0f)).preserveAspect = true;
            neferium = HudUI.NewText(counter, style.Mono, "", new Vector2(72f, 0f), 42, TextAnchor.MiddleRight, style.Neutral);
            HudUI.NewText(counter, style.Bold, "NFS-0", new Vector2(134f, 0f), 22, TextAnchor.MiddleRight, style.Label);

            // Engramas na mochila: só aparece depois do primeiro.
            bag = Corner(HudUI.NewPlate("Engramas", root, style, new Vector2(96f, 94f)), 412f);
            HudUI.NewImage("Ícone", bag, engramIcon, style.Neutral, Vector2.one * 36f, new Vector2(-20f, 0f)).preserveAspect = true;
            bagText = HudUI.NewText(bag, style.Mono, "", new Vector2(36f, 0f), 30, TextAnchor.MiddleRight, style.Neutral);
            bag.gameObject.SetActive(false);

            // Corpos reserva: só aparece quando há algum.
            spare = Corner(HudUI.NewPlate("Corpos reserva", root, style, new Vector2(96f, 94f)), 520f);
            HudUI.NewImage("Ícone", spare, spareIcon, ArenaDirector.ExtractionColor, Vector2.one * 36f, new Vector2(-20f, 0f)).preserveAspect = true;
            spareText = HudUI.NewText(spare, style.Mono, "", new Vector2(36f, 0f), 30, TextAnchor.MiddleRight, style.Neutral);
            spare.gameObject.SetActive(false);
            extraction = ExtractionMarker.Create(root, style, extractionIcon);

            bossRoot = HudUI.NewPlate("Chefe", root, style, new Vector2(700f, 66f), new Vector2(0f, 340f)).rectTransform;
            HudUI.AddLine(bossRoot, style.Danger);
            bossName = HudUI.NewText(bossRoot, style.Bold, "", new Vector2(-326f, 13f), 30, TextAnchor.MiddleLeft, style.Neutral);
            RectTransform slot = HudUI.NewImage("Vida", bossRoot, null, style.Track, new Vector2(652f, 14f), new Vector2(0f, -17f)).rectTransform;
            bossTrail = HudUI.NewFill(slot, style.Neutral);
            bossFill = HudUI.NewFill(slot, style.EnemyHealth);
            HudUI.Divide(slot, 652f, 14f, 10, style.Ink);

            for (int i = 0; i < chips.Length; i++) chips[i] = NewChip(root, new Vector2(150f, 120f - i * 56f));
            placeRoot = HudUI.NewPlate("Lugar", root, style, new Vector2(380f, 56f), new Vector2(0f, -340f)).rectTransform;
            placeName = HudUI.NewText(placeRoot, style.Bold, "", new Vector2(0f, 9f), 24, TextAnchor.MiddleCenter, style.Neutral);
            RectTransform placeSlot = HudUI.NewImage("Progresso", placeRoot, null, style.Track, new Vector2(330f, 8f), new Vector2(0f, -15f)).rectTransform;
            placeFill = HudUI.NewFill(placeSlot, style.Accent);

            notice = new HudLabel("Aviso do contrato", root, style, new Vector2(0f, 276f), 30, true);
            run.OnNotice += Run_Notice;
            Run_Notice(run.Title, false);
        }

        private void OnDestroy()
        {
            if (run != null) run.OnNotice -= Run_Notice;
        }

        // Preso no canto de cima à direita, em qualquer proporção de tela.
        private static RectTransform Corner(CutPlate plate, float fromRight)
        {
            RectTransform rect = plate.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.anchoredPosition = new Vector2(-fromRight, -87f);
            return rect;
        }

        private Chip NewChip(RectTransform root, Vector2 position)
        {
            Chip chip = new Chip { root = HudUI.NewPlate("Powerup", root, style, new Vector2(250f, 48f), position).rectTransform };
            chip.root.anchorMin = chip.root.anchorMax = new Vector2(0f, 0.5f); // preso na borda esquerda, em qualquer proporção de tela
            chip.root.anchoredPosition = position;
            chip.icon = HudUI.NewImage("Ícone", chip.root, null, style.Neutral, Vector2.one * 30f, new Vector2(-104f, 0f));
            chip.icon.preserveAspect = true;
            chip.title = HudUI.NewText(chip.root, style.Bold, "", new Vector2(-82f, 6f), style.SmallText, TextAnchor.MiddleLeft, style.Neutral);
            RectTransform slot = HudUI.NewImage("Tempo", chip.root, null, style.Track, new Vector2(196f, 5f), new Vector2(16f, -14f)).rectTransform;
            chip.fill = HudUI.NewFill(slot, style.Focus);
            chip.root.gameObject.SetActive(false);
            return chip;
        }

        private void UpdateChips()
        {
            for (int i = 0; i < chips.Length; i++)
            {
                PowerupEffects.Active item = i < PowerupEffects.Instance.Current.Count ? PowerupEffects.Instance.Current[i] : null;
                if (chips[i].root.gameObject.activeSelf != (item != null)) chips[i].root.gameObject.SetActive(item != null);
                if (item == null) continue;
                chips[i].icon.sprite = item.info.icon;
                chips[i].title.text = item.info.title;
                chips[i].fill.rectTransform.anchorMax = new Vector2(item.left / item.info.duration, 1f);
                chips[i].fill.color = item.left < 2f ? style.Attention : style.Focus;
            }

            ArenaPlace place = ArenaDirector.Instance.Inside;
            bool showPlace = place != null && !GameClock.IsStopped;
            if (placeRoot.gameObject.activeSelf != showPlace) placeRoot.gameObject.SetActive(showPlace);
            if (!showPlace) return;
            placeName.text = place.Title;
            placeFill.rectTransform.anchorMax = new Vector2(place.Progress, 1f);
        }

        // Vários avisos juntos entram em fila. Os urgentes passam na frente dos comuns.
        private void Run_Notice(string text, bool urgent)
        {
            Notice item = new Notice { text = text, urgent = urgent };
            if (noticeTimer <= 0f || (urgent && !current.urgent)) ShowNotice(item);
            else if (text != current.text && !waiting.Exists(other => other.text == text))
            {
                if (urgent) waiting.Insert(waiting.FindAll(other => other.urgent).Count, item);
                else
                {
                    waiting.Add(item);
                    if (waiting.FindAll(other => !other.urgent).Count > CommonLimit) waiting.RemoveAt(waiting.FindIndex(other => !other.urgent));
                }
            }
        }

        private void ShowNotice(Notice item)
        {
            current = item;
            noticeTimer = noticeTime;
            noticeAge = 0f;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            RunProgress progress = run.Progress;

            clock.text = run.IsFinalBoss ? "+" + RunResultPanel.Clock(run.BossTime) : RunResultPanel.Clock(Mathf.Ceil(run.TimeLeft));
            clock.color = run.IsFinalBoss ? style.DangerText : run.TimeLeft < 30f ? style.Attention : style.Neutral;
            level.text = "NV " + progress.Level;
            levelFill.rectTransform.anchorMax = new Vector2(Mathf.MoveTowards(levelFill.rectTransform.anchorMax.x, progress.LevelProgress, dt * 3f), 1f);

            // O número corre até o valor certo e a placa pulsa a cada alma.
            if (shownNeferium < progress.Neferium)
            {
                shownNeferium = Mathf.MoveTowards(shownNeferium, progress.Neferium, dt * Mathf.Max(20f, (progress.Neferium - shownNeferium) * 6f));
                pop = 1f;
            }
            pop = Mathf.MoveTowards(pop, 0f, dt / 0.2f);
            counter.localScale = Vector3.one * (1f + pop * 0.08f);
            neferium.text = Mathf.FloorToInt(shownNeferium).ToString();

            int engrams = EngramBag.Instance.Items.Count;
            if (bag.gameObject.activeSelf != engrams > 0) bag.gameObject.SetActive(engrams > 0);
            if (engrams > 0) bagText.text = engrams.ToString();

            int bodies = PowerupEffects.Instance.SpareBodies;
            if (spare.gameObject.activeSelf != bodies > 0) spare.gameObject.SetActive(bodies > 0);
            if (bodies > 0) spareText.text = bodies.ToString();
            extraction.Show(ArenaDirector.Instance.Extraction);

            UpdateChips();
            Enemy boss = run.Boss;
            bool showBoss = boss != null && boss.IsAlive;
            if (bossRoot.gameObject.activeSelf != showBoss)
            {
                bossRoot.gameObject.SetActive(showBoss);
                bossShown = 1f;
            }
            if (showBoss)
            {
                bossName.text = boss.DisplayName.ToUpper(RunResultPanel.Culture);
                bossShown = Mathf.MoveTowards(bossShown, boss.HealthNormalized, Time.deltaTime * 0.35f);
                bossFill.rectTransform.anchorMax = new Vector2(boss.HealthNormalized, 1f);
                bossTrail.rectTransform.anchorMax = new Vector2(Mathf.Max(bossShown, boss.HealthNormalized), 1f);
            }

            noticeTimer -= Time.deltaTime;
            noticeAge += Time.deltaTime;
            if (waiting.Count > 0 && (noticeTimer <= 0f || noticeAge > 1.4f)) // com fila, cada um fica menos tempo
            {
                Notice next = waiting[0];
                waiting.RemoveAt(0);
                ShowNotice(next);
            }
            notice.Set(noticeTimer > 0f && !PlayerHealth.IsDead && !GameClock.IsStopped ? current.text : "", style.Neutral, Mathf.Clamp01(noticeTimer * 3f), current.urgent);
        }
    }
}
