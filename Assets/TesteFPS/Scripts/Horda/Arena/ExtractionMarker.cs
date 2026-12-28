using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Mostra onde fica a extração: ícone, distância e tempo que resta.
    // Fora da tela, ele encosta na borda e a seta aponta para o lado certo.
    public class ExtractionMarker : MonoBehaviour
    {
        private const float Height = 7f;         // altura do ícone acima do chão (m)
        private const float SideMargin = 190f, TopMargin = 200f, BottomMargin = 210f; // longe das bordas (pixels da tela de referência)
        private const float ListMargin = 370f;   // na Incursão, fica abaixo da lista de objetivos

        private RectTransform root, arrow, canvasRect;
        private Image plate;
        private Text title, distance, time;
        private CanvasGroup group;
        private ArenaPlace shown;
        private HudStyle style;
        private float age;

        public static ExtractionMarker Create(RectTransform parent, HudStyle style, Sprite icon)
        {
            ExtractionMarker marker = HudUI.NewRect("Marcador da extração", parent).gameObject.AddComponent<ExtractionMarker>();
            marker.style = style;
            marker.canvasRect = parent;
            marker.Build(icon);
            marker.gameObject.SetActive(false);
            return marker;
        }

        private void Build(Sprite icon)
        {
            root = (RectTransform)transform;
            plate = HudUI.NewPlate("Placa", root, style, Vector2.one * 66f);
            HudUI.NewImage("Ícone", root, icon, ArenaDirector.ExtractionColor, Vector2.one * 46f).preserveAspect = true;
            title = HudUI.NewText(root, style.Bold, "EXTRAÇÃO", new Vector2(0f, 48f), 22, TextAnchor.MiddleCenter, ArenaDirector.ExtractionColor);
            HudUI.AddEdge(title, 2f);
            group = gameObject.AddComponent<CanvasGroup>();
            distance = HudUI.NewText(root, style.Mono, "", new Vector2(0f, -48f), 26, TextAnchor.MiddleCenter, style.Neutral);
            time = HudUI.NewText(root, style.Mono, "", new Vector2(0f, -76f), 20, TextAnchor.MiddleCenter, style.Neutral);
            HudUI.AddEdge(distance, 2f);
            HudUI.AddEdge(time, 2f);
            // Seta: um arco curto que gira em volta do ícone.
            arrow = HudUI.NewRect("Seta", root);
            HudUI.NewArc("Ponta", arrow, ArenaDirector.ExtractionColor, 104f, 12f, 78f, 24f, 1.5f);
        }

        public void Show(ArenaPlace place)
        {
            bool visible = place != null && !place.PlayerInside && !GameClock.IsStopped && !PlayerHealth.IsDead;
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
            if (!visible) return;
            if (shown != place) age = 0f; // só pulsa quando abre, e não a cada carta escolhida
            shown = place;
            age += Time.deltaTime;

            Transform view = Camera.main.transform;
            Vector3 local = view.InverseTransformPoint(place.transform.position + Vector3.up * (ZeroGravity.Active ? 0f : Height));
            float half = Mathf.Tan(Camera.main.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector2 size = canvasRect.rect.size * 0.5f;
            Vector2 point = new Vector2(local.x, local.y) / (Mathf.Max(0.01f, Mathf.Abs(local.z)) * half) * size.y;
            if (local.z <= 0f) point.y = -size.y; // atrás do jogador: vai para a borda de baixo
            Vector2 limit = new Vector2(size.x - SideMargin, size.y);
            Vector2 clamped = new Vector2(Mathf.Clamp(point.x, -limit.x, limit.x), Mathf.Clamp(point.y, -limit.y + BottomMargin, limit.y - (place.StaysOpen ? ListMargin : TopMargin)));
            root.anchoredPosition = clamped;
            // Perto da mira fica transparente, para não tampar o tiro.
            bool overAim = clamped.magnitude < 170f;
            group.alpha = overAim ? 0.35f : 1f;
            title.enabled = !overAim;

            Vector2 outside = point - clamped;
            bool offScreen = local.z <= 0f || outside.sqrMagnitude > 4f;
            arrow.gameObject.SetActive(offScreen);
            if (offScreen) arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(outside.y, outside.x) * Mathf.Rad2Deg - 90f);

            Vector3 toPlace = place.transform.position - Player.Instance.transform.position;
            float height = toPlace.y;
            if (!ZeroGravity.Active) toPlace.y = 0f;
            distance.text = Mathf.RoundToInt(toPlace.magnitude) + " m" + (ZeroGravity.Active && Mathf.Abs(height) > 8f ? height > 0f ? "  ACIMA" : "  ABAIXO" : "");
            float left = Mathf.Max(0f, place.TimeLeft);
            // Portal da Incursão: não fecha, então mostra quanto paga no lugar do tempo.
            time.text = place.StaysOpen ? "PAGA " + Mathf.RoundToInt(place.Pay * 100f) + "%" : RunResultPanel.Clock(Mathf.Ceil(left));
            bool hurry = left < 15f;
            time.color = hurry ? style.DangerText : style.Neutral;
            plate.color = hurry && Mathf.Repeat(age, 0.6f) < 0.3f ? style.AlarmPlate : style.Plate;
            // Chama atenção ao aparecer e depois fica quieto.
            float pulse = age < 3f ? 1f + 0.18f * Mathf.Abs(Mathf.Sin(age * 5f)) : 1f;
            root.localScale = Vector3.one * pulse;
        }
    }
}
