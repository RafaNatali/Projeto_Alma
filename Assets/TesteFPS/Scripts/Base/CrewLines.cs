using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Escolhe a fala da volta à base. As falas ficam em UI/Textos/Falas.txt, uma por linha: CHAVE|QUEM FALA|texto.
    public class CrewLines
    {
        public struct Line
        {
            public string speaker, text;
        }

        private readonly Dictionary<string, List<Line>> lines = new Dictionary<string, List<Line>>();

        public CrewLines(string content)
        {
            foreach (string row in content.Split('\n'))
            {
                string[] fields = row.Trim().Split('|');
                if (fields.Length < 3 || row.StartsWith("#")) continue;
                if (!lines.ContainsKey(fields[0])) lines.Add(fields[0], new List<Line>());
                lines[fields[0]].Add(new Line { speaker = fields[1], text = fields[2] });
            }
        }

        // Uma fala por volta, da mais importante para a mais comum.
        public Line Welcome(SaveData save)
        {
            save.pendingWelcome = false;
            if (save.runs == 0) return Pick("PRIMEIRA_VEZ", save);
            if (save.lastRun == LastRun.Morte && save.runs == 1 && save.engrams.Count > 0) return Pick("CORTESIA", save);
            if (save.lastEngrams > 0 && !save.freePartUsed) return Pick("PRIMEIRO_ENGRAMA", save);
            if (save.sawShadow && !save.commentedShadow)
            {
                save.commentedShadow = true;
                return Pick("SOMBRA", save);
            }
            if (save.lastRun == LastRun.Morte && Economy.LegendaryBlocked && Random.value < 0.5f) return Pick("DIVIDA_ALTA", save);
            if (save.lastRun == LastRun.Morte) return Pick("MORTE", save);
            if (CrossedMilestone(save)) return Pick(save.milestone == 4 ? "QUITADA" : "MARCO", save);
            if (save.lastEngrams > 0 && Random.value < 0.6f) return Pick("ENGRAMA", save);
            if (save.lastRun == LastRun.Extracao && save.lastEngrams == 0 && Random.value < 0.5f) return Pick("SEM_ENGRAMA", save);
            string key = save.lastRun == LastRun.Vitoria ? "VITORIA" : save.lastRun == LastRun.Extracao ? "EXTRACAO" : "COMUM";
            return Pick(Random.value < 0.75f ? key : "COMUM", save);
        }

        // A dívida passou de 25%, 50%, 75% ou 100% paga e ninguém comentou ainda?
        public static bool CrossedMilestone(SaveData save)
        {
            int reached = Mathf.Min(4, Mathf.FloorToInt(Economy.PaidFraction * 4f));
            if (reached <= save.milestone) return false;
            save.milestone = reached;
            return true;
        }

        public Line Pick(string key, SaveData save)
        {
            List<Line> options = lines[key].FindAll(line => !save.lastLines.Contains(line.text));
            if (options.Count == 0) options = lines[key];
            Line chosen = options[Random.Range(0, options.Count)];
            save.lastLines.Add(chosen.text);
            if (save.lastLines.Count > 6) save.lastLines.RemoveAt(0);
            return chosen;
        }
    }
}
