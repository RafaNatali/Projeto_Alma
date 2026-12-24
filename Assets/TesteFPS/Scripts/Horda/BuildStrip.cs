using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Fileira com tudo o que o jogador tem na partida e as vagas livres. Usada nas cartas, no pause e na tela final.
    public class BuildStrip : MonoBehaviour
    {
        private const float Size = 52f, Step = 60f, GroupGap = 32f; // px
        private static readonly UpgradeCategory[] Groups = { UpgradeCategory.Arma, UpgradeCategory.Modulo, UpgradeCategory.Sistema, UpgradeCategory.Protocolo };
        private static readonly string[] Names = { "ARMAS", "MÓDULOS", "SISTEMAS", "PROTOCOLOS" };

        private RectTransform content;
        private readonly System.Collections.Generic.Dictionary<UpgradeKind, Outline> borders = new System.Collections.Generic.Dictionary<UpgradeKind, Outline>();

        public static BuildStrip Create(Transform parent, Vector2 position) => HudUI.NewRect("Build", parent, position).gameObject.AddComponent<BuildStrip>();

        public void Draw(RunProgress progress)
        {
            if (content != null)
            {
                content.gameObject.SetActive(false); // some já: o Destroy só apaga no fim do quadro
                Destroy(content.gameObject);
            }
            borders.Clear();
            content = HudUI.NewRect("Conteúdo", transform);

            int total = 0;
            foreach (UpgradeCategory group in Groups) total += Slots(progress, group);
            float x = -((total - 1) * Step + (Groups.Length - 1) * GroupGap) * 0.5f;
            for (int g = 0; g < Groups.Length; g++)
            {
                int slots = Slots(progress, Groups[g]), used = 0;
                HudUI.AddEdge(HudUI.NewText(content, MenuKit.Instance.Style.Bold, Names[g], new Vector2(x + (slots - 1) * Step * 0.5f, 42f), 20, TextAnchor.MiddleCenter, MenuKit.Instance.Style.Label), 1f);
                foreach (RunProgress.Owned item in progress.Upgrades)
                    if (item.data.category == Groups[g]) Slot(item, x + used++ * Step);
                for (; used < slots; used++) Slot(null, x + used * Step);
                x += slots * Step + GroupGap;
            }
        }

        private static int Slots(RunProgress progress, UpgradeCategory group) => group == UpgradeCategory.Arma ? progress.Count(group) : Mathf.Max(progress.SlotsOf(group), progress.Count(group));

        private void Slot(RunProgress.Owned item, float x)
        {
            HudStyle style = MenuKit.Instance.Style;
            CutPlate plate = HudUI.NewPlate("Vaga", content, style, Vector2.one * Size, new Vector2(x, 0f));
            if (item == null) plate.color = HudStyle.Fade(style.Plate, 0.35f);
            if (item == null) return;
            HudUI.NewImage("Ícone", plate.transform, item.Icon, item.evolved ? style.Accent : style.Neutral, Vector2.one * 36f, new Vector2(0f, 4f)).preserveAspect = true;
            if (item.data.maxLevel > 1)
                for (int i = 0; i < item.data.maxLevel; i++)
                    HudUI.NewImage("Nível", plate.transform, null, i < item.level ? style.Focus : style.Track, new Vector2(7f, 4f), new Vector2((i - (item.data.maxLevel - 1) * 0.5f) * 9f, -20f));
            Outline border = plate.gameObject.AddComponent<Outline>();
            border.effectColor = style.Accent;
            border.effectDistance = new Vector2(3f, -3f);
            border.enabled = false;
            borders[item.data.kind] = border;
        }

        // null = nenhum.
        public void Highlight(UpgradeData data)
        {
            foreach (System.Collections.Generic.KeyValuePair<UpgradeKind, Outline> pair in borders) pair.Value.enabled = data != null && pair.Key == data.kind;
        }
    }
}
