using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TesteFPS
{
    // Dicas de quem está começando, uma por vez, cada uma quando o assunto aparece no jogo, e as falas do rádio.
    // Quem já viu uma dica não vê de novo: fica marcado no arquivo salvo, um bit por dica. Dicas novas só no fim da lista.
    [DefaultExecutionOrder(202)]
    public class RunHints : MonoBehaviour
    {
        [SerializeField] private HudStyle style;
        [Tooltip("Tempo de cada dica na tela (s).")]
        [SerializeField] private float showTime = 6f;

        [Header("Rádio da tripulação")]
        [SerializeField] private TextAsset crewText;
        [SerializeField] private float radioTime = 4f;
        [Tooltip("Menor tempo entre duas falas (s).")]
        [SerializeField] private float radioGap = 45f;
        [SerializeField, Range(0f, 1f)] private float lowHealth = 0.25f;

        private static readonly string[] Hints =
        {
            "Segure o tiro: a mira trava sozinha",
            "Passe perto das almas para subir de nível",
            "Marca no chão é ataque: saia dela",
            "Engrama: pegue e extraia para abrir na base",
            "Luz verde: saia antes e guarde a carga",
            "Jazida: fique no círculo e ganhe um bônus",
            "{Dash} dá um dash e tira você do cerco",
            "Segure {Missile}, passe a mira neles e solte",
            "Arma no nível máximo evolui numa caixa"
        };

        private HudLabel label;
        private int current = -1;
        private float timer;
        private CrewLines crew;
        private string radioText = "";
        private float radioTimer, sinceRadio;
        private readonly HashSet<string> said = new HashSet<string>(); // cada assunto uma vez por contrato

        private void Start()
        {
            if (!RunController.IsRunning)
            {
                enabled = false;
                return;
            }
            crew = new CrewLines(crewText.text);
            sinceRadio = radioGap;
            label = new HudLabel("Dica", transform, style, new Vector2(0f, 222f), 24, false);
        }

        private void LateUpdate()
        {
            timer -= Time.deltaTime;
            radioTimer -= Time.deltaTime;
            sinceRadio += Time.deltaTime;
            if (timer <= -1f && radioTimer <= 0f) // um respiro entre uma dica e outra
            {
                current = Next();
                if (current >= 0)
                {
                    timer = showTime;
                    SaveSystem.Current.hintsSeen |= 1 << current;
                }
                else if (sinceRadio >= radioGap) Radio(NextRadio());
            }
            bool canShow = !GameClock.IsStopped && !PlayerHealth.IsDead;
            if (radioTimer > 0f) label.Set(canShow ? radioText : "", style.Neutral, Mathf.Clamp01(radioTimer * 3f));
            else label.Set(canShow && current >= 0 && timer > 0f ? WithKeys(Hints[current]) : "", style.Attention, Mathf.Clamp01(timer * 3f));
        }

        private int Next()
        {
            RunController run = RunController.Instance;
            if (run.Current != RunController.State.EmCombate) return -1;
            if (NotSeen(3) && EngramBag.Instance.OnGround.Count > 0) return 3;
            if (NotSeen(4) && ArenaDirector.Instance.Extraction != null) return 4;
            if (NotSeen(2) && DangerMark.WasShown) return 2;
            if (NotSeen(6) && PlayerHealth.Instance.Normalized < 0.6f) return 6;
            if (NotSeen(5) && ArenaDirector.Instance.Places.Exists(place => place.Kind == PlaceKind.Jazida)) return 5;
            if (NotSeen(0) && run.Elapsed > 3f) return 0;
            if (NotSeen(1) && run.Kills > 3) return 1;
            if (NotSeen(7) && run.Kills > 25) return 7;
            if (NotSeen(8) && MaxedWeapon(run)) return 8;
            return -1;
        }

        private static bool MaxedWeapon(RunController run)
        {
            foreach (RunProgress.Owned item in run.Progress.Upgrades) if (item.data.CanEvolve && !item.evolved && item.level >= item.data.maxLevel) return true;
            return false;
        }

        private static bool NotSeen(int hint) => (SaveSystem.Current.hintsSeen & (1 << hint)) == 0;

        // Troca {Dash} pela tecla ou botão que está valendo agora.
        private static string WithKeys(string text)
        {
            InputActionAsset actions = MenuKit.Instance.Input.Actions;
            bool pad = CameraFeel.UsingGamepad();
            foreach (string action in new[] { "Dash", "Missile" })
                if (text.Contains("{" + action + "}")) text = text.Replace("{" + action + "}", BindingNames.Get(actions[action], pad));
            return text;
        }

        // O assunto da próxima fala, ou nada. Depois que a silhueta aparece, o rádio fica mudo até o fim.
        private string NextRadio()
        {
            RunController run = RunController.Instance;
            if (run.Current != RunController.State.EmCombate) return "";
            if (run.IsFinalBoss || (run.Definition.silhouetteTime > 0f && run.Elapsed >= run.Definition.silhouetteTime - radioTime)) return "";
            if (Fresh("RADIO_VIDA_BAIXA") && PlayerHealth.Instance.Normalized < lowHealth) return "RADIO_VIDA_BAIXA";
            if (Fresh("RADIO_EXTRACAO") && ArenaDirector.Instance.Extraction != null) return "RADIO_EXTRACAO";
            if (Fresh("RADIO_CHEFE") && run.Boss != null) return "RADIO_CHEFE";
            if (Fresh("RADIO_ENGRAMA") && EngramBag.Instance.Items.Count > 0) return "RADIO_ENGRAMA";
            if (Fresh("RADIO_INICIO") && run.Elapsed > 2f && run.Elapsed < 30f) return "RADIO_INICIO";
            return "";
        }

        private bool Fresh(string key) => !said.Contains(key);

        private void Radio(string key)
        {
            if (key == "") return;
            said.Add(key);
            CrewLines.Line line = crew.Pick(key, SaveSystem.Current);
            radioText = line.speaker + ":  " + line.text;
            radioTimer = radioTime;
            sinceRadio = 0f;
        }
    }
}
