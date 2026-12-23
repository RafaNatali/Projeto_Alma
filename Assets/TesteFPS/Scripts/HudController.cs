using System.Collections.Generic;
using UnityEngine;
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
        private UIArc circle, missileCircle, healthArc, fuelArc, missileArc, candidateRing;
        private Image centerDot, centerCross, centerAim, target, hit, damageFlash;
        private Text killsText, statusText, lockText, distanceText;
        private readonly UIArc[] damageArcs = new UIArc[4];
        private readonly Vector3[] damageOrigins = new Vector3[4];
        private readonly float[] damageTimers = new float[4];
        private int nextDamageArc;
        private readonly List<Image> markers = new List<Image>();
        private readonly List<Image> blips = new List<Image>();
        private readonly Dictionary<Enemy, float> markTime = new Dictionary<Enemy, float>();
        private RectTransform radar;
        private float hitTimer, killTimer, damageTimer, killPop, hintTimer = 14f;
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
            hit = NewImage("Acerto", root, hitMarker, Color.white, Vector2.one * 70f);

            distanceText = NewText("", Vector2.zero, 22, TextAnchor.MiddleCenter, locked);
            candidateRing = NewArc("Marcando", root, missileColor, 46f, 5f, 90f, -360f);
            for (int i = 0; i < damageArcs.Length; i++) damageArcs[i] = NewArc("Origem do dano", root, locked, 265f, 12f, 72f, 36f);

            // Vida à direita, combustível à esquerda, míssil embaixo: curvas em volta da mira.
            NewArc("Vida fundo", root, dim, 330f, 7f, -28f, 56f);
            healthArc = NewArc("Vida", root, main, 330f, 7f, -28f, 56f);
            NewArc("Combustivel fundo", root, dim, 330f, 7f, 208f, -56f);
            fuelArc = NewArc("Combustivel", root, main, 330f, 7f, 208f, -56f);
            NewArc("Missil fundo", root, dim, 330f, 4f, 248f, 44f);
            missileArc = NewArc("Missil", root, missileColor, 330f, 4f, 248f, 44f);

            NewText("BLINDAGEM", new Vector2(395f, -190f), 24, TextAnchor.MiddleLeft, new Color(main.r, main.g, main.b, 0.75f));
            NewText("PROPULSOR", new Vector2(-395f, -190f), 24, TextAnchor.MiddleRight, new Color(main.r, main.g, main.b, 0.75f));
            lockText = NewText("", new Vector2(0f, 365f), 30, TextAnchor.MiddleCenter, missileColor);
            statusText = NewText("", new Vector2(0f, 250f), 40, TextAnchor.MiddleCenter, locked);

            killsText = NewText("", Vector2.zero, 34, TextAnchor.UpperRight, main);
            Anchor(killsText.rectTransform, Vector2.one, new Vector2(-250f, -50f));

            BuildRadar();
            Text help = NewText("WASD mover   ESPAÇO pular/planar   SHIFT dash\nESQ atirar   DIR mirar   Q segurar: mísseis   V câmera", Vector2.zero, 20, TextAnchor.LowerCenter, main);
            help.name = "Ajuda";
            Anchor(help.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 60f));
            helpText = help;
        }

        private Text helpText;

        private void OnEnable() => Enemy.OnAnyDamaged += EnemyDamaged;
        private void OnDisable() => Enemy.OnAnyDamaged -= EnemyDamaged;
        private void Start() => PlayerHealth.Instance.OnDamaged += PlayerDamaged;

        private void PlayerDamaged(Vector3 origin)
        {
            damageTimer = 1f;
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
            hitTimer = 1f;
            if (!died) return;
            killTimer = 1f;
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

            hitTimer = Mathf.MoveTowards(hitTimer, 0f, dt / 0.18f);
            killTimer = Mathf.MoveTowards(killTimer, 0f, dt / 0.4f);
            hit.color = killTimer > 0f ? new Color(locked.r, locked.g, locked.b, killTimer) : new Color(1f, 1f, 1f, hitTimer);
            hit.rectTransform.localScale = Vector3.one * (0.8f + 0.5f * Mathf.Max(hitTimer * 0.6f, killTimer));
            hit.rectTransform.anchoredPosition = aim.AutoTarget != null ? ToCanvas(aim.AutoTarget.Center) : Vector2.zero;

            damageTimer = Mathf.MoveTowards(damageTimer, 0f, dt / 0.35f);
            float low = Mathf.Clamp01(1f - PlayerHealth.Instance.Normalized / 0.3f) * (0.08f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f));
            damageFlash.color = new Color(1f, 0.1f, 0.05f, damageTimer * 0.45f + low * 3f);

            shownHealth = Mathf.Lerp(shownHealth, PlayerHealth.Instance.Normalized, 1f - Mathf.Exp(-12f * dt));
            healthArc.Set(330f, shownHealth);
            healthArc.color = shownHealth < 0.3f ? locked : main;
            fuelArc.Set(330f, Player.Instance.FuelNormalized);
            missileArc.Set(330f, missiles.Ready);

            killPop = Mathf.MoveTowards(killPop, 0f, dt / 0.2f);
            killsText.text = "ABATES  " + spawner.Kills.ToString("000");
            killsText.rectTransform.localScale = Vector3.one * (1f + killPop * 0.18f);
            statusText.text = PlayerHealth.IsDead ? "MECHA DESTRUÍDO" : "";

            cockpitLines.gameObject.SetActive(ViewModeController.Instance.ShowsCockpit);
            cockpitLines.localRotation = Quaternion.Euler(0f, 0f, -Player.Instance.transform.InverseTransformDirection(Player.Instance.Velocity).x * 0.12f);

            hintTimer -= dt;
            helpText.color = new Color(main.r, main.g, main.b, Mathf.Clamp01(hintTimer) * 0.8f);
        }

        private void UpdateReticle(float aimBlend)
        {
            Enemy current = aim.AutoTarget != null ? aim.AutoTarget : aim.AssistTarget;
            float distance = current != null ? Vector3.Distance(Player.Instance.transform.position, current.Center) : 0f;
            Color color = current == null ? main : distance <= effectiveRange ? locked : farLocked;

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
            target.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 90f);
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
            Tick(NewArc("Arco D", cockpitLines, thin, 620f, 2f, -38f, 76f), 38, 12f);
            Tick(NewArc("Arco E", cockpitLines, thin, 620f, 2f, 142f, 76f), 38, 12f);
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

        private static RectTransform NewRect(string label, Transform parent)
        {
            RectTransform rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image NewImage(string label, Transform parent, Sprite sprite, Color color, Vector2 size)
        {
            Image image = NewRect(label, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        private static UIArc NewArc(string label, Transform parent, Color color, float radius, float thickness, float start, float sweep)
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

        private Text NewText(string content, Vector2 position, int size, TextAnchor anchor, Color color)
        {
            Text text = NewRect("Texto " + content, root).gameObject.AddComponent<Text>();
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
