using UnityEngine;

namespace TesteFPS
{
    // Música do contrato: duas faixas de combate se revezam, e cada chefe tem a sua.
    public class RunMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip[] combat;
        [SerializeField] private AudioClip boss;
        [Tooltip("As faixas foram gravadas em alturas diferentes: estes volumes igualam.")]
        [SerializeField] private float[] combatVolumes = { 0.13f, 0.11f };
        [SerializeField] private float bossVolume = 0.11f;
        [SerializeField] private float finalBossVolume = 0.12f;
        [Tooltip("Toca na tela final, no lugar do silêncio.")]
        [SerializeField] private AudioClip result;
        [SerializeField] private float resultVolume = 0.4f;
        [Tooltip("Tempo para uma faixa virar a outra (s).")]
        [SerializeField] private float fade = 1.5f;

        private readonly AudioSource[] sources = new AudioSource[2];
        private readonly float[] targets = new float[2];
        private int current;
        private int nextCombat;
        private bool hadBoss;
        private bool ended;
        private float silence; // s

        private void Start()
        {
            for (int i = 0; i < sources.Length; i++) sources[i] = TesteAssets.Instance.NewMusic(null);
            PlayCombat();
        }

        // A música some por um instante: algo está errado.
        public void Silence(float seconds) => silence = seconds;

        private void Update()
        {
            RunController run = RunController.Instance;
            AudioClip finalBoss = run.Definition.finalBossMusic;
            bool hasBoss = run.Boss != null && run.Boss.IsAlive;
            if (ended) { }
            else if (hasBoss && !hadBoss) Play(run.IsFinalBoss && finalBoss != null ? finalBoss : boss, run.IsFinalBoss && finalBoss != null ? finalBossVolume : bossVolume);
            else if (hasBoss && run.IsFinalBoss && finalBoss != null && sources[current].clip != finalBoss) Play(finalBoss, finalBossVolume);
            else if (!hasBoss && hadBoss) PlayCombat();
            hadBoss = hasBoss;

            if (run.Current == RunController.State.Fim && !ended)
            {
                ended = true;
                Play(result, resultVolume);
            }

            silence -= Time.unscaledDeltaTime;
            bool playing = ended || (silence <= 0f && run.Current == RunController.State.EmCombate && !PlayerHealth.IsDead);
            for (int i = 0; i < sources.Length; i++)
            {
                float target = i == current && playing ? targets[i] : 0f;
                sources[i].volume = Mathf.MoveTowards(sources[i].volume, target, targets[i] * Time.unscaledDeltaTime / fade);
                if (i != current && sources[i].volume <= 0f && sources[i].isPlaying) sources[i].Stop();
            }
        }

        private void PlayCombat()
        {
            Play(combat[nextCombat], combatVolumes[nextCombat]);
            nextCombat = (nextCombat + 1) % combat.Length;
        }

        private void Play(AudioClip clip, float volume)
        {
            current = 1 - current;
            sources[current].clip = clip;
            sources[current].volume = 0f;
            targets[current] = volume;
            sources[current].Play();
        }
    }
}
