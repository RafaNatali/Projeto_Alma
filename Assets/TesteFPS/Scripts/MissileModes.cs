namespace TesteFPS
{
    // Habilidade dos mísseis, escolhida no Hangar. O número vai para o arquivo salvo: novas sempre no fim.
    public enum MissileMode { Enxame, Torpedo, Chuva, Fragmentacao, Plasma, Supressao }

    public static class MissileModes
    {
        public class Info
        {
            public MissileMode mode;
            public string title, about;
            public float damage, area, cooldown; // em relação ao enxame, que é o de sempre
        }

        public static readonly Info[] All =
        {
            new Info { mode = MissileMode.Enxame, title = "ENXAME RASTREADOR", damage = 1f, area = 1f, cooldown = 1f,
                about = "Um míssil para cada marca. Bom para tudo." },
            new Info { mode = MissileMode.Torpedo, title = "TORPEDO", damage = 1.25f, area = 1.6f, cooldown = 1.15f,
                about = "Junta todas as marcas num míssil só, que vai no alvo com mais vida. Quanto mais marcas, maior o estrago. Feito para chefes." },
            new Info { mode = MissileMode.Chuva, title = "CHUVA VERTICAL", damage = 1.1f, area = 1.15f, cooldown = 1f,
                about = "Os mísseis sobem e caem em cima do alvo. Passam por cima das coberturas, mas demoram mais para chegar." },
            new Info { mode = MissileMode.Fragmentacao, title = "FRAGMENTAÇÃO", damage = 1.5f, area = 0.55f, cooldown = 1.1f,
                about = "Perto do alvo, cada míssil se abre em cinco pequenos, que procuram inimigos diferentes. Limpa grupos." },
            new Info { mode = MissileMode.Plasma, title = "PLASMA", damage = 1.6f, area = 0.9f, cooldown = 1.15f,
                about = "A explosão é fraca, mas deixa uma esfera que queima quem ficar dentro por 4 segundos." },
            new Info { mode = MissileMode.Supressao, title = "SUPRESSÃO", damage = 0.45f, area = 1.35f, cooldown = 0.85f,
                about = "Pouco dano e muita área. Paralisa os inimigos por 2,5 segundos e deixa os chefes mais lentos." }
        };

        public static Info Chosen => All[SaveSystem.Current.missileMode];
    }
}
