using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TesteFPS
{
    // Ajustes do visual de anime dos anos 90 dentro de um Volume. Quem desenha é o FilmFeature.
    [Serializable, VolumeComponentMenu("Teste FPS/Filme")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    public class FilmLook : VolumeComponent
    {
        [Header("Névoa com luz")]
        [Tooltip("Quanto a névoa é densa rente ao chão. A cor vem da neblina da cena e do sol, e o sol abre feixes entre as construções.")]
        public ClampedFloatParameter mist = new ClampedFloatParameter(0f, 0f, 0.1f);
        [Tooltip("Altura em que a névoa já está rala (m).")]
        public MinFloatParameter mistHeight = new MinFloatParameter(14f, 1f);
        [Tooltip("Força dos feixes de sol dentro da névoa.")]
        public ClampedFloatParameter mistSun = new ClampedFloatParameter(0.35f, 0f, 2f);

        [Header("Contorno do mecha")]
        [Tooltip("0 = sem contorno.")]
        public ClampedFloatParameter outline = new ClampedFloatParameter(0f, 0f, 1f);
        [Tooltip("Grossura da linha, em pontos de uma tela de 1080 linhas.")]
        public ClampedFloatParameter outlineWidth = new ClampedFloatParameter(1.4f, 0.5f, 4f);
        public ColorParameter outlineColor = new ColorParameter(new Color(0.02f, 0.03f, 0.04f));
        [Tooltip("Distância em que a linha some (m).")]
        public MinFloatParameter outlineDistance = new MinFloatParameter(110f, 1f);

        [Header("Halo de filme (halation)")]
        public ClampedFloatParameter halation = new ClampedFloatParameter(0f, 0f, 2f);
        [Tooltip("Só o que é mais claro que isto ganha halo.")]
        public MinFloatParameter halationThreshold = new MinFloatParameter(1.1f, 0f);
        public ColorParameter halationTint = new ColorParameter(new Color(1f, 0.32f, 0.12f));

        [Header("Lente e película")]
        [Tooltip("Separação de cores nas bordas da tela. O centro, onde fica a mira, nunca muda.")]
        public ClampedFloatParameter aberration = new ClampedFloatParameter(0f, 0f, 1f);
        [Tooltip("Desfoque nas bordas da tela.")]
        public ClampedFloatParameter defocus = new ClampedFloatParameter(0f, 0f, 1f);
        public ClampedFloatParameter grain = new ClampedFloatParameter(0f, 0f, 1f);

        [Header("TV de tubo")]
        [Tooltip("Imagem de televisão antiga: poucas linhas, vidro curvo, chiado e uma faixa que desce. Usado atrás do logo.")]
        public ClampedFloatParameter tube = new ClampedFloatParameter(0f, 0f, 1f);
    }
}
