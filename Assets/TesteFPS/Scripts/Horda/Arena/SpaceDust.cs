using UnityEngine;

namespace TesteFPS
{
    // Grãos parados em volta da câmera. Sem chão por perto, são eles que mostram para onde e com que velocidade o mecha voa.
    [RequireComponent(typeof(ParticleSystem))]
    public class SpaceDust : MonoBehaviour
    {
        [SerializeField] private int count = 420;
        [Tooltip("Metade do lado do cubo de grãos (m).")]
        [SerializeField] private float reach = 45f;
        [SerializeField] private float size = 0.07f;

        private ParticleSystem system;
        private ParticleSystem.Particle[] grains;

        private void Start()
        {
            system = GetComponent<ParticleSystem>();
            grains = new ParticleSystem.Particle[count];
            Vector3 center = Camera.main.transform.position;
            for (int i = 0; i < count; i++)
            {
                grains[i].position = center + new Vector3(Random.Range(-reach, reach), Random.Range(-reach, reach), Random.Range(-reach, reach));
                grains[i].startSize = size * Random.Range(0.5f, 1.6f);
                grains[i].startColor = new Color(0.8f, 0.86f, 0.95f, Random.Range(0.25f, 0.7f));
                grains[i].startLifetime = grains[i].remainingLifetime = 1000f;
            }
        }

        // O grão que fica para trás volta pela frente: o cubo sempre acompanha a câmera.
        private void LateUpdate()
        {
            Vector3 center = Camera.main.transform.position;
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = grains[i].position - center;
                for (int axis = 0; axis < 3; axis++) offset[axis] = Mathf.Repeat(offset[axis] + reach, reach * 2f) - reach;
                grains[i].position = center + offset;
                grains[i].remainingLifetime = 1000f;
            }
            system.SetParticles(grains, count);
        }
    }
}
