using UnityEngine;

namespace TesteFPS
{
    // Fontes e cores de toda a interface, num lugar só. Regra: texto é verde bem claro, verde-água é vida e item escolhido,
    // laranja marca o que importa na tela, âmbar é energia e atenção, vermelho é inimigo ou perigo.
    [CreateAssetMenu(menuName = "TesteFPS/Estilo do HUD", fileName = "EstiloDoHud")]
    public class HudStyle : ScriptableObject
    {
        [Header("Fontes")]
        [Tooltip("Textos corridos.")]
        [SerializeField] private Font regular;
        [Tooltip("Títulos, rótulos e avisos.")]
        [SerializeField] private Font bold;
        [Tooltip("Números: todos os algarismos têm a mesma largura e não tremem ao contar.")]
        [SerializeField] private Font mono;

        [Header("Cores")]
        [SerializeField] private Color neutral = new Color(0.94f, 0.97f, 0.98f, 1f);
        [Tooltip("Pede atenção: calor alto, pouca energia, trava fechando, acerto na cabeça.")]
        [SerializeField] private Color attention = new Color(1f, 0.76f, 0.28f, 1f);
        [Tooltip("Perigo: alvo ao alcance, dano recebido, blindagem crítica, arma quente. Puxa para o laranja.")]
        [SerializeField] private Color danger = new Color(1f, 0.38f, 0.2f, 1f);
        [Tooltip("Vida do mecha e item escolhido nos menus.")]
        [SerializeField] private Color focus = new Color(0.37f, 0.88f, 0.75f, 1f);
        [Tooltip("Destaque: código do lugar, aba aberta, nível, ação principal.")]
        [SerializeField] private Color accent = new Color(1f, 0.54f, 0.3f, 1f);
        [Tooltip("Rótulos e textos menos importantes.")]
        [SerializeField] private Color label = new Color(0.58f, 0.82f, 0.77f, 1f);
        [Tooltip("Linhas da grade do fundo, divisórias e trilho das barras.")]
        [SerializeField] private Color line = new Color(0.18f, 0.55f, 0.51f, 0.8f);
        [Tooltip("Barra de vida dos inimigos.")]
        [SerializeField] private Color enemyHealth = new Color(0.86f, 0.17f, 0.13f, 1f);
        [Tooltip("Fundo atrás dos textos. É ele que garante a leitura em cima do chão claro.")]
        [SerializeField] private Color plate = new Color(0.03f, 0.05f, 0.07f, 0.88f);

        [Tooltip("Placa dos avisos graves: vermelho escuro com texto branco lê melhor do que texto vermelho.")]
        [SerializeField] private Color alarmPlate = new Color(0.6f, 0.05f, 0.04f, 0.95f);

        [Header("Tamanhos (pixels em 1080p)")]
        [Tooltip("Menor texto da interface. Abaixo de 18 fica difícil de ler.")]
        [SerializeField, Range(18, 30)] private int smallText = 18;
        [SerializeField, Range(18, 36)] private int numberText = 22;

        public Font Regular => regular;
        public Font Bold => bold;
        public Font Mono => mono;
        public Color Neutral => neutral;
        public Color Attention => attention;
        public Color Danger => danger;
        public Color EnemyHealth => enemyHealth;
        public Color Focus => focus;
        public Color Accent => accent;
        public Color Line => line;
        public Color Ink => new Color(plate.r, plate.g, plate.b, 1f); // texto escuro em cima de placa clara
        public Color Plate => plate;
        public Color AlarmPlate => alarmPlate;
        // Botões e linhas de opção: um tom mais claros que a placa, para aparecerem sem contorno.
        public Color Row => Fade(Color.Lerp(plate, line, 0.17f), 0.8f);
        public int SmallText => smallText;
        public int NumberText => numberText;

        public Color Label => label;
        public Color Track => Fade(line, 0.25f); // parte vazia das barras
        // Texto vermelho puro lê mal na placa escura: nos números o vermelho é mais claro.
        public Color DangerText => Color.Lerp(danger, Color.white, 0.4f);

        public Color Heat(float value) => value < 0.6f ? neutral : value < 0.82f ? attention : danger;

        public static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
