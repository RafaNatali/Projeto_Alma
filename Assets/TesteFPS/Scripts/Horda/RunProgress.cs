using System;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Neferium, nível e build da partida.
    public class RunProgress : MonoBehaviour
    {
        public class Owned
        {
            public UpgradeData data;
            public int level;    // conta as partes inteiras: mais um míssil, mais um alvo
            public float power;  // soma da força das cartas: vale para os bônus numéricos
            public bool evolved;
            public string Title => evolved ? data.evolvedTitle : data.title;
            public Sprite Icon => evolved && data.evolvedIcon != null ? data.evolvedIcon : data.icon;
        }

        [SerializeField] private SoulOrbs souls;
        [SerializeField] private UpgradeData[] pool;
        [Tooltip("Rifle e mísseis: a partida já começa com eles no nível 1.")]
        [SerializeField] private UpgradeData[] startingWeapons;
        [Tooltip("Módulos automáticos que cabem na build. O quarto abre ao vencer o Bastião.")]
        [SerializeField] private int moduleSlots = 3;
        [SerializeField] private int systemSlots = 4;
        [SerializeField] private int protocolSlots = 3;
        [Tooltip("Nesta escolha aparece um módulo com certeza, se ainda não houver nenhum.")]
        [SerializeField] private int moduleByChoice = 3;
        [Tooltip("Com a build completa, cada nível dá este bônus de dano, sem limite.")]
        [SerializeField] private float overloadPerLevel = 0.02f;
        [Tooltip("Semente do sorteio das cartas. 0 = cada partida é diferente.")]
        [SerializeField] private int seed;

        [Tooltip("Coletor no nível máximo: puxa tudo a cada tanto (s).")]
        [SerializeField] private float magnetEvery = 45f;
        private float magnetTimer;

        public event Action OnChanged;            // a build mudou
        public event Action<Owned> OnEvolved;

        public int Neferium { get; private set; } // tudo o que foi sugado; subir de nível não gasta
        public int Level { get; private set; } = 1;
        public float LevelProgress => experience / (float)Cost;
        public int PendingChoices { get; private set; }
        public bool NextIsCrate => crates.Count > 0;
        public IReadOnlyList<Owned> Upgrades => owned;
        public int Overload { get; private set; }
        public float NeferiumScale { get; set; } = 1f; // terminal de risco
        public int PendingDeposits { get; private set; } // jazidas esperando a escolha do bônus
        public bool CanBan { get; private set; } = true;

        private int Cost => RunController.Instance.Definition.CostOf(Level);
        private readonly List<Owned> owned = new List<Owned>();
        private readonly HashSet<UpgradeKind> banned = new HashSet<UpgradeKind>();
        private readonly Queue<Rarity> crates = new Queue<Rarity>(); // raridade mínima de cada caixa aberta
        private int experience;
        private float fraction; // resto do Neferium que ainda não deu 1
        private int choicesMade;
        private int extraModuleSlots;
        private float bonusDamage, bonusHealth, bonusLuck; // jazidas
        private UpgradeRoller roller;
        private Loadout loadout;

        private void Awake()
        {
            roller = new UpgradeRoller(seed);
            loadout = Loadout.Equipped;
            foreach (UpgradeData weapon in startingWeapons) owned.Add(new Owned { data = weapon, level = 1 });
        }

        // As peças do mecha valem desde o primeiro segundo.
        private void Start()
        {
            ApplyAll();
            if (Economy.StartsWithCrate) AddCrate(); // vantagem de quem já pagou 25% da dívida
            PlayerHealth.Instance.Heal(9999f);
            PlayerEnergy.Instance.Refill();
        }

        // Neferium que não vem de alma: conta no pagamento, não na experiência.
        public void AddCargo(int value) => Neferium += value;

        private void OnEnable() => souls.OnCollected += AddNeferium;
        private void OnDisable() => souls.OnCollected -= AddNeferium;

        // Coletor no nível máximo: puxa todas as almas de tempos em tempos.
        private void Update()
        {
            Owned magnet = Find(UpgradeKind.Coletor);
            if (magnet == null || magnet.level < magnet.data.maxLevel) return;
            magnetTimer += Time.deltaTime;
            if (magnetTimer < magnetEvery) return;
            magnetTimer = 0f;
            souls.PullNow();
        }

        public void AddNeferium(int value)
        {
            fraction += value * NeferiumScale;
            int gained = Mathf.FloorToInt(fraction);
            fraction -= gained;
            Neferium += gained;
            experience += gained;
            while (experience >= Cost)
            {
                experience -= Cost;
                Level++;
                PlayerHealth.Instance.Heal(RunController.Instance.Definition.healOnLevel);
                PendingChoices++;
            }
        }

        // minimum: pior raridade que pode sair. choices: quantas escolhas a caixa dá.
        public void AddCrate(Rarity minimum = Rarity.Incomum, int choices = 1)
        {
            for (int i = 0; i < choices; i++) crates.Enqueue(minimum);
            PendingChoices += choices;
        }

        public void OpenModuleSlot() => extraModuleSlots++;

        public void AddDeposit() => PendingDeposits++;

        // Prêmio das jazidas.
        public void AddBonus(float damage, float health, float luck)
        {
            PendingDeposits--;
            AddPermanent(damage, health, luck);
        }

        // Vale até o fim do contrato.
        public void AddPermanent(float damage, float health, float luck = 0f)
        {
            bonusDamage += damage;
            bonusHealth += health;
            bonusLuck += luck;
            ApplyAll();
            if (health > 0f) PlayerHealth.Instance.Heal(health);
        }

        // Chamado a cada acerto: laço simples, sem criar lixo na memória.
        public Owned Find(UpgradeKind kind)
        {
            foreach (Owned item in owned) if (item.data.kind == kind) return item;
            return null;
        }

        public bool Has(UpgradeKind kind) => Find(kind) != null;

        public int LevelOf(UpgradeKind kind)
        {
            Owned item = Find(kind);
            return item == null ? 0 : item.level;
        }

        public int Evolutions => owned.FindAll(item => item.evolved).Count;

        public int Count(UpgradeCategory category)
        {
            int count = 0;
            foreach (Owned item in owned) if (item.data.category == category) count++;
            return count;
        }

        public int SlotsOf(UpgradeCategory category) =>
            category == UpgradeCategory.Modulo ? moduleSlots + extraModuleSlots : category == UpgradeCategory.Sistema ? systemSlots : category == UpgradeCategory.Protocolo ? protocolSlots : 99;

        // Arma no nível máximo, com o sistema par na build e ainda não evoluída.
        public bool CanEvolve(Owned item) => item.data.CanEvolve && !item.evolved && item.level >= item.data.maxLevel && Has(item.data.partner.kind);

        // Até 3 cartas diferentes. Lista vazia = build completa.
        public List<UpgradeCard> Draw()
        {
            // Caixa com evolução pronta: a carta é ela.
            if (NextIsCrate)
            {
                List<UpgradeCard> evolutions = new List<UpgradeCard>();
                foreach (Owned item in owned)
                    if (CanEvolve(item) && evolutions.Count < 3) evolutions.Add(new UpgradeCard { data = item.data, rarity = Rarity.Lendario, evolution = true });
                if (evolutions.Count > 0) return evolutions;
            }

            List<UpgradeData> options = new List<UpgradeData>(), protocols = new List<UpgradeData>(), modules = new List<UpgradeData>();
            foreach (UpgradeData data in pool)
            {
                Owned item = Find(data.kind);
                if (banned.Contains(data.kind) || (item == null ? Count(data.category) >= SlotsOf(data.category) : item.level >= data.maxLevel)) continue;
                if (data.category == UpgradeCategory.Protocolo) protocols.Add(data);
                else options.Add(data);
                if (data.category == UpgradeCategory.Modulo) modules.Add(data);
            }

            bool force = Count(UpgradeCategory.Modulo) == 0 && choicesMade + 1 >= moduleByChoice && modules.Count > 0;
            UpgradeData forced = force ? modules[UnityEngine.Random.Range(0, modules.Count)] : null;
            RunController run = RunController.Instance;
            return roller.Roll(options, protocols, forced, 3, run.Definition.RarityAt(run.Elapsed), RunStats.Luck, NextIsCrate ? crates.Peek() : Rarity.Comum, WeightOf);
        }

        // O que o jogador já tem aparece mais. O sistema que falta para evoluir uma arma, mais ainda.
        private float WeightOf(UpgradeData data)
        {
            float weight = data.weight;
            if (Has(data.kind)) return weight * 2f;
            foreach (Owned item in owned) if (item.data.CanEvolve && item.data.partner.kind == data.kind) return weight * 3f;
            return weight;
        }

        // Uma vez por partida: a carta nunca mais aparece.
        public void Ban(UpgradeCard card)
        {
            CanBan = false;
            banned.Add(card.data.kind);
        }

        public void Recalculate() => ApplyAll(); // um powerup começou ou acabou

        public void Choose(UpgradeCard card)
        {
            Owned item = Find(card.data.kind);
            if (item == null) owned.Add(item = new Owned { data = card.data });
            if (card.evolution) item.evolved = true;
            else
            {
                item.level++;
                item.power += card.power;
            }
            ApplyAll();
            if (card.data.kind == UpgradeKind.Blindagem) PlayerHealth.Instance.Heal(card.data.amount * card.power);
            FinishChoice();
            if (card.evolution) OnEvolved?.Invoke(item);
        }

        // Build completa: dano extra em vez de carta.
        public void AddOverload()
        {
            Overload++;
            ApplyAll();
            FinishChoice();
        }

        public void FinishChoice()
        {
            PendingChoices--;
            choicesMade++;
            if (crates.Count > 0) crates.Dequeue();
        }

        // Recalcula tudo do zero: nenhum bônus se soma duas vezes por engano.
        private void ApplyAll()
        {
            RunStats.Reset();
            float damage = 1f + bonusDamage + Overload * overloadPerLevel;
            foreach (Owned item in owned)
            {
                float a = item.data.amount * item.power;
                float b = item.data.amount2 * item.power;
                switch (item.data.kind)
                {
                    case UpgradeKind.Calibre: damage *= 1f + a; break;
                    case UpgradeKind.Cadencia: RunStats.FireInterval = Mathf.Pow(1f - item.data.amount, item.power); break;
                    case UpgradeKind.Radiador: RunStats.HeatPerShot = Mathf.Max(0.2f, 1f - a); RunStats.Cooling = 1f + b; break;
                    case UpgradeKind.Ogiva: RunStats.BlastRadius = 1f + a; break;
                    case UpgradeKind.Capacitor: RunStats.ExtraEnergy = a; RunStats.EnergyRegen = 1f + b; break;
                    case UpgradeKind.Optica: RunStats.CritChance = a; break;
                    case UpgradeKind.Propulsor: RunStats.Speed = 1f + a; RunStats.Fuel = 1f + b; break;
                    case UpgradeKind.Coletor: RunStats.SoulRange = 1f + a; break;
                    case UpgradeKind.Blindagem: RunStats.ExtraHealth += a; break;
                    case UpgradeKind.Rifle:
                        RunStats.RifleDamage = 1f + a;
                        RunStats.Pierce = RiflePierce(item.level);
                        RunStats.Furnace = item.evolved;
                        break;
                    case UpgradeKind.Misseis:
                        RunStats.MissileDamage = 1f + a;
                        RunStats.ExtraLocks = MissileLocks(item.level);
                        RunStats.MissileCost = 8f / (8f + RunStats.ExtraLocks); // a salva cheia custa a mesma energia de sempre
                        RunStats.Swarm = item.evolved;
                        break;
                    case UpgradeKind.TravaDupla: RunStats.MissilesPerLock = 2; break;
                    case UpgradeKind.SemTrava: RunStats.NoOverheat = true; break;
                    case UpgradeKind.MargemDeRisco: damage *= 1.25f; break;
                    case UpgradeKind.Horizonte: RunStats.ModuleReach = 1.5f; RunStats.ModuleInterval = 1.15f; break;
                }
            }
            RunStats.Damage = damage;
            RunStats.ExtraHealth += bonusHealth;
            RunStats.Luck += bonusLuck;
            loadout.Apply();
            PilotUpgrades.Apply();
            if (PowerupEffects.Instance != null) PowerupEffects.Instance.ModifyStats();
            Player.Instance.SpeedScale = RunStats.Speed;
            Player.Instance.FuelScale = RunStats.Fuel;
            PlayerHealth.Instance.HealthScale = Has(UpgradeKind.MargemDeRisco) ? 0.75f : 1f;
            OnChanged?.Invoke();
        }

        private static int RiflePierce(int level) => level >= 5 ? 2 : level >= 3 ? 1 : 0;
        private static int MissileLocks(int level) => level >= 4 ? 4 : level >= 2 ? 2 : 0;

        // Texto "antes → depois" da carta.
        public string Preview(UpgradeCard card)
        {
            UpgradeData data = card.data;
            if (card.evolution || data.category == UpgradeCategory.Protocolo) return "";
            Owned item = Find(data.kind);
            int level = item == null ? 0 : item.level, nextLevel = level + 1;
            float now = item == null ? 0f : item.power, next = now + card.power;
            float a = data.amount, b = data.amount2;
            switch (data.kind)
            {
                case UpgradeKind.Calibre: return Change("Dano", Percent(a * now), Percent(a * next));
                case UpgradeKind.Cadencia: return Change("Intervalo", Percent(Mathf.Pow(1f - a, now) - 1f), Percent(Mathf.Pow(1f - a, next) - 1f));
                case UpgradeKind.Radiador: return Change("Calor por tiro", Percent(-a * now), Percent(-a * next)) + "\n" + Change("Resfriamento", Percent(b * now), Percent(b * next));
                case UpgradeKind.Ogiva: return Change("Área", Percent(a * now), Percent(a * next));
                case UpgradeKind.Capacitor: return Change("Energia", "+" + Number(a * now), "+" + Number(a * next)) + "\n" + Change("Recarga", Percent(b * now), Percent(b * next));
                case UpgradeKind.Optica: return Change("Chance de crítico", Percent(a * now), Percent(a * next));
                case UpgradeKind.Propulsor: return Change("Velocidade", Percent(a * now), Percent(a * next)) + "\n" + Change("Combustível", Percent(b * now), Percent(b * next));
                case UpgradeKind.Coletor: return Change("Alcance", Percent(a * now), Percent(a * next));
                case UpgradeKind.Blindagem: return Change("Vida máxima", "+" + Number(a * now), "+" + Number(a * next));
                case UpgradeKind.Rifle: return Change("Dano", Percent(a * now), Percent(a * next)) + "\n" + Change("Atravessa", Number(RiflePierce(level)), Number(RiflePierce(nextLevel)));
                case UpgradeKind.Misseis: return Change("Dano", Percent(a * now), Percent(a * next)) + "\n" + Change("Mísseis", Number(8 + MissileLocks(level)), Number(8 + MissileLocks(nextLevel)));
                default:
                    WeaponModule module = WeaponModule.Of(data.kind);
                    return module == null ? "" : module.Preview(level, now, nextLevel, next);
            }
        }

        public static string Change(string label, string before, string after) => before == after || before == "0" || before == "0%" || before == "+0" ? label + "  " + after : label + "  " + before + " > " + after;
        public static string Number(float value) => Mathf.RoundToInt(value).ToString();
        private static string Percent(float value) => (value > 0f ? "+" : "") + Mathf.RoundToInt(value * 100f) + "%";
    }
}
