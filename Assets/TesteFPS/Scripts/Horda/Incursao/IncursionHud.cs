using UnityEngine;
using UnityEngine.UI;

namespace TesteFPS
{
    // Tela do modo Incursão: medidor do alerta ao lado do radar, etiquetas dos acampamentos no radar e a lista de objetivos.
    [DefaultExecutionOrder(203)]
    public class IncursionHud : MonoBehaviour
    {
        [SerializeField] private HudStyle style;
        [Tooltip("Canvas do HUD do mecha.")]
        [SerializeField] private RectTransform canvas;
        [SerializeField] private CockpitHud cockpitHud;
        [SerializeField] private HudRadar radar;
        [SerializeField] private CampDirector director;
        [SerializeField] private ShadowAlert alert;
        [Tooltip("Lugar do medidor, a partir do centro do radar (pixels em 1080p).")]
        [SerializeField] private Vector2 meterPlace = new Vector2(134f, 0f);
        [Tooltip("Lugar da lista de objetivos, a partir do canto de cima à direita.")]
        [SerializeField] private Vector2 listPlace = new Vector2(-244f, -222f);
        [Tooltip("Tempo em que o último erro fica escrito ao lado do medidor (s).")]
        [SerializeField] private float mistakeTime = 1.8f;

        private const int Marks = 4;
        private const float ListWidth = 400f, RowHeight = 32f;
        private readonly Image[] marks = new Image[Marks];
        private CutPlate meter, list;
        private Text mistake;
        private RectTransform tagLayer;
        private CutPlate[] tagPlates;
        private Text[] tags, names, states;
        private float mistakeTimer, pulse;

        private void Start()
        {
            BuildMeter();
            BuildList();
            tagLayer = HudUI.NewRect("Etiquetas", cockpitHud.RadarSlot);
            tags = new Text[director.Camps.Length];
            tagPlates = new CutPlate[tags.Length];
            for (int i = 0; i < tags.Length; i++)
            {
                // Placa escura atrás, para ler por cima dos pontos dos inimigos.
                tagPlates[i] = HudUI.NewPlate("Etiqueta", tagLayer, style, new Vector2(84f, 26f));
                tagPlates[i].color = HudStyle.Fade(style.Plate, 0.9f);
                tags[i] = HudUI.NewText(tagPlates[i].transform, style.Bold, "", Vector2.zero, 20, TextAnchor.MiddleCenter, style.Neutral);
            }
            alert.OnMistake += Alert_Mistake;
        }

        private void OnDestroy()
        {
            if (alert != null) alert.OnMistake -= Alert_Mistake;
        }

        // Quatro marcas de 25 pontos, de baixo para cima.
        private void BuildMeter()
        {
            meter = HudUI.NewPlate("Alerta da Sombra", cockpitHud.RadarSlot, style, new Vector2(44f, 196f), meterPlace);
            for (int i = 0; i < Marks; i++)
                marks[i] = HudUI.NewBar("Marca", meter.transform, style.Track, alert.Color, new Vector2(24f, 38f), new Vector2(0f, -66f + i * 44f));
            mistake = HudUI.NewText(meter.transform, style.Bold, "", new Vector2(34f, 0f), 22, TextAnchor.MiddleLeft, alert.Color);
            HudUI.AddEdge(mistake, 2f);
        }

        // Uma linha por acampamento, uma do portal e uma do alerta.
        private void BuildList()
        {
            int rows = director.Camps.Length + 2;
            list = HudUI.NewPlate("Objetivos", canvas, style, new Vector2(ListWidth, rows * RowHeight + 20f));
            list.rectTransform.anchorMin = list.rectTransform.anchorMax = Vector2.one;
            list.rectTransform.anchoredPosition = listPlace;
            names = new Text[rows];
            states = new Text[rows];
            for (int i = 0; i < rows; i++)
            {
                float y = ((rows - 1) * 0.5f - i) * RowHeight;
                names[i] = HudUI.NewText(list.transform, style.Bold, "", new Vector2(-ListWidth * 0.5f + 18f, y), 21, TextAnchor.MiddleLeft, style.Neutral);
                states[i] = HudUI.NewText(list.transform, style.Regular, "", new Vector2(ListWidth * 0.5f - 18f, y), 20, TextAnchor.MiddleRight, style.Neutral);
            }
        }

