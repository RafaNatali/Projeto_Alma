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

        private readonly float scale; // 1 no painel do cockpit, maior na faixa da 3ª pessoa

        public MechaRow(Transform parent, HudStyle style, Vector2 position, float scale = 1f, Sprite missileIcon = null)
        {
            this.scale = scale;
            this.style = style;
            root = HudUI.NewRect("Energia, propulsor e mísseis", parent, position);
            energy = AddBar("ENERGIA", 140f * scale, 12f * scale);
            HudUI.Divide(energy.transform.parent, 140f * scale, 12f * scale, 4, style.Ink); // cada divisão vale um dash
            cursor += Gap * scale;
            fuel = AddBar("PROPULSOR", 100f * scale, 6f * scale);
            cursor += Gap * scale;
            if (missileIcon != null)
            {
                HudUI.NewImage("Ícone dos mísseis", root, missileIcon, style.Neutral, Vector2.one * 36f, new Vector2(cursor + 18f, 0f)).preserveAspect = true;
                cursor += 48f;
            }
            AddLabel("MÍSSEIS");
            missileText = HudUI.NewText(root, style.Mono, "", new Vector2(cursor, 0f), Mathf.RoundToInt(style.NumberText * scale), TextAnchor.MiddleLeft, style.Neutral);
            Width = cursor + 30f * scale; // cabe "10s"
            foreach (RectTransform child in root) child.anchoredPosition += Vector2.left * (Width * 0.5f); // centraliza
        }

        public void ShowDenied() => denied = 1f;

        public void Refresh(MissileSystem missiles)
        {
            PlayerEnergy reserve = PlayerEnergy.Instance;
            denied = Mathf.MoveTowards(denied, 0f, Time.unscaledDeltaTime / 0.6f);
            bool blink = denied > 0f && Mathf.Repeat(Time.unscaledTime * 6f, 1f) < 0.5f;

            energy.rectTransform.anchorMax = new Vector2(reserve.Normalized, 1f);
            energy.color = blink ? HudStyle.Fade(style.Danger, 0.4f) : reserve.CanDash ? style.Attention : style.Danger;
            fuel.rectTransform.anchorMax = new Vector2(Player.Instance.FuelNormalized, 1f);
            fuel.color = Player.Instance.FuelNormalized < 0.2f ? style.Attention : style.Neutral;

            int count = missiles.IsLocking ? missiles.Locks.Count : Mathf.Min(missiles.MaxLocks, reserve.AffordableMissiles);
            // Recarregando: mostra quantos segundos faltam.
            string shown = missiles.CooldownLeft > 0f ? Mathf.CeilToInt(missiles.CooldownLeft) + "s" : count.ToString();
            if (missileText.text != shown) missileText.text = shown;
            missileText.color = missiles.IsLocking || count == 0 ? style.Attention : missiles.Ready >= 1f ? style.Neutral : HudStyle.Fade(style.Neutral, 0.55f);
        }

        private Image AddBar(string label, float width, float height)
        {
            AddLabel(label);
            Image fill = HudUI.NewBar(label, root, style.Track, style.Neutral, new Vector2(width, height), new Vector2(cursor + width * 0.5f, 0f));
            cursor += width;
            return fill;
        }

        private void AddLabel(string label)
        {
            Text text = HudUI.NewText(root, style.Bold, label, new Vector2(cursor, 0f), Mathf.RoundToInt(20f * scale), TextAnchor.MiddleLeft, style.Label);
            cursor += text.preferredWidth + 12f * scale;
        }
    }
}
