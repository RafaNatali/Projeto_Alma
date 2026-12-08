// Script de EDITOR: só roda dentro do Unity Editor, nunca entra no jogo final.
// Ele aplica os 3 requisitos do Surface Cache GI de uma vez.
// Para usar: menu  Tools > Iluminação > Configurar Surface Cache GI
// Depois que funcionar, você pode apagar este arquivo se quiser.

using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class SurfaceCacheGISetup
{
    [MenuItem("Tools/Iluminação/Configurar Surface Cache GI")]
    static void Configurar()
    {
        // 1) Static Batching desligado.
        //    O static batching junta várias meshes estáticas numa só, e o Surface Cache não suporta isso.
        BuildTarget alvo = EditorUserBuildSettings.activeBuildTarget;
        if (PlayerSettings.GetStaticBatchingForPlatform(alvo))
        {
            PlayerSettings.SetStaticBatchingForPlatform(alvo, false);
            Debug.Log("[Surface Cache GI] Static Batching desligado para " + alvo + ".");
        }

        // 2) Default Mesh Buffer Target = Raw.
        //    O Surface Cache lê os vértices das meshes direto na GPU para traçar raios,
        //    e para isso os buffers precisam estar no formato "Raw".
        if (EditorGraphicsSettings.defaultMeshBufferTarget != DefaultMeshBufferTarget.Raw)
        {
            EditorGraphicsSettings.defaultMeshBufferTarget = DefaultMeshBufferTarget.Raw;
            Debug.Log("[Surface Cache GI] Default Mesh Buffer Target mudado para Raw.");
        }

        // 3) Renderer Feature no renderer que o URP está usando agora.
        //    O override no Volume só CONFIGURA o efeito; a Renderer Feature é quem EXECUTA.
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline == null)
        {
            Debug.LogError("[Surface Cache GI] Não achei um URP Asset ativo.");
            return;
        }

        // O "rendererDataList" guarda os renderers do URP Asset. Pegamos o primeiro (o padrão).
        var so = new SerializedObject(pipeline);
        var rendererData = so.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData;
        if (rendererData == null)
        {
            Debug.LogError("[Surface Cache GI] O URP Asset não tem renderer.");
            return;
        }

        foreach (var feature in rendererData.rendererFeatures)
        {
            if (feature is SurfaceCacheGIRendererFeature)
            {
                Debug.Log("[Surface Cache GI] A Renderer Feature já existe em " + rendererData.name + ".");
                Finalizar();
                return;
            }
        }

        // Cria a feature e salva ela "dentro" do arquivo do renderer (é assim que o botão Add Renderer Feature faz).
        var novaFeature = ScriptableObject.CreateInstance<SurfaceCacheGIRendererFeature>();
        novaFeature.name = "SurfaceCacheGI";
        AssetDatabase.AddObjectToAsset(novaFeature, rendererData);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(novaFeature, out string _, out long idLocal);

        var dataSO = new SerializedObject(rendererData);
        var lista = dataSO.FindProperty("m_RendererFeatures");
        var mapa = dataSO.FindProperty("m_RendererFeatureMap");
        lista.arraySize++;
        lista.GetArrayElementAtIndex(lista.arraySize - 1).objectReferenceValue = novaFeature;
        mapa.arraySize++;
        mapa.GetArrayElementAtIndex(mapa.arraySize - 1).longValue = idLocal;
        dataSO.ApplyModifiedProperties();

        EditorUtility.SetDirty(rendererData);
        Debug.Log("[Surface Cache GI] Renderer Feature adicionada em " + rendererData.name + ".");
        Finalizar();
    }

    static void Finalizar()
    {
        AssetDatabase.SaveAssets();
        Debug.Log("[Surface Cache GI] Pronto! Confira o Volume com o override 'Surface Cache Global Illumination' e ligue 'Always Refresh' no Scene view.");
    }
}
