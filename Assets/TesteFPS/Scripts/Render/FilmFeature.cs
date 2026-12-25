using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace TesteFPS
{
    // Visual de anime dos anos 90, em quatro etapas:
    // 1) contorno fino só no mecha do jogador, 2) névoa rente ao chão com feixes de sol, 3) halo quente em volta do que brilha,
    // 4) lente e película (cores separadas e desfoque nas bordas, grão a 12 quadros por segundo).
    // A interface é desenhada depois de tudo isto, então continua nítida.
    public class FilmFeature : ScriptableRendererFeature
    {
        // Camada de renderização 2 = "CelActors" na bíblia de arte. Só quem está nela ganha contorno: hoje, o mecha e a arma dele.
        public const uint ActorLayer = 1u << 2;

        // Escolhas do jogador (o MenuKit preenche).
        public static float LensStrength = 1f;  // grão, cores separadas e desfoque
        public static bool Simple;              // qualidade Baixa: sem contorno e sem halo

        public static bool Halo = true;
        public static int MistSteps = 24;       // passos da névoa: 0 = desligada, 12 = leve, 24 = cheia

        [SerializeField] private Shader shader;

        private Material material;
        private OutlinePass outline;
        private MistPass mist;
        private HalationPass halation;
        private LensPass lens;
        private TubePass tube;

        private static readonly int BlitTexture = Shader.PropertyToID("_BlitTexture");
        private static readonly int BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");
        private static readonly int ActorMask = Shader.PropertyToID("_ActorMask");
        private static readonly int LineData = Shader.PropertyToID("_LineData");
        private static readonly int LineColor = Shader.PropertyToID("_LineColor");
        private static readonly int HaloData = Shader.PropertyToID("_HaloData");
        private static readonly int HaloTint = Shader.PropertyToID("_HaloTint");
        private static readonly int LensData = Shader.PropertyToID("_LensData");
        private static readonly int TubeData = Shader.PropertyToID("_TubeData");
        private const int MaskPass = 0, OutlineShaderPass = 1, BrightPass = 2, BlurXPass = 3, BlurYPass = 4, HaloPass = 5, LensShaderPass = 6, MistShaderPass = 7, MistBlendPass = 8, TubeShaderPass = 9;
        private static readonly int MistData = Shader.PropertyToID("_MistData");
        private static readonly int MistColor = Shader.PropertyToID("_MistColor");

        public override void Create()
        {
            if (shader == null) return;
            block = new MaterialPropertyBlock();
            material = CoreUtils.CreateEngineMaterial(shader);
            outline = new OutlinePass(material) { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
            mist = new MistPass(material) { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
            halation = new HalationPass(material) { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
            lens = new LensPass(material) { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing, requiresIntermediateTexture = true };
            tube = new TubePass(material) { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing, requiresIntermediateTexture = true };
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            CameraData cameraData = renderingData.cameraData;
            if (material == null || cameraData.cameraType != CameraType.Game) return;
            FilmLook look = VolumeManager.instance.stack.GetComponent<FilmLook>();
            if (look == null) return;

            if (!Simple && look.outline.value > 0f && cameraData.renderType == CameraRenderType.Base)
            {
                outline.look = look;
                outline.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
                renderer.EnqueuePass(outline);
            }
            if (!cameraData.postProcessEnabled) return;
            if (MistSteps > 0 && !ZeroGravity.Active && look.mist.value > 0f)
            {
                mist.look = look;
                mist.ConfigureInput(ScriptableRenderPassInput.Depth);
                renderer.EnqueuePass(mist);
            }
            if (!Simple && Halo && look.halation.value > 0f)
            {
                halation.look = look;
                renderer.EnqueuePass(halation);
            }
            if (LensStrength > 0.01f && (look.aberration.value > 0f || look.defocus.value > 0f || look.grain.value > 0f))
            {
                lens.look = look;
                renderer.EnqueuePass(lens);
            }
            if (look.tube.value > 0f)
            {
                tube.look = look;
                renderer.EnqueuePass(tube);
            }
        }

        private class PassData
        {
            public Material material;
            public int pass;
            public TextureHandle source, mask;
            public RendererListHandle actors;
        }

        // Desenha um triângulo que cobre a tela inteira com uma das passadas do shader.
        private static MaterialPropertyBlock block;
        private static void DrawScreen(PassData data, RasterGraphContext context)
        {
            block.Clear();
            if (data.source.IsValid()) block.SetTexture(BlitTexture, data.source);
            if (data.mask.IsValid()) block.SetTexture(ActorMask, data.mask);
            block.SetVector(BlitScaleBias, new Vector4(1f, 1f, 0f, 0f));
            context.cmd.DrawProcedural(Matrix4x4.identity, data.material, data.pass, MeshTopology.Triangles, 3, 1, block);
        }

        private static void AddScreenPass(RenderGraph graph, string name, Material material, int pass, TextureHandle source, TextureHandle target, AccessFlags access = AccessFlags.Write)
        {
            using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass(name, out PassData data))
            {
                data.material = material;
                data.pass = pass;
                data.source = source;
                data.mask = TextureHandle.nullHandle;
                builder.UseTexture(source);
                builder.SetRenderAttachment(target, 0, access);
                builder.SetRenderFunc(static (PassData d, RasterGraphContext context) => DrawScreen(d, context));
            }
        }

        private class OutlinePass : ScriptableRenderPass
        {
            public FilmLook look;
            private readonly Material material;
            private readonly List<ShaderTagId> tags = new List<ShaderTagId> { new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly"), new ShaderTagId("SRPDefaultUnlit") };
            private Matrix4x4 lastView;
            private float seed, nextRedraw;

            public OutlinePass(Material material) => this.material = material;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                UniversalResourceData resources = frame.Get<UniversalResourceData>();
                UniversalCameraData camera = frame.Get<UniversalCameraData>();
                UniversalRenderingData rendering = frame.Get<UniversalRenderingData>();

                // A linha treme como se fosse redesenhada à mão, mas só enquanto a câmera se move.
                Matrix4x4 view = camera.GetViewMatrix();
                if (Time.unscaledTime >= nextRedraw && view != lastView)
                {
                    seed = Random.value * 50f;
                    lastView = view;
                    nextRedraw = Time.unscaledTime + 1f / 12f;
                }
                material.SetVector(LineData, new Vector4(look.outlineWidth.value * camera.scaledHeight / 1080f, look.outline.value, look.outlineDistance.value, seed));
                material.SetColor(LineColor, look.outlineColor.value);

                // Máscara: onde aparecem mechas e inimigos na tela.
                TextureDesc size = graph.GetTextureDesc(resources.activeColorTexture);
                TextureHandle mask = graph.CreateTexture(new TextureDesc(size.width, size.height) { name = "_ActorMask", format = GraphicsFormat.R8_UNorm, clearBuffer = true, clearColor = Color.clear, filterMode = FilterMode.Point });
                DrawingSettings drawing = RenderingUtils.CreateDrawingSettings(tags, rendering, camera, frame.Get<UniversalLightData>(), SortingCriteria.CommonOpaque);
                drawing.overrideMaterial = material;
                drawing.overrideMaterialPassIndex = MaskPass;
                FilteringSettings filter = new FilteringSettings(RenderQueueRange.opaque, -1, ActorLayer);
                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Filme: mascara dos atores", out PassData data))
                {
                    data.actors = graph.CreateRendererList(new RendererListParams(rendering.cullResults, drawing, filter));
                    builder.UseRendererList(data.actors);
                    builder.SetRenderAttachment(mask, 0);
                    builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext context) => context.cmd.DrawRendererList(d.actors));
                }
                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Filme: contorno", out PassData data))
                {
                    data.material = material;
                    data.pass = OutlineShaderPass;
                    data.source = TextureHandle.nullHandle;
                    data.mask = mask;
                    builder.UseTexture(mask);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.UseTexture(resources.cameraNormalsTexture);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext context) => DrawScreen(d, context));
                }
            }
        }

        // Anda pela névoa em cada ponto da tela, em meia resolução, perguntando ao mapa de sombra se ali bate sol.
        private class MistPass : ScriptableRenderPass
        {
            public FilmLook look;
            private readonly Material material;
            public MistPass(Material material) => this.material = material;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                UniversalResourceData resources = frame.Get<UniversalResourceData>();
                TextureHandle color = resources.activeColorTexture;
                material.SetVector(MistData, new Vector4(look.mist.value, look.mistHeight.value, look.mistSun.value, MistSteps));
                material.SetColor(MistColor, RenderSettings.fogColor.linear);

                TextureDesc size = graph.GetTextureDesc(color);
                TextureHandle half = graph.CreateTexture(new TextureDesc(Mathf.Max(1, size.width / 2), Mathf.Max(1, size.height / 2)) { name = "_Nevoa", format = GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp });
                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Filme: nevoa", out PassData data))
                {
                    data.material = material;
                    data.pass = MistShaderPass;
                    data.source = data.mask = TextureHandle.nullHandle;
                    builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.mainShadowsTexture.IsValid()) builder.UseTexture(resources.mainShadowsTexture);
                    builder.SetRenderAttachment(half, 0);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext context) => DrawScreen(d, context));
                }
                AddScreenPass(graph, "Filme: somar a nevoa", material, MistBlendPass, half, color, AccessFlags.ReadWrite);
            }
        }

        private class HalationPass : ScriptableRenderPass
        {
            public FilmLook look;
            private readonly Material material;
            public HalationPass(Material material) => this.material = material;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                TextureHandle color = frame.Get<UniversalResourceData>().activeColorTexture;
                material.SetVector(HaloData, new Vector4(look.halation.value, look.halationThreshold.value, 0f, 0f));
                material.SetColor(HaloTint, look.halationTint.value);

                // Um oitavo da tela: o halo é largo e borrado, ninguém nota.
                TextureDesc size = graph.GetTextureDesc(color);
                TextureDesc small = new TextureDesc(Mathf.Max(1, size.width / 8), Mathf.Max(1, size.height / 8)) { name = "_Halo", format = GraphicsFormat.B10G11R11_UFloatPack32, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                TextureHandle a = graph.CreateTexture(small), b = graph.CreateTexture(small);
                AddScreenPass(graph, "Filme: partes claras", material, BrightPass, color, a);
                AddScreenPass(graph, "Filme: borrar na horizontal", material, BlurXPass, a, b);
                AddScreenPass(graph, "Filme: borrar na vertical", material, BlurYPass, b, a);
                AddScreenPass(graph, "Filme: somar o halo", material, HaloPass, a, color, AccessFlags.ReadWrite);
            }
        }

        private class LensPass : ScriptableRenderPass
        {
            public FilmLook look;
            private readonly Material material;
            public LensPass(Material material) => this.material = material;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                UniversalResourceData resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                float grainFrame = Mathf.Floor(Time.unscaledTime * 12f) % 64f; // grão a 12 quadros por segundo, como no filme
                material.SetVector(LensData, new Vector4(look.aberration.value * LensStrength, look.defocus.value * LensStrength, look.grain.value * LensStrength, grainFrame));

                TextureHandle source = resources.activeColorTexture;
                TextureDesc copy = graph.GetTextureDesc(source);
                copy.name = "_Filme";
                copy.clearBuffer = false;
                TextureHandle target = graph.CreateTexture(copy);
                AddScreenPass(graph, "Filme: lente e grao", material, LensShaderPass, source, target);
                resources.cameraColor = target;
            }
        }

        private class TubePass : ScriptableRenderPass
        {
            public FilmLook look;
            private readonly Material material;
            public TubePass(Material material) => this.material = material;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                UniversalResourceData resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                // O chiado e o tremor seguem a opção de grão: quem desliga fica só com as linhas e o vidro.
                material.SetVector(TubeData, new Vector4(look.tube.value, LensStrength, Time.unscaledTime % 600f, 0f));

                TextureHandle source = resources.activeColorTexture;
                TextureDesc copy = graph.GetTextureDesc(source);
                copy.name = "_Tubo";
                copy.clearBuffer = false;
                TextureHandle target = graph.CreateTexture(copy);
                AddScreenPass(graph, "Filme: TV de tubo", material, TubeShaderPass, source, target);
                resources.cameraColor = target;
            }
        }
    }
}
