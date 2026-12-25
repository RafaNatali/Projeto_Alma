using System;
using UnityEngine;

namespace TesteFPS
{
    // Escolhas do jogador, salvas no computador. Sensibilidade, tremor e FOV são guardados em relação
    // ao valor do prefab: se o prefab mudar, o padrão do menu muda junto.
    public static class GameSettings
    {
        [Serializable]
        public class Data
        {
            // Controles
            public float mouse = 1f;
            public float gamepad = 1f;
            public bool invertY;
            public float vibration = 1f;
            public string bindings = ""; // teclas trocadas, no formato do Input System
            // Gráficos
            public int width;            // 0 = resolução do monitor
            public int height;
            public int windowMode;       // 0 = tela cheia sem borda, 1 = exclusiva, 2 = janela
            public int quality = 2;      // 0 = baixa, 1 = média, 2 = alta
            public bool vsync = true;
            public int fpsLimit;         // 0 = sem limite
            public bool showFps;         // medidor de quadros por segundo na tela
            public float film = 1f;      // grão, cores separadas e desfoque nas bordas
            // Efeitos de imagem (cada um pode ser desligado)
            public int mist = 2;         // névoa: 0 = desligada, 1 = leve, 2 = cheia
            public bool bloom = true;
            public bool halo = true;     // halo de filme
            public bool flare = true;    // reflexos de lente
            public bool contactShadows = true;
            public bool reflections = true;
            public bool bounceLight = true;
            public bool depthBlur = true;
            public bool motionBlur;
            // Áudio
            public float master = 1f;
            public float music = 1f;
            public float effects = 1f;
            // Jogabilidade
            public float fovTps;         // graus somados ao FOV do prefab
            public float shake = 1f;
            public float cameraEffects = 1f; // FOV do dash e clarões
            public bool aimAssist = true;
            public float numberSize = 1f;     // números de dano
            public bool fewerEffects;         // corta os efeitos repetidos da horda
            public bool altWarning;           // avisos do chão em magenta
        }

        private const string Key = "TesteFPS.Configuracoes";
        private static Data current;

        public static event Action OnChanged;

        public static Data Current
        {
            get
            {
                if (current == null) Load();
                return current;
            }
        }

        private static void Load()
        {
            current = new Data();
            try
            {
                JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key, "{}"), current);
            }
            catch (ArgumentException)
            {
                current = new Data(); // arquivo estragado: volta ao padrão
            }
        }

        // Chame depois de mudar qualquer valor de Current.
        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            OnChanged?.Invoke();
        }

        public static void ResetAll()
        {
            current = new Data();
            Save();
        }
    }
}
