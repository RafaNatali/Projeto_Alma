using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TesteFPS
{
    // Linha com opções: esquerda e direita trocam, clicar em cada metade também.
    public class MenuChoice : Selectable, IPointerClickHandler, ISubmitHandler
    {
        public int Index { get; private set; }

        private string[] options;
        private Text label;
        private float center; // meio da área das opções, em relação ao meio da linha
        private Action<int> onChange;

        public void Init(string[] choices, int index, Text text, float optionsCenter, Action<int> changed)
        {
            options = choices;
            label = text;
            center = optionsCenter;
            onChange = changed;
            Index = Mathf.Clamp(index, 0, options.Length - 1);
            label.text = options[Index];
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) Step(-1);
            else if (eventData.moveDir == MoveDirection.Right) Step(1);
            else base.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData) => Step(1);

        public void OnPointerClick(PointerEventData eventData)
        {
            RectTransform rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 point)) return;
            Step(point.x < center ? -1 : 1);
        }

        private void Step(int direction)
        {
            Index = (Index + direction + options.Length) % options.Length;
            label.text = options[Index];
            MenuKit.Instance.PlayMove();
            onChange(Index);
        }
    }
}
