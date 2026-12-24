using UnityEngine;

namespace TesteFPS
{
    // Aviso no chão antes de um ataque forte. Enche até a hora do golpe.
    // Círculo = explosão, faixa = investida, anel = onda.
    public class DangerMark : MonoBehaviour
    {
        public enum Shape { Circulo, Faixa, Anel }

        [SerializeField] private Renderer view;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int ShapeId = Shader.PropertyToID("_Shape");
        private static readonly int SizeId = Shader.PropertyToID("_Size");
        private MaterialPropertyBlock block;
        private float time, duration;
        private Shape shape;
        private Vector2 size;
        private float strikeDamage; // > 0 = explode no fim
        private static float lastStrike;
        public static bool WasShown { get; private set; } // para a dica do primeiro contrato

        // size: diâmetro no círculo e no anel; largura e comprimento na faixa (m).
        public static DangerMark Show(Shape shape, Vector3 center, Quaternion rotation, Vector2 size, float duration)
        {
            DangerMark prefab = TesteAssets.Instance.dangerMark;
            DangerMark mark = TesteAssets.Instance.Get(prefab, center + Vector3.up * 0.08f, rotation);
            WasShown = true;
            mark.shape = shape;
            mark.duration = duration;
            mark.strikeDamage = 0f;
            mark.time = 0f;
            mark.Resize(size);
            return mark;
        }

        // Círculo que explode quando enche.
        public static void Strike(Vector3 point, float radius, float warning, float damage)
        {
            if (Physics.Raycast(point + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 40f, 65, QueryTriggerInteraction.Ignore)) point = hit.point;
            Show(Shape.Circulo, point, Quaternion.identity, Vector2.one * (radius * 2f), warning).strikeDamage = damage;
        }

        private void Explode()
        {
            TesteAssets assets = TesteAssets.Instance;
            Vector3 point = transform.position;
            float radius = size.x * 0.5f;
            assets.Vfx(assets.explosionSmall, point + Vector3.up * 0.5f, Quaternion.identity, radius * 0.5f, 2f);
            assets.PlayExplosion(point, 0.6f);
            CameraFeel.Instance.ShakeAt(point, 0.3f, 45f);
            Vector3 offset = Player.Instance.transform.position - point;
            // Dois círculos juntos contam um golpe só.
            if (Time.time - lastStrike < 0.35f || new Vector2(offset.x, offset.z).magnitude > radius || Mathf.Abs(offset.y) > 3f) return;
            lastStrike = Time.time;
            PlayerHealth.Instance.TakeDamage(strikeDamage, point, DamageSource.Inimigo);
        }

        public void Resize(Vector2 newSize)
        {
            size = newSize;
            transform.localScale = new Vector3(size.x, 1f, size.y);
            Refresh();
        }

        public void Hide() => TesteAssets.Instance.Release(TesteAssets.Instance.dangerMark.gameObject, gameObject);

        private void Update()
        {
            time += Time.deltaTime;
            if (time >= duration)
            {
                if (strikeDamage > 0f) Explode();
                Hide();
            }
            else Refresh();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lastStrike = -9f;
            WasShown = false;
        }

        private void Refresh()
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.SetFloat(FillId, Mathf.Clamp01(time / duration));
            block.SetFloat(ShapeId, (float)shape);
            block.SetVector(SizeId, size);
            if (GameSettings.Current.altWarning) block.SetColor(ColorId, new Color(2.1f, 0.3f, 1.7f, 1f)); // magenta: quem confunde vermelho e verde ainda vê
            else block.SetColor(ColorId, view.sharedMaterial.GetColor(ColorId));
            view.SetPropertyBlock(block);
        }
    }
}
