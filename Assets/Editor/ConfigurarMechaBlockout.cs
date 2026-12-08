using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Configura a importação do Mecha_Blockout.fbx:
// - Rig Humanoid com Avatar criado a partir do próprio modelo
// - Clips com Loop Time e raiz "presa" (Bake Into Pose), já que as animações são in-place
// - Cria um Avatar Mask de upper body para o clip Shoot
// Roda sozinho uma vez quando o Unity compila este script. Depois disso você pode
// mudar tudo no Inspector normalmente. Para rodar de novo: menu Alma > Configurar Mecha Blockout.
public static class ConfigurarMechaBlockout
{
    const string CaminhoFbx = "Assets/Art/Placeholders/Mecha/Mecha_Blockout.fbx";
    const string CaminhoMask = "Assets/Art/Placeholders/Mecha/Mecha_UpperBody.mask";
    const string Marca = "alma-mecha-configurado";
    const string ArquivoLog = "Logs/ConfigurarMechaBlockout.txt";

    static readonly string[] ClipsSemLoop = { "Shoot", "Dash" };

    [InitializeOnLoadMethod]
    static void AoCarregar()
    {
        EditorApplication.delayCall += () =>
        {
            var importer = AssetImporter.GetAtPath(CaminhoFbx) as ModelImporter;
            if (importer != null && importer.userData != Marca)
                Configurar();
        };
    }

    [MenuItem("Alma/Configurar Mecha Blockout")]
    public static void Configurar()
    {
        var log = new List<string>();
        try
        {
            var importer = AssetImporter.GetAtPath(CaminhoFbx) as ModelImporter;
            if (importer == null) { log.Add("ERRO: FBX não encontrado em " + CaminhoFbx); return; }

            // 1) Escala e materiais
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importAnimation = true;

            // 2) Avatar Humanoid. Os ossos do FBX já têm os nomes do Unity (Hips, LeftUpperArm...),
            //    então o mapeamento é feito comparando os nomes.
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(CaminhoFbx);
            var transforms = modelo.GetComponentsInChildren<Transform>(true);
            var nomes = new HashSet<string>(transforms.Select(t => t.name));

            var ossosHumanos = new List<HumanBone>();
            foreach (var nomeHumano in HumanTrait.BoneName)
            {
                string nomeOsso = nomeHumano.Replace(" ", "");
                if (!nomes.Contains(nomeOsso)) continue;
                var hb = new HumanBone { humanName = nomeHumano, boneName = nomeOsso };
                hb.limit.useDefaultValues = true;
                ossosHumanos.Add(hb);
            }

            var esqueleto = transforms.Select(t => new SkeletonBone
            {
                name = t.name,
                position = t.localPosition,
                rotation = t.localRotation,
                scale = t.localScale
            }).ToArray();

            var desc = importer.humanDescription;
            desc.human = ossosHumanos.ToArray();
            desc.skeleton = esqueleto;
            desc.hasTranslationDoF = false;
            importer.humanDescription = desc;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            log.Add("Ossos mapeados no Humanoid: " + ossosHumanos.Count + " (" + string.Join(", ", ossosHumanos.Select(h => h.boneName)) + ")");

            var avatar = AssetDatabase.LoadAllAssetsAtPath(CaminhoFbx).OfType<Avatar>().FirstOrDefault();
            log.Add("Avatar: " + (avatar == null ? "NÃO criado" : (avatar.name + " | válido=" + avatar.isValid + " | humano=" + avatar.isHuman)));

            // 3) Clips: loop e raiz travada (as animações são in-place, quem move é o script)
            var clips = importer.defaultClipAnimations;
            foreach (var c in clips)
            {
                bool loop = !ClipsSemLoop.Contains(c.name);
                c.loopTime = loop;
                c.loopPose = false;
                c.lockRootRotation = true;      // Root Transform Rotation > Bake Into Pose
                c.lockRootHeightY = true;       // Root Transform Position (Y) > Bake Into Pose
                c.lockRootPositionXZ = true;    // Root Transform Position (XZ) > Bake Into Pose
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
                log.Add($"Clip {c.name}: frames {c.firstFrame}-{c.lastFrame}, loop={loop}");
            }
            importer.clipAnimations = clips;
            importer.userData = Marca;
            importer.SaveAndReimport();

            // 4) Avatar Mask de upper body (tronco, cabeça e braços) para a layer do Shoot
            if (AssetDatabase.LoadAssetAtPath<AvatarMask>(CaminhoMask) == null)
            {
                var mask = new AvatarMask();
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                {
                    var parte = (AvatarMaskBodyPart)i;
                    bool ativo = parte == AvatarMaskBodyPart.Body || parte == AvatarMaskBodyPart.Head
                              || parte == AvatarMaskBodyPart.LeftArm || parte == AvatarMaskBodyPart.RightArm
                              || parte == AvatarMaskBodyPart.LeftFingers || parte == AvatarMaskBodyPart.RightFingers;
                    mask.SetHumanoidBodyPartActive(parte, ativo);
                }
                AssetDatabase.CreateAsset(mask, CaminhoMask);
                AssetDatabase.SaveAssets();
                log.Add("Avatar Mask criado: " + CaminhoMask);
            }
            log.Add("OK");
        }
        catch (System.Exception e)
        {
            log.Add("ERRO: " + e);
        }
        finally
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllLines(ArquivoLog, log);
            Debug.Log("[ConfigurarMechaBlockout]\n" + string.Join("\n", log));
        }
    }
}
