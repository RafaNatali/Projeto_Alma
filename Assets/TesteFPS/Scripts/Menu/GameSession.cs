using UnityEngine;
using UnityEngine.SceneManagement;

namespace TesteFPS
{
    // O que passa de uma cena para a outra.
    public static class GameSession
    {
        public const string MenuScene = "Menu";
        public const string GameScene = "TesteFPS";

        public static bool Tutorial { get; set; }

        public static void Load(string scene, bool tutorial = false)
        {
            Tutorial = tutorial;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadSceneAsync(scene);
        }
    }
}
