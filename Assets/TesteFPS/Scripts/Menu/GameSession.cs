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
        public static GameMode Mode { get; private set; }

        public static bool IsLoading { get; private set; }

        public static void Load(string scene, GameMode mode = GameMode.Treino, bool tutorial = false)
        {
            Mode = mode;
            Tutorial = tutorial;
            GameClock.Reset();
            AudioListener.pause = false;
            IsLoading = true;
            SceneManager.LoadSceneAsync(scene).completed += _ => IsLoading = false;
        }
    }
}
