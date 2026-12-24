using System;
using System.Collections.Generic;

namespace TesteFPS
{
    public enum Perk
    {
        Nenhum,
        // Gerais
        AlcanceDeAlmas, DanoDepoisDoDash, DanoEmChefes, Execucao, EnergiaPorMissil, Sorte,
        // Do espaço da peça
        CirculoMaior, DashBarato, TerceiroPulo, PousoDeImpacto,
        // Poderes únicos das lendárias
        OlhoDeAuditoria, ClausulaDeRetorno, PlaneioDeAssalto, PassoDeRuptura
    }

    // Uma peça ou arma que o jogador tem. Vai inteira para o arquivo salvo.
    [Serializable]
    public class ItemInstance
    {
        public int uid;      // número único, para saber qual está equipada
        public string id;    // PartData.id ou WeaponData.id
        public bool weapon;
        public Rarity rarity;
        public int[] points = new int[5]; // na ordem de PartStat
        public List<Perk> perks = new List<Perk>();
        public int level;    // calibração, 0 a 3
        public bool favorite;
        public bool isNew = true;
    }

    [Serializable]
    public class Engram
    {
        public Rarity rarity;
        public bool forcePart; // o da primeira Vanguarda sempre vira peça
    }
}
