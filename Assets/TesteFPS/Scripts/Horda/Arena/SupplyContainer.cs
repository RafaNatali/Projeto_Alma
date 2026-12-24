using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Contêiner da arena: um tiro ou uma explosão quebra e solta um powerup.
    public class SupplyContainer : MonoBehaviour, IDamageable
    {
        public static List<SupplyContainer> All { get; } = new List<SupplyContainer>();

        private bool broken;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void TakeDamage(float amount, Vector3 point, DamageSource source)
        {
            if (broken || source == DamageSource.Inimigo) return;
            broken = true;
            HordeVfx.Play(HordeVfx.Instance.containerBreak, transform.position + Vector3.up, 1f, 1.5f);
            TesteAssets.Instance.PlayExplosion(transform.position, 0.3f);
            PowerupEffects.Instance.Drop(transform.position, Rarity.Comum);
            ArenaDirector.Instance.ContainerBroken();
            Destroy(gameObject);
        }

        // As explosões do jogador também quebram.
        public static void Blast(Vector3 point, float radius)
        {
            for (int i = All.Count - 1; i >= 0; i--)
                if ((All[i].transform.position + Vector3.up - point).sqrMagnitude < (radius + 1f) * (radius + 1f)) All[i].TakeDamage(1f, point, DamageSource.Protocolo);
        }
    }
}
