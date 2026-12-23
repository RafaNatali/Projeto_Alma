using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Único lugar que mexe no Time.timeScale. Pause, cartas e tela final pedem para parar o tempo,
    // e ele só volta quando ninguém mais está pedindo. O hit stop nunca passa por cima deles.
    public static class GameClock
    {
        private static readonly HashSet<object> stoppers = new HashSet<object>();
        private static float slowMotion = 1f;

        public static bool IsStopped => stoppers.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            stoppers.Clear();
            slowMotion = 1f;
            Time.timeScale = 1f;
        }

        public static void Stop(object who)
        {
            stoppers.Add(who);
            Apply();
        }

        public static void Resume(object who)
        {
            stoppers.Remove(who);
            Apply();
        }

        // 1 = velocidade normal.
        public static void SetSlowMotion(float scale)
        {
            slowMotion = scale;
            Time.timeScale = IsStopped ? 0f : slowMotion;
        }

        // Com o tempo parado, o cursor fica livre e os comandos do mecha não passam.
        private static void Apply()
        {
            Time.timeScale = IsStopped ? 0f : slowMotion;
            if (MenuKit.Instance == null) return;
            MenuKit.Instance.Input.SetGameplayEnabled(!IsStopped);
            ViewModeController.SetCursor(!IsStopped);
        }
    }
}
