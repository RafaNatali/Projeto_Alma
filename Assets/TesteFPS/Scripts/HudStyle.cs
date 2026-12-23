using UnityEngine;

namespace TesteFPS
{
    // Fontes e cores de toda a interface, num lugar só. Regra: estado normal é branco e discreto,
    // âmbar pede atenção, vermelho é inimigo ou perigo. Nenhuma outra cor carrega informação.
    [CreateAssetMenu(menuName = "TesteFPS/Estilo do HUD", fileName = "EstiloDoHud")]
    public class HudStyle : ScriptableObject
    {
        [Header("Fontes")]
        [SerializeField] private Font regular;
        [Tooltip("Números e avisos.")]
        [SerializeField] private Font bold;

        [Header("Cores")]
        [SerializeField] private Color neutral = new Color(0.94f, 0.97f, 0.98f, 1f);
        [Tooltip("Pede atenção: calor alto, pouca energia, trava fechando, acerto na cabeça.")]
        [SerializeField] private Color attention = new Color(1f, 0.76f, 0.28f, 1f);
        [Tooltip("Perigo: alvo ao alcance, dano recebido, blindagem crítica, arma quente. Puxa para o laranja.")]
        [SerializeField] private Color danger = new Color(1f, 0.38f, 0.2f, 1f);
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
        public Color Neutral => neutral;
        public Color Attention => attention;
        public Color Danger => danger;
        public Color EnemyHealth => enemyHealth;
        public Color Plate => plate;
        public Color AlarmPlate => alarmPlate;
        public int SmallText => smallText;
        public int NumberText => numberText;

        // Três níveis de branco: informação, rótulo e fundo de barra.
        public Color Label => Fade(neutral, 0.86f);
        public Color Track => Fade(neutral, 0.24f);
        // Texto vermelho puro lê mal na placa escura: nos números o vermelho é mais claro.
        public Color DangerText => Color.Lerp(danger, Color.white, 0.4f);

        public Color Heat(float value) => value < 0.6f ? neutral : value < 0.82f ? attention : danger;

        public static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
