using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Cuida do que aparece no mapa durante o contrato: contêineres, lugares, janelas de extração e os dois momentos estranhos da Sombra.
    public class ArenaDirector : MonoBehaviour
    {
        public static ArenaDirector Instance { get; private set; }

        [SerializeField] private RunMusic music;
        [SerializeField] private SoulOrbs souls;
        [SerializeField] private LayerMask worldMask = 65; // Default + Ground
        [Tooltip("Metade do lado da área onde as coisas aparecem (m).")]
        [SerializeField] private float halfSize = 95f;

        [Header("Modelos")]
        [SerializeField] private SupplyContainer containerPrefab;
        [SerializeField] private ArenaPlace depositPrefab;
        [SerializeField] private ArenaPlace magnetPrefab;
        [SerializeField] private ArenaPlace terminalPrefab;
        [SerializeField] private ArenaPlace extractionPrefab;
        [Tooltip("A Sombra só olhando, sem lutar.")]
        [SerializeField] private GameObject silhouettePrefab;

        [Header("Tempos (s)")]
        [Tooltip("Um contêiner quebrado volta em outro lugar depois disto.")]
        [SerializeField] private float containerReturn = 20f;
        [Tooltip("Na luta final aparece um a cada tanto.")]
        [SerializeField] private float finalContainerEvery = 45f;
        [SerializeField] private float extractionWarning = 15f;
        [SerializeField] private float extractionOpen = 60f;
        [Tooltip("Distância do jogador em que a extração abre: mínima e máxima (m).")]
        [SerializeField] private Vector2 extractionDistance = new Vector2(30f, 70f);
        [Tooltip("Até que distância do jogador aparecem jazidas, coletores, terminais e contêineres novos (m).")]
        [SerializeField] private float placeDistance = 100f;
        [SerializeField] private float silhouetteTime = 5f;

        [Header("Céu da Sombra")]
        [SerializeField] private Light sun;
        [SerializeField] private Color darkSun = new Color(0.62f, 0.5f, 0.85f);
        [SerializeField, Range(0f, 1f)] private float darkIntensity = 0.55f;
        [SerializeField] private float darkenTime = 12f;

        public List<ArenaPlace> Places { get; } = new List<ArenaPlace>();
        // Verde só da extração: nenhuma outra coisa da arena usa esta cor.
        public static readonly Color ExtractionColor = new Color(0.25f, 1f, 0.45f);
        public ArenaPlace Extraction => extraction;
        public ArenaPlace Inside => Places.Find(place => place.PlayerInside); // onde o jogador está agora

        private RunController run;
        private RunDefinition contract;
        private int nextDeposit, nextMagnet, nextTerminal, nextWindow;
        private bool warned, delayed, sawSilhouette, darkened;
        private ArenaPlace extraction;
        private float finalTimer;

        // Luz normal guardada, para o céu poder clarear de novo.
        private Coroutine skyRoutine;
        private bool hasSky;
        private float skyDark; // 0 = normal, 1 = escuro
        private Material sky;
        private Color sunColor, fog, tint;
        private float sunIntensity, ambient, exposure;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            run = RunController.Instance;
            contract = run.Definition;
            for (int i = 0; i < contract.containers; i++) SpawnContainer(12f, i % 3 == 0 ? placeDistance : 999f); // parte sempre fica perto do começo
        }

        private void Update()
        {
            if (run.Current != RunController.State.EmCombate) return;
            float time = run.Elapsed;
            if (run.IsFinalBoss)
            {
                UpdateFinalFight();
                return;
            }
            if (IsDue(contract.depositTimes, ref nextDeposit, time)) AddPlace(depositPrefab, "JAZIDA DE NEFERIUM LOCALIZADA");
            if (IsDue(contract.magnetTimes, ref nextMagnet, time)) AddPlace(magnetPrefab, null);
            if (IsDue(contract.terminalTimes, ref nextTerminal, time)) AddPlace(terminalPrefab, "TERMINAL DE RISCO ATIVO");
            UpdateExtraction(time);

            if (!sawSilhouette && contract.silhouetteTime > 0f && time >= contract.silhouetteTime)
            {
                sawSilhouette = true;
                SaveSystem.Current.sawShadow = true; // a tripulação comenta na volta
                StartCoroutine(ShowSilhouette());
            }
            if (!darkened && contract.darkenTime > 0f && time >= contract.darkenTime)
            {
                darkened = true;
                StartCoroutine(Darken());
            }
        }

        private static bool IsDue(float[] times, ref int next, float time)
        {
            if (next >= times.Length || time < times[next]) return false;
            next++;
            return true;
        }

        // ---- Contêineres ----

        public void ContainerBroken()
        {
            if (!run.IsFinalBoss) StartCoroutine(ReturnContainer());
        }

        private IEnumerator ReturnContainer()
        {
            yield return new WaitForSeconds(containerReturn);
            if (!run.IsFinalBoss) SpawnContainer(35f, placeDistance);
        }

        private void SpawnContainer(float awayFromPlayer, float farthest)
        {
            if (FindSpot(awayFromPlayer, 2f, out Vector3 point, farthest)) Instantiate(containerPrefab, point, ZeroGravity.Active ? Random.rotation : Quaternion.Euler(0f, Random.value * 360f, 0f));
        }

        // Socorro: na luta final o mapa se esvazia e só vem um contêiner de tempos em tempos.
        private void UpdateFinalFight()
        {
            for (int i = Places.Count - 1; i >= 0; i--)
            {
                if (Places[i] == extraction)
                {
                    if (extraction.StaysOpen) continue; // o portal da Incursão não fecha
                    if (extraction.PlayerInside && extraction.TimeLeft > 0f) continue; // quem já está dentro termina
                    run.Notify("JANELA DE EXTRAÇÃO FECHADA", true);
                }
                RemovePlace(Places[i]);
            }
            if (nextWindow < contract.extractions.Length)
            {
                nextWindow = contract.extractions.Length;
                run.Notify("SEM EXTRAÇÃO: AGORA, SÓ VENCENDO", true);
            }
            if (contract.containers == 0) return;
            finalTimer += Time.deltaTime;
            if (finalTimer < finalContainerEvery) return;
            finalTimer = 0f;
            SpawnContainer(15f, 60f);
        }

        // ---- Lugares ----

        private ArenaPlace AddPlace(ArenaPlace prefab, string notice, float nearest = 25f, float farthest = 0f)
        {
            if (farthest <= 0f) farthest = placeDistance;
            if (!FindSpot(nearest, 5f, out Vector3 point, farthest) && !FindSpot(12f, 3f, out point)) return null;
            return AddPlaceAt(prefab, notice, point);
        }

        private ArenaPlace AddPlaceAt(ArenaPlace prefab, string notice, Vector3 point)
        {
            ArenaPlace place = Instantiate(prefab, point, Quaternion.identity);
            place.OnFilled += Place_Filled;
            Places.Add(place);
            if (notice != null) run.Notify(notice, place.Kind == PlaceKind.Extracao);
            return place;
        }

        private void RemovePlace(ArenaPlace place)
        {
            Places.Remove(place);
            Destroy(place.gameObject);
        }

        private void Place_Filled(ArenaPlace place)
        {
            HordeSounds.Instance.engramCollected.Play();
            switch (place.Kind)
            {
                case PlaceKind.Jazida:
                    run.Progress.AddDeposit();
                    break;
                case PlaceKind.Coletor:
                    souls.PullNow();
                    HordeVfx.Play(HordeVfx.Instance.vortex, place.transform.position + Vector3.up * 0.3f, 2f, 1f);
                    run.Notify("CAMPO MAGNÉTICO LIBERADO");
                    break;
                case PlaceKind.Terminal:
                    run.Waves.RateScale += 0.25f;
                    run.Progress.NeferiumScale += 0.25f;
                    run.Notify("RISCO AUMENTADO: +25% DE INIMIGOS E DE NEFERIUM");
                    break;
                case PlaceKind.Extracao:
                    run.ExtractEarly(place.Pay);
                    break;
            }
            RemovePlace(place);
        }

        // ---- Extração antecipada ----

        private void UpdateExtraction(float time)
        {
            if (extraction != null)
            {
                bool closed = extraction.TimeLeft <= 0f && !extraction.PlayerInside; // quem já está dentro termina
                if (!closed) return;
                RemovePlace(extraction);
                extraction = null;
                run.Notify("JANELA DE EXTRAÇÃO FECHADA", true);
                return;
            }
            if (nextWindow >= contract.extractions.Length) return;
            // Se um chefe demorou, vale a última janela que já passou, que paga mais.
            int current = nextWindow;
            while (current + 1 < contract.extractions.Length && contract.extractions[current + 1].time <= time) current++;
            RunDefinition.Extraction window = contract.extractions[current];
            if (!warned && time >= window.time - extractionWarning)
            {
                warned = true;
                bool last = nextWindow == contract.extractions.Length - 1;
                run.Notify(last ? "ÚLTIMA EXTRAÇÃO EM 15 s. DEPOIS DELA, SÓ VENCENDO" : "EXTRAÇÃO DISPONÍVEL EM 15 s", true);
            }
            if (time < window.time) return;
            // Com chefe na arena ela espera, e abre pelo tempo todo quando ele cair.
            if (run.Boss != null)
            {
                if (!delayed) run.Notify("EXTRAÇÃO ADIADA: DERROTE O ALVO PARA ELA ABRIR", true);
                delayed = true;
                return;
            }
            extraction = AddPlace(extractionPrefab, "EXTRAÇÃO ABERTA: " + Mathf.RoundToInt(window.pay * 100f) + "% DO PAGAMENTO", extractionDistance.x, extractionDistance.y);
            if (extraction == null) return; // sem lugar livre agora: tenta de novo no próximo quadro
            nextWindow = current + 1;
            warned = delayed = false;
            extraction.Pay = window.pay;
            extraction.TimeLeft = extractionOpen;
            HordeSounds.Instance.extraction.Play();
        }

        // ---- Incursão ----

        // Portal que abre perto de um ponto fixo e não fecha mais. Chamado de novo, só muda quanto ele paga.
        // Devolve falso se não achou lugar livre: quem chamou tenta de novo.
        public bool OpenPortal(float pay, Vector3 center)
        {
            if (extraction == null)
            {
                if (!FindSpotNear(center, 5f, out Vector3 point)) return false;
                extraction = AddPlaceAt(extractionPrefab, "PORTAL DE EXTRAÇÃO ABERTO", point);
            }
            extraction.Pay = pay;
            return true;
        }

        // Lugar livre para algo que não é um ArenaPlace, como a âncora da Sombra.
        public bool FindFreeSpot(float nearest, float farthest, out Vector3 point) => FindSpot(nearest, 4f, out point, farthest);

        // ---- A Sombra observa ----

        private IEnumerator ShowSilhouette()
        {
            Transform view = Camera.main.transform;
            Vector3 player = Player.Instance.transform.position;
            Vector3 best = Vector3.zero;
            float bestHeight = 4f; // mais baixo que isto não chama atenção
            // O ponto mais alto à frente do jogador.
            for (int i = 0; i < 900; i++)
            {
                // Primeiro só à frente; se não houver nada alto ali, abre a busca para os lados.
                if (i >= 300 && best != Vector3.zero) break;
                float spread = i < 300 ? 28f : i < 600 ? 70f : 180f;
                Vector3 direction = Quaternion.Euler(0f, view.eulerAngles.y + Random.Range(-spread, spread), 0f) * Vector3.forward;
                Vector3 from = player + direction * Random.Range(30f, 75f) + Vector3.up * 80f;
                if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, 100f, worldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.9f || hit.point.y < bestHeight) continue;
                bestHeight = hit.point.y;
                best = hit.point;
            }
            music.Silence(silhouetteTime);
            if (best == Vector3.zero) yield break; // sem nada alto à vista: só o silêncio
            Vector3 toPlayer = player - best;
            toPlayer.y = 0f;
            GameObject shadow = Instantiate(silhouettePrefab, best, Quaternion.LookRotation(toPlayer));
            yield return new WaitForSeconds(silhouetteTime);
            HordeVfx.Play(HordeVfx.Instance.shadowBorn, best + Vector3.up * 3f, 2f, 1.4f);
            HordeSounds.Instance.shadowArrives.Play(best);
            Destroy(shadow);
        }

        // O céu do Alerta da Sombra: escurece e depois volta ao normal.
        public void SetShadowSky(bool dark, float time)
        {
            if (skyRoutine != null) StopCoroutine(skyRoutine);
            skyRoutine = StartCoroutine(FadeSky(dark ? 1f : 0f, time));
        }

        private IEnumerator Darken() => FadeSky(1f, darkenTime);

        private IEnumerator FadeSky(float target, float time)
        {
            if (!hasSky) StoreSky();
            while (skyDark != target)
            {
                skyDark = Mathf.MoveTowards(skyDark, target, Time.deltaTime / time);
                ApplySky(skyDark);
                yield return null;
            }
        }

        // Guarda a luz normal, para poder voltar a ela.
        private void StoreSky()
        {
            hasSky = true;
            sunColor = sun.color;
            sunIntensity = sun.intensity;
            ambient = RenderSettings.ambientIntensity;
            sky = RenderSettings.skybox != null ? new Material(RenderSettings.skybox) : null; // cópia: não muda o arquivo do projeto
            exposure = sky != null && sky.HasProperty("_Exposure") ? sky.GetFloat("_Exposure") : -1f;
            fog = RenderSettings.fogColor;
            tint = exposure > 0f ? sky.GetColor("_Tint") : Color.white;
            if (exposure > 0f) RenderSettings.skybox = sky;
        }

        // 0 = luz normal, 1 = céu da Sombra.
        private void ApplySky(float t)
        {
            sun.color = Color.Lerp(sunColor, darkSun, t);
            sun.intensity = Mathf.Lerp(sunIntensity, sunIntensity * darkIntensity, t);
            RenderSettings.ambientIntensity = Mathf.Lerp(ambient, ambient * darkIntensity, t);
            RenderSettings.fogColor = Color.Lerp(fog, fog * darkSun * darkIntensity, t);
            if (exposure <= 0f) return;
            sky.SetFloat("_Exposure", Mathf.Lerp(exposure, exposure * darkIntensity * 0.7f, t));
            sky.SetColor("_Tint", Color.Lerp(tint, tint * darkSun, t));
        }

        // Gravidade zero: em qualquer altura da arena.
        private bool FindFlyingSpot(float awayFromPlayer, float clearRadius, out Vector3 point, float farthest)
        {
            Vector3 player = Player.Instance.transform.position;
            for (int i = 0; i < 300; i++)
            {
                point = ZeroGravity.Center + Vector3.Scale(Random.insideUnitSphere, ZeroGravity.Size) * 0.88f;
                float distance = Vector3.Distance(point, player);
                if (distance < awayFromPlayer || distance > farthest) continue;
                if (Physics.CheckSphere(point, clearRadius + 1f, worldMask, QueryTriggerInteraction.Ignore)) continue;
                bool taken = false;
                foreach (ArenaPlace place in Places) if ((place.transform.position - point).sqrMagnitude < 900f) taken = true;
                foreach (SupplyContainer other in SupplyContainer.All) if ((other.transform.position - point).sqrMagnitude < 400f) taken = true;
                if (!taken) return true;
            }
            point = Vector3.zero;
            return false;
        }

        // Lugar livre no chão, longe do jogador e dos outros.
        private bool FindSpot(float awayFromPlayer, float clearRadius, out Vector3 point, float farthest = 999f)
        {
            if (ZeroGravity.Active) return FindFlyingSpot(awayFromPlayer, clearRadius, out point, farthest);
            Vector3 player = Player.Instance.transform.position;
            // Só sorteia perto o bastante: a arena é grande e quase tudo cairia longe demais.
            float left = Mathf.Max(-halfSize, player.x - farthest), right = Mathf.Min(halfSize, player.x + farthest);
            float back = Mathf.Max(-halfSize, player.z - farthest), front = Mathf.Min(halfSize, player.z + farthest);
            for (int i = 0; i < 200; i++)
            {
                point = new Vector3(Random.Range(left, right), 0f, Random.Range(back, front));
                float distance = Vector3.Distance(point, new Vector3(player.x, 0f, player.z));
                if (distance < awayFromPlayer || distance > farthest) continue;
                if (IsFree(point, clearRadius)) return true;
            }
            point = Vector3.zero;
            return false;
        }

        // O lugar livre mais perto possível de um ponto: a busca abre aos poucos, até 30 m.
        private bool FindSpotNear(Vector3 center, float clearRadius, out Vector3 point)
        {
            for (int i = 0; i < 200; i++)
            {
                Vector2 side = Random.insideUnitCircle * (30f * i / 200f);
                point = new Vector3(center.x + side.x, 0f, center.z + side.y);
                if (IsFree(point, clearRadius)) return true;
            }
            point = Vector3.zero;
            return false;
        }

        // Sem parede, outro lugar ou contêiner em cima.
        private bool IsFree(Vector3 point, float clearRadius)
        {
            if (Physics.CheckSphere(point + Vector3.up * (clearRadius + 0.5f), clearRadius, worldMask, QueryTriggerInteraction.Ignore)) return false;
            foreach (ArenaPlace place in Places) if ((place.transform.position - point).sqrMagnitude < 400f) return false;
            foreach (SupplyContainer other in SupplyContainer.All) if ((other.transform.position - point).sqrMagnitude < 400f) return false;
            return true;
        }
    }
}