        private void Alert_Mistake(string label, int points)
        {
            mistake.text = label + "  +" + points;
            mistakeTimer = mistakeTime;
            pulse = 1f;
        }

        private void LateUpdate()
        {
            UpdateMeter();
            UpdateTags();
            for (int i = 0; i < director.Camps.Length; i++) UpdateCamp(i, director.Camps[i]);

            int row = director.Camps.Length;
            bool open = director.PortalOpen;
            Set(row, "PORTAL", open ? "ABERTO, PAGA " + Percent(director.PortalPay) : "LIMPE UM ACAMPAMENTO", open ? ArenaDirector.ExtractionColor : style.Label);
            if (alert.IsAttacking) Set(row + 1, "SOMBRAS", alert.Killed + " / " + alert.Quota + (alert.Anchor != null ? "  OU A ÂNCORA" : ""), alert.Color);
            else Set(row + 1, "ALERTA DA SOMBRA", Mathf.CeilToInt(alert.Value) + " / 100", style.Label);
        }

        private void UpdateMeter()
        {
            for (int i = 0; i < Marks; i++)
            {
                float fill = alert.IsAttacking ? 1f : Mathf.Clamp01(alert.Value / 25f - i);
                marks[i].rectTransform.anchorMax = new Vector2(1f, fill); // enche de baixo para cima
            }
            // No ataque as marcas respiram devagar.
            float glow = alert.IsAttacking ? 0.7f + 0.3f * Mathf.Sin(Time.time * 4f) : 1f;
            foreach (Image mark in marks) mark.color = HudStyle.Fade(alert.Color, glow);
            pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime / 0.3f);
            meter.rectTransform.localScale = Vector3.one * (1f + 0.15f * pulse);
            mistakeTimer -= Time.deltaTime;
            mistake.color = HudStyle.Fade(alert.Color, Mathf.Clamp01(mistakeTimer * 3f));
        }

        // Perigo e prêmio ao lado do triângulo de cada acampamento no radar.
        private void UpdateTags()
        {
            tagLayer.SetAsLastSibling(); // na frente do fundo do radar, que é criado depois
            float yaw = Camera.main.transform.eulerAngles.y;
            for (int i = 0; i < tags.Length; i++)
            {
                Camp camp = director.Camps[i];
                bool visible = !camp.IsCleared && !camp.IsFighting; // na luta, o radar fica livre para os inimigos
                tagPlates[i].gameObject.SetActive(visible);
                if (!visible) continue;
                Vector2 point = radar.PointOf(camp.transform.position, yaw);
                tags[i].text = camp.DangerText.Replace("PERIGO ", "") + "  +" + Percent(camp.Pay);
                tagPlates[i].rectTransform.anchoredPosition = point * 0.72f + Vector2.up * (point.y > 0f ? -20f : 20f); // para dentro do radar
            }
        }

        private void UpdateCamp(int row, Camp camp)
        {
            if (camp.IsCleared) Set(row, camp.Title, "LIMPO", style.Label);
            else if (camp.ReturnLeft > 0f) Set(row, camp.Title, "VOLTE EM " + Mathf.CeilToInt(camp.ReturnLeft) + " s", style.DangerText);
            else if (camp.IsFighting) Set(row, camp.Title, "ONDA " + camp.WaveNumber + "/" + camp.WaveCount + "   RESTAM " + camp.EnemiesLeft, style.Attention);
            else Set(row, camp.Title, camp.DangerText + "   " + camp.PrizeText, style.Neutral);
        }

        private void Set(int row, string label, string state, Color color)
        {
            if (names[row].text != label) names[row].text = label;
            if (states[row].text != state) states[row].text = state;
            names[row].color = states[row].color = color;
        }

        private static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";
    }
}
