using System.Collections;
using System.Collections.Generic;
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
        private const float Left = -480f, Right = 480f, HalfWidth = 380f; // duas colunas
        private const float RowStep = 44f;
        private float rowDelay; // cada linha entra um pouco depois da anterior (s)

        public void Show(RunController run, bool died)
        {
            kit = MenuKit.Instance;
            GameClock.Stop(this);
            canvas = kit.NewCanvas("Resultado", 80);
            kit.NewShade(canvas, 0.6f);
            HudUI.NewPlate("Extrato", canvas, kit.Style, new Vector2(830f, 560f), new Vector2(Left, 40f));
            HudUI.NewPlate("Dano e prêmios", canvas, kit.Style, new Vector2(830f, 560f), new Vector2(Right, 40f));

            Text title = kit.NewText(canvas, died ? "FATURA DE ÓBITO OPERACIONAL" : run.Pay < 1f ? "EXTRAÇÃO ANTECIPADA" : "CONTRATO CUMPRIDO", new Vector2(0f, 400f), 54, TextAnchor.MiddleCenter, true);
            if (died) title.color = kit.Style.DangerText;
            kit.NewText(canvas, run.Title, new Vector2(0f, 345f), 22, TextAnchor.MiddleCenter).color = kit.Style.Label;

            float y = 280f;
            if (died)
            {
                Row("Reimpressão corporal", Money(run.DeathPrice(Economy.BodyCost)), ref y);
                Row("Soul Frame de reposição", Money(run.DeathPrice(Economy.FrameCost)), ref y);
                Row("Reindexação de memória", Money(run.DeathPrice(Economy.MemoryCost)), ref y);
                Row("SOMADO À DÍVIDA", Money(run.DeathPrice(Economy.DeathCost)), ref y, kit.Style.DangerText);
                y -= 24f;
                Row("Carga não extraída: perdida", Money(run.Progress.Neferium), ref y);
                if (run.Bounty > 0) Row("ALVOS CONFIRMADOS", "+" + Money(run.Bounty), ref y, kit.Style.Accent);
            }
            else
            {
                Row("Contrato" + (Threat.Now.pay > 0 ? ", ameaça " + Threat.Now.name : "") + (run.Pay < 1f ? " (" + Mathf.RoundToInt(run.Pay * 100f) + "%)" : ""), Money(run.Payment), ref y);
                Row("Neferium das almas", Money(run.Progress.Neferium), ref y);
                Row("NA CARTEIRA", "+" + Money(run.Earned), ref y, kit.Style.Accent);
            }
            if (died && SaveSystem.Current.runs == 1) Row("Cortesia da Oficina", "1 engrama de peça", ref y);
            int engrams = EngramBag.Instance.Items.Count;
            if (engrams > 0) Row(died ? "Engramas perdidos" : "Engramas para a Oficina", EngramList(), ref y, died ? kit.Style.DangerText : kit.Style.Neutral);
            Row("Tempo em operação", Clock(Mathf.Min(run.Elapsed, run.Definition.duration)), ref y);
            if (run.IsFinalBoss) Row("Luta final", Clock(run.BossTime), ref y);
            Row("Abates e nível", run.Kills.ToString("N0", Culture) + "  /  " + run.Progress.Level, ref y);
            DamageTable(run);
            Prizes(run);
            NextUpgrade();
            BuildStrip.Create(canvas, new Vector2(0f, -345f)).Draw(run.Progress);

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
            RectTransform row = HudUI.NewRect("Linha do relatório", canvas, new Vector2(Left, y));
            kit.NewText(row, label, new Vector2(-HalfWidth, 0f), 24, TextAnchor.MiddleLeft, color.HasValue).color = tint;
            Text number = kit.NewNumber(row, value, new Vector2(HalfWidth, 0f), 23, TextAnchor.MiddleRight);
            number.color = tint;
            HudUI.NewImage("Linha", row, null, kit.Style.Track, new Vector2(HalfWidth * 2f, 1f), new Vector2(0f, -21f));
            rowDelay += 0.13f;
            TextCount.Play(number, rowDelay);
            if (color.HasValue) UIFlash.Play(NewGlow(row), tint, 0.45f, 0.5f, rowDelay + 0.5f); // o total acende quando a conta termina
            MenuFade.Play(row, rowDelay);
            StartCoroutine(Tick(rowDelay));
            y -= RowStep;
        }

        private static RectTransform NewGlow(RectTransform row)
        {
            RectTransform glow = HudUI.NewRect("Clarão", row);
            glow.sizeDelta = new Vector2(HalfWidth * 2f + 24f, RowStep - 4f);
            return glow;
        }

        // O que causou mais dano: ensina que parte da build está funcionando.
        private void DamageTable(RunController run)
        {
            List<KeyValuePair<DamageSource, float>> ranking = run.Log.Ranking();
            if (ranking.Count == 0) return;
            kit.NewText(canvas, "DANO POR ARMA", new Vector2(Right - HalfWidth, 280f), 22, TextAnchor.MiddleLeft, true).color = kit.Style.Label;
            float total = 0f;
            foreach (KeyValuePair<DamageSource, float> item in ranking) total += item.Value;
            for (int i = 0; i < Mathf.Min(6, ranking.Count); i++)
            {
                RectTransform row = HudUI.NewRect("Dano", canvas, new Vector2(Right, 236f - i * 46f));
                RunProgress.Owned owned = FindSource(run.Progress, ranking[i].Key);
                float share = ranking[i].Value / total;
                Color tint = i == 0 ? kit.Style.Accent : kit.Style.Neutral;
                bool weapon = ranking[i].Key == DamageSource.Rifle; // a arma principal usa o nome da que está equipada
                string title = weapon ? Loadout.Equipped.WeaponData.title : owned != null ? owned.Title : "PROTOCOLOS E EFEITOS";
                Sprite icon = weapon ? Loadout.Equipped.WeaponData.icon : owned != null ? owned.Icon : null;
                if (icon != null) HudUI.NewImage("Ícone", row, icon, tint, Vector2.one * 30f, new Vector2(-HalfWidth + 15f, 4f)).preserveAspect = true;
                kit.NewText(row, title, new Vector2(-HalfWidth + 42f, 5f), 22, TextAnchor.MiddleLeft).color = tint;
                kit.NewNumber(row, Mathf.RoundToInt(share * 100f) + "%", new Vector2(HalfWidth, 5f), 23, TextAnchor.MiddleRight).color = tint;
                HudUI.NewBar("Parte", row, kit.Style.Track, tint, new Vector2(HalfWidth * 2f, 5f), new Vector2(0f, -17f)).rectTransform.anchorMax = new Vector2(share, 1f);
                MenuFade.Play(row, 0.4f + i * 0.08f);
            }
        }

        private static RunProgress.Owned FindSource(RunProgress progress, DamageSource source)
        {
            if (source == DamageSource.Missil) return progress.Find(UpgradeKind.Misseis);
            return System.Enum.TryParse(source.ToString(), out UpgradeKind kind) ? progress.Find(kind) : null;
        }

        // Ordens cumpridas agora e o prêmio da ameaça.
        private void Prizes(RunController run)
        {
            List<string> lines = new List<string>();
            if (run.ThreatPrize != "") lines.Add("AMEAÇA " + Threat.Now.name + " VENCIDA:  " + run.ThreatPrize);
            foreach (Orders.Order order in run.NewOrders) lines.Add("ORDEM CUMPRIDA:  " + order.title + "  (+" + Orders.PrizeText(order) + ")");
            if (run.OpenedThreat > 0) lines.Add("AMEAÇA " + Threat.Of(run.OpenedThreat).name + " LIBERADA NO MAPA DE CONTRATOS");
            const int limit = 5;
            if (lines.Count > limit)
            {
                int extra = lines.Count - (limit - 1);
                lines.RemoveRange(limit - 1, extra);
                lines.Add("E MAIS " + extra + ". VEJA NA ABA ORDENS");
            }
            for (int i = 0; i < lines.Count; i++)
                kit.NewText(canvas, lines[i], new Vector2(Right - HalfWidth, -62f - i * 36f), 21, TextAnchor.MiddleLeft, true).color = kit.Style.Accent;
        }

        // Um motivo para passar na base.
        private void NextUpgrade()
        {
            PilotUpgrade best = 0;
            int price = int.MaxValue;
            for (int i = 0; i < PilotUpgrades.Count; i++)
            {
                PilotUpgrade kind = (PilotUpgrade)i;
                if (PilotUpgrades.Level(kind) >= PilotUpgrades.Of(kind).maxLevel || PilotUpgrades.NextCost(kind) >= price) continue;
                best = kind;
                price = PilotUpgrades.NextCost(kind);
            }
            if (price == int.MaxValue) return;
            bool canPay = SaveSystem.Current.wallet >= price;
            kit.NewText(canvas, "PRÓXIMA MELHORIA DO PILOTO:  " + PilotUpgrades.Of(best).title + ", " + Money(price) + (canPay ? "  (JÁ DÁ PARA COMPRAR)" : ""), new Vector2(0f, -262f), 21, TextAnchor.MiddleCenter).color = canPay ? kit.Style.Accent : kit.Style.Label;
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
