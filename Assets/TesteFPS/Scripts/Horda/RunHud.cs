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
        [SerializeField] private float noticeTime = 2.6f;

        private RunController run;
        private Text clock, level, neferium, bossName;
        private Image levelFill, bossFill, bossTrail;
        private RectTransform bossRoot, counter;
        private HudLabel notice;
        private string noticeText = "";
        private float noticeTimer;
        private float shownNeferium, pop, bossShown = 1f;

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
            levelFill = HudUI.NewFill(bar, style.Neutral);

            RectTransform clockPlate = HudUI.NewImage("Relógio", root, null, style.Plate, new Vector2(230f, 40f), new Vector2(0f, 502f)).rectTransform;
            clock = HudUI.NewText(clockPlate, style.Bold, "", new Vector2(-34f, 0f), 28, TextAnchor.MiddleCenter, style.Neutral);
            level = HudUI.NewText(clockPlate, style.Bold, "", new Vector2(104f, 0f), style.SmallText, TextAnchor.MiddleRight, style.Label);

            counter = HudUI.NewImage("Neferium", root, null, style.Plate, new Vector2(150f, 40f), new Vector2(200f, 502f)).rectTransform;
            Image icon = HudUI.NewImage("Ícone", counter, neferiumIcon, style.Neutral, Vector2.one * 26f, new Vector2(-54f, 0f));
            icon.preserveAspect = true;
            neferium = HudUI.NewText(counter, style.Bold, "", new Vector2(62f, 0f), style.NumberText, TextAnchor.MiddleRight, style.Neutral);

            bossRoot = HudUI.NewImage("Chefe", root, null, style.Plate, new Vector2(640f, 46f), new Vector2(0f, 398f)).rectTransform;
            bossName = HudUI.NewText(bossRoot, style.Bold, "", new Vector2(0f, 9f), style.SmallText, TextAnchor.MiddleCenter, style.Neutral);
            RectTransform slot = HudUI.NewImage("Vida", bossRoot, null, style.Track, new Vector2(616f, 10f), new Vector2(0f, -13f)).rectTransform;
            bossTrail = HudUI.NewFill(slot, style.Neutral);
            bossFill = HudUI.NewFill(slot, style.EnemyHealth);

            notice = new HudLabel("Aviso do contrato", root, style, new Vector2(0f, 330f), 28, true);
            run.OnNotice += Run_Notice;
            Run_Notice(run.Title);
        }

        private void OnDestroy()
        {
            if (run != null) run.OnNotice -= Run_Notice;
        }

        private void Run_Notice(string text)
        {
            noticeText = text;
            noticeTimer = noticeTime;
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

            Enemy boss = run.Boss;
            bool showBoss = boss != null && boss.IsAlive;
            if (bossRoot.gameObject.activeSelf != showBoss)
            {
                bossRoot.gameObject.SetActive(showBoss);
                bossShown = 1f;
            }
            if (showBoss)
            {
                bossName.text = boss.DisplayName;
                bossShown = Mathf.MoveTowards(bossShown, boss.HealthNormalized, Time.deltaTime * 0.35f);
                bossFill.rectTransform.anchorMax = new Vector2(boss.HealthNormalized, 1f);
                bossTrail.rectTransform.anchorMax = new Vector2(Mathf.Max(bossShown, boss.HealthNormalized), 1f);
            }

            noticeTimer -= Time.deltaTime;
            notice.Set(noticeTimer > 0f && !PlayerHealth.IsDead && !GameClock.IsStopped ? noticeText : "", style.Neutral, Mathf.Clamp01(noticeTimer * 3f));
        }
    }
}
