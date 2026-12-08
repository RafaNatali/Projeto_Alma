using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Cria uma versão ANIMADA do Assets/Art/Mecha_Placeholder.prefab sem mexer no original.
//
// Por que uma cópia? No prefab original os cubos estão pendurados em pais com escala
// não uniforme e o pivô de cada cubo fica no centro dele. Se você girar o "braço", ele gira
// pelo meio (e não pelo ombro), e os filhos podem ficar deformados (shear).
// Então o script:
//   1) cria "pivôs" vazios nas juntas (quadril, peito, ombro, cotovelo, joelho...), sem escala;
//   2) copia cada cubo para dentro do pivô certo, com a mesma posição/forma no mundo;
//   3) gera os clips .anim girando só os pivôs, um Animator Controller e um prefab novo.
// Saída: Assets/Art/Mecha_Animado/
// Roda sozinho uma vez (se a pasta ainda não existir). Para refazer: menu Alma > Animar Mecha Placeholder.
public static class AnimarMechaPlaceholder
{
    const string Origem = "Assets/Art/Mecha_Placeholder.prefab";
    const string Pasta = "Assets/Art/Mecha_Animado";
    const string ArquivoLog = "Logs/AnimarMechaPlaceholder.txt";
    const float Fps = 30f;

    // nome do cubo no prefab original -> pivô que vai carregá-lo
    static readonly Dictionary<string, string> PecaParaPivo = new Dictionary<string, string>
    {
        {"Hip","Hips"}, {"Cube","Chest"}, {"Cube (11)","Chest"}, {"Neck","Neck"},
        {"Head","Head"}, {"Antena_L","Head"}, {"Antena_R","Head"},
        {"Shoulder_L","Shoulder_L"}, {"Shoulder_R","Shoulder_R"},
        {"Upper_Arm_L","UpperArm_L"}, {"Upper_Arm_R","UpperArm_R"},
        {"Lower_Arm_L","LowerArm_L"}, {"Lower_Arm_R","LowerArm_R"},
        {"Upper_Leg_L","UpperLeg_L"}, {"Upper_Leg_R","UpperLeg_R"},
        {"Lower_Leg_L","LowerLeg_L"}, {"Lower_Leg_R","LowerLeg_R"},
    };

    [InitializeOnLoadMethod]
    static void AoCarregar()
    {
        EditorApplication.delayCall += () =>
        {
            if (!AssetDatabase.IsValidFolder(Pasta) && AssetDatabase.LoadAssetAtPath<GameObject>(Origem) != null)
                Gerar();
        };
    }

