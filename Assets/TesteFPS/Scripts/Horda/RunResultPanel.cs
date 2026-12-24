using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TesteFPS
{
    // Fim do contrato: relatório de extração ou fatura de óbito.
    public class RunResultPanel : MonoBehaviour
    {
        public static readonly System.Globalization.CultureInfo Culture = new System.Globalization.CultureInfo("pt-BR");

        private MenuKit kit;
        private RectTransform canvas;
        private Button first;
        private bool leaving;
        private float rowDelay; // cada linha entra um pouco depois da anterior (s)

        public void Show(RunController run, bool died)
        {
            kit = MenuKit.Instance;
            GameClock.Stop(this);
            canvas = kit.NewCanvas("Resultado", 80);
            kit.NewShade(canvas, 0.9f);

            Text title = kit.NewText(canvas, died ? "FATURA DE ÓBITO OPERACIONAL" : run.Pay < 1f ? "EXTRAÇÃO ANTECIPADA" : "CONTRATO CUMPRIDO", new Vector2(0f, 400f), 54, TextAnchor.MiddleCenter, true);
            if (died) title.color = kit.Style.DangerText;
            kit.NewText(canvas, run.Title, new Vector2(0f, 345f), 22, TextAnchor.MiddleCenter).color = kit.Style.Label;

            float y = 270f;
            if (died)
            {
                Row("Reimpressão corporal", Money(run.DeathPrice(Economy.BodyCost)), ref y);
                Row("Soul Frame de reposição", Money(run.DeathPrice(Economy.FrameCost)), ref y);
                Row("Reindexação de memória", Money(run.DeathPrice(Economy.MemoryCost)), ref y);
                Row("SOMADO À DÍVIDA", Money(run.DeathPrice(Economy.DeathCost)), ref y, kit.Style.DangerText);
                y -= 24f;
                Row("CARGA NÃO EXTRAÍDA: PERDIDA", Money(run.Progress.Neferium), ref y, kit.Style.Attention);
            }
            else
            {
                Row("Contrato" + (run.Pay < 1f ? " (" + Mathf.RoundToInt(run.Pay * 100f) + "%)" : ""), Money(Mathf.RoundToInt(run.Definition.payment * run.Pay)), ref y);
                Row("Neferium extraído", Money(run.Progress.Neferium), ref y);
                Row("NA CARTEIRA", "+" + Money(run.Earned), ref y, kit.Style.Attention);
            }
            if (died && SaveSystem.Current.runs == 1) Row("Cortesia da Oficina", "1 engrama de peça", ref y);
            int engrams = EngramBag.Instance.Items.Count;
            if (engrams > 0) Row(died ? "Engramas perdidos" : "Engramas para a Oficina", EngramList(), ref y, died ? kit.Style.DangerText : kit.Style.Neutral);
            Row("Tempo em operação", Clock(Mathf.Min(run.Elapsed, run.Definition.duration)), ref y);
            if (run.IsFinalBoss) Row("Luta final", Clock(run.BossTime), ref y);
            Row("Abates", run.Kills.ToString(), ref y);
            Row("Nível", run.Progress.Level.ToString(), ref y);

            Text list = kit.NewText(canvas, UpgradeList(run.Progress), new Vector2(0f, y - 40f), 21, TextAnchor.UpperCenter);
            list.horizontalOverflow = HorizontalWrapMode.Wrap;
            list.rectTransform.pivot = new Vector2(0.5f, 1f);
            list.rectTransform.sizeDelta = new Vector2(1000f, 120f);
            list.color = kit.Style.Label;

            first = kit.NewButton(canvas, "IR PARA A BASE", new Vector2(-460f, -430f), new Vector2(440f, 74f), () =>
            {
                GameSession.OpenBase = true;
                Leave(GameSession.MenuScene);
            });
            kit.NewButton(canvas, "NOVO CONTRATO", new Vector2(0f, -430f), new Vector2(440f, 74f), () => Leave(GameSession.GameScene));
            kit.NewButton(canvas, "MENU", new Vector2(460f, -430f), new Vector2(440f, 74f), () => Leave(GameSession.MenuScene));
            MenuHints.Create(canvas, new Vector2(0f, -500f), "SETAS|CRUZ|Escolher", "ENTER|A|Confirmar");
            MenuKit.Select(first);
        }

        private void Update()
        {
            if (first != null && !leaving && !PauseMenu.IsPaused && EventSystem.current.currentSelectedGameObject == null) MenuKit.Select(first);
        }

        private void Row(string label, string value, ref float y, Color? color = null)
        {
            Color tint = color ?? kit.Style.Neutral;
            RectTransform row = HudUI.NewRect("Linha do relatório", canvas, new Vector2(0f, y));
            kit.NewText(row, label, new Vector2(-430f, 0f), 26, TextAnchor.MiddleLeft, color.HasValue).color = tint;
            kit.NewText(row, value, new Vector2(430f, 0f), 28, TextAnchor.MiddleRight, true).color = tint;
            HudUI.NewImage("Linha", row, null, kit.Style.Track, new Vector2(860f, 1f), new Vector2(0f, -24f));
            rowDelay += 0.13f;
            MenuFade.Play(row, rowDelay);
            StartCoroutine(Tick(rowDelay));
            y -= 50f;
        }

        private IEnumerator Tick(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (!leaving) kit.PlayMove();
        }

        // "1 RARO, 2 COMUM"
        private static string EngramList()
        {
            int[] counts = new int[4];
            foreach (Engram engram in EngramBag.Instance.Items) counts[(int)engram.rarity]++;
            string text = "";
            for (int i = 3; i >= 0; i--) if (counts[i] > 0) text += (text == "" ? "" : ", ") + counts[i] + " " + RarityStyle.NameOf((Rarity)i);
            return text;
        }

        public static string UpgradeList(RunProgress progress)
        {
            StringBuilder text = new StringBuilder();
            foreach (RunProgress.Owned owned in progress.Upgrades)
            {
                if (text.Length > 0) text.Append("   |   ");
                text.Append(owned.data.title.Replace(' ', '\u00A0')).Append('\u00A0').Append(owned.level);
            }
            return text.ToString();
        }

        private void Leave(string scene)
        {
            if (leaving) return;
            leaving = true;
            GameSession.Load(scene, GameSession.Mode);
        }

        public static string Money(int value) => value.ToString("N0", Culture) + " NFS-0";
        public static string Clock(float seconds) => Mathf.FloorToInt(seconds / 60f) + ":" + Mathf.FloorToInt(seconds % 60f).ToString("00");
    }
}
