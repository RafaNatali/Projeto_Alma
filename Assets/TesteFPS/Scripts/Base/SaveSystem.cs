using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TesteFPS
{
    public enum LastRun { Nenhuma, Vitoria, Extracao, Morte }

    // Tudo o que sobrevive ao fechar o jogo.
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int wallet;                       // Neferium na carteira
        public int debt = Economy.StartingDebt;
        public int paid;                         // total já abatido
        public int nextUid = 1;
        public List<Engram> engrams = new List<Engram>();
        public List<ItemInstance> items = new List<ItemInstance>();
        public int equippedWeapon;               // uid. 0 = rifle padrão
        public int[] equippedParts = new int[4]; // uid por espaço. 0 = peça padrão
        public int[] pilot = new int[PilotUpgrades.Count]; // nível de cada melhoria permanente
        public bool freePartUsed;                // a primeira peça sai de graça
        public int runsWithoutLegendary;
        public int runs, wins, deaths, kills, bestTime;
        public LastRun lastRun;
        public int lastEngrams;                  // quantos vieram na última volta
        public bool sawShadow, commentedShadow;
        public int hintsSeen; // um bit por dica do primeiro contrato
        public int milestone;                    // último marco da dívida atingido: 0 a 4. Vale para as vantagens da Ponte
        public bool pendingWelcome = true;       // ainda não falaram desta volta
        public bool debtCleared;                 // já quitou uma vez e recebeu o prêmio
        public int missileMode;                  // habilidade dos mísseis escolhida: MissileMode
        public int threat, threatMax, threatPaid; // ameaça escolhida, a maior aberta e a maior já premiada
        public List<string> orders = new List<string>(); // ordens cumpridas
        public int familyWins;                   // um bit por tipo de arma com que já venceu
        public bool tutorialDone;
        public List<string> lastLines = new List<string>();
        public List<string> history = new List<string>();

        public ItemInstance Find(int uid) => uid == 0 ? null : items.Find(item => item.uid == uid);
        public ItemInstance Weapon => Find(equippedWeapon);
        public ItemInstance Part(PartSlot slot) => Find(equippedParts[(int)slot]);
        public bool IsEquipped(ItemInstance item) => item.uid == equippedWeapon || Array.IndexOf(equippedParts, item.uid) >= 0;
    }

    // Um arquivo JSON com cópia de segurança. Grava num temporário e troca, para uma queda de luz não estragar os dois.
    public static class SaveSystem
    {
        // Os testes automáticos trocam a pasta para não mexer no jogo salvo de verdade.
        public static string Folder { get; set; }

        private static string FilePath => Path.Combine(string.IsNullOrEmpty(Folder) ? Application.persistentDataPath : Folder, "alma_teste.json");
        private static string BackupPath => FilePath + ".bak";

        public static bool Failed { get; private set; } // a última gravação não funcionou: a base avisa
        private static SaveData current;
        public static SaveData Current
        {
            get
            {
                if (current == null) Load();
                return current;
            }
        }

        // O editor pode não recarregar os scripts entre um Play e outro.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            Folder = null;
        }

        public static void Load()
        {
            current = Read(FilePath) ?? Read(BackupPath);
            if (current == null)
            {
                current = new SaveData();
                KeepUnreadable();
            }
            if (current.pilot == null) current.pilot = new int[PilotUpgrades.Count];
            if (current.orders == null) current.orders = new List<string>();
            current.items.RemoveAll(item => !ItemCatalog.Instance.Exists(item));
            if (current.Weapon == null) current.equippedWeapon = 0;
            if (current.missileMode < 0 || current.missileMode >= MissileModes.All.Length) current.missileMode = 0;
            for (int i = 0; i < current.equippedParts.Length; i++)
                if (current.Find(current.equippedParts[i]) == null) current.equippedParts[i] = 0;
        }

        // O arquivo existe mas não abriu: guarda uma cópia antes que o jogo novo grave por cima.
        private static void KeepUnreadable()
        {
            try
            {
                foreach (string path in new[] { FilePath, BackupPath })
                    if (File.Exists(path)) File.Copy(path, path + ".ruim", true);
            }
            catch (Exception error)
            {
                Debug.LogWarning("Não deu para guardar o jogo salvo que não abriu: " + error.Message);
            }
        }

        private static SaveData Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null && data.version >= 1 && data.equippedParts != null && data.equippedParts.Length == 4 ? data : null;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Não deu para ler o jogo salvo (" + error.Message + "). Tentando a cópia.");
                return null;
            }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(Current, true));
                // A cópia só é trocada por um arquivo que ainda abre: um estragado nunca apaga a cópia boa.
                if (Read(FilePath) != null) File.Copy(FilePath, BackupPath, true);
                File.Copy(temporary, FilePath, true);
                File.Delete(temporary);
                Failed = false;
            }
            catch (IOException error)
            {
                Failed = true;
                Debug.LogWarning("Não deu para salvar: " + error.Message);
            }
            catch (UnauthorizedAccessException error)
            {
                Failed = true;
                Debug.LogWarning("Não deu para salvar: " + error.Message);
            }
        }

        public static void Erase()
        {
            current = new SaveData();
            Save();
        }
    }
}
