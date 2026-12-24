using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Fileira com energia, propulsor e mísseis. A mesma peça serve ao painel do cockpit (1ª pessoa)
    // e à faixa embaixo da tela (3ª pessoa), para a ordem ser igual nos dois modos.
    public class MechaRow
    {
        public float Width { get; }

        private const float Gap = 26f;
        private readonly HudStyle style;
        private readonly RectTransform root;
        private readonly Image energy, fuel;
        private readonly Text missileText;
        private float cursor;
        private float denied;

        public MechaRow(Transform parent, HudStyle style, Vector2 position)
        {
            this.style = style;
            root = HudUI.NewRect("Energia, propulsor e mísseis", parent, position);
            Color cut = HudStyle.Fade(style.Plate, 0.9f);

            energy = AddBar("ENERGIA", 168f);
            HudUI.Divide(energy.transform.parent, 168f, 8f, 4, cut); // cada divisão vale um dash
            cursor += Gap;
            fuel = AddBar("PROPULSOR", 110f);
            cursor += Gap;
            AddLabel("MÍSSEIS");
            missileText = HudUI.NewText(root, style.Bold, "", new Vector2(cursor, 0f), style.NumberText, TextAnchor.MiddleLeft, style.Neutral);
            Width = cursor + 14f;
            foreach (RectTransform child in root) child.anchoredPosition += Vector2.left * (Width * 0.5f); // centraliza
        }

        public void ShowDenied() => denied = 1f;

        public void Refresh(MissileSystem missiles)
        {
            PlayerEnergy reserve = PlayerEnergy.Instance;
            denied = Mathf.MoveTowards(denied, 0f, Time.unscaledDeltaTime / 0.6f);
            bool blink = denied > 0f && Mathf.Repeat(Time.unscaledTime * 6f, 1f) < 0.5f;

            energy.rectTransform.anchorMax = new Vector2(reserve.Normalized, 1f);
            energy.color = blink ? HudStyle.Fade(style.Attention, 0.4f) : reserve.CanDash ? style.Neutral : style.Attention;
            fuel.rectTransform.anchorMax = new Vector2(Player.Instance.FuelNormalized, 1f);
            fuel.color = Player.Instance.FuelNormalized < 0.2f ? style.Attention : style.Neutral;

            int count = missiles.IsLocking ? missiles.Locks.Count : Mathf.Min(missiles.MaxLocks, reserve.AffordableMissiles);
            // Recarregando: mostra quantos segundos faltam.
            string shown = missiles.CooldownLeft > 0f ? Mathf.CeilToInt(missiles.CooldownLeft) + "s" : count.ToString();
            if (missileText.text != shown) missileText.text = shown;
            missileText.color = missiles.IsLocking || count == 0 ? style.Attention : missiles.Ready >= 1f ? style.Neutral : HudStyle.Fade(style.Neutral, 0.55f);
        }

        private Image AddBar(string label, float width)
        {
            AddLabel(label);
            Image fill = HudUI.NewBar(label, root, style.Track, style.Neutral, new Vector2(width, 8f), new Vector2(cursor + width * 0.5f, 0f));
            cursor += width;
            return fill;
        }

        private void AddLabel(string label)
        {
            Text text = HudUI.NewText(root, style.Regular, label, new Vector2(cursor, 0f), style.SmallText, TextAnchor.MiddleLeft, style.Label);
            cursor += text.preferredWidth + 10f;
        }
    }
}
