using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace TesteFPS
{
    // Registro de cada partida em CSV, para ajustar o ritmo com números de verdade.
    // Fica em Application.persistentDataPath/Partidas. Nada sai do computador.
    public class RunLog
    {
        private const float Interval = 10f;
        private readonly StreamWriter file;
        private readonly float[] damage = new float[Enum.GetValues(typeof(DamageSource)).Length];
        private float next;
        private int frames;
        private float frameTime;

        public RunLog()
        {
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "Partidas");
                Directory.CreateDirectory(folder);
                file = new StreamWriter(Path.Combine(folder, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".csv"), false, Encoding.UTF8) { AutoFlush = true };
                file.WriteLine("tempo;vivos;abates;nivel;neferium;vida;fps");
            }
            catch (Exception error) // disco cheio ou pasta bloqueada não pode parar o jogo
            {
                Debug.LogWarning("Sem registro da partida: " + error.Message);
            }
        }

        public void AddDamage(EnemyHit hit) => damage[(int)hit.source] += hit.dealt;

        // Dano de cada fonte, da maior para a menor. A tela final mostra.
        public List<KeyValuePair<DamageSource, float>> Ranking()
        {
            List<KeyValuePair<DamageSource, float>> list = new List<KeyValuePair<DamageSource, float>>();
            for (int i = 0; i < damage.Length; i++) if (damage[i] > 0f) list.Add(new KeyValuePair<DamageSource, float>((DamageSource)i, damage[i]));
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            return list;
        }

        public void Tick(RunController run)
        {
            frames++;
            frameTime += Time.unscaledDeltaTime;
            if (file == null || run.Elapsed < next) return;
            next += Interval;
            WriteState(run);
            frames = 0;
            frameTime = 0f;
        }

        public void Finish(RunController run, bool died)
        {
            if (file == null) return;
            WriteState(run);
            Write("resultado;" + (died ? "morte" : "extracao"));
            foreach (RunProgress.Owned owned in run.Progress.Upgrades) Write("upgrade;" + owned.data.title + ";" + owned.level);
            for (int i = 0; i < damage.Length; i++) if (damage[i] > 0f) Write("dano;" + (DamageSource)i + ";" + Mathf.RoundToInt(damage[i]));
            Close();
        }

        public void Close() => file?.Dispose();

        private void Write(string line)
        {
            try { file.WriteLine(line); }
            catch (Exception error) { Debug.LogWarning("Registro da partida falhou: " + error.Message); }
        }

        private void WriteState(RunController run)
        {
            float fps = frameTime > 0f ? frames / frameTime : 0f;
            Write(string.Format(CultureInfo.InvariantCulture, "{0:0};{1};{2};{3};{4};{5:0};{6:0}",
                run.Elapsed, Enemy.Active.Count, run.Kills, run.Progress.Level, run.Progress.Neferium, PlayerHealth.Instance.Current, fps));
        }
    }
}
