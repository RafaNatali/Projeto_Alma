using System;
using UnityEngine;
using UnityEngine.Audio;

namespace TesteFPS
{
    // Um som com o volume e o grupo do mixer certos. A tabela com a origem e as medidas está em Docs_TesteFPS/Sons.md.
    [Serializable]
    public class Sound
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.5f;
        public AudioMixerGroup group;
        [Tooltip("Toca no lugar onde aconteceu.")]
        public bool in3D;
        [Tooltip("Tem voz reservada: nunca é cortado pelos tiros.")]
        public bool important;
        [Range(0f, 0.3f)] public float pitchVariation = 0.04f;

        public void Play(Vector3 position = default, float pitch = 1f)
        {
            if (clip != null) TesteAssets.Instance.Play(this, position, pitch);
        }
    }

    // Todos os sons do modo de hordas, num lugar só.
    public class HordeSounds : MonoBehaviour
    {
        public static HordeSounds Instance { get; private set; }

        [Header("Partida")]
        public Sound soul;
        public Sound levelUp, cardChosen, evolution, crateAppears, crateOpened, siege, tide, extraction, invoice;
        [Header("Chefes")]
        public Sound bossWarning;
        public Sound bossArrives, bossCharge, bossWave, bossExplosion, shadowArrives, shadowShot, shadowBeam;
        [Header("Módulos")]
        public Sound turret;
        public Sound mortarShot, mortarBlast, arc, ring, trailLoop, fieldLoop, blade;
        [Header("Inimigos")]
        public Sound soldierBurst;
        public Sound artilleryShot, armorBlock;
        [Header("Achados")]
        public Sound engramDrops;
        public Sound engramCollected, depositLoop, extractionLoop;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // Som contínuo. Quem criou controla o volume e desliga.
        public AudioSource NewLoop(Sound sound, Transform parent)
        {
            AudioSource source = new GameObject("Loop " + sound.clip.name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.clip = sound.clip;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            source.spatialBlend = sound.in3D ? 0.85f : 0f;
            source.minDistance = 12f;
            source.maxDistance = 120f;
            source.dopplerLevel = 0f;
            source.outputAudioMixerGroup = sound.group;
            return source;
        }

        // Entra e sai em 0,2 s, para não estalar.
        public static void Fade(AudioSource source, float volume)
        {
            if (volume > 0f && !source.isPlaying) source.Play();
            source.volume = Mathf.MoveTowards(source.volume, volume, Time.unscaledDeltaTime * 5f * Mathf.Max(volume, 0.2f));
            if (volume <= 0f && source.volume <= 0f && source.isPlaying) source.Stop();
        }
    }
}
