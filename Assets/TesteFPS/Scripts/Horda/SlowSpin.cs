using UnityEngine;

namespace TesteFPS
{
    // Gira devagar sem parar. Usado no halo e nos anéis da Sombra.
    public class SlowSpin : MonoBehaviour
    {
        [Tooltip("Graus por segundo em cada eixo.")]
        [SerializeField] private Vector3 speed = new Vector3(0f, 0f, 20f);

        private void Update() => transform.Rotate(speed * Time.deltaTime, Space.Self);
    }
}
