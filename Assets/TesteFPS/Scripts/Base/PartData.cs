using UnityEngine;

namespace TesteFPS
{
    public enum PartSlot { Sensores, Nucleo, Asas, Pernas }
    public enum PartLine { Leve, Media, Pesada }
    public enum PartStat { Blindagem, Energia, Mobilidade, Propulsao, Mira }

    // Modelo de uma peça do mecha. O que muda de uma cópia para outra (raridade, pontos, perks) fica no ItemInstance.
    [CreateAssetMenu(menuName = "TesteFPS/Peça do mecha", fileName = "Peca")]
    public class PartData : ScriptableObject
    {
        [Tooltip("Nome usado no arquivo salvo. Não mude depois que alguém já jogou.")]
        public string id;
        public string title;
        public PartSlot slot;
        public PartLine line;
        [Tooltip("Cada filho do modelo tem o nome do osso em que ele se prende.")]
        public GameObject model;
        [Tooltip("Poder que toda cópia desta peça tem. Nenhum = só os sorteados.")]
        public Perk signature;
        [Tooltip("Raridade mínima. Raro ou mais = protótipo: mais forte e mais difícil de achar.")]
        public Rarity minimum = Rarity.Comum;
        public Sprite icon;

        public bool IsPrototype => minimum >= Rarity.Raro;

        public int Weight => (int)line + 1; // leve 1, média 2, pesada 3

        public PartStat MainStat => line == PartLine.Leve ? PartStat.Mobilidade : line == PartLine.Media ? PartStat.Energia : PartStat.Blindagem;

        public PartStat SecondStat =>
            slot == PartSlot.Sensores ? PartStat.Mira : slot == PartSlot.Nucleo ? PartStat.Energia : slot == PartSlot.Asas ? PartStat.Propulsao : PartStat.Mobilidade;
    }
}
