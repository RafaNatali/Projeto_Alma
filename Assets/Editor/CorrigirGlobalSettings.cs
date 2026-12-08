// Script de EDITOR: remove do "URP Global Settings" uma configuração antiga (URPLightFalloffSettings)
// que não existe mais nesta versão do URP. Esse resto fazia o Unity tentar salvar o arquivo
// durante a importação e gerava o erro "AssetDatabase.SaveAssetIfDirty are restricted during asset importing".
// Terminal (Unity fechado):
//   Unity.exe -batchmode -projectPath <pasta> -executeMethod CorrigirGlobalSettings.Executar -quit -logFile log.txt

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class CorrigirGlobalSettings
{
    [MenuItem("Tools/Iluminação/Corrigir URP Global Settings")]
    public static void Executar()
    {
        var settings = GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>();
        if (settings == null)
        {
            Debug.LogError("[Correcao] Não achei o URP Global Settings.");
            return;
        }

        if (!SerializationUtility.HasManagedReferencesWithMissingTypes(settings))
        {
            Debug.Log("[Correcao] '" + settings.name + "' não tem tipos faltando. Nada a fazer.");
            return;
        }

        foreach (var faltando in SerializationUtility.GetManagedReferencesWithMissingTypes(settings))
            Debug.Log("[Correcao] Removendo tipo faltando: " + faltando.namespaceName + "." + faltando.className);

        SerializationUtility.ClearAllManagedReferencesWithMissingTypes(settings);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
        Debug.Log("[Correcao] Pronto: '" + AssetDatabase.GetAssetPath(settings) + "' limpo e salvo.");
    }

    // Confere de novo se os materiais URP/Lit têm o passe "Meta" (o Surface Cache usa esse passe para saber a cor).
    public static void VerificarMeta()
    {
        string[] caminhos =
        {
            "Assets/StorePackages/Grid Master/URP/Materials/New Material.mat",
            "Assets/StorePackages/Grid Master/URP/Materials/New Material 1.mat",
        };
        foreach (var c in caminhos)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(c);
            if (m == null) { Debug.Log("[Meta] não achei " + c); continue; }
            var nomes = new System.Text.StringBuilder();
            for (int i = 0; i < m.passCount; i++) nomes.Append(m.GetPassName(i)).Append(", ");
            Debug.Log("[Meta] " + m.name + " shader=" + m.shader.name + " suportado=" + m.shader.isSupported
                + " FindPass(Meta)=" + m.FindPass("Meta") + " passes: " + nomes);
        }
    }
}
