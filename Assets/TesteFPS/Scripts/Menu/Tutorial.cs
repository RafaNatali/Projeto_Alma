using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TesteFPS
{
    // Ensina um comando por vez e só avança quando o jogador faz. Liga pelo botão Tutorial do menu.
    public class Tutorial : MonoBehaviour
    {
        private class Step
        {
            public string title;
            public Func<string> text;      // função: os nomes das teclas mudam conforme o aparelho em uso
            public Func<float> progress;   // 1 = feito
        }

        [Header("Componentes")]
        [SerializeField] private ThirdPersonCameraController look;
        [SerializeField] private AimSystem aim;
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private MissileSystem missiles;
        [SerializeField] private EnemySpawner spawner;

        [Tooltip("Tempo mostrando que a etapa foi feita, antes da próxima (s).")]
        [SerializeField] private float doneTime = 0.9f;

        private readonly List<Step> steps = new List<Step>();
        private MenuKit kit;
        private RectTransform panel;
        private Text title, body, footer;
        private Image bar;
        private int index;
        private float doneTimer = -1f;

        // Contadores da etapa atual. Zeram a cada etapa.
        private float turned, walked, hovered;
        private int jumps, airJumps, dashes, switches, autoHits, aimedHits, salvos;
        private bool heated;

        private void Start()
        {
            if (!GameSession.Tutorial)
            {
                enabled = false;
                return;
            }
            kit = MenuKit.Instance;
            BuildSteps();
            BuildPanel();
            Player.Instance.OnJumped += Player_Jumped;
            Player.Instance.OnAirJumped += Player_AirJumped;
            Player.Instance.OnDashExecuted += Player_Dash;
            ViewModeController.Instance.OnModeChanged += View_Changed;
            Enemy.OnAnyDamaged += Enemy_Damaged;
            missiles.OnLaunched += Missiles_Launched;
            Show(0);
        }

        private void OnDestroy()
        {
            if (kit == null) return; // não era o tutorial
            Enemy.OnAnyDamaged -= Enemy_Damaged;
            if (Player.Instance != null)
            {
                Player.Instance.OnJumped -= Player_Jumped;
                Player.Instance.OnAirJumped -= Player_AirJumped;
                Player.Instance.OnDashExecuted -= Player_Dash;
            }
            if (ViewModeController.Instance != null) ViewModeController.Instance.OnModeChanged -= View_Changed;
            if (missiles != null) missiles.OnLaunched -= Missiles_Launched;
        }

        private void Player_Jumped(object sender, EventArgs e) => jumps++;
        private void Player_AirJumped(object sender, EventArgs e) => airJumps++;
        private void Player_Dash(object sender, EventArgs e) => dashes++;
        private void View_Changed(object sender, EventArgs e) => switches++;
        private void Missiles_Launched() => salvos++;

        private void Enemy_Damaged(EnemyHit hit)
        {
            if (hit.fromMissile) return;
            if (aim.IsAiming) aimedHits++;
            else autoHits++;
        }

        private void BuildSteps()
        {
            Add("OLHAR", () => Pad ? "Mova o ANALÓGICO DIR para olhar em volta." : "Mova o MOUSE para olhar em volta.", () => turned / 120f);
            Add("ANDAR", () => "Ande com " + BindingNames.Movement(kit.Input.Actions["Move"], Pad) + ".", () => walked / 15f);
            Add("PULAR", () => "Aperte " + Key("Jump") + " para pular.", () => jumps);
            Add("PULO DUPLO", () => "No ar, aperte " + Key("Jump") + " outra vez para subir mais.", () => airJumps);
            Add("PLANAR", () => "Pule e continue segurando " + Key("Jump") + ". O mecha plana enquanto houver PROPULSOR, que recarrega no chão.", () => hovered / 1f);
            Add("DASH", () => "Aperte " + Key("Dash") + " para dar um dash na direção em que anda. Gasta ENERGIA, que volta sozinha. Faça 2.", () => dashes / 2f);
            Add("TROCAR DE CÂMERA", () => "Aperte " + Key("SwitchView") + " para alternar entre primeira e terceira pessoa. Vá e volte.", () => switches / 2f);
            Add("MIRA AUTOMÁTICA", () => "Vire para um boneco. Quem entra no círculo é travado sozinho. Segure " + Key("Fire") + " e acerte 5 tiros sem mirar.", () => autoHits / 5f);
            Add("MIRA FOCADA", () => "Segure " + Key("Aim") + ": agora a mira é sua, mais precisa. Acerte 5 tiros. Na cabeça o dano é maior.", () => aimedHits / 5f);
            Add("CALOR DA ARMA", () => heated ? "Solte o tiro e espere a arma esfriar." : "Segure " + Key("Fire") + " até a arma ficar quente. Se chegar a 100%, ela trava por 2 segundos.", HeatProgress);
            Add("MÍSSEIS", () => "Segure " + Key("Missile") + " e passe a mira pelos bonecos para marcá-los. Solte para disparar. Cada míssil gasta ENERGIA.", () => salvos);
            Add("COMBATE", () => "Atire no botão verde da arena. Os bonecos passam a lutar com você. Outro tiro no botão para o combate.", () => spawner.InCombat ? 1f : 0f);
        }

        private void Add(string name, Func<string> text, Func<float> progress) => steps.Add(new Step { title = name, text = text, progress = progress });

        private static bool Pad => CameraFeel.UsingGamepad();
        private string Key(string action) => BindingNames.Get(kit.Input.Actions[action], Pad);

        private float HeatProgress()
        {
            if (weapons.Temperature > 0.7f) heated = true;
            return heated ? 0.7f + 0.3f * Mathf.InverseLerp(0.7f, 0.2f, weapons.Temperature) : weapons.Temperature;
        }

        private void BuildPanel()
        {
            RectTransform canvas = kit.NewCanvas("Tutorial", 5);
            panel = HudUI.NewImage("Painel", canvas, null, kit.Style.Plate, new Vector2(820f, 168f), new Vector2(0f, -310f)).rectTransform;
            title = kit.NewText(panel, "", new Vector2(-386f, 56f), 24, TextAnchor.MiddleLeft, true);
            body = kit.NewText(panel, "", new Vector2(0f, 6f), 24, TextAnchor.MiddleLeft);
            body.rectTransform.pivot = Vector2.one * 0.5f;
            body.rectTransform.sizeDelta = new Vector2(772f, 70f);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            footer = kit.NewText(panel, "", new Vector2(386f, 56f), 18, TextAnchor.MiddleRight);
            bar = HudUI.NewBar("Progresso", panel, kit.Style.Track, kit.Style.Neutral, new Vector2(772f, 8f), new Vector2(0f, -62f));
        }

        private void Show(int step)
        {
            index = step;
            doneTimer = -1f;
            turned = walked = hovered = 0f;
            jumps = airJumps = dashes = switches = autoHits = aimedHits = salvos = 0;
            heated = false;
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return; // pausado
            turned += look.LookDelta.magnitude;
            if (Player.Instance.IsGrounded) walked += new Vector2(Player.Instance.Velocity.x, Player.Instance.Velocity.z).magnitude * Time.deltaTime;
            if (Player.Instance.IsHovering) hovered += Time.deltaTime;

            Step step = steps[index];
            bool done = doneTimer >= 0f;
            float progress = done ? 1f : Mathf.Clamp01(step.progress());
            title.text = (index + 1) + "/" + steps.Count + "   " + step.title;
            body.text = done ? "Feito!" : step.text();
            footer.text = Pad ? "CRUZ BAIXO pula a etapa" : "TAB pula a etapa";
            bar.rectTransform.anchorMax = new Vector2(progress, 1f);

            if (!done && progress >= 1f)
            {
                doneTimer = doneTime;
                TesteAssets.Instance.Play2D(TesteAssets.Instance.weaponReady, 0.4f, 0f);
            }
            else if (done)
            {
                doneTimer -= Time.deltaTime;
                if (doneTimer < 0f) Next();
            }
            else if (SkipPressed()) Next();
        }

        private static bool SkipPressed() =>
            (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.dpad.down.wasPressedThisFrame);

        private void Next()
        {
            if (index + 1 < steps.Count)
            {
                Show(index + 1);
                return;
            }
            title.text = "TUTORIAL CONCLUÍDO";
            body.text = "Continue jogando à vontade. Para sair, " + (Pad ? "START" : "ESC") + " abre o pause.";
            footer.text = "";
            bar.transform.parent.gameObject.SetActive(false);
            GameSession.Tutorial = false;
            SaveSystem.Current.tutorialDone = true;
            SaveSystem.Save();
            enabled = false;
            Destroy(panel.gameObject, 7f);
        }
    }
}
