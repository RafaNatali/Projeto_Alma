using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TesteFPS
{
    // Destaque do item escolhido. O mouse, o teclado e o controle usam a mesma seleção: passar por cima já seleciona.
    // O item escolhido inverte (placa clara, texto escuro), ganha uma barra laranja na esquerda e cresce um pouco.
    public class MenuHover : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, ISelectHandler, IDeselectHandler, ISubmitHandler, IPointerClickHandler
    {
        private const float GrowPixels = 10f; // quanto a placa cresce na largura

        public Selectable Target { get; set; }
        public RectTransform Plate { get; set; } // o que cresce: a linha inteira, no caso das barras de valor

        public bool KeepsColors { get; set; } // não inverte: só acende o contorno

        private readonly List<Graphic> pieces = new List<Graphic>();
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
            Flip(true);
            MenuKit.Instance.PlayMove();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            Flip(false);
        }

        // Escurece ou devolve a cor de tudo o que está em cima da placa.
        private void Flip(bool on)
        {
            if (Plate == null) return;
            HudStyle style = MenuKit.Instance.Style;
            Plate.GetComponentsInChildren(true, pieces);
            foreach (Graphic piece in pieces)
            {
                if (piece.transform == Plate || KeepsOwnColor(piece.transform)) continue;
                if (KeepsColors)
                {
                    if (piece.name == "Contorno") piece.color = on ? style.Focus : style.Line;
                    continue;
                }
                InkFlip flip = piece.GetComponent<InkFlip>();
                if (flip == null)
                {
                    if (!on) continue;
                    flip = piece.gameObject.AddComponent<InkFlip>();
                }
                flip.Ink = style.Ink;
                flip.enabled = on;
            }
        }

        // A cor da raridade, a imagem do lugar no mapa e a marca laranja nunca mudam.
        private bool KeepsOwnColor(Transform piece)
        {
            for (; piece != Plate && piece != null; piece = piece.parent)
                if (piece.name == "Raridade" || piece.name == "Desenho" || piece.name == "Marca da seleção") return true;
            return false;
        }

        public void OnSubmit(BaseEventData eventData) => push = 1f;
        public void OnPointerClick(PointerEventData eventData) => push = 1f;

        private void OnDisable()
        {
            if (selected && MenuKit.Instance != null) Flip(false);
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
                mark = HudUI.NewImage("Marca da seleção", Plate, null, MenuKit.Instance.Style.Accent, Vector2.zero);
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
