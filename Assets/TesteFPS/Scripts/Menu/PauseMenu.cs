using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TesteFPS
{
    // Pause da cena do jogo: Esc no teclado, Start no controle. Congela o jogo e o som.
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }

        [SerializeField] private PauseMap map;

        private const float ColumnX = -480f; // botões à esquerda, mapa à direita

        private MenuKit kit;
        private RectTransform canvas, panel;
        private SettingsPanel settings;
        private Button first, settingsButton, leaveButton;
        private Text build; // nível e abates
        private BuildStrip strip; // cartas desta partida
        private bool leaving;
        private bool confirmLeave; // abandonar pede dois cliques: quem pausa correndo pode cair no botão sem querer

        private void Awake() => IsPaused = false;
        private void OnDestroy() => IsPaused = false;

        private void Start()
        {
            kit = MenuKit.Instance;
            kit.Input.SetGameplayEnabled(true);
            ViewModeController.SetCursor(true);

            canvas = kit.NewCanvas("Pause", 100);
            panel = HudUI.NewRect("Painel", canvas);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.sizeDelta = Vector2.zero;
            kit.NewShade(panel, 0.5f);
            HudUI.NewPlate("Coluna", panel, kit.Style, new Vector2(760f, 780f), new Vector2(ColumnX, 20f));
            HudUI.NewCode(panel, kit.Style, RunController.IsRunning ? "S01" : "T01", RunController.IsRunning ? "PÁTIO" : "TREINO", new Vector2(ColumnX - 380f, 382f), 56f);
            kit.NewText(panel, "PAUSADO", new Vector2(ColumnX, 276f), 84, TextAnchor.MiddleCenter, true);
            first = Item("CONTINUAR", 150f, () => SetPaused(false));
            settingsButton = Item("CONFIGURAÇÕES", 64f, OpenSettings);
            leaveButton = Item(RunController.IsRunning ? "ABANDONAR CONTRATO" : "VOLTAR AO MENU", -22f, BackToMenu);
            if (RunController.IsRunning) kit.Warn(leaveButton);
            if (RunController.IsRunning) kit.NewText(panel, "Abandonar não paga e perde os engramas da mochila.", new Vector2(ColumnX, -86f), 20, TextAnchor.MiddleCenter);
            MenuKit.LinkColumn(new[] { first, settingsButton, leaveButton });
            build = kit.NewText(panel, "", new Vector2(ColumnX, -160f), 22, TextAnchor.UpperCenter);
            build.horizontalOverflow = HorizontalWrapMode.Wrap;
            build.rectTransform.sizeDelta = new Vector2(700f, 40f);
            if (RunController.IsRunning) strip = BuildStrip.Create(panel, new Vector2(ColumnX, -270f));
            build.color = kit.Style.Label;
            MenuHints.Create(panel, new Vector2(0f, -460f), "ENTER|A|Confirmar", "ESC|B|Continuar");
            settings = SettingsPanel.Create(canvas);
            canvas.gameObject.SetActive(false);
        }

        private Button Item(string label, float y, System.Action onClick) => kit.NewButton(panel, label, new Vector2(ColumnX, y), new Vector2(460f, 74f), onClick);

        private void Update()
        {
            if (GameSession.IsLoading) return; // pausar durante a troca de cena deixaria a próxima congelada
            if (leaving || settings.IsOpen || settingsClosedFrame == Time.frameCount) return;
            bool toggle = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                          (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
            if (toggle) SetPaused(!IsPaused);
            else if (IsPaused && MenuKit.CancelPressed) SetPaused(false);
            else if (IsPaused && EventSystem.current.currentSelectedGameObject == null) MenuKit.Select(first);
        }

        // Alt+Tab pausa sozinho.
        private void OnApplicationFocus(bool focused)
        {
            if (GameSession.IsLoading) return;
            if (!focused && !Application.isEditor && canvas != null && !IsPaused && !leaving) SetPaused(true);
        }

        private void SetPaused(bool value)
        {
            IsPaused = value;
            if (value) GameClock.Stop(this);
            else GameClock.Resume(this);
            AudioListener.pause = value;
            CameraFeel.Instance.StopRumble();
            canvas.gameObject.SetActive(value);
            if (!value) kit.PlayBack();
            if (!value) return;
            MenuKit.Select(first);
            MenuFade.Play(panel);
            confirmLeave = false;
            RunController run = RunController.Instance;
            build.text = run == null ? "" : "NÍVEL " + run.Progress.Level + "     " + run.Kills + " ABATES";
            if (run != null) strip.Draw(run.Progress);
            map.Draw(panel, new Vector2(400f, 60f));
            if (RunController.IsRunning) leaveButton.GetComponentInChildren<Text>().text = "ABANDONAR CONTRATO";
        }

        private int settingsClosedFrame = -1; // o mesmo Esc que fecha as configurações não pode despausar

        private void OpenSettings()
        {
            panel.gameObject.SetActive(false);
            settings.Open(() =>
            {
                settingsClosedFrame = Time.frameCount;
                panel.gameObject.SetActive(true);
                MenuKit.Select(settingsButton);
            });
        }

        private void BackToMenu()
        {
            if (RunController.IsRunning && !confirmLeave)
            {
                confirmLeave = true;
                leaveButton.GetComponentInChildren<Text>().text = "CONFIRMAR: ABANDONAR";
                kit.Deny("ABANDONAR PERDE O PAGAMENTO E OS ENGRAMAS. CLIQUE DE NOVO PARA CONFIRMAR");
                return;
            }
            leaving = true;
            IsPaused = false;
            if (RunController.IsRunning) RunController.Instance.Leave();
            PlayerPrefs.Save();
            GameSession.Load(GameSession.MenuScene);
        }
    }
}
