using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TesteFPS
{
    // Desliga os efeitos de imagem que o jogador não quer. É um Volume que fica por cima de todos os outros e só escreve
    // o valor "desligado". O que está ligado continua com o ajuste de cada cena.
    public static class EffectSwitches
    {
        private static Volume volume;
        private static Bloom bloom;
        private static ScreenSpaceLensFlare flare;
        private static ScreenSpaceAmbientOcclusionVolumeOverride occlusion;
        private static ScreenSpaceReflectionVolumeSettings reflections;
        private static SurfaceCacheGIVolumeOverride bounce;
        private static DepthOfField depth;
        private static MotionBlur motion;

        public static void Apply(GameSettings.Data data)
        {
            if (volume == null) Build();
            bool low = data.quality == 0; // na qualidade Baixa os mais pesados nunca ligam
            bloom.active = !data.bloom;
            flare.active = !data.flare;
            occlusion.active = !data.contactShadows || low;
            reflections.active = !data.reflections || low;
            bounce.active = !data.bounceLight || low;
            depth.active = !data.depthBlur;
            motion.active = data.motionBlur; // este é o contrário: nenhuma cena usa, então aqui ele liga
            FilmFeature.MistSteps = low ? 0 : data.mist * 12;
            FilmFeature.Halo = data.halo;
        }

        private static void Build()
        {
            GameObject holder = new GameObject("Efeitos desligados");
            Object.DontDestroyOnLoad(holder);
            volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;

            bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0f);
            flare = profile.Add<ScreenSpaceLensFlare>();
            flare.intensity.Override(0f);
            occlusion = profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>();
            occlusion.intensity = 0f;
            reflections = profile.Add<ScreenSpaceReflectionVolumeSettings>();
            reflections.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled);
            bounce = profile.Add<SurfaceCacheGIVolumeOverride>();
            bounce.enabled.Override(false);
            depth = profile.Add<DepthOfField>();
            depth.mode.Override(DepthOfFieldMode.Off);
            motion = profile.Add<MotionBlur>();
            motion.intensity.Override(0.35f);
            motion.quality.Override(MotionBlurQuality.High);
        }
    }
}
