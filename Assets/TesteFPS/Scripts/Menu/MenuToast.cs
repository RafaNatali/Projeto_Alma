using UnityEngine;

namespace TesteFPS
{
    // Aviso curto dos menus: o que acabou de acontecer, ou por que um botão não funcionou.
    public class MenuToast : MonoBehaviour
    {
        private const float Life = 2.2f; // s

        private HudLabel label;
        private string text = "";
        private bool denied;
        private float age = Life;

        // Centro do aviso na tela. A base troca para cima do mecha, onde não cobre nada.
        public static readonly Vector2 Normal = new Vector2(0f, 420f), OverMecha = new Vector2(660f, 395f);
        public Vector2 Place { get; set; } = Normal;

        public static MenuToast Create(MenuKit kit)
        {
            RectTransform canvas = kit.NewCanvas("Avisos dos menus", 200);
            canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().enabled = false; // não rouba cliques
            MenuToast toast = canvas.gameObject.AddComponent<MenuToast>();
            toast.label = new HudLabel("Aviso do menu", canvas, kit.Style, Normal, 26, true);
            toast.label.Set("", Color.white);
            return toast;
        }

        public void Show(string content, bool isDenied)
        {
            text = content;
            denied = isDenied;
            age = 0f;
        }

        private void Update()
        {
            if (age > Life) return;
            age += Time.unscaledDeltaTime;
            MenuKit kit = MenuKit.Instance;
            label.Set(age < Life ? text : "", denied ? kit.Style.DangerText : kit.Style.Attention, Mathf.Clamp01((Life - age) * 4f));
            // Negado balança para os lados; o resto só dá um pulinho.
            float kick = Mathf.Clamp01(1f - age / 0.3f);
            label.rect.anchoredPosition = Place + new Vector2(denied ? Mathf.Sin(age * 55f) * 12f * kick : 0f, denied ? 0f : 14f * kick);
        }
    }
}
