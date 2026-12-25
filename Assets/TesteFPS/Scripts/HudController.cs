using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TesteFPS
{
    // Centro da tela: mira, trava, mísseis, origem do dano e avisos. As bordas ficam com CockpitHud e HudRadar.
    // Roda por último, com câmera e mira já resolvidas.
    [DefaultExecutionOrder(200)]
    public class HudController : MonoBehaviour
    {
        [Header("Componentes")]
        [SerializeField] private HudStyle style;
        [SerializeField] private AimSystem aim;
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;
        [SerializeField] private EnemySpawner spawner;

        [Header("Sprites (Kenney Crosshair Pack)")]
        [SerializeField] private Sprite dot;
        [SerializeField] private Sprite cross;
        [SerializeField] private Sprite aimReticle;
        [SerializeField] private Sprite targetMarker;
        [SerializeField] private Sprite missileMarker;

        [Header("Mira")]
        [Tooltip("Até esta distância o marcador do alvo fica vermelho (m). Mais longe, branco: a chance de errar é maior.")]
        [SerializeField] private float effectiveRange = 45f;
        [Tooltip("Raio dos arcos de energia (esquerda) e calor (direita) em volta da mira (pixels em 1080p).")]
        [SerializeField] private float gaugeRadius = 92f;

        [Header("Avisos")]
        [Tooltip("Tempo que cada aviso fica na tela (s).")]
        [SerializeField] private float warningTime = 1.6f;
        [Tooltip("Abaixo desta fração a blindagem é crítica.")]
        [SerializeField, Range(0f, 1f)] private float criticalArmor = 0.3f;

        private class Gauge
        {
            public UIArc track, value;
            public float hold, alpha;
        }

        private RectTransform root;
        private UIArc circle, missileCircle, candidateRing;
        private Image lead, centerDot, centerCross, centerAim, target, damageFlash;
        private Gauge energyGauge, heatGauge, healthGauge;
        private float recentHit;             // tempo que o arco de vida fica depois de um golpe (s)
        private CanvasGroup screenGroup;     // some com as cartas, o pause e a tela final

        // Quem está carregando um tiro fora da tela ganha um arco âmbar do lado certo.
        private class Shooter
        {
            public Enemy enemy;
            public Vector3 position;
            public float timer;
            public UIArc arc;
        }
        private const float ShooterHold = 0.6f; // continua um pouco depois do tiro, enquanto a bala viaja (s)
        private readonly Shooter[] shooters = new Shooter[6];
        private UIArc bossArc;
        private Image bossIcon;
        private HudLabel warning, notice, lockLabel, help;
        private float vignette, lastVignetteTime = -9f;
        private readonly UIArc[] damageArcs = new UIArc[4];
        private readonly Vector3[] damageOrigins = new Vector3[4];
        private readonly float[] damageTimers = new float[4];
        private int nextDamageArc;
        private readonly List<Image> markers = new List<Image>();
        private readonly Dictionary<Enemy, float> markTime = new Dictionary<Enemy, float>();
        private float hintTimer = 14f;
        private float energyDenied, missileDenied, armorNotice, combatNotice;
        private bool wasCritical;

        private void Awake()
        {
            root = (RectTransform)transform;

            damageFlash = HudUI.NewImage("Dano", root, NewVignette(), Color.clear, Vector2.zero);
            damageFlash.rectTransform.anchorMin = Vector2.zero;
            damageFlash.rectTransform.anchorMax = Vector2.one;
            damageFlash.transform.SetAsFirstSibling(); // atrás de tudo: não mancha as placas nem os textos

            circle = HudUI.NewArc("Circulo", root, style.Neutral, 200f, 1.5f, 0f, 360f, 0.35f);
            missileCircle = HudUI.NewArc("Area misseis", root, HudStyle.Fade(style.Attention, 0.7f), 400f, 1.5f, 0f, 360f, 0.35f);
            for (int i = 0; i < damageArcs.Length; i++) damageArcs[i] = HudUI.NewArc("Origem do dano", root, style.Danger, 250f, 6f, 74f, 32f, 0.6f);
            for (int i = 0; i < shooters.Length; i++) shooters[i] = new Shooter { arc = HudUI.NewArc("Tiro fora da tela", root, Color.clear, 300f, 10f, 83f, 14f, 0.6f) };
            bossArc = HudUI.NewArc("Chefe fora da tela", root, style.Danger, 330f, 12f, 80f, 20f, 0.6f);
            bossIcon = NewIcon("Ícone do chefe", null, 34f);
            healthGauge = NewGauge("Vida", 236f, 68f, 1);
            energyGauge = NewGauge("Energia", 214f, -68f, 4); // cada parte vale um dash
            heatGauge = NewGauge("Calor", -34f, 68f, 1);

            lead = NewIcon("Antecipação", dot, 84f);
            centerCross = NewIcon("Cruz", cross, 52f);
            centerAim = NewIcon("Mira", aimReticle, 72f);
            centerDot = NewIcon("Ponto", dot, 48f);
            target = NewIcon("Alvo", targetMarker, 58f);
            candidateRing = HudUI.NewArc("Marcando", root, style.Attention, 32f, 3f, 90f, -360f, 0.6f);

            warning = new HudLabel("Aviso", root, style, Vector2.zero, 30, true);
            notice = new HudLabel("Notícia", root, style, new Vector2(0f, 276f), 28, true);
            lockLabel = new HudLabel("Mísseis marcados", root, style, Vector2.zero, 28, true);
            help = new HudLabel("Ajuda", root, style, new Vector2(0f, -396f), style.SmallText, false);
            help.rect.sizeDelta = new Vector2(0f, 60f);
        }

        private Gauge NewGauge(string label, float start, float sweep, int divisions)
        {
            Gauge gauge = new Gauge();
            gauge.track = HudUI.NewArc(label + " fundo", root, style.Plate, gaugeRadius, 8f, start, sweep);
            gauge.value = HudUI.NewArc(label, root, style.Neutral, gaugeRadius, 4f, start, sweep);
            gauge.track.divisions = gauge.value.divisions = divisions;
            return gauge;
        }

        private Image NewIcon(string label, Sprite sprite, float size)
        {
            Image image = HudUI.NewImage(label, root, sprite, style.Neutral, Vector2.one * size);
            HudUI.AddEdge(image);
            return image;
        }

        private void OnEnable() => Enemy.OnAnyDamaged += Enemy_Damaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= Enemy_Damaged;

        private void Start()
        {
            GameObject canvas = GetComponentInParent<Canvas>().rootCanvas.gameObject;
            if (!canvas.TryGetComponent(out screenGroup)) screenGroup = canvas.AddComponent<CanvasGroup>();
            PlayerHealth.Instance.OnDamaged += Player_Damaged;
            spawner.OnCombatChanged += Spawner_CombatChanged;
            PlayerEnergy.Instance.OnDenied += Energy_Denied;
            missiles.OnNotReady += Missiles_NotReady;
        }

        private void OnDestroy()
        {
            if (PlayerHealth.Instance != null) PlayerHealth.Instance.OnDamaged -= Player_Damaged;
            if (spawner != null) spawner.OnCombatChanged -= Spawner_CombatChanged;
            if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.OnDenied -= Energy_Denied;
            if (missiles != null) missiles.OnNotReady -= Missiles_NotReady;
        }

        private void Spawner_CombatChanged(bool inCombat) => combatNotice = 1.8f;
        private void Energy_Denied() => energyDenied = warningTime;
        private void Missiles_NotReady() => missileDenied = warningTime;

        private void Player_Damaged(Vector3 origin)
        {
            // No máximo um pico a cada 0.4 s: golpes seguidos mantêm o brilho em vez de piscar.
            if (Time.unscaledTime - lastVignetteTime > 0.4f)
            {
                lastVignetteTime = Time.unscaledTime;
                vignette = 1f;
            }
            else vignette = Mathf.Max(vignette, 0.6f);
            recentHit = 2f;
            damageOrigins[nextDamageArc] = origin;
            damageTimers[nextDamageArc] = 1f;
            nextDamageArc = (nextDamageArc + 1) % damageArcs.Length;
        }

        private void Enemy_Damaged(EnemyHit hit)
        {
            TesteAssets assets = TesteAssets.Instance;
            if (hit.died) assets.PlayKillConfirm();
            else if (!hit.automatic) assets.Play2D(assets.hitConfirm, 0.4f, 0.04f, hit.critical ? 1.35f : 1f);
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateReticle(CameraFeel.Instance.AimBlend);
            UpdateMissiles(dt);
            screenGroup.alpha = Mathf.MoveTowards(screenGroup.alpha, GameClock.IsStopped ? 0f : 1f, dt / 0.15f);
            UpdateDamage(dt);
            UpdateOffScreen();
            UpdateGauges(dt);
            UpdateMessages(dt);
        }

        // A cor vermelha fica só no marcador pequeno do alvo. Círculo e cruz são sempre brancos: não competem com ele.
        private void UpdateReticle(float aimBlend)
        {
            Enemy current = aim.AutoTarget != null ? aim.AutoTarget : aim.AssistTarget;
            float distance = current != null ? Vector3.Distance(Player.Instance.transform.position, current.Center) : 0f;
            bool closing = aim.AutoTarget != null && !aim.IsLocked;
            Color color = current == null ? style.Neutral : closing ? style.Attention : distance <= effectiveRange ? style.Danger : style.Neutral;

            // Ponto da antecipação: para onde a bala vai, não onde o inimigo está.
            lead.enabled = current != null && current.Velocity.sqrMagnitude > 4f;
            if (lead.enabled) lead.rectTransform.anchoredPosition = ToCanvas(aim.LeadPoint);

            // O círculo mostra exatamente a área de lock que a mira usa. Marcando mísseis, quem vale é o outro círculo.
            circle.enabled = !missiles.IsLocking;
            circle.Set(aim.RadiusFraction * HudUI.ScreenHeight, 1f);
            circle.color = HudStyle.Fade(style.Neutral, Mathf.Lerp(0.45f, 0.8f, aimBlend));

            centerCross.color = HudStyle.Fade(style.Neutral, 1f - aimBlend);
            centerCross.rectTransform.localScale = Vector3.one * (1f + weapons.Heat * 0.5f);
            Color aimColor = aim.IsAiming ? color : style.Neutral; // mirando não há marcador no alvo: a cor vai na mira
            centerDot.color = aimColor;
            centerAim.color = HudStyle.Fade(aimColor, aimBlend);
            centerAim.rectTransform.localScale = Vector3.one * (Mathf.Lerp(1.8f, 1f, aimBlend) + weapons.Heat * 0.1f);

            target.enabled = aim.AutoTarget != null;
            if (!target.enabled) return;
            target.color = color;
            target.rectTransform.anchoredPosition = ToCanvas(aim.AimPoint); // o ponto que a arma persegue, com o atraso
            // Pré-trava: marcador maior, âmbar e girando. Travado: fecha e para.
            float open = 1f - aim.LockProgress;
            target.rectTransform.localScale = Vector3.one * (1f + open * 0.7f);
            target.rectTransform.localRotation = Quaternion.Euler(0f, 0f, open * 180f);
        }

        private void UpdateMissiles(float dt)
        {
            float radius = missiles.LockRadius * HudUI.ScreenHeight;
            missileCircle.enabled = missiles.IsLocking;
            missileCircle.Set(radius, 1f);
            lockLabel.Set(missiles.IsLocking ? "MÍSSEIS  " + missiles.Locks.Count + " / " + missiles.MaxLocks : "", style.Attention);
            lockLabel.rect.anchoredPosition = new Vector2(0f, Mathf.Min(radius, 350f)); // nunca em cima da barra de vida

            bool marking = missiles.IsLocking && missiles.Candidate != null;
            candidateRing.enabled = marking;
            if (marking)
            {
                candidateRing.Set(32f, missiles.CandidateProgress);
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

                float close = 1f - Mathf.Clamp01(age / 0.16f);
                int count = missiles.CountLocks(enemy);
                PlaceMarker(used++, enemy, Mathf.Lerp(1f, 2.2f, close * close), close * 90f);
                // Dois mísseis no mesmo alvo: um segundo marcador menor, girado, por dentro do primeiro.
                if (count > 1) PlaceMarker(used++, enemy, 0.6f, 45f);
            }
            for (int i = used; i < markers.Count; i++) markers[i].enabled = false;
        }

        private void PlaceMarker(int index, Enemy enemy, float scale, float angle)
        {
            if (index == markers.Count)
            {
                markers.Add(NewIcon("Marcador", missileMarker, 54f));
                markers[index].color = style.Attention;
            }
            Image marker = markers[index];
            marker.enabled = true;
            marker.rectTransform.anchoredPosition = ToCanvas(enemy.Center);
            marker.rectTransform.localScale = Vector3.one * scale;
            marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void UpdateDamage(float dt)
        {
            // Arco em volta da mira apontando de onde veio o golpe.
            for (int i = 0; i < damageArcs.Length; i++)
            {
                damageTimers[i] = Mathf.MoveTowards(damageTimers[i], 0f, dt / 1.2f);
                PointTo(damageArcs[i].rectTransform, damageOrigins[i]);
                damageArcs[i].color = HudStyle.Fade(style.Danger, Mathf.Clamp01(damageTimers[i] * 1.5f));
            }

            // Pulso lento: avisa sem virar pisca-pisca. Fica atrás dos textos, então não atrapalha a leitura.
            vignette = Mathf.MoveTowards(vignette, 0f, dt / 0.6f);
            float low = Mathf.Clamp01(1f - PlayerHealth.Instance.Normalized / criticalArmor) * (0.16f + 0.04f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f));
            float scale = Mathf.Lerp(0.4f, 1f, CameraFeel.Instance.EffectScale);
            damageFlash.color = HudStyle.Fade(style.Danger, Mathf.Max(vignette * 0.35f, low) * scale);
        }

        // Ameaças que o jogador não está vendo: quem vai atirar e o chefe.
        private void UpdateOffScreen()
        {
            foreach (Shooter shooter in shooters)
            {
                shooter.timer -= Time.deltaTime;
                if (shooter.timer <= 0f) shooter.enemy = null;
            }
            foreach (Enemy enemy in Enemy.Active)
            {
                if (!enemy.IsAboutToShoot || enemy.IsBoss || enemy.IsOnScreen()) continue;
                Shooter slot = System.Array.Find(shooters, item => item.enemy == enemy) ?? System.Array.Find(shooters, item => item.enemy == null);
                if (slot == null) break;
                slot.enemy = enemy;
                slot.position = enemy.transform.position;
                slot.timer = ShooterHold;
            }
            foreach (Shooter shooter in shooters)
            {
                shooter.arc.color = HudStyle.Fade(style.Attention, Mathf.Clamp01(shooter.timer / 0.25f));
                PointTo(shooter.arc.rectTransform, shooter.position);
            }

            Enemy boss = RunController.IsRunning ? RunController.Instance.Boss : null;
            bool hidden = boss != null && boss.IsAlive && !boss.IsOnScreen();
            bossArc.enabled = bossIcon.enabled = hidden;
            if (!hidden) return;
            PointTo(bossArc.rectTransform, boss.transform.position);
            bossIcon.sprite = boss.Icon;
            bossIcon.enabled = boss.Icon != null;
            bossIcon.rectTransform.anchoredPosition = bossArc.rectTransform.localRotation * Vector3.up * 365f;
        }

        // Gira um arco para o lado do ponto: em cima = frente, embaixo = trás.
        private static void PointTo(RectTransform arc, Vector3 point)
        {
            Vector3 rel = Quaternion.Euler(0f, -Camera.main.transform.eulerAngles.y, 0f) * (point - Player.Instance.transform.position);
            arc.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(rel.x, rel.z) * Mathf.Rad2Deg);
        }

        // Energia e calor só aparecem em volta da mira quando saem do repouso, e somem pouco depois.
        private void UpdateGauges(float dt)
        {
            PlayerEnergy energy = PlayerEnergy.Instance;
            Show(energyGauge, energy.Normalized, energy.Normalized < 0.995f, energy.CanDash ? style.Neutral : style.Attention, dt);
            float heat = weapons.Temperature;
            Show(heatGauge, heat, heat > 0.02f, weapons.IsMelee ? heat >= 0.98f ? style.Attention : style.Neutral : weapons.IsOverheated ? style.Danger : style.Heat(heat), dt);
            recentHit -= Time.deltaTime;
            float health = PlayerHealth.Instance.Normalized;
            Show(healthGauge, health, health < 0.6f || recentHit > 0f, health < criticalArmor ? style.Danger : style.Neutral, dt);
        }

        private void Show(Gauge gauge, float value, bool active, Color color, float dt)
        {
            gauge.hold = active ? 0.5f : gauge.hold - dt;
            gauge.alpha = Mathf.MoveTowards(gauge.alpha, gauge.hold > 0f ? 1f : 0f, dt / 0.2f);
            gauge.track.color = HudStyle.Fade(style.Plate, style.Plate.a * gauge.alpha); // fundo escuro: a parte vazia aparece também no chão claro
            gauge.value.color = HudStyle.Fade(color, gauge.alpha);
            gauge.value.Set(gaugeRadius, value);
        }

        // Um aviso por vez, sempre no mesmo lugar, do mais grave para o menos grave.
        private void UpdateMessages(float dt)
        {
            bool critical = PlayerHealth.Instance.Normalized < criticalArmor;
            if (critical && !wasCritical) armorNotice = warningTime;
            wasCritical = critical;

            if (armorNotice > 0f && !PlayerHealth.IsDead) warning.Set("VIDA CRÍTICA", style.Neutral, 1f, true);
            else if (weapons.IsOverheated) warning.Set("SUPERAQUECIDA", style.Neutral, 1f, true);
            else if (missileDenied > 0f && missiles.CooldownLeft > 0f) warning.Set("MÍSSEIS PRONTOS EM " + Mathf.CeilToInt(missiles.CooldownLeft) + " s", style.Attention);
            else warning.Set(energyDenied > 0f ? "SEM ENERGIA" : "", style.Attention);
            warning.rect.anchoredPosition = Vector2.down * (Mathf.Max(aim.RadiusFraction * HudUI.ScreenHeight, gaugeRadius) + 38f);

            if (PlayerHealth.IsDead) notice.Set("MECHA DESTRUÍDO", style.Neutral, 1f, true);
            else notice.Set(combatNotice <= 0f ? "" : spawner.InCombat ? "COMBATE INICIADO" : "MODO TREINO", style.Neutral);

            help.Set(GameSession.Tutorial || hintTimer <= 0f ? "" : HelpText(), style.Neutral, Mathf.Clamp01(hintTimer));

            if (!GameClock.IsStopped) hintTimer -= dt;
            armorNotice -= dt;
            energyDenied -= dt;
            missileDenied -= dt;
            combatNotice -= dt;
        }

        // Usa as teclas atuais, mesmo se o jogador trocou alguma.
        private static string HelpText()
        {
            InputActionAsset actions = MenuKit.Instance.Input.Actions;
            bool pad = CameraFeel.UsingGamepad();
            string Key(string action) => BindingNames.Get(actions[action], pad);
            string fly = ZeroGravity.Active ? " subir   " + Key("Descend") + " descer   " : " pular/planar   " + Key("Descend") + " descida com impacto   ";
            return BindingNames.Movement(actions["Move"], pad) + " mover   " + Key("Jump") + fly + Key("Dash") + " dash\n" +
                   Key("Fire") + " atirar   " + Key("Aim") + " mirar   " + Key("Missile") + " segurar: mísseis   " + (pad ? "START" : "ESC") + " pause";
        }

        private Vector2 ToCanvas(Vector3 world) => aim.ScreenOffset(world) * HudUI.ScreenHeight;

        // Vermelho só nas bordas: avisa do dano sem tampar o centro da tela.
        private static Sprite NewVignette()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) / (size - 1f) * 2f - Vector2.one;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (p.magnitude - 0.85f) / 0.55f)));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f);
        }
    }
}
