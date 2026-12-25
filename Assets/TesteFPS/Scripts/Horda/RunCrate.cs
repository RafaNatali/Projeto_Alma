using UnityEngine;

namespace TesteFPS
{
    // Caixa do miniboss. Chegar perto abre um upgrade grátis.
    public class RunCrate : MonoBehaviour
    {
        [SerializeField] private float pickRange = 3.2f;
        [SerializeField] private Transform visual;

        public bool IsBig { get; set; } // caixa de chefe

        private void Update()
        {
            visual.localPosition = Vector3.up * (1.3f + Mathf.Sin(Time.time * 2f) * 0.2f);
            visual.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            if (RunController.Instance.Current != RunController.State.EmCombate) return;
            Vector3 toPlayer = Player.Instance.transform.position - transform.position;
            // Também vale passando por cima, até 6 m.
            if (ZeroGravity.Active)
            {
                if (toPlayer.magnitude > pickRange + 2f) return;
            }
            else if (new Vector2(toPlayer.x, toPlayer.z).magnitude > pickRange || Mathf.Abs(toPlayer.y) > 6f) return;
            RunController.Instance.Crates.Remove(this);
            if (IsBig) RunController.Instance.Progress.AddCrate(Rarity.Raro, 2);
            else RunController.Instance.Progress.AddCrate();
            HordeSounds.Instance.crateOpened.Play();
            Destroy(gameObject);
        }
    }
}
