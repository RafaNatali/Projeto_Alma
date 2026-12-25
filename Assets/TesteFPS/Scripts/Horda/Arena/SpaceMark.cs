using UnityEngine;

namespace TesteFPS
{
    // Aviso de ataque sem chão: bola (explosão) ou linha (investida e tiro de precisão). Enche até a hora do golpe.
    // Só existe em mapas de gravidade zero. Com gravidade, quem avisa é o DangerMark.
    public class SpaceMark : MonoBehaviour
    {
        [SerializeField] private Renderer view;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly Color Orange = new Color(2.2f, 0.62f, 0.14f, 1f), Magenta = new Color(2.1f, 0.3f, 1.7f, 1f);
        private static float lastStrike;
        private MaterialPropertyBlock block;
        private GameObject prefab;
        private float time, duration, radius, damage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => lastStrike = -9f;

        private static SpaceMark Get(SpaceMark source, Vector3 position, Quaternion rotation, float time)
        {
            SpaceMark mark = TesteAssets.Instance.Get(source, position, rotation);
            mark.prefab = source.gameObject;
            mark.time = 0f;
            mark.duration = time;
            mark.damage = mark.radius = 0f;
            mark.Refresh();
            return mark;
        }

        // Bola que explode quando enche. damage 0 = só o aviso.
        public static SpaceMark Sphere(Vector3 center, float radius, float warning, float damage = 0f)
        {
            SpaceMark mark = Get(TesteAssets.Instance.spaceSphere, center, Quaternion.identity, warning);
            mark.radius = radius;
            mark.damage = damage;
            mark.transform.localScale = Vector3.one * (radius * 2f);
            return mark;
        }

        public static SpaceMark Line(Vector3 from, Vector3 direction, float length, float width, float warning)
        {
            SpaceMark mark = Get(TesteAssets.Instance.spaceLine, from, Quaternion.LookRotation(direction), warning);
            mark.Aim(from, direction, length, width);
            return mark;
        }

        // Área de um lugar da arena. Não some sozinha.
        public static SpaceMark Zone(Transform parent, float radius, Color color)
        {
            SpaceMark mark = Instantiate(TesteAssets.Instance.spaceSphere, parent);
            mark.transform.localPosition = Vector3.zero;
            mark.transform.localScale = Vector3.one * (radius * 2f);
            mark.duration = float.PositiveInfinity;
            mark.Show(color, 0f);
            return mark;
        }

        public void Aim(Vector3 from, Vector3 direction, float length, float width)
        {
            transform.SetPositionAndRotation(from, Quaternion.LookRotation(direction));
            transform.localScale = new Vector3(width, width, length);
        }

        public void Show(Color color, float fill)
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor(ColorId, color);
            block.SetFloat(FillId, Mathf.Clamp01(fill));
            view.SetPropertyBlock(block);
        }

        public void Hide()
        {
            if (gameObject.activeSelf) TesteAssets.Instance.Release(prefab, gameObject);
        }

        private void Refresh() => Show(GameSettings.Current.altWarning ? Magenta : Orange, time / duration);

        private void Update()
        {
            if (float.IsInfinity(duration)) return;
            time += Time.deltaTime;
            if (duration < 50f) Refresh(); // as mais longas são desenhadas por quem as criou
            if (time < duration) return;
            if (damage > 0f) Explode();
            Hide();
        }

        private void Explode()
        {
            TesteAssets assets = TesteAssets.Instance;
            Vector3 point = transform.position;
            assets.Vfx(assets.explosionSmall, point, Quaternion.identity, radius * 0.5f, 2f);
            assets.PlayExplosion(point, 0.6f);
            CameraFeel.Instance.ShakeAt(point, 0.3f, 45f);
            // Duas bolas juntas contam um golpe só.
            if (Time.time - lastStrike < 0.35f || Vector3.Distance(Player.Instance.transform.position + Vector3.up * 1.6f, point) > radius + 0.6f) return;
            lastStrike = Time.time;
            PlayerHealth.Instance.TakeDamage(damage, point, DamageSource.Inimigo);
        }
    }
}
