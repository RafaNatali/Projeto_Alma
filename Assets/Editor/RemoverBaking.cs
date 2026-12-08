// Script de EDITOR: remove a iluminação "baked" (pré-calculada) da cena Playground
// e deixa só a iluminação em tempo real + Surface Cache GI.
// Pode rodar pelo menu  Tools > Iluminação > Remover Baking (usar só Surface Cache GI)
// ou pelo terminal (Unity fechado):
//   Unity.exe -batchmode -projectPath <pasta> -executeMethod RemoverBaking.Executar -quit -logFile log.txt

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RemoverBaking
{
    const string CaminhoCena = "Assets/Scenes/Playground.unity";
    const string CaminhoLightingSettings = "Assets/Settings/Playground_Realtime.lighting";

    [MenuItem("Tools/Iluminação/Remover Baking (usar só Surface Cache GI)")]
    public static void Executar()
    {
        // Abre a cena (no modo batch não existe cena aberta).
        var cena = EditorSceneManager.OpenScene(CaminhoCena, OpenSceneMode.Single);

        // 1) Todas as luzes em Realtime. Luz "Baked" ou "Mixed" é calculada antes e gravada
        //    em texturas (lightmaps); o Surface Cache GI só enxerga luzes Realtime.
        foreach (var luz in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (luz.lightmapBakeType != LightmapBakeType.Realtime)
            {
                luz.lightmapBakeType = LightmapBakeType.Realtime;
                EditorUtility.SetDirty(luz);
                Debug.Log("[Baking] Luz '" + luz.name + "' agora é Realtime.");
            }
        }

        // 2) Lighting Settings com Baked GI e Realtime GI (Enlighten) desligados.
        //    O Surface Cache GI substitui os dois.
        var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(CaminhoLightingSettings);
        if (settings == null)
        {
            settings = new LightingSettings { name = "Playground_Realtime" };
            AssetDatabase.CreateAsset(settings, CaminhoLightingSettings);
        }
        settings.bakedGI = false;
        settings.realtimeGI = false;
        EditorUtility.SetDirty(settings);
        Lightmapping.lightingSettings = settings;
        Debug.Log("[Baking] Baked GI e Realtime GI desligados (" + CaminhoLightingSettings + ").");

        // 3) Limpa os dados que já tinham sido "assados".
        Lightmapping.Clear();
        Lightmapping.ClearLightingDataAsset();

        // 4) Manda para a Lixeira do Windows os arquivos gerados pelo bake (dá para recuperar).
        string[] arquivosBake =
        {
            "Assets/Scenes/Playground/LightingData.asset",
            "Assets/Scenes/Playground/ReflectionProbe-0.exr",
            "Assets/Scenes/Playground/Playground Baking Set.asset",
        };
        foreach (var caminho in arquivosBake)
        {
            if (AssetDatabase.LoadMainAssetAtPath(caminho) != null && AssetDatabase.MoveAssetToTrash(caminho))
                Debug.Log("[Baking] Movido para a Lixeira: " + caminho);
        }

        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
        AssetDatabase.SaveAssets();
        Debug.Log("[Baking] Pronto! A cena agora usa só luz em tempo real + Surface Cache GI.");
    }
}
