// Script de EDITOR para diagnosticar o Surface Cache GI pelo terminal (Unity fechado):
//   Unity.exe -batchmode -projectPath <pasta> -executeMethod DiagnosticoSCGI.Executar -quit -logFile log.txt
// Também dá para rodar pelo menu Tools > Iluminação > Diagnosticar Surface Cache GI.
// Ele só LÊ as configurações e tira 2 "fotos" da cena (com e sem o efeito). Não salva nada no projeto.

using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class DiagnosticoSCGI
{
    const string CaminhoCena = "Assets/Scenes/Playground.unity";

    [MenuItem("Tools/Iluminação/Diagnosticar Surface Cache GI")]
    public static void Executar()
    {
        var sb = new StringBuilder();
        void L(string s) { sb.AppendLine(s); }

        EditorSceneManager.OpenScene(CaminhoCena, OpenSceneMode.Single);

        L("== Sistema ==");
        L("API gráfica: " + SystemInfo.graphicsDeviceType + " | GPU: " + SystemInfo.graphicsDeviceName);
        L("Compute shaders: " + SystemInfo.supportsComputeShaders + " | Ray tracing (HW): " + SystemInfo.supportsRayTracing + " | Inline RT: " + SystemInfo.supportsInlineRayTracing);

        L("== Pipeline ==");
        L("Quality ativo: " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        L("RP Asset em uso: " + (rp ? rp.name : "NENHUM"));
        if (rp)
        {
            var so = new SerializedObject(rp);
            var lista = so.FindProperty("m_RendererDataList");
            int idx = so.FindProperty("m_DefaultRendererIndex").intValue;
            var data = lista.GetArrayElementAtIndex(idx).objectReferenceValue as ScriptableRendererData;
            L("Renderer padrão: " + (data ? data.name : "NENHUM"));
            if (data) foreach (var f in data.rendererFeatures)
                L("  feature: " + (f ? f.GetType().Name + " ativa=" + f.isActive : "(nula/quebrada)"));
        }
        L("Static batching: " + PlayerSettings.GetStaticBatchingForPlatform(EditorUserBuildSettings.activeBuildTarget));
        L("Mesh buffer target: " + UnityEditor.Rendering.EditorGraphicsSettings.defaultMeshBufferTarget);

        L("== Volumes ==");
        foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var p = v.sharedProfile;
            L("Volume '" + v.name + "' global=" + v.isGlobal + " peso=" + v.weight + " ativo=" + v.isActiveAndEnabled + " perfil=" + (p ? p.name : "NENHUM"));
            if (p && p.TryGet(out SurfaceCacheGIVolumeOverride o))
                L("  SCGI override: active=" + o.active + " enabled=" + o.enabled.value + " (override " + o.enabled.overrideState + ") intensity=" + o.intensity.value);
        }

        L("== Luzes ==");
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            L("Luz '" + l.name + "' tipo=" + l.type + " modo=" + l.lightmapBakeType + " isBaked=" + l.bakingOutput.isBaked + " intensidade=" + l.intensity + " ativa=" + l.isActiveAndEnabled);

        L("== Materiais (precisam do passe 'Meta' para dar cor à luz indireta) ==");
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m) L("'" + r.name + "' -> material '" + m.name + "' shader '" + m.shader.name + "' Meta=" + (m.FindPass("Meta") != -1) + " static=" + r.isPartOfStaticBatch);

        // Teste visual: renderiza a mesma imagem com o efeito ligado e desligado e compara.
        L("== Teste de render ==");
        try
        {
            var vol = Object.FindFirstObjectByType<Volume>();
            SurfaceCacheGIVolumeOverride ov = null;
            if (vol && vol.sharedProfile) vol.sharedProfile.TryGet(out ov);
            var esfera = GameObject.Find("Sphere");
            var alvo = esfera ? esfera.transform.position : Vector3.zero;

            var go = new GameObject("CamDiagnostico");
            var cam = go.AddComponent<Camera>();
            cam.transform.position = alvo + new Vector3(-12f, 6f, -14f);
            cam.transform.LookAt(alvo);
            var rt = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            Texture2D Render(bool ligado)
            {
                if (ov) ov.enabled.value = ligado;
                for (int i = 0; i < 60; i++) cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                return tex;
            }

            var on = Render(true);
            var off = Render(false);
            if (ov) ov.enabled.value = true;

            Directory.CreateDirectory("Logs");
            File.WriteAllBytes("Logs/scgi_ligado.png", on.EncodeToPNG());
            File.WriteAllBytes("Logs/scgi_desligado.png", off.EncodeToPNG());

            var a = on.GetPixels(); var b = off.GetPixels();
            double soma = 0; int diferentes = 0;
            for (int i = 0; i < a.Length; i++)
            {
                float d = Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
                soma += d; if (d > 0.02f) diferentes++;
            }
            L("Diferença média ligado x desligado: " + (soma / a.Length).ToString("F4") + " | pixels diferentes: " + (100.0 * diferentes / a.Length).ToString("F1") + "%");
            L("Imagens salvas em Logs/scgi_ligado.png e Logs/scgi_desligado.png");
            Object.DestroyImmediate(go);
        }
        catch (System.Exception e) { L("Teste de render falhou: " + e); }

        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/diagnostico_scgi.txt", sb.ToString());
        Debug.Log("[Diagnostico]\n" + sb);
    }
}
