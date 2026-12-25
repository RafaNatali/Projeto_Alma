using UnityEngine;

namespace TesteFPS
{
    // Risco de luz de um golpe: um pedaço de anel que acende de uma ponta à outra e apaga.
    public class SlashView : MonoBehaviour
    {
        private const int Steps = 36;
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color Cold = new Color(0.55f, 1.5f, 1.9f), Hot = new Color(2.4f, 1.3f, 0.45f); // sem ímpeto e com ele cheio

        public bool IsPlaying => gameObject.activeSelf;

        private Mesh mesh;
        private Renderer view;
        private MaterialPropertyBlock block;
        private Transform follow;
        private Vector3 offset;
        private float time, life;
        private readonly Vector3[] points = new Vector3[(Steps + 1) * 2];

        public static SlashView Create()
        {
            SlashView slash = new GameObject("Risco do golpe").AddComponent<SlashView>();
            slash.Build();
            return slash;
        }

        private void Build()
        {
            mesh = new Mesh { name = "Risco" };
            Vector2[] uv = new Vector2[points.Length];
            int[] triangles = new int[Steps * 6];
            for (int i = 0; i <= Steps; i++)
            {
                uv[i * 2] = new Vector2(i / (float)Steps, 0f);
                uv[i * 2 + 1] = new Vector2(i / (float)Steps, 1f);
                if (i == Steps) break;
                int t = i * 6, v = i * 2;
                triangles[t] = v;
                triangles[t + 1] = triangles[t + 3] = v + 1;
                triangles[t + 2] = triangles[t + 5] = v + 2;
                triangles[t + 4] = v + 3;
            }
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = gameObject.AddComponent<MeshRenderer>();
            view.sharedMaterial = TesteAssets.Instance.slash;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            block = new MaterialPropertyBlock();
        }

        private void Shape(float reach, float arc, float inner)
        {
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps, angle = Mathf.Lerp(-arc * 0.5f, arc * 0.5f, t) * Mathf.Deg2Rad;
                Vector3 way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                float thin = Mathf.Sin(t * Mathf.PI); // some nas pontas
                points[i * 2] = way * (reach * Mathf.Lerp(0.96f, inner, thin));
                points[i * 2 + 1] = way * reach;
            }
            mesh.vertices = points;
            mesh.RecalculateBounds();
        }

        // Acompanha o mecha enquanto dura.
        public void Play(Transform owner, Vector3 position, Quaternion rotation, float reach, float arc, float seconds, float heat)
        {
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(position, rotation);
            follow = owner;
            offset = position - owner.position;
            time = 0f;
            life = seconds;
            Shape(reach, arc, arc < 60f ? 0.2f : 0.45f);
            block.SetColor(ColorId, Color.Lerp(Cold, Hot, heat));
            Refresh();
        }

        // Onda cortante: quem a criou move e destrói.
        public void Fly(Vector3 position, Quaternion rotation, float width, float heat)
        {
            transform.SetPositionAndRotation(position, rotation);
            life = 0f;
            Shape(width, 140f, 0.55f);
            block.SetColor(ColorId, Color.Lerp(Cold, Hot, heat));
            block.SetFloat(ProgressId, 0.5f);
            view.SetPropertyBlock(block);
        }

        private void Refresh()
        {
            block.SetFloat(ProgressId, time / life);
            view.SetPropertyBlock(block);
        }

        private void LateUpdate()
        {
            if (life <= 0f) return;
            time += Time.deltaTime;
            if (time >= life)
            {
                gameObject.SetActive(false);
                return;
            }
            transform.position = follow.position + offset;
            Refresh();
        }

        private void OnDestroy() => Destroy(mesh);
    }
}
