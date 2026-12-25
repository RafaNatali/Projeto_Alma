using UnityEngine;

namespace TesteFPS
{
    public enum PowerupKind { Reparo, Celula, Fragmento, Dissipador, PropulsaoLivre, CargaPerfurante, Succao, Interferencia, PlacaExtra, PulsoOrbital, Sincronia, BlindagemDeFase,
        MunicaoTermica, Nanorreparo, OlhoClinico, SobrecargaDeModulos, SalvaLivre, DrenoVital, PacoteDeMelhoria, ModoTita, NucleoDeMelhoria, CorpoReserva,
        Lubrificante, BateriaDeBolso, LenteDeAumento, SucataBoa, PolvoraSeca, GatilhoDuplo, Elastico, CascaGrossa, ImaPotente, Refluxo, OndaDeChoque, TempoMorto, SalvaExtra, RedomaCortaBalas,
        ChuvaDeMorteiros, Adrenalina, OficinaDeCampo, TrevoDeMetal, Tempestade, BuracoNegro, PacoteDuplo, Frenesi } // novos sempre no fim

    // Item temporário no chão. Encostar já usa: não abre tela nem ocupa espaço.
    public class Powerup : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Renderer body;
        [Tooltip("Uma cor de luz por raridade, da comum à lendária.")]
        [SerializeField] private Material[] rarityMaterials;
        [Tooltip("Cápsula preta da raridade lendária.")]
        [SerializeField] private Mesh legendaryMesh;
        [SerializeField] private float pickRange = 3f;
        [Tooltip("Tempo no chão antes de sumir (s). Pisca nos últimos 5.")]
        [SerializeField] private float life = 30f;

        public PowerupEffects.Info Info { get; private set; }
        private float age;

        public void Setup(PowerupEffects.Info info)
        {
            Info = info;
            body.sharedMaterial = rarityMaterials[(int)info.rarity];
            if (info.rarity == Rarity.Lendario) body.GetComponent<MeshFilter>().sharedMesh = legendaryMesh;
            GameObject glow = Instantiate(HordeVfx.Instance.rarityGlow[(int)info.rarity], transform);
            glow.transform.localPosition = Vector3.up * 0.2f;
        }

        private void Update()
        {
            age += Time.deltaTime;
            visual.localPosition = Vector3.up * (1.2f + Mathf.Sin(Time.time * 2.5f) * 0.2f);
            visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            if (age > life - 5f) visual.gameObject.SetActive(Mathf.Repeat(age, 0.4f) < 0.25f);
            if (age > life)
            {
                PowerupEffects.Instance.Remove(this);
                return;
            }
            if (PlayerHealth.IsDead || RunController.Instance.Current != RunController.State.EmCombate) return;
            Vector3 toPlayer = Player.Instance.transform.position - transform.position;
            if (ZeroGravity.Active)
            {
                if (toPlayer.magnitude > pickRange + 2f) return;
            }
            else if (new Vector2(toPlayer.x, toPlayer.z).magnitude > pickRange || Mathf.Abs(toPlayer.y) > 6f) return;
            PowerupEffects.Instance.Use(Info);
            PowerupEffects.Instance.Remove(this);
        }
    }
}
