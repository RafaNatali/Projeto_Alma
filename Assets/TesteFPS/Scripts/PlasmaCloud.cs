using UnityEngine;

namespace TesteFPS
{
    // Esfera que queima quem fica dentro. Deixada pelos mísseis de plasma.
    public class PlasmaCloud : MonoBehaviour
    {
        private const float Life = 4f, Gap = 0.4f; // s
        private static readonly Color Glow = new Color(0.35f, 1.3f, 1.9f, 0.9f);

        private SpaceMark mark;
        private float radius, damage, time, timer;

        public static void Create(Vector3 point, float radius, float totalDamage)
        {
            PlasmaCloud cloud = new GameObject("Plasma").AddComponent<PlasmaCloud>();
            cloud.transform.position = point;
            cloud.radius = radius;
            cloud.damage = totalDamage * Gap / Life;
            cloud.mark = SpaceMark.Zone(cloud.transform, radius, Glow);
        }

        private void Update()
        {
            time += Time.deltaTime;
            float left = 1f - time / Life;
            mark.Show(Glow * Mathf.Min(1f, left * 3f), 0.5f + 0.5f * Mathf.Sin(time * 9f));
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = Gap;
                WeaponModule.Blast(transform.position, radius, damage, DamageSource.Missil);
            }
            if (left <= 0f) Destroy(gameObject);
        }
    }
}
