using UnityEngine;
using UnityEngine.SceneManagement;

namespace TesteFPS
{
    // O que passa de uma cena para a outra.
    public enum GameMode { Treino, Contrato, ContratoCurto, Incursao } // novos sempre no fim
    public enum ContractPlace { Patio, Orbita } // onde o contrato acontece

    public static class GameSession
    {
        public const string MenuScene = "Menu";
        public const string GameScene = "TesteFPS";

        public static bool Tutorial { get; set; }
        // A cena do menu abre direto na base, na volta de um contrato.
        public static bool OpenBase { get; set; }
        public static GameMode Mode { get; private set; }
        // Escolhido na tela de contratos. Tentar de novo volta ao mesmo lugar.
        public static ContractPlace Place { get; set; }
        public static bool InOrbit => Mode != GameMode.Treino && Place == ContractPlace.Orbita;
        public static bool InIncursion => Mode == GameMode.Incursao;
        public static string PlaceCode => Mode == GameMode.Treino ? "T01" : InOrbit ? "O01" : "S01";
        public static string PlaceName => Mode == GameMode.Treino ? "TREINO" : InOrbit ? "ÓRBITA" : "PÁTIO";

        // Treino e tutorial usam sempre o rifle padrão, para testar com os valores de fábrica.
        public static bool InTraining => Mode == GameMode.Treino && SceneManager.GetActiveScene().name == GameScene;
        public static bool IsLoading { get; private set; }

        public static void Load(string scene, GameMode mode = GameMode.Treino, bool tutorial = false)
        {
            if (IsLoading) return; // dois cliques no mesmo botão
            Mode = mode;
            Tutorial = tutorial;
            GameClock.Reset();
            AudioListener.pause = false;
            IsLoading = true;
            SceneManager.LoadSceneAsync(scene).completed += _ => IsLoading = false;
        }
    }
}
