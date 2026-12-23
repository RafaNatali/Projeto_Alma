using System;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Neferium, nível e upgrades da partida.
    public class RunProgress : MonoBehaviour
    {
        public class Owned
        {
            public UpgradeData data;
            public int level;    // conta as partes inteiras: mais um míssil, mais um alvo
            public float power;  // soma da força das cartas: vale para os bônus numéricos
        }

        [SerializeField] private SoulOrbs souls;
        [SerializeField] private UpgradeData[] pool;
        [Tooltip("Nesta escolha a torreta aparece com certeza, se ainda não apareceu.")]
        [SerializeField] private int turretByChoice = 3;
        [Tooltip("0 = sorteio diferente a cada partida. Outro número repete sempre o mesmo, para testes.")]
        [SerializeField] private int seed;

        public int Neferium { get; private set; } // tudo o que foi sugado; subir de nível não gasta
        public int Level { get; private set; } = 1;
        public float LevelProgress => experience / (float)Cost;
        public int PendingChoices { get; private set; }
        public bool NextIsCrate => pendingCrates > 0;
        public IReadOnlyList<Owned> Upgrades => owned;

        private int Cost => RunController.Instance.Definition.costPerLevel * Level;
        private readonly List<Owned> owned = new List<Owned>();
        private int experience;
        private int pendingCrates;
        private int choicesMade;
        private bool turretSeen, turretOffered;
        private UpgradeRoller roller;

        private void Awake() => roller = new UpgradeRoller(seed);

        private void OnEnable() => souls.OnCollected += AddNeferium;
        private void OnDisable() => souls.OnCollected -= AddNeferium;

        public void AddNeferium(int value)
        {
            Neferium += value;
            experience += value;
            while (experience >= Cost)
            {
                experience -= Cost;
                Level++;
                PendingChoices++;
            }
        }

        public void AddCrate()
        {
            pendingCrates++;
            PendingChoices++;
        }

        public Owned Find(UpgradeKind kind) => owned.Find(item => item.data.kind == kind);

        public int LevelOf(UpgradeKind kind)
        {
            Owned item = Find(kind);
            return item == null ? 0 : item.level;
        }

        // Até 3 cartas diferentes. Lista vazia = tudo no máximo.
        public List<UpgradeCard> Draw()
        {
            List<UpgradeData> options = new List<UpgradeData>();
            foreach (UpgradeData data in pool) if (LevelOf(data.kind) < data.maxLevel) options.Add(data);

            UpgradeData turret = options.Find(data => data.kind == UpgradeKind.Torreta);
            bool force = !turretSeen && choicesMade + 1 >= turretByChoice;
            List<UpgradeCard> cards = roller.Roll(options, force ? turret : null, 3);
            turretOffered = cards.Exists(card => card.data.kind == UpgradeKind.Torreta);
            return cards;
        }

        public void Choose(UpgradeCard card)
        {
            Owned item = Find(card.data.kind);
            if (item == null) owned.Add(item = new Owned { data = card.data });
            item.level++;
            item.power += card.power;
            ApplyAll();
            if (card.data.kind == UpgradeKind.Blindagem) PlayerHealth.Instance.Heal(card.data.amount * card.power);
            FinishChoice();
        }

        public void FinishChoice()
        {
            turretSeen |= turretOffered; // só depois de escolher: trocar as cartas não tira a torreta garantida
            PendingChoices--;
            choicesMade++;
            if (pendingCrates > 0) pendingCrates--;
        }

        // Recalcula tudo do zero: nenhum bônus se soma duas vezes por engano.
        private void ApplyAll()
        {
            RunStats.Reset();
            foreach (Owned item in owned)
            {
                float a = item.data.amount * item.power;
                float b = item.data.amount2 * item.power;
                switch (item.data.kind)
                {
                    case UpgradeKind.Calibre: RunStats.Damage = 1f + a; break;
                    case UpgradeKind.Cadencia: RunStats.FireInterval = Mathf.Pow(1f - item.data.amount, item.power); break;
                    case UpgradeKind.Radiador: RunStats.HeatPerShot = 1f - a; RunStats.Cooling = 1f + b; break;
                    case UpgradeKind.Perfuracao: RunStats.Pierce = Mathf.RoundToInt(item.data.amount * item.level); break;
                    case UpgradeKind.Marcacao: RunStats.ExtraLocks = Mathf.RoundToInt(item.data.amount * item.level); RunStats.LockInterval = Mathf.Pow(1f - item.data.amount2, item.power); RunStats.MissileCost = 8f / (8f + RunStats.ExtraLocks); break; // a salva cheia custa a mesma energia de sempre
                    case UpgradeKind.Ogiva: RunStats.BlastRadius = 1f + a; break;
                    case UpgradeKind.Capacitor: RunStats.ExtraEnergy = a; RunStats.EnergyRegen = 1f + b; break;
                    case UpgradeKind.Propulsor: RunStats.Speed = 1f + a; RunStats.Fuel = 1f + b; break;
                    case UpgradeKind.Coletor: RunStats.SoulRange = 1f + a; break;
                    case UpgradeKind.Blindagem: RunStats.ExtraHealth = a; break;
                }
            }
            Player.Instance.SpeedScale = RunStats.Speed;
            Player.Instance.FuelScale = RunStats.Fuel;
        }

        // Texto "antes → depois" da carta.
        public string Preview(UpgradeCard card)
        {
            UpgradeData data = card.data;
            Owned item = Find(data.kind);
            int level = item == null ? 0 : item.level, nextLevel = level + 1;
            float now = item == null ? 0f : item.power, next = now + card.power;
            float a = data.amount, b = data.amount2;
            switch (data.kind)
            {
                case UpgradeKind.Calibre: return Change("Dano", Percent(a * now), Percent(a * next));
                case UpgradeKind.Cadencia: return Change("Intervalo", Percent(Mathf.Pow(1f - a, now) - 1f), Percent(Mathf.Pow(1f - a, next) - 1f));
                case UpgradeKind.Radiador: return Change("Calor por tiro", Percent(-a * now), Percent(-a * next)) + "\n" + Change("Resfriamento", Percent(b * now), Percent(b * next));
                case UpgradeKind.Perfuracao: return Change("Atravessa", Number(a * level), Number(a * nextLevel));
                case UpgradeKind.Marcacao: return Change("Mísseis extras", Number(a * level), Number(a * nextLevel)) + "\n" + Change("Tempo de marca", Percent(Mathf.Pow(1f - b, now) - 1f), Percent(Mathf.Pow(1f - b, next) - 1f));
                case UpgradeKind.Ogiva: return Change("Área", Percent(a * now), Percent(a * next));
                case UpgradeKind.Capacitor: return Change("Energia", "+" + Number(a * now), "+" + Number(a * next)) + "\n" + Change("Recarga", Percent(b * now), Percent(b * next));
                case UpgradeKind.Propulsor: return Change("Velocidade", Percent(a * now), Percent(a * next)) + "\n" + Change("Combustível", Percent(b * now), Percent(b * next));
                case UpgradeKind.Coletor: return Change("Alcance", Percent(a * now), Percent(a * next));
                case UpgradeKind.Blindagem: return Change("Vida máxima", "+" + Number(a * now), "+" + Number(a * next));
                case UpgradeKind.Torreta: return Change("Dano", Number(AutoTurret.DamageAt(now)), Number(AutoTurret.DamageAt(next))) + "\n" + Change("Alvos", Number(AutoTurret.TargetsAt(level)), Number(AutoTurret.TargetsAt(nextLevel)));
                default: return "";
            }
        }

        private static string Change(string label, string before, string after) => before == after ? label + "  " + after : label + "  " + before + " > " + after;
        private static string Number(float value) => Mathf.RoundToInt(value).ToString();
        private static string Percent(float value) => (value > 0f ? "+" : "") + Mathf.RoundToInt(value * 100f) + "%";
    }
}
