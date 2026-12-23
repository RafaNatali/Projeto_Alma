using UnityEngine;

namespace TesteFPS
{
    // Aviso no chão antes de um ataque forte. Enche até a hora do golpe.
    // Círculo = explosão, faixa = investida, anel = onda.
    public class DangerMark : MonoBehaviour
    {
        public enum Shape { Circulo, Faixa, Anel }

        [SerializeField] private Renderer view;
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int ShapeId = Shader.PropertyToID("_Shape");
        private static readonly int SizeId = Shader.PropertyToID("_Size");
        private MaterialPropertyBlock block;
        private float time, duration;
        private Shape shape;
        private Vector2 size;

        // size: diâmetro no círculo e no anel; largura e comprimento na faixa (m).
        public static DangerMark Show(Shape shape, Vector3 center, Quaternion rotation, Vector2 size, float duration)
        {
            DangerMark prefab = TesteAssets.Instance.dangerMark;
            DangerMark mark = TesteAssets.Instance.Get(prefab, center + Vector3.up * 0.08f, rotation);
            mark.shape = shape;
            mark.duration = duration;
            mark.time = 0f;
            mark.Resize(size);
            return mark;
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
            if (time >= duration) Hide();
            else Refresh();
        }

        private void Refresh()
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.SetFloat(FillId, Mathf.Clamp01(time / duration));
            block.SetFloat(ShapeId, (float)shape);
            block.SetVector(SizeId, size);
            view.SetPropertyBlock(block);
        }
    }
}
