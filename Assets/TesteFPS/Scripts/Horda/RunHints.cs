using UnityEngine;

namespace TesteFPS
{
    // Quatro dicas do primeiro contrato, uma por vez, cada uma quando o assunto aparece no jogo.
    // Quem já viu não vê de novo: fica marcado no arquivo salvo.
    [DefaultExecutionOrder(202)]
    public class RunHints : MonoBehaviour
    {
        [SerializeField] private HudStyle style;
        [Tooltip("Tempo de cada dica na tela (s).")]
        [SerializeField] private float showTime = 6f;

        private static readonly string[] Hints =
        {
            "Segure o tiro: dentro do círculo, a mira trava sozinha",
            "Inimigos soltam almas. Passe perto para puxar e subir de nível",
            "Marca no chão é ataque. Saia antes de ela encher",
            "Isto é um engrama. Extraia com ele para fabricar uma peça na base"
        };

        private HudLabel label;
        private int current = -1;
        private float timer;

        private void Start()
        {
            if (!RunController.IsRunning || SaveSystem.Current.hintsSeen == (1 << Hints.Length) - 1)
            {
                enabled = false;
                return;
            }
            label = new HudLabel("Dica", transform, style, new Vector2(0f, 250f), 24, false);
        }

        private void LateUpdate()
        {
            timer -= Time.deltaTime;
            if (timer <= -1f) // um respiro entre uma dica e outra
            {
                current = Next();
                if (current >= 0)
                {
                    timer = showTime;
                    SaveSystem.Current.hintsSeen |= 1 << current;
                }
            }
            bool visible = current >= 0 && timer > 0f && !GameClock.IsStopped && !PlayerHealth.IsDead;
            label.Set(visible ? Hints[current] : "", style.Attention, Mathf.Clamp01(timer * 3f));
        }

        private int Next()
        {
            RunController run = RunController.Instance;
            if (run.Current != RunController.State.EmCombate) return -1;
            if (NotSeen(3) && EngramBag.Instance.OnGround.Count > 0) return 3;
            if (NotSeen(2) && DangerMark.WasShown) return 2;
            if (NotSeen(0) && run.Elapsed > 3f) return 0;
            if (NotSeen(1) && run.Kills > 3) return 1;
            return -1;
        }

        private static bool NotSeen(int hint) => (SaveSystem.Current.hintsSeen & (1 << hint)) == 0;
    }
}
