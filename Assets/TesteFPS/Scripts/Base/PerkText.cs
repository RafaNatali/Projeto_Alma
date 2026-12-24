namespace TesteFPS
{
    // Nome e efeito de cada perk, para as telas.
    public static class PerkText
    {
        public static string Title(Perk perk)
        {
            switch (perk)
            {
                case Perk.AlcanceDeAlmas: return "CAPTAÇÃO AMPLA";
                case Perk.DanoDepoisDoDash: return "EMBALO";
                case Perk.DanoEmChefes: return "ALVO PRIORITÁRIO";
                case Perk.Execucao: return "EXECUÇÃO";
                case Perk.EnergiaPorMissil: return "REAPROVEITAMENTO";
                case Perk.Sorte: return "ESTATÍSTICA FAVORÁVEL";
                case Perk.CirculoMaior: return "LENTE LARGA";
                case Perk.DashBarato: return "PURGA EFICIENTE";
                case Perk.TerceiroPulo: return "TERCEIRO IMPULSO";
                case Perk.PousoDeImpacto: return "POUSO DE IMPACTO";
                case Perk.OlhoDeAuditoria: return "OLHO DE AUDITORIA";
                case Perk.ClausulaDeRetorno: return "CLÁUSULA DE RETORNO";
                case Perk.PlaneioDeAssalto: return "PLANEIO DE ASSALTO";
                case Perk.PassoDeRuptura: return "PASSO DE RUPTURA";
                default: return "";
            }
        }

        public static string Effect(Perk perk)
        {
            switch (perk)
            {
                case Perk.AlcanceDeAlmas: return "+20% de alcance das almas";
                case Perk.DanoDepoisDoDash: return "+10% de dano por 3 s depois do dash";
                case Perk.DanoEmChefes: return "+15% de dano em elites e chefes";
                case Perk.Execucao: return "+20% de dano em inimigo abaixo de 30% da vida";
                case Perk.EnergiaPorMissil: return "abate com míssil devolve 2 de energia";
                case Perk.Sorte: return "+10% de sorte nas cartas";
                case Perk.CirculoMaior: return "círculo da mira 10% maior";
                case Perk.DashBarato: return "dash custa 5 de energia a menos";
                case Perk.TerceiroPulo: return "mais um pulo no ar";
                case Perk.PousoDeImpacto: return "pousar causa 40 de dano em 5 m";
                case Perk.OlhoDeAuditoria: return "elites aparecem no radar e recebem +20% de dano";
                case Perk.ClausulaDeRetorno: return "o primeiro golpe fatal deixa 1 de vida e 2 s sem dano";
                case Perk.PlaneioDeAssalto: return "planando, +15% de cadência";
                case Perk.PassoDeRuptura: return "o dash atravessa inimigos e causa 30 de dano";
                default: return "";
            }
        }

        public static string StatName(PartStat stat) =>
            stat == PartStat.Blindagem ? "Blindagem" : stat == PartStat.Energia ? "Energia" : stat == PartStat.Mobilidade ? "Mobilidade" : stat == PartStat.Propulsao ? "Propulsão" : "Mira";

        public static string SlotName(PartSlot slot) => slot == PartSlot.Sensores ? "SENSORES" : slot == PartSlot.Nucleo ? "NÚCLEO" : slot == PartSlot.Asas ? "ASAS" : "PERNAS";
        public static string LineName(PartLine line) => line == PartLine.Leve ? "LEVE" : line == PartLine.Media ? "MÉDIA" : "PESADA";
    }
}
