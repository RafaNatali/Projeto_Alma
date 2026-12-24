using UnityEngine;
using UnityEngine.SceneManagement;

namespace TesteFPS
{
    // O que passa de uma cena para a outra.
    public enum GameMode { Treino, Contrato, ContratoCurto }

    public static class GameSession
    {
        public const string MenuScene = "Menu";
        public const string GameScene = "TesteFPS";

        public static bool Tutorial { get; set; }
        // A cena do menu abre direto na base, na volta de um contrato.
        public static bool OpenBase { get; set; }
        public static GameMode Mode { get; private set; }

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
