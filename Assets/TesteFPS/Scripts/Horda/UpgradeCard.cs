using UnityEngine;

namespace TesteFPS
{
    // Uma escala só para o jogo inteiro: cartas, powerups, engramas e peças.
    public enum Rarity { Comum, Incomum, Raro, Lendario }

    public static class RarityStyle
    {
        private static readonly Color32[] Colors =
        {
            new Color32(0x9A, 0xA6, 0xB2, 255), new Color32(0x7F, 0xD1, 0xA0, 255), new Color32(0x5C, 0x9D, 0xFF, 255), new Color32(0xF2, 0xF5, 0xF7, 255)
        };
        private static readonly string[] Names = { "COMUM", "INCOMUM", "RARO", "LENDÁRIO" };
        // O lendário vale o dobro do comum. As tabelas de armas mostram o valor do incomum.
        private static readonly float[] Powers = { 0.8f, 1f, 1.25f, 1.6f };

        public static Color ColorOf(Rarity rarity) => Colors[(int)rarity];
        public static string NameOf(Rarity rarity) => Names[(int)rarity];
        public static float PowerOf(Rarity rarity) => Powers[(int)rarity];
        // As marcas repetem a cor, para quem não distingue bem as cores.
        public static int MarksOf(Rarity rarity) => (int)rarity + 1;
    }

    // Uma carta oferecida: o mesmo upgrade pode sair em raridades diferentes.
    public class UpgradeCard
    {
        public UpgradeData data;
        public Rarity rarity;
        // Multiplica os bônus numéricos. Partes inteiras, como mais um míssil, não mudam.
        public float power = 1f;
        public bool evolution; // troca a arma pela versão evoluída
    }
}
