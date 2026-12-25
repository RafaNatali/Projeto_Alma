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
        OlhoDeAuditoria, ClausulaDeRetorno, PlaneioDeAssalto, PassoDeRuptura,
        // Próprios de um modelo de peça. Novos sempre no fim: o arquivo salvo guarda o número.
        RotinaParalela, OlhoNoturno, CorteDeVento, Cicatrizacao, LeituraTotal, ReatorSemLacre, ColheitaVital, CascoDeCerco,
        // Só de armas
        CanoGemeo, Ricochete, PontaExplosiva, GatilhoNervoso, NucleoFrio, Tungstenio, VisaoLetal, Sanguessuga,
        // Mais poderes de modelos de peça: três por espaço
        RecargaDeMisseis, TiroLongo, LeituraDeCaos, CirculacaoFria, BateriaQuente, NucleoGemeo, VooBlindado, RecargaAerea, Vendaval, Ancora, Amortecedor, UltimoFolego,
        // Só de armas corpo a corpo
        FioLongo, EcoDoGolpe, ImpetoConstante, BalaDevolvida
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
        public int level;    // aprimoramento, 0 a 5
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
