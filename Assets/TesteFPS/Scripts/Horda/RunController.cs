using System;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Conduz um contrato do começo ao fim: relógio, chefes, vitória, morte e tela final.
    // No modo Treino ele se desliga e a arena funciona como sempre.
    [DefaultExecutionOrder(-30)]
    public class RunController : MonoBehaviour
    {
        public enum State { Preparando, EmCombate, Extraindo, Fim }

        public static RunController Instance { get; private set; }
        public static bool IsRunning => Instance != null;
        public static bool IsSafe => Instance != null && Instance.Current == State.Extraindo; // ninguém morre durante a extração

        public event Action<string, bool> OnNotice; // texto, urgente

        [Tooltip("Contrato de 20 minutos e o curto, de 5.")]
        [SerializeField] private RunDefinition fullContract;
        [SerializeField] private RunDefinition shortContract;
        [Tooltip("Os mesmos dois, na órbita.")]
        [SerializeField] private RunDefinition orbitFull, orbitShort;
        [Tooltip("Modo Incursão: o contrato e o objeto com os acampamentos e o alerta. O objeto fica desligado nos outros modos.")]
        [SerializeField] private RunDefinition incursionContract;
        [SerializeField] private GameObject incursion;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private WaveDirector waves;
        [SerializeField] private SoulOrbs souls;
        [SerializeField] private RunProgress progress;
        [SerializeField] private RunResultPanel result;
        [SerializeField] private RunCrate cratePrefab;
        [Tooltip("HUD do mecha: some na tela de resultado.")]
        [SerializeField] private Canvas hud;
        [Tooltip("O que só existe no treino, como o botão da arena. Some durante o contrato.")]
        [SerializeField] private GameObject[] trainingOnly;
        [SerializeField] private ContractArena arena;
        [Tooltip("Tempo entre o fim e a tela de resultado (s).")]
        [SerializeField] private float endDelay = 2.8f;

        public State Current { get; private set; }
        public float Elapsed { get; private set; }
        public float TimeLeft => Mathf.Max(0f, definition.duration - Elapsed);
        public bool IsFinalBoss => Elapsed >= definition.duration; // o relógio acabou: só falta o chefe, sem limite de tempo
        public RunDefinition Definition => definition;
        public float BossTime => Mathf.Max(0f, Elapsed - definition.duration);
        public string Title => definition.title;
        public Enemy Boss => waves.CurrentBoss;
        public WaveDirector Waves => waves;
        public List<RunCrate> Crates { get; } = new List<RunCrate>();
        public int Kills => spawner.Kills;
        public RunProgress Progress => progress;

        public HashSet<string> Downed { get; } = new HashSet<string>(); // nomes dos chefes derrubados
        public int Bounty { get; private set; }                         // pago só se o piloto morrer
        public List<Orders.Order> NewOrders { get; private set; } = new List<Orders.Order>();
        public int OpenedThreat { get; private set; } // nível de ameaça que esta vitória abriu
        public string ThreatPrize { get; private set; } = "";
        public RunLog Log => log;
        public int Payment => Mathf.RoundToInt((definition.payment + Threat.Now.pay) * Pay); // contrato, sem a carga

        private RunDefinition definition;
        public float Pay { get; private set; } = 1f; // parte do contrato que é paga
        private bool finalBossDead;
        private bool died, settled;
        private float endTimer;
        private RunLog log;

        private void Awake()
        {
            if (GameSession.Mode == GameMode.Treino)
            {
                gameObject.SetActive(false);
                return;
            }
            Instance = this;
            bool brief = GameSession.Mode == GameMode.ContratoCurto;
            definition = GameSession.InOrbit ? brief ? orbitShort : orbitFull : brief ? shortContract : fullContract;
            if (GameSession.InIncursion)
            {
                definition = incursionContract;
                incursion.SetActive(true);
            }
            RunStats.Reset();
            Enemy.FrozenUntil = Enemy.SlowUntil = 0f;
            foreach (GameObject item in trainingOnly) item.SetActive(false);
            arena.Show();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            log?.Close();
            RunStats.Reset();
        }

        private void OnEnable() => Enemy.OnAnyDamaged += Enemy_Damaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= Enemy_Damaged;

        private void Start()
        {
            spawner.BeginContract();
            waves.Begin(definition, spawner);
            log = new RunLog();
            Current = State.EmCombate;
            Notify(definition.title);
        }

        private void Update()
        {
            if (GameSession.IsLoading) return; // já está saindo da cena
            if (Current == State.EmCombate) UpdateCombat();
            else if (Current != State.Preparando && endTimer > 0f)
            {
                endTimer -= Time.deltaTime;
                if (endTimer <= 0f) ShowResult();
            }
        }

        private void UpdateCombat()
        {
            // A morte vem primeiro: morrer junto com o chefe é derrota.
            if (PlayerHealth.IsDead)
            {
                died = true;
                End(State.Fim);
                return;
            }

            Elapsed += Time.deltaTime;
            waves.Tick(Elapsed);
            log.Tick(this);
            if (finalBossDead) Extract();
        }

        private void Enemy_Damaged(EnemyHit hit)
        {
            log?.AddDamage(hit);
            if (hit.died && !IsFinalBoss && UnityEngine.Random.value < hit.enemy.SplitChance) waves.SpawnCopy(hit.enemy);
            RunDefinition.Boss boss = hit.died ? waves.BossKilled(hit.enemy) : null;
            if (boss == null) return;
            if (boss.final) finalBossDead = true;
            Downed.Add(hit.enemy.DisplayName);
            Bounty += boss.bounty;
            if (boss.dropsCrate) DropCrate(hit.enemy.transform.position, boss.bigCrate);
            EngramBag.Instance.BossKilled(hit.enemy, boss);
            if (boss.opensModuleSlot) progress.OpenModuleSlot();
            Notify("ALVO ABATIDO: " + hit.enemy.DisplayName + (boss.opensModuleSlot ? ". QUARTO MÓDULO LIBERADO" : ""));
        }

        // Caixa com carta grátis. big = duas escolhas, raras ou melhores.
        public void DropCrate(Vector3 position, bool big)
        {
            RunCrate crate = Instantiate(cratePrefab, position, Quaternion.identity);
            crate.IsBig = big;
            Crates.Add(crate);
            HordeSounds.Instance.crateAppears.Play(position);
        }

        public void BossArrived(Enemy boss)
        {
            Notify("ALVO PRIORITÁRIO: " + boss.DisplayName, true);
            if (waves.CurrentIsShadow) SaveSystem.Current.sawShadow = true;
            HordeSounds.Instance.bossArrives.Play();
            HordeVfx.Play(HordeVfx.Instance.bossArrives, boss.transform.position + Vector3.up * 0.1f, 1f, 2f);
        }

        // urgent: passa na frente dos outros avisos e usa a placa vermelha.
        public void Notify(string text, bool urgent = false) => OnNotice?.Invoke(text, urgent);

        // Saiu numa janela, antes de terminar: leva o que juntou e recebe só parte do contrato.
        public void ExtractEarly(float pay)
        {
            Pay = pay;
            Enemy.RemoveAll();
            Extract();
        }

        private void Extract()
        {
            Notify("EXTRAÇÃO AUTORIZADA");
            HordeSounds.Instance.extraction.Play();
            Enemy.RemoveAll(true); // o chefe ainda está caindo
            souls.PullAll();
            End(State.Extraindo);
        }

        private void End(State next)
        {
            Current = next;
            endTimer = endDelay;
            TesteAssets.Instance.InCombat = false;
        }

        public int Earned { get; private set; }  // foi para a carteira
        public int Balance => SaveSystem.Current.debt;

        // A fatura da morte, na medida deste contrato.
        public int DeathPrice(int cost) => Mathf.RoundToInt(cost * definition.deathScale * Economy.DeathDiscount);

        // Acerto de contas. Acontece uma vez só, antes da tela final, e já grava no disco.
        private void Settle()
        {
            settled = true;
            if (!died)
            {
                souls.CollectAll(); // o que ainda vinha de longe também conta
                EngramBag.Instance.CollectAll();
            }
            SaveData save = SaveSystem.Current;
            save.runs++;
            save.kills += Kills;
            save.bestTime = Mathf.Max(save.bestTime, Mathf.FloorToInt(Elapsed));
            save.pendingWelcome = true;
            save.lastEngrams = 0;
            if (died)
            {
                save.deaths++;
                save.debt += DeathPrice(Economy.DeathCost);
                Earned = Bounty;
                save.wallet += Earned;
                save.lastRun = LastRun.Morte;
            }
            else
            {
                Earned = Payment + progress.Neferium;
                save.wallet += Earned;
                save.engrams.AddRange(EngramBag.Instance.Items);
                save.lastEngrams = EngramBag.Instance.Items.Count;
                bool legendary = false;
                foreach (Engram engram in EngramBag.Instance.Items) if (engram.rarity == Rarity.Lendario) legendary = true;
                save.runsWithoutLegendary = legendary ? 0 : save.runsWithoutLegendary + 1;
                if (Pay >= 1f) save.wins++;
                if (Pay >= 1f && GameSession.Mode == GameMode.Contrato) 
                {
                    int before = save.threatMax;
                    ThreatPrize = Threat.Win(save);
                    if (save.threatMax > before) OpenedThreat = save.threatMax;
                }
                save.lastRun = Pay >= 1f ? LastRun.Vitoria : LastRun.Extracao;
            }
            NewOrders = Orders.Check(this, died);
            save.history.Insert(0, (died ? "ÓBITO" : Pay >= 1f ? "CUMPRIDO" : "EXTRAÇÃO") + "|" + RunResultPanel.Clock(Elapsed) + "|" + Kills + "|" + (died ? -DeathPrice(Economy.DeathCost) : Earned));
            if (save.history.Count > 8) save.history.RemoveAt(8);
            // Cortesia da Oficina: quem perde a primeira partida ainda assim conhece a troca de peças.
            if (save.runs == 1 && save.engrams.Count == 0) save.engrams.Add(new Engram { rarity = Rarity.Comum, forcePart = true });
            SaveSystem.Save();
        }

        // Sair pelo pause no meio do combate: não paga, não cobra e perde o que estava na mochila.
        // Se o contrato já tinha acabado, faz o acerto normal.
        public void Leave()
        {
            if (settled) return;
            if (Current != State.EmCombate || PlayerHealth.IsDead)
            {
                died = Current != State.Extraindo;
                Settle();
                return;
            }
            SaveData save = SaveSystem.Current;
            save.history.Insert(0, "ABANDONO|" + RunResultPanel.Clock(Elapsed) + "|" + Kills + "|0");
            if (save.history.Count > 8) save.history.RemoveAt(8);
            SaveSystem.Save();
        }

        // Fechar o jogo antes da tela final não pula a conta.
        private void OnApplicationQuit()
        {
            if (Current == State.Extraindo || Current == State.Fim || PlayerHealth.IsDead) Leave();
        }

        private void ShowResult()
        {
            Settle();
            log.Finish(this, died);
            Current = State.Fim;
            hud.enabled = false;
            if (died) HordeSounds.Instance.invoice.Play();
            result.Show(this, died);
        }
    }
}
