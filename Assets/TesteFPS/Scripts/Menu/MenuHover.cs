using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TesteFPS
{
    // O mouse e o teclado usam a mesma seleção: passar por cima já seleciona.
    public class MenuHover : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public Selectable Target { get; set; }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Target.IsInteractable() || EventSystem.current.currentSelectedGameObject == Target.gameObject) return;
            if (!eventData.dragging) EventSystem.current.SetSelectedGameObject(Target.gameObject);
        }

        public void OnSelect(BaseEventData eventData) => MenuKit.Instance.PlayMove();
    }
}
