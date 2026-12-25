using UnityEngine;

namespace TesteFPS
{
    public enum WeaponFamily { Rifle, Metralhadora, Escopeta, Precisao, CorpoACorpo } // novos sempre no fim
    // Técnica que cada arma corpo a corpo solta ao segurar mirar e largar.
    public enum MeleeMove { Onda, Moedor, Rajada, Perfuracao, Impacto, Giro, Estaca, Reboque }

    // Arma principal fabricada na Oficina. Muda o perfil do tiro; mira, calor, coice e evolução são os mesmos do rifle.
    // Os números são multiplicadores do rifle: mexer no rifle, no prefab do jogador, mexe em todas.
    [CreateAssetMenu(menuName = "TesteFPS/Arma principal", fileName = "Arma")]
    public class WeaponData : ScriptableObject
    {
        [Tooltip("Nome usado no arquivo salvo. Não mude depois que alguém já jogou.")]
        public string id;
        public string title;
        public WeaponFamily family;
        [TextArea] public string description;
        [Tooltip("Pior raridade em que ela pode sair.")]
        public Rarity minimum;
        public GameObject model;
        public Sprite icon;

        [Header("Em relação ao rifle padrão")]
        public float damage = 1f;
        [Tooltip("Tempo entre tiros. 2 = metade da cadência.")]
        public float interval = 1f;
        public float heat = 1f;
        public float spread = 1f;
        public float recoil = 1f;
        [Tooltip("Tom do som do tiro. Menor = mais grave.")]
        public float pitch = 1f;
        [Tooltip("Sons do tiro. Vazio = os do rifle padrão.")]
        public AudioClip[] shots = { };
        public float shotVolume = 0.44f;
        [Tooltip("Tamanho do clarão do cano e do rastro da bala, em relação ao rifle.")]
        public float flashScale = 1f;
        public float trailScale = 1f;

        [Header("Diferenças")]
        [Tooltip("Balas por disparo.")]
        public int pellets = 1;
        [Tooltip("Abertura do leque, somada à dispersão (graus).")]
        public float cone;
        [Tooltip("Alcance (m). 0 = o do rifle.")]
        public float range;
        [Tooltip("Quantos inimigos a mais atravessa.")]
        public int pierce;
        [Tooltip("Multiplicador mínimo do tiro na cabeça. Vale o maior entre este e o do inimigo.")]
        public float headshot = 1f;
        [Tooltip("O abate puxa a alma na hora.")]
        public bool pullsSouls;

        [Header("Regras de algumas armas de tiro (0 = não tem)")]
        [Tooltip("Tiros em sequência a cada aperto.")]
        public int burst = 1;
        [Tooltip("Vezes que a bala quica na parede.")]
        public int bounces;
        [Tooltip("Raio da explosão de cada bala (m).")]
        public float blast;
        [Tooltip("Cadência a mais com a arma no limite do calor. 0,6 = 60%.")]
        public float heatHaste;
        [Tooltip("Para quantos inimigos o tiro salta, com metade do dano.")]
        public int chain;
        [Tooltip("Curva da bala atrás do inimigo (graus por segundo).")]
        public float homing;
        [Tooltip("Dano a mais por acerto seguido no mesmo alvo, até 6 vezes.")]
        public float streak;

        [Header("Corpo a corpo")]
        [Tooltip("Alcance do golpe (m) e abertura (graus).")]
        public float reach = 6f;
        public float arc = 130f;
        [Tooltip("De quão longe o golpe puxa o mecha até o alvo (m).")]
        public float lunge = 14f;
        [Tooltip("Golpeia para a frente, como uma lança.")]
        public bool thrust;
        public MeleeMove move;
        [Tooltip("Tempo segurando para a técnica ficar pronta (s), e o dano dela em golpes normais.")]
        public float chargeTime = 0.9f;
        public float moveDamage = 4f;

        public bool IsMelee => family == WeaponFamily.CorpoACorpo;
        // Dano por segundo em relação ao rifle padrão, para comparar na base.
        public float Dps(float power) => 100f * damage * pellets * burst * power / (interval + (burst - 1) * 0.6f);
    }
}
