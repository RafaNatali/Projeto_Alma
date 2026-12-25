using UnityEngine;

namespace TesteFPS
{
    // Impacto da descida forçada: fere e empurra quem está perto do pouso. O movimento fica no Player.
    public class SlamAttack : MonoBehaviour
    {
        [Tooltip("Altura da descida que dá o impacto máximo (m).")]
        [SerializeField] private float fullHeight = 14f;
        [Tooltip("Raio do impacto: descida curta e descida máxima (m).")]
        [SerializeField] private Vector2 radius = new Vector2(5f, 9f);
        [Tooltip("Dano: descida curta e descida máxima.")]
        [SerializeField] private Vector2 damage = new Vector2(30f, 90f);
        [Tooltip("Força do empurrão (m/s).")]
        [SerializeField] private float push = 14f;
        [SerializeField] private LayerMask groundMask = 65; // Default e cenário

        private void Start() => Player.Instance.OnSlamLanded += Player_SlamLanded;

        private void OnDestroy()
        {
            if (Player.Instance != null) Player.Instance.OnSlamLanded -= Player_SlamLanded;
        }

        private void Player_SlamLanded(object sender, float height)
        {
            float force = Mathf.Clamp01(height / fullHeight);
            float reach = Mathf.Lerp(radius.x, radius.y, force) * RunStats.BlastRadius;
            Vector3 feet = Player.Instance.transform.position;
            Vector3 center = feet + Vector3.up;

            HordeVfx.Play(HordeVfx.Instance.pulse, feet + Vector3.up * 0.3f, reach, 0.6f);
            TesteAssets.Instance.Vfx(TesteAssets.Instance.landingSmoke, feet + Vector3.up * 0.1f, Quaternion.identity, reach * 0.35f, 1.5f); // poeira, e não fogo: o mecha continua visível
            TesteAssets.Instance.PlayExplosion(center, Mathf.Lerp(0.45f, 0.8f, force));
            TesteAssets.Instance.Scorch(feet, groundMask);
            CameraFeel.Instance.Shake(Mathf.Lerp(0.3f, 0.7f, force), Vector3.down);
            CameraFeel.Instance.Rumble(Mathf.Lerp(0.5f, 1f, force), 0.4f, 0.2f);

            foreach (Enemy enemy in Enemy.Active)
            {
                Vector3 away = enemy.Center - center;
                if (away.magnitude > reach + enemy.Radius) continue;
                away.y = 0f;
                enemy.Push(away.normalized * push);
            }
            WeaponModule.Blast(center, reach, Mathf.Lerp(damage.x, damage.y, force) * RunStats.Damage, DamageSource.Protocolo);
        }
    }
}