    [MenuItem("Alma/Animar Mecha Placeholder")]
    public static void Gerar()
    {
        var log = new List<string>();
        GameObject copia = null, novo = null;
        try
        {
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(Origem);
            if (original == null) { log.Add("ERRO: prefab não encontrado: " + Origem); return; }
            if (!AssetDatabase.IsValidFolder(Pasta)) AssetDatabase.CreateFolder("Assets/Art", "Mecha_Animado");

            // cópia temporária do original, na origem do mundo
            copia = UnityEngine.Object.Instantiate(original);
            copia.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copia.transform.localScale = Vector3.one;

            // --- 1) juntar as peças com malha e medir cada uma no espaço do mundo ---
            var pecas = new List<(MeshFilter mf, MeshRenderer mr, string pivo)>();
            foreach (var mf in copia.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!PecaParaPivo.TryGetValue(mf.name, out var pivo)) { log.Add("AVISO: peça sem pivô definido, vai no Chest: " + mf.name); pivo = "Chest"; }
                pecas.Add((mf, mf.GetComponent<MeshRenderer>(), pivo));
            }
            var limites = new Dictionary<string, Bounds>();   // por pivô
            var limitesPeca = new Dictionary<MeshFilter, Bounds>();
            foreach (var p in pecas)
            {
                var m = p.mf.transform.localToWorldMatrix;
                var vs = p.mf.sharedMesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
                var b = new Bounds(vs[0], Vector3.zero); foreach (var v in vs) b.Encapsulate(v);
                limitesPeca[p.mf] = b;
                if (limites.TryGetValue(p.pivo, out var acc)) { acc.Encapsulate(b); limites[p.pivo] = acc; } else limites[p.pivo] = b;
            }
            Bounds B(string n) => limites[n];
            Vector3 Topo(Bounds b) => new Vector3(b.center.x, b.max.y, b.center.z);
            Vector3 Base(Bounds b) => new Vector3(b.center.x, b.min.y, b.center.z);
            // ponto de articulação: para a cabeça uso só o cubo "Head" (sem antenas)
            var headCube = pecas.First(p => p.mf.name == "Head").mf;

            // --- 2) criar a hierarquia de pivôs ---
            novo = new GameObject("Mecha_Placeholder_Animado");
            Transform Pivo(string nome, Transform pai, Vector3 posMundo)
            {
                var t = new GameObject(nome).transform;
                t.SetParent(pai, false);
                t.position = posMundo; t.rotation = Quaternion.identity; t.localScale = Vector3.one;
                return t;
            }
            var pivos = new Dictionary<string, Transform>();
            var hover = Pivo("Hover", novo.transform, Vector3.zero);
            pivos["Hips"] = Pivo("Hips", hover, B("Hips").center);
            pivos["Chest"] = Pivo("Chest", pivos["Hips"], Base(B("Chest")));
            pivos["Neck"] = Pivo("Neck", pivos["Chest"], Base(B("Neck")));
            pivos["Head"] = Pivo("Head", pivos["Neck"], Base(limitesPeca[headCube]));
            foreach (var s in new[] { "L", "R" })
            {
                pivos["Shoulder_" + s] = Pivo("Shoulder_" + s, pivos["Chest"], B("Shoulder_" + s).center);
                pivos["UpperArm_" + s] = Pivo("UpperArm_" + s, pivos["Shoulder_" + s], Topo(B("UpperArm_" + s)));
                pivos["LowerArm_" + s] = Pivo("LowerArm_" + s, pivos["UpperArm_" + s], Topo(B("LowerArm_" + s)));
                pivos["UpperLeg_" + s] = Pivo("UpperLeg_" + s, pivos["Hips"], Topo(B("UpperLeg_" + s)));
                pivos["LowerLeg_" + s] = Pivo("LowerLeg_" + s, pivos["UpperLeg_" + s], Topo(B("LowerLeg_" + s)));
            }
            foreach (var kv in pivos) log.Add($"Pivô {kv.Key}: {kv.Value.position.ToString("F3")}");

            // --- 3) copiar cada cubo para dentro do pivô, "assando" a forma (escala/rotação/shear) na malha ---
            string caminhoMeshes = Pasta + "/Mecha_Animado_Meshes.asset";
            AssetDatabase.DeleteAsset(caminhoMeshes);
            var container = ScriptableObject.CreateInstance<MeshContainer>();
            AssetDatabase.CreateAsset(container, caminhoMeshes);
            foreach (var p in pecas)
            {
                var pivo = pivos[p.pivo];
                var m = pivo.worldToLocalMatrix * p.mf.transform.localToWorldMatrix;
                var src = p.mf.sharedMesh;
                var mesh = new Mesh { name = p.mf.name + "_" + p.pivo };
                mesh.vertices = src.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
                mesh.uv = src.uv;
                var tris = src.triangles;
                if (m.determinant < 0) for (int i = 0; i < tris.Length; i += 3) (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
                mesh.triangles = tris;
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                AssetDatabase.AddObjectToAsset(mesh, container);
                var go = new GameObject(p.mf.name);
                go.transform.SetParent(pivo, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = p.mr.sharedMaterials;
            }
            AssetDatabase.SaveAssets();
            log.Add("Peças copiadas: " + pecas.Count);

            // --- 4) clips ---
            var clips = new List<AnimationClip>();
            clips.Add(CriarClip("Idle_Hover", 60, true, t => Base_(t)));
            clips.Add(CriarClip("Move_Forward", 40, true, MoveForward));
            clips.Add(CriarClip("Move_Backward", 40, true, MoveBackward));
            clips.Add(CriarClip("Strafe_Left", 40, true, t => Strafe(t, 1)));
            clips.Add(CriarClip("Strafe_Right", 40, true, t => Strafe(t, -1)));
            clips.Add(CriarClip("Ascend", 30, true, Ascend));
            clips.Add(CriarClip("Fall", 30, true, Fall));
            clips.Add(CriarClip("Shoot", 12, false, Shoot));
            clips.Add(CriarClip("Dash", 15, false, Dash));
            foreach (var c in clips) log.Add($"Clip {c.name}: {c.length:F2}s loop={c.isLooping}");

            // --- 5) Animator Controller: todos os estados na Base Layer, Idle_Hover como padrão ---
            string caminhoCtrl = Pasta + "/Mecha_Animado.controller";
            AssetDatabase.DeleteAsset(caminhoCtrl);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(caminhoCtrl);
            var sm = ctrl.layers[0].stateMachine;
            for (int i = 0; i < clips.Count; i++)
            {
                var st = sm.AddState(clips[i].name, new Vector3(300, 60 * i, 0));
                st.motion = clips[i];
                if (clips[i].name == "Idle_Hover") sm.defaultState = st;
            }

            // --- 6) prefab novo ---
            var anim = novo.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            string caminhoPrefab = Pasta + "/Mecha_Placeholder_Animado.prefab";
            PrefabUtility.SaveAsPrefabAsset(novo, caminhoPrefab);
            log.Add("Prefab criado: " + caminhoPrefab);

            // --- 7) prints de conferência (Logs/MechaAnimado_*.png) ---
            try { Prints(caminhoPrefab, clips, log); } catch (Exception e) { log.Add("Prints falharam: " + e.Message); }
            log.Add("OK");
        }
        catch (Exception e) { log.Add("ERRO: " + e); }
        finally
        {
            if (copia != null) UnityEngine.Object.DestroyImmediate(copia);
            if (novo != null) UnityEngine.Object.DestroyImmediate(novo);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Directory.CreateDirectory("Logs");
            File.WriteAllLines(ArquivoLog, log);
            Debug.Log("[AnimarMechaPlaceholder]\n" + string.Join("\n", log));
        }
    }

    public class MeshContainer : ScriptableObject { }

    // ================== POSES ==================
    // Ângulos em graus, nos eixos do Unity (o mecha olha para +Z):
    //   X positivo = inclina para frente (e pernas/braços pendurados vão para trás)
    //   Z positivo = inclina para a esquerda (e pernas/braços pendurados vão para a direita)
    //   Y = gira o corpo (yaw)
    class Pose
    {
        public Dictionary<string, Vector3> rot = new Dictionary<string, Vector3>();
        public float bob;
        public void Add(string p, float x = 0, float y = 0, float z = 0)
        { rot.TryGetValue(p, out var v); rot[p] = v + new Vector3(x, y, z); }
    }
    static readonly string[] Pivos = { "Hips", "Chest", "Neck", "Head", "Shoulder_L", "UpperArm_L", "LowerArm_L",
        "Shoulder_R", "UpperArm_R", "LowerArm_R", "UpperLeg_L", "LowerLeg_L", "UpperLeg_R", "LowerLeg_R" };
    static readonly Dictionary<string, string> Caminho = new Dictionary<string, string>
    {
        {"Hover","Hover"}, {"Hips","Hover/Hips"}, {"Chest","Hover/Hips/Chest"}, {"Neck","Hover/Hips/Chest/Neck"},
        {"Head","Hover/Hips/Chest/Neck/Head"},
        {"Shoulder_L","Hover/Hips/Chest/Shoulder_L"}, {"UpperArm_L","Hover/Hips/Chest/Shoulder_L/UpperArm_L"},
        {"LowerArm_L","Hover/Hips/Chest/Shoulder_L/UpperArm_L/LowerArm_L"},
        {"Shoulder_R","Hover/Hips/Chest/Shoulder_R"}, {"UpperArm_R","Hover/Hips/Chest/Shoulder_R/UpperArm_R"},
        {"LowerArm_R","Hover/Hips/Chest/Shoulder_R/UpperArm_R/LowerArm_R"},
        {"UpperLeg_L","Hover/Hips/UpperLeg_L"}, {"LowerLeg_L","Hover/Hips/UpperLeg_L/LowerLeg_L"},
        {"UpperLeg_R","Hover/Hips/UpperLeg_R"}, {"LowerLeg_R","Hover/Hips/UpperLeg_R/LowerLeg_R"},
    };
    static float S(float t) => Mathf.Sin(2 * Mathf.PI * t);
    static float C(float t) => Mathf.Cos(2 * Mathf.PI * t);
    static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

    // flutuação base: bob vertical de ~5 cm e balanço leve
    static Pose Base_(float t, float bob = 0.05f, float sway = 1f, int speed = 1)
    {
        var p = new Pose();
        float s = S(t * speed), c = C(t * speed);
        p.bob = bob * s;
        p.Add("Hips", x: 1.5f * sway * c);
        p.Add("Chest", x: 1f * sway * s);
        p.Add("Head", x: -1f * sway * s);
        foreach (var (L, sg) in new[] { ("L", 1f), ("R", -1f) })
        {
            p.Add("UpperArm_" + L, x: 3 * sway * s);
            p.Add("LowerArm_" + L, x: -15);                                   // cotovelo levemente dobrado
            p.Add("UpperLeg_" + L, x: 4 * sway * S(t * speed + 0.15f * sg));
            p.Add("LowerLeg_" + L, x: 6 + 4 * sway * S(t * speed + 0.25f * sg)); // canela balança para trás
        }
        return p;
    }
    static Pose MoveForward(float t)
    {
        var p = Base_(t, 0.04f, 1.4f, 2);
        p.Add("Hips", x: 15); p.Add("Head", x: -8);
        foreach (var L in new[] { "L", "R" })
        { p.Add("UpperLeg_" + L, x: 28); p.Add("LowerLeg_" + L, x: 15); p.Add("UpperArm_" + L, x: 12); }
        return p;
    }
    static Pose MoveBackward(float t)
    {
        var p = Base_(t, 0.04f, 1.2f, 2);
        p.Add("Hips", x: -12); p.Add("Head", x: 6);
        foreach (var L in new[] { "L", "R" })
        { p.Add("UpperLeg_" + L, x: -25); p.Add("LowerLeg_" + L, x: 8); p.Add("UpperArm_" + L, x: -10); }
        return p;
    }
    static Pose Strafe(float t, float dir) // dir 1 = esquerda, -1 = direita
    {
        var p = Base_(t, 0.04f, 1.2f, 2);
        p.Add("Hips", z: 12 * dir);          // inclina para o lado do movimento
        p.Add("Head", z: -6 * dir);
        foreach (var L in new[] { "L", "R" })
        { p.Add("UpperLeg_" + L, z: 10 * dir); p.Add("UpperArm_" + L, z: 8 * dir); } // pernas e braços para o lado oposto
        return p;
    }
    static Pose Ascend(float t)
    {
        var p = Base_(t, 0.03f, 1.5f, 2);
        p.Add("Hips", x: -5);
        p.Add("UpperArm_L", z: -35); p.Add("UpperArm_R", z: 35);          // braços abertos
        foreach (var L in new[] { "L", "R" })
        { p.Add("UpperLeg_" + L, x: -45); p.Add("LowerLeg_" + L, x: 75); p.Add("LowerArm_" + L, x: 10); } // pernas recolhidas
        return p;
    }
    static Pose Fall(float t)
    {
        var p = Base_(t, 0.02f, 2f, 3);
        p.Add("Hips", x: 4);
        p.Add("UpperArm_L", z: -60); p.Add("UpperArm_R", z: 60);          // braços um pouco para cima
        foreach (var L in new[] { "L", "R" })
        { p.Add("LowerLeg_" + L, x: -6); p.Add("LowerArm_" + L, x: 8); }  // pernas esticadas
        return p;
    }
    static Pose Shoot(float t)
    {
        var p = Base_(0);
        float k = Ease(t < 0.12f ? t / 0.12f : 1 - (t - 0.12f) / 0.6f);   // recuo rápido e volta
        p.rot["UpperArm_R"] = new Vector3(-90 - 12 * k, 0, 0);             // braço direito apontando para frente
        p.rot["LowerArm_R"] = new Vector3(-8 * k, 0, 0);
        p.Add("Shoulder_R", z: 4 * k);
        p.Add("Chest", x: -3 * k, y: -8);                                  // gira o peito para mirar
        p.Add("Head", y: 6);
        return p;
    }
    static Pose Dash(float t)
    {
        var p = Base_(0);
        float a, b;   // a = antecipação, b = impulso
        if (t < 0.2f) { a = Ease(t / 0.2f); b = 0; }
        else if (t < 0.55f) { a = t < 0.32f ? 1 - Ease((t - 0.2f) / 0.12f) : 0; b = Ease((t - 0.2f) / 0.12f); }
        else { a = 0; b = 1 - Ease((t - 0.55f) / 0.45f); }
        p.Add("Hips", x: -10 * a + 35 * b); p.Add("Chest", x: -4 * a + 6 * b); p.Add("Head", x: -15 * b);
        p.bob = -0.08f * a + 0.03f * b;
        foreach (var L in new[] { "L", "R" })
        {
            p.Add("UpperLeg_" + L, x: -15 * a + 45 * b); p.Add("LowerLeg_" + L, x: 10 * a - 6 * b);
            p.Add("UpperArm_" + L, x: -10 * a + 40 * b);
        }
        return p;
    }

    static AnimationClip CriarClip(string nome, int frames, bool loop, Func<float, Pose> pose)
    {
        var clip = new AnimationClip { name = nome, frameRate = Fps };
        var curvas = new Dictionary<string, List<Keyframe>>();
        void K(string chave, float tempo, float v)
        { if (!curvas.TryGetValue(chave, out var l)) curvas[chave] = l = new List<Keyframe>(); l.Add(new Keyframe(tempo, v)); }
        for (int f = 0; f <= frames; f++)
        {
            float t = (float)f / frames, tempo = f / Fps;
            var p = pose(t);
            K("Hover|m_LocalPosition.y", tempo, p.bob);
            foreach (var n in Pivos)
            {
                p.rot.TryGetValue(n, out var r);
                K(n + "|localEulerAnglesRaw.x", tempo, r.x);
                K(n + "|localEulerAnglesRaw.y", tempo, r.y);
                K(n + "|localEulerAnglesRaw.z", tempo, r.z);
            }
        }
        foreach (var kv in curvas)
        {
            var ks = kv.Value.ToArray();
            for (int i = 0; i < ks.Length; i++)   // tangentes suaves (diferença finita)
            {
                int a = Mathf.Max(0, i - 1), b = Mathf.Min(ks.Length - 1, i + 1);
                float tg = (ks[b].value - ks[a].value) / Mathf.Max(1e-5f, ks[b].time - ks[a].time);
                ks[i].inTangent = ks[i].outTangent = tg;
            }
            var partes = kv.Key.Split('|');
            var binding = EditorCurveBinding.FloatCurve(Caminho[partes[0]], typeof(Transform), partes[1]);
            AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(ks));
        }
        var cfg = AnimationUtility.GetAnimationClipSettings(clip);
        cfg.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, cfg);
        string caminho = Pasta + "/" + nome + ".anim";
        AssetDatabase.DeleteAsset(caminho);
        AssetDatabase.CreateAsset(clip, caminho);
        return clip;
    }

    // Renderiza alguns quadros de cada clip numa cena de preview, só para conferência.
    static void Prints(string caminhoPrefab, List<AnimationClip> clips, List<string> log)
    {
        var cena = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(caminhoPrefab), cena);
            var luz = new GameObject("Luz").AddComponent<Light>(); luz.type = LightType.Directional;
            luz.transform.rotation = Quaternion.Euler(40, 150, 0);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(luz.gameObject, cena);
            var cam = new GameObject("Cam").AddComponent<Camera>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cam.gameObject, cena);
            cam.scene = cena; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.58f, 0.62f);
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            cam.fieldOfView = 35;
            int w = 256, h = 300, quadros = 5;
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt;
            var folha = new Texture2D(w * quadros, h * clips.Count, TextureFormat.RGB24, false);
            var tmp = new Texture2D(w, h, TextureFormat.RGB24, false);
            for (int ci = 0; ci < clips.Count; ci++)
            {
                for (int q = 0; q < quadros; q++)
                {
                    clips[ci].SampleAnimation(go, clips[ci].length * q / (quadros - 1));
                    float az = (ci == 3 || ci == 4) ? 160f : 120f;   // de lado-frente; strafes mais de frente
                    var dir = Quaternion.Euler(10, az, 0) * Vector3.forward;
                    cam.transform.position = b.center - dir * b.size.magnitude * 1.8f;
                    cam.transform.LookAt(b.center);
                    cam.Render();
                    RenderTexture.active = rt; tmp.ReadPixels(new Rect(0, 0, w, h), 0, 0); tmp.Apply();
                    folha.SetPixels(q * w, (clips.Count - 1 - ci) * h, w, h, tmp.GetPixels());
                }
            }
            RenderTexture.active = null;
            File.WriteAllBytes("Logs/MechaAnimado_clips.png", folha.EncodeToPNG());
            log.Add("Prints: Logs/MechaAnimado_clips.png (linhas: " + string.Join(", ", clips.Select(c => c.name)) + ")");
            UnityEngine.Object.DestroyImmediate(rt);
        }
        finally { EditorSceneManager.ClosePreviewScene(cena); }
    }
}
