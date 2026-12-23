using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TesteFPS
{
    // Monta e atualiza o HUD. Roda por último, com câmera e mira já resolvidas.
    [DefaultExecutionOrder(200)]
    public class HudController : MonoBehaviour
    {
        [Header("Componentes")]
        [SerializeField] private AimSystem aim;
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private CockpitPanel cockpitPanel;
        [SerializeField] private Font font;

        [Header("Sprites (Kenney Crosshair Pack)")]
        [SerializeField] private Sprite dot;
        [SerializeField] private Sprite cross;
        [SerializeField] private Sprite aimReticle;
        [SerializeField] private Sprite targetMarker;
        [SerializeField] private Sprite missileMarker;
        [SerializeField] private Sprite hitMarker;
        [SerializeField] private Sprite blip;

        [Header("Cores")]
        [SerializeField] private Color main = new Color(0.55f, 1f, 0.92f, 0.9f);
        [SerializeField] private Color locked = new Color(1f, 0.45f, 0.25f, 1f);
        [Tooltip("Alvo travado, mas longe: a chance de errar é maior.")]
        [SerializeField] private Color farLocked = Color.white;
        [Tooltip("Até esta distância a retícula fica vermelha (m).")]
        [SerializeField] private float effectiveRange = 45f;
        [SerializeField] private Color missileColor = new Color(1f, 0.75f, 0.2f, 1f);

        private const float ScreenHeight = 1080f; // resolução de referência do Canvas
        private RectTransform root;
        private RectTransform cockpitLines;
        private UIArc circle, missileCircle, healthArc, energyArc, fuelArc, heatArc, candidateRing;
        private RectTransform statusGroup; // só em 3ª pessoa: no cockpit os mesmos dados ficam no painel
        private Text dashText, missileText, heatText;
        private Image lead;
        private float energyDenied;
        private Image centerDot, centerCross, centerAim, target, damageFlash;
        private readonly List<Image> hits = new List<Image>();
        private readonly Vector3[] hitPoints = new Vector3[6];
        private readonly float[] hitTimers = new float[6];
        private readonly bool[] hitKills = new bool[6];
        private int nextHit;
        private float vignette, lastVignetteTime = -9f;
        private Text killsText, statusText, lockText, distanceText;
        private readonly UIArc[] damageArcs = new UIArc[4];
        private readonly Vector3[] damageOrigins = new Vector3[4];
        private readonly float[] damageTimers = new float[4];
        private int nextDamageArc;
        private readonly List<Image> markers = new List<Image>();
        private readonly List<Image> blips = new List<Image>();
        private readonly Dictionary<Enemy, float> markTime = new Dictionary<Enemy, float>();
        private RectTransform radar;
        private float killPop, hintTimer = 14f;
        private float shownHealth = 1f;

        private void Awake()
        {
            root = (RectTransform)transform;
            Color dim = new Color(main.r, main.g, main.b, 0.22f);

            damageFlash = NewImage("Dano", root, null, new Color(1f, 0.1f, 0.05f, 0f), Vector2.zero);
            Stretch(damageFlash.rectTransform);
            damageFlash.sprite = NewVignette();

            BuildCockpitLines();
            circle = NewArc("Circulo", root, main, 200f, 2f, 0f, 360f);
            missileCircle = NewArc("Area misseis", root, missileColor, 400f, 3f, 0f, 360f);
            missileCircle.ticks = 24;
            missileCircle.tickLength = 14f;

            centerDot = NewImage("Ponto", root, dot, main, Vector2.one * 64f);
            centerCross = NewImage("Cruz", root, cross, main, Vector2.one * 80f);
            centerAim = NewImage("Mira", root, aimReticle, main, Vector2.one * 96f);
            target = NewImage("Alvo", root, targetMarker, locked, Vector2.one * 90f);

            distanceText = NewText("", Vector2.zero, 22, TextAnchor.MiddleCenter, locked);
            candidateRing = NewArc("Marcando", root, missileColor, 46f, 5f, 90f, -360f);
            for (int i = 0; i < damageArcs.Length; i++) damageArcs[i] = NewArc("Origem do dano", root, locked, 265f, 12f, 72f, 36f);

            // Vida à direita, energia e propulsor à esquerda, calor da arma embaixo: curvas em volta da mira.
            statusGroup = NewRect("Estado do mecha", root);
            NewArc("Vida fundo", statusGroup, dim, 330f, 7f, -28f, 56f);
            healthArc = NewArc("Vida", statusGroup, main, 330f, 7f, -28f, 56f);
            Tick(NewArc("Energia fundo", statusGroup, dim, 330f, 7f, 208f, -56f), 4, 18f); // cada divisão = um dash
            energyArc = NewArc("Energia", statusGroup, main, 330f, 7f, 208f, -56f);
            NewArc("Combustivel fundo", statusGroup, dim, 345f, 3f, 208f, -56f);
            fuelArc = NewArc("Combustivel", statusGroup, main, 345f, 3f, 208f, -56f);
            // O calor fica perto da mira nos dois modos: é para lá que o jogador olha enquanto atira.
            Tick(NewArc("Calor fundo", root, dim, 236f, 6f, 235f, 70f), 10, 9f);
            heatArc = NewArc("Calor", root, main, 236f, 6f, 235f, 70f);
            heatText = NewText("", new Vector2(0f, -272f), 24, TextAnchor.MiddleCenter, locked);
            lead = NewImage("Antecipação", root, dot, Color.white, Vector2.one * 110f);

            NewText(statusGroup, font, "BLINDAGEM", new Vector2(395f, -190f), 24, TextAnchor.MiddleLeft, new Color(main.r, main.g, main.b, 0.75f));
            NewText(statusGroup, font, "ENERGIA", new Vector2(-395f, -190f), 24, TextAnchor.MiddleRight, new Color(main.r, main.g, main.b, 0.75f));
            dashText = NewText(statusGroup, font, "", new Vector2(-395f, -222f), 22, TextAnchor.MiddleRight, main);
            missileText = NewText(statusGroup, font, "", new Vector2(395f, -222f), 22, TextAnchor.MiddleLeft, main);
            lockText = NewText("", new Vector2(0f, 365f), 30, TextAnchor.MiddleCenter, missileColor);
            statusText = NewText("", new Vector2(0f, 250f), 40, TextAnchor.MiddleCenter, locked);

            killsText = NewText("", Vector2.zero, 34, TextAnchor.UpperRight, main);
            Anchor(killsText.rectTransform, Vector2.one, new Vector2(-250f, -50f));

            BuildRadar();
            Text help = NewText("WASD mover   ESPAÇO pular/planar   SHIFT dash\nESQ atirar   DIR mirar   Q segurar: mísseis   V câmera   F2 efeitos ", Vector2.zero, 20, TextAnchor.LowerCenter, main);
            help.name = "Ajuda";
            Anchor(help.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 60f));
            helpText = help;
        }

        private Text helpText;
        private float effectNotice;

        private void OnEnable() => Enemy.OnAnyDamaged += EnemyDamaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= EnemyDamaged;
        private void Start()
        {
            PlayerHealth.Instance.OnDamaged += PlayerDamaged;
            PlayerEnergy.Instance.OnDenied += () => energyDenied = 1f;
        }

        private void PlayerDamaged(Vector3 origin)
        {
            // No máximo um pico a cada 0.4 s: golpes seguidos mantêm o brilho em vez de piscar.
            if (Time.unscaledTime - lastVignetteTime > 0.4f)
            {
                lastVignetteTime = Time.unscaledTime;
                vignette = 1f;
            }
            else vignette = Mathf.Max(vignette, 0.6f);
            damageOrigins[nextDamageArc] = origin;
            damageTimers[nextDamageArc] = 1f;
            nextDamageArc = (nextDamageArc + 1) % damageArcs.Length;
        }

        // Arco em volta da mira apontando de onde veio o golpe: em cima = frente, embaixo = trás.
        private void UpdateDamageArcs(float dt)
        {
            for (int i = 0; i < damageArcs.Length; i++)
            {
                damageTimers[i] = Mathf.MoveTowards(damageTimers[i], 0f, dt / 1.2f);
                Vector3 rel = Quaternion.Euler(0f, -Camera.main.transform.eulerAngles.y, 0f) * (damageOrigins[i] - Player.Instance.transform.position);
                damageArcs[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(rel.x, rel.z) * Mathf.Rad2Deg);
                damageArcs[i].color = new Color(locked.r, locked.g, locked.b, damageTimers[i]);
            }
        }

        private void EnemyDamaged(Enemy enemy, bool died)
        {
            ShowHit(enemy.Center, died);
            TesteAssets assets = TesteAssets.Instance;
            if (died) assets.PlayImportant(assets.killConfirm, 0.5f, 0.04f);
            else assets.Play2D(assets.hitConfirm, 0.22f, 0.04f);
            if (!died) return;
            killPop = 1f;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float aimBlend = CameraFeel.Instance.AimBlend;
            UpdateReticle(aimBlend);
            UpdateMissiles(dt);
            UpdateRadar();
            UpdateDamageArcs(dt);

            UpdateHits(dt);

            // Laranja em vez de vermelho puro, e pulso lento: não vira pisca-pisca.
            vignette = Mathf.MoveTowards(vignette, 0f, dt / 0.6f);
            float low = Mathf.Clamp01(1f - PlayerHealth.Instance.Normalized / 0.3f) * (0.16f + 0.04f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f));
            float flashScale = Mathf.Lerp(0.4f, 1f, CameraFeel.Instance.EffectScale);
            damageFlash.color = new Color(1f, 0.38f, 0.2f, Mathf.Max(vignette * 0.35f, low) * flashScale);

            shownHealth = Mathf.Lerp(shownHealth, PlayerHealth.Instance.Normalized, 1f - Mathf.Exp(-12f * dt));
            healthArc.Set(330f, shownHealth);
            healthArc.color = shownHealth < 0.3f ? locked : main;
            UpdateStatus(dt);

            killPop = Mathf.MoveTowards(killPop, 0f, dt / 0.2f);
            killsText.text = "ABATES  " + spawner.Kills.ToString("000");
            killsText.rectTransform.localScale = Vector3.one * (1f + killPop * 0.18f);
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame) effectNotice = 1.2f;
            effectNotice -= dt;
            statusText.text = PlayerHealth.IsDead ? "MECHA DESTRUÍDO" : effectNotice > 0f ? "EFEITOS " + Mathf.RoundToInt(CameraFeel.Instance.EffectScale * 100f) + "%" : "";

            bool cockpit = ViewModeController.Instance.ShowsCockpit;
            cockpitLines.gameObject.SetActive(cockpit);
            statusGroup.gameObject.SetActive(!cockpit);
            Transform radarParent = cockpit ? cockpitPanel.RadarSlot : root;
            if (radar.parent != radarParent) MoveRadar(radarParent, cockpit);
            cockpitLines.localRotation = Quaternion.Euler(0f, 0f, -Player.Instance.transform.InverseTransformDirection(Player.Instance.Velocity).x * 0.12f);

            hintTimer -= dt;
            helpText.color = new Color(main.r, main.g, main.b, Mathf.Clamp01(hintTimer) * 0.8f);
        }

        private void ShowHit(Vector3 point, bool died)
        {
            hitPoints[nextHit] = point;
            hitTimers[nextHit] = 1f;
            hitKills[nextHit] = died;
            nextHit = (nextHit + 1) % hitTimers.Length;
        }

        // O X aparece em cima de quem foi atingido, inclusive por míssil.
        private void UpdateHits(float dt)
        {
            for (int i = 0; i < hitTimers.Length; i++)
            {
                bool kill = hitKills[i];
                hitTimers[i] = Mathf.MoveTowards(hitTimers[i], 0f, dt / (kill ? 0.35f : 0.12f));
                Image mark = Pooled(hits, i, "Acerto", hitMarker, Color.white, 70f);
                mark.enabled = hitTimers[i] > 0f;
                mark.color = kill ? new Color(locked.r, locked.g, locked.b, hitTimers[i]) : new Color(1f, 1f, 1f, hitTimers[i]);
                mark.rectTransform.localScale = Vector3.one * ((kill ? 1.5f : 1f) * (0.8f + 0.3f * hitTimers[i]));
                mark.rectTransform.anchoredPosition = ToCanvas(hitPoints[i]);
            }
        }

        private void UpdateStatus(float dt)
        {
            PlayerEnergy energy = PlayerEnergy.Instance;
            bool blink = Mathf.Repeat(Time.unscaledTime * 6f, 1f) < 0.5f;
            energyDenied = Mathf.MoveTowards(energyDenied, 0f, dt / 0.5f);
            energyArc.Set(330f, energy.Normalized);
            energyArc.color = energyDenied > 0f && blink ? locked : energy.CanDash ? main : missileColor;
            fuelArc.Set(345f, Player.Instance.FuelNormalized);

            bool dashReady = Player.Instance.DashReady >= 1f && energy.CanDash;
            dashText.text = dashReady ? "DASH PRONTO" : energy.CanDash ? "DASH ..." : "SEM ENERGIA";
            dashText.color = dashReady ? main : missileColor;
            int count = Mathf.Min(missiles.MaxLocks, energy.AffordableMissiles);
            missileText.text = "MÍSSEIS " + count;
            missileText.color = count > 0 && missiles.Ready >= 1f ? main : missileColor;

            float heat = weapons.Temperature;
            heatArc.Set(236f, heat);
            heatArc.color = weapons.IsOverheated ? (blink ? locked : missileColor) : CockpitPanel.HeatColor(heat, main, missileColor, locked);
            heatText.text = weapons.IsOverheated ? "SUPERAQUECIDA" : heat > 0.7f ? "CALOR " + Mathf.RoundToInt(heat * 100f) + "%" : "";
            heatText.color = heatArc.color;
        }

        private void MoveRadar(Transform parent, bool cockpit)
        {
            radar.SetParent(parent, false);
            radar.localRotation = Quaternion.identity;
            radar.localScale = Vector3.one * (cockpit ? 0.9f : 1f);
            if (cockpit) Anchor(radar, Vector2.one * 0.5f, Vector2.zero);
            else Anchor(radar, new Vector2(0f, 1f), new Vector2(160f, -160f));
        }

        private void UpdateReticle(float aimBlend)
        {
            Enemy current = aim.AutoTarget != null ? aim.AutoTarget : aim.AssistTarget;
            float distance = current != null ? Vector3.Distance(Player.Instance.transform.position, current.Center) : 0f;
            Color color = current == null ? main : aim.AutoTarget != null && !aim.IsLocked ? missileColor : distance <= effectiveRange ? locked : farLocked;

            // Ponto da antecipação: para onde a bala vai, não onde o inimigo está.
            lead.enabled = current != null && current.Velocity.sqrMagnitude > 4f;
            if (lead.enabled) lead.rectTransform.anchoredPosition = ToCanvas(aim.LeadPoint);
            lead.color = color;

            // O círculo mostra exatamente a área de lock que a mira usa.
            circle.Set(aim.RadiusFraction * ScreenHeight, 1f);
            circle.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.55f, 1f, aimBlend));

            centerDot.color = color;
            centerCross.color = new Color(color.r, color.g, color.b, 1f - aimBlend);
            centerCross.rectTransform.localScale = Vector3.one * (1f + weapons.Heat * 0.8f);
            centerAim.color = new Color(color.r, color.g, color.b, aimBlend);
            centerAim.rectTransform.localScale = Vector3.one * (Mathf.Lerp(2.2f, 1f, aimBlend) + weapons.Heat * 0.1f);

            Enemy marked = aim.AutoTarget;
            target.enabled = marked != null;
            distanceText.text = current != null ? Mathf.RoundToInt(distance) + " m" : "";
            distanceText.color = color;
            if (current != null) distanceText.rectTransform.anchoredPosition = ToCanvas(marked != null ? aim.AimPoint : current.Center) + Vector2.down * 62f;
            if (marked == null) return;
            target.color = color;
            target.rectTransform.anchoredPosition = ToCanvas(aim.AimPoint); // o ponto que a arma persegue, com o atraso
            // Pré-trava: marcador grande, amarelo e girando. Travado: fecha e para.
            float closing = 1f - aim.LockProgress;
            target.rectTransform.localScale = Vector3.one * (1f + closing * 0.9f);
            target.rectTransform.localRotation = Quaternion.Euler(0f, 0f, closing * 180f);
        }

        private void UpdateMissiles(float dt)
        {
            missileCircle.gameObject.SetActive(missiles.IsLocking);
            missileCircle.Set(missiles.LockRadius * ScreenHeight, 1f);
            missileCircle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 25f);
            lockText.text = missiles.IsLocking ? "LOCK " + missiles.Locks.Count + " / " + missiles.MaxLocks : "";

            bool marking = missiles.IsLocking && missiles.Candidate != null;
            candidateRing.enabled = marking;
            if (marking)
            {
                candidateRing.Set(46f, missiles.CandidateProgress);
                candidateRing.rectTransform.anchoredPosition = ToCanvas(missiles.Candidate.Center);
            }

            int used = 0;
            if (!missiles.IsLocking) markTime.Clear();
            for (int i = 0; i < missiles.Locks.Count; i++)
            {
                Enemy enemy = missiles.Locks[i];
                if (enemy == null || missiles.Locks.IndexOf(enemy) != i) continue; // um marcador por inimigo
                if (!markTime.TryGetValue(enemy, out float age)) age = 0f;
                markTime[enemy] = age + dt;

                Image marker = Pooled(markers, used++, "Marcador", missileMarker, missileColor, 84f);
                float close = Mathf.Clamp01(age / 0.16f);
                bool doubled = missiles.CountLocks(enemy) > 1;
                marker.rectTransform.anchoredPosition = ToCanvas(enemy.Center);
                marker.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.6f, doubled ? 0.75f : 1f, 1f - (1f - close) * (1f - close));
                marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (1f - close) * 90f + (doubled ? 45f : 0f));
                marker.color = doubled ? locked : missileColor;
            }
            for (int i = used; i < markers.Count; i++) markers[i].enabled = false;
        }

        private void UpdateRadar()
        {
            const float range = 60f;
            const float size = 88f;
            float yaw = Camera.main.transform.eulerAngles.y;
            Vector3 origin = Player.Instance.transform.position;
            int used = 0;
            foreach (Enemy enemy in Enemy.Active)
            {
                Vector3 rel = Quaternion.Euler(0f, -yaw, 0f) * (enemy.Center - origin);
                Vector2 point = Vector2.ClampMagnitude(new Vector2(rel.x, rel.z) / range, 1f) * size;
                Image image = Pooled(blips, used++, "Inimigo", blip, locked, 26f, radar);
                image.rectTransform.anchoredPosition = point;
                image.color = new Color(locked.r, locked.g, locked.b, rel.magnitude < range ? 1f : 0.4f);
            }
            for (int i = used; i < blips.Count; i++) blips[i].enabled = false;
        }

        private Vector2 ToCanvas(Vector3 world)
        {
            Vector2 offset = aim.ScreenOffset(world);
            return offset * ScreenHeight;
        }

        private void BuildCockpitLines()
        {
            cockpitLines = NewRect("Linhas do cockpit", root);
            Color thin = new Color(0.8f, 0.95f, 1f, 0.28f);
            Color accent = new Color(main.r, main.g, main.b, 0.5f);
            Tick(NewArc("Arco D", cockpitLines, thin, 620f, 2f, -24f, 62f), 31, 12f);
            Tick(NewArc("Arco E", cockpitLines, thin, 620f, 2f, 142f, 62f), 31, 12f);
            NewArc("Arco D2", cockpitLines, thin, 645f, 6f, -14f, 28f);
            NewArc("Arco E2", cockpitLines, thin, 645f, 6f, 166f, 28f);
            NewArc("Detalhe D", cockpitLines, accent, 600f, 4f, 22f, 10f);
            NewArc("Detalhe E", cockpitLines, accent, 600f, 4f, 148f, 10f);
            UIArc top = NewArc("Arco topo", cockpitLines, thin, 420f, 2f, 215f, 110f);
            top.rectTransform.anchoredPosition = new Vector2(0f, 760f);
            Tick(top, 22, 10f);
        }

        private static void Tick(UIArc arc, int count, float length)
        {
            arc.ticks = count;
            arc.tickLength = length;
        }

        private void BuildRadar()
        {
            radar = NewRect("Radar", root);
            Anchor(radar, new Vector2(0f, 1f), new Vector2(160f, -160f));
            NewArc("Fundo", radar, new Color(0.02f, 0.08f, 0.1f, 0.55f), 50f, 100f, 0f, 360f);
            NewArc("Borda", radar, main, 100f, 2.5f, 0f, 360f);
            NewArc("Meio", radar, new Color(main.r, main.g, main.b, 0.25f), 50f, 1.5f, 0f, 360f);
            NewArc("Frente", radar, main, 108f, 5f, 60f, 60f);
            NewImage("Eu", radar, dot, main, Vector2.one * 70f);
        }

        private Image Pooled(List<Image> list, int index, string label, Sprite sprite, Color color, float size, Transform parent = null)
        {
            if (index >= list.Count) list.Add(NewImage(label, parent == null ? root : parent, sprite, color, Vector2.one * size));
            list[index].enabled = true;
            return list[index];
        }

        // Vermelho só nas bordas: avisa do dano sem tampar o centro da tela.
        private static Sprite NewVignette()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) / (size - 1f) * 2f - Vector2.one;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (p.magnitude - 0.6f) / 0.8f)));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f);
        }

        internal static RectTransform NewRect(string label, Transform parent)
        {
            RectTransform rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        internal static Image NewImage(string label, Transform parent, Sprite sprite, Color color, Vector2 size)
        {
            Image image = NewRect(label, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        internal static UIArc NewArc(string label, Transform parent, Color color, float radius, float thickness, float start, float sweep)
        {
            UIArc arc = NewRect(label, parent).gameObject.AddComponent<UIArc>();
            arc.color = color;
            arc.radius = radius;
            arc.thickness = thickness;
            arc.startAngle = start;
            arc.sweep = sweep;
            arc.raycastTarget = false;
            return arc;
        }

        private Text NewText(string content, Vector2 position, int size, TextAnchor anchor, Color color) => NewText(root, font, content, position, size, anchor, color);

        internal static Text NewText(Transform parent, Font font, string content, Vector2 position, int size, TextAnchor anchor, Color color)
        {
            Text text = NewRect("Texto " + content, parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = content;
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            Outline outline = text.gameObject.AddComponent<Outline>(); // legível também sobre o chão claro
            outline.effectColor = new Color(0f, 0.05f, 0.08f, 0.6f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.sizeDelta = new Vector2(400f, 40f);
            if (anchor == TextAnchor.MiddleLeft) text.rectTransform.pivot = new Vector2(0f, 0.5f);
            if (anchor == TextAnchor.MiddleRight) text.rectTransform.pivot = new Vector2(1f, 0.5f);
            text.rectTransform.anchoredPosition = position;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
        }
    }
}
