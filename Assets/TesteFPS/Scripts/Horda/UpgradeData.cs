using UnityEngine;

namespace TesteFPS
{
    // A ordem não pode mudar: os assets guardam o número. Novos entram no fim.
    public enum UpgradeKind
    {
        Calibre, Cadencia, Radiador, Perfuracao, Marcacao, Ogiva, Capacitor, Propulsor, Coletor, Blindagem, Torreta,
        Optica, Rifle, Misseis, Morteiro, Arco, Anel, Rastro, Campo,
        Sangria, Rebote, PousoPesado, Reserva, PrimeiroGolpe, Corrente, DashDeChoque, MargemDeRisco, TravaDupla, SemTrava, Colheita, Horizonte
    }

    // Arma: rifle e mísseis, que já começam no nível 1. Módulo: atira sozinho. Sistema: bônus. Protocolo: muda uma regra.
    public enum UpgradeCategory { Sistema, Modulo, Arma, Protocolo }

    // Uma carta. O que cada tipo faz com os valores está no RunProgress.
    [CreateAssetMenu(menuName = "TesteFPS/Upgrade", fileName = "Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        public UpgradeKind kind;
        public UpgradeCategory category;
        public string title;
        [TextArea] public string description;
        public Sprite icon;
        public int maxLevel = 5;
        [Tooltip("Primeiro valor, por nível. 0,15 = 15%.")]
        public float amount = 0.15f;
        [Tooltip("Segundo valor, por nível, se houver.")]
        public float amount2;
        [Tooltip("Chance de aparecer em relação às outras.")]
        public float weight = 1f;

        [Header("Só Protocolos")]
        public Rarity rarity = Rarity.Incomum;

        [Header("Evolução (armas e módulos)")]
        [Tooltip("Sistema que precisa estar na build para esta arma evoluir no nível máximo.")]
        public UpgradeData partner;
        public string evolvedTitle;
        [TextArea] public string evolvedDescription;
        public Sprite evolvedIcon;

        public bool CanEvolve => partner != null;
    }
}
