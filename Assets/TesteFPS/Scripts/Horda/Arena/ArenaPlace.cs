using System;
using UnityEngine;

namespace TesteFPS
{
    public enum PlaceKind { Jazida, Coletor, Terminal, Extracao }

    // Lugar que funciona por proximidade: ficar dentro do círculo enche a barra. Sair esvazia devagar.
    public class ArenaPlace : MonoBehaviour
    {
        public event Action<ArenaPlace> OnFilled;

        [SerializeField] private PlaceKind kind;
        [SerializeField] private string title;
        [SerializeField] private float radius = 6f;
        [Tooltip("Quanto tempo ficar dentro (s). 0 = só encostar.")]
        [SerializeField] private float holdTime = 8f;
        [Tooltip("Círculo que cresce conforme enche. Com escala 1 tem 1 m de raio.")]
        [SerializeField] private Transform fill;
        [SerializeField] private Color color = Color.white;

        public PlaceKind Kind => kind;
        public string Title => title;
        public Color Color => color;
        public float Progress { get; private set; } // 0 a 1
        public bool PlayerInside { get; private set; }
        public float Pay { get; set; } = 1f;         // só na extração: parte do contrato que é paga
        public float TimeLeft { get; set; } = float.PositiveInfinity;

        public bool StaysOpen => float.IsInfinity(TimeLeft); // sem hora para fechar

        private AudioSource loop;
        private float loopVolume;
        private SpaceMark sphere; // em gravidade zero o lugar é uma bola, e não um círculo no chão
        private float SphereRadius => radius * 1.6f;

        private void Start()
        {
            if (ZeroGravity.Active) sphere = SpaceMark.Zone(transform, SphereRadius, color);
            if (kind != PlaceKind.Jazida && kind != PlaceKind.Extracao) return;
            Sound sound = kind == PlaceKind.Jazida ? HordeSounds.Instance.depositLoop : HordeSounds.Instance.extractionLoop;
            loop = HordeSounds.Instance.NewLoop(sound, transform);
            loopVolume = sound.volume;
        }

        private void Update()
        {
            if (RunController.Instance.Current != RunController.State.EmCombate) return;
            float dt = Time.deltaTime;
            TimeLeft -= dt;
            Vector3 toPlayer = Player.Instance.transform.position - transform.position;
            bool near = ZeroGravity.Active ? (toPlayer + Vector3.up * 1.6f).magnitude < SphereRadius : new Vector2(toPlayer.x, toPlayer.z).magnitude < radius && Mathf.Abs(toPlayer.y) < 8f;
            PlayerInside = !PlayerHealth.IsDead && near;
            Progress = Mathf.Clamp01(Progress + (PlayerInside ? dt / Mathf.Max(0.01f, holdTime) : -dt * 0.15f));
            fill.localScale = Vector3.one * (radius * Progress);
            if (sphere != null) sphere.Show(color, Progress);
            if (loop != null) HordeSounds.Fade(loop, PlayerInside ? loopVolume : 0f);
            if (Progress >= 1f)
            {
                enabled = false;
                OnFilled?.Invoke(this);
            }
        }
    }
}
