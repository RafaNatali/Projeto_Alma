using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TesteFPS
{
    // Destaque do item escolhido. O mouse, o teclado e o controle usam a mesma seleção: passar por cima já seleciona.
    // O item escolhido ganha uma barra colorida na esquerda e cresce um pouco.
    public class MenuHover : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, ISelectHandler, IDeselectHandler, ISubmitHandler, IPointerClickHandler
    {
        private const float GrowPixels = 10f; // quanto a placa cresce na largura

        public Selectable Target { get; set; }
        public RectTransform Plate { get; set; } // o que cresce: a linha inteira, no caso das barras de valor

        private Image mark;
        private float glow; // 0 = parado, 1 = escolhido
        private float push; // 1 = acabou de ser confirmado
        private bool selected;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!eventData.IsPointerMoving()) return; // um botão que nasceu embaixo do mouse parado não rouba a seleção
            if (!Target.IsInteractable() || EventSystem.current.currentSelectedGameObject == Target.gameObject) return;
            if (!eventData.dragging) EventSystem.current.SetSelectedGameObject(Target.gameObject);
        }

        // Mexeu o mouse já em cima do botão: também escolhe.
        public void OnPointerMove(PointerEventData eventData)
        {
            if (!eventData.fullyExited) OnPointerEnter(eventData);
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            MenuKit.Instance.PlayMove();
        }

        public void OnDeselect(BaseEventData eventData) => selected = false;
        public void OnSubmit(BaseEventData eventData) => push = 1f;
        public void OnPointerClick(PointerEventData eventData) => push = 1f;

        private void OnDisable()
        {
            selected = false;
            glow = push = 0f;
            if (Plate != null) Plate.localScale = Vector3.one;
            if (mark != null) mark.enabled = false;
        }

        private void Update()
        {
            // Só o objeto que recebe a seleção anima. A linha em volta de uma barra só repassa o mouse.
            if (Target == null || gameObject != Target.gameObject) return;
            float goal = selected ? 1f : 0f;
            if (glow == goal && push <= 0f) return;
            float dt = Time.unscaledDeltaTime;
            glow = Mathf.MoveTowards(glow, goal, dt / 0.09f);
            push = Mathf.MoveTowards(push, 0f, dt / 0.16f);

            if (mark == null)
            {
                mark = HudUI.NewImage("Marca da seleção", Plate, null, MenuKit.Instance.Style.Attention, Vector2.zero);
                mark.rectTransform.anchorMin = Vector2.zero;
                mark.rectTransform.anchorMax = new Vector2(0f, 1f);
                mark.rectTransform.pivot = new Vector2(1f, 0.5f);
                mark.rectTransform.anchoredPosition = Vector2.zero;
            }
            mark.enabled = glow > 0f;
            mark.rectTransform.sizeDelta = new Vector2(7f * glow, 0f);
            float grow = GrowPixels / Mathf.Max(100f, Plate.rect.width);
            Plate.localScale = Vector3.one * (1f + grow * glow - 0.03f * push);
        }
    }
}
