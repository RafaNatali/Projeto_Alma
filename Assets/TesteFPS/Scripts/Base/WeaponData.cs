using UnityEngine;

namespace TesteFPS
{
    public enum WeaponFamily { Rifle, Metralhadora, Escopeta, Precisao }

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
        [Tooltip("Tamanho no cockpit. Menor que 1 nas armas largas, para não tapar a tela.")]
        public float cockpitScale = 1f;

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
    }
}
