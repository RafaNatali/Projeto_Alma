using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TesteFPS
{
    // Tela inicial.
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private AudioSource music;
        [SerializeField] private Animator mecha;
        [Tooltip("Giro lento do mecha no fundo (graus por segundo).")]
        [SerializeField] private float turnSpeed = 8f;

        [SerializeField] private TextAsset creditsText;
        [SerializeField] private BaseScreen baseScreen;

        private MenuKit kit;
        private RectTransform buttons;
        private Text loading;
        private SettingsPanel settings;
        private CreditsPanel credits;
        private Button first, baseButton, settingsButton, creditsButton;
        private RectTransform canvas;

        private void Start()
        {
            kit = MenuKit.Instance;
            kit.Input.SetGameplayEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            mecha.SetBool("Grounded", true);

            canvas = kit.NewCanvas("Menu", 10);
            buttons = HudUI.NewRect("Botões", canvas, new Vector2(-560f, 0f));
            Text title = kit.NewText(buttons, "ALMA", new Vector2(-220f, 360f), 150, TextAnchor.MiddleLeft, true);
            HudUI.AddEdge(title, 2f);
            HudUI.AddEdge(kit.NewText(buttons, "VERSÃO DE TESTE", new Vector2(-212f, 266f), 26, TextAnchor.MiddleLeft), 1f);
            first = Item("CONTRATO", 160f, () => Play(GameMode.Contrato, false));
            baseButton = Item("BASE", 80f, OpenBase);
            Item("CONTRATO CURTO", 0f, () => Play(GameMode.ContratoCurto, false));
            Item("TREINO", -80f, () => Play(GameMode.Treino, false));
            Item("TUTORIAL", -160f, () => Play(GameMode.Treino, true));
            settingsButton = Item("CONFIGURAÇÕES", -240f, OpenSettings);
            creditsButton = Item("CRÉDITOS", -320f, OpenCredits);
            Item("SAIR", -400f, Quit);
            loading = kit.NewText(canvas, "CARREGANDO...", Vector2.zero, 34, TextAnchor.MiddleCenter, true);
            loading.gameObject.SetActive(false);
            settings = SettingsPanel.Create(canvas);
            credits = CreditsPanel.Create(canvas, creditsText.text);
            MenuKit.Select(first);
            music.Play();
            if (GameSession.OpenBase) OpenBase();
            GameSession.OpenBase = false;
        }

        private Button Item(string label, float y, System.Action onClick) => kit.NewButton(buttons, label, new Vector2(0f, y), new Vector2(440f, 74f), onClick, TextAnchor.MiddleLeft);

        private void Update()
        {
            mecha.transform.parent.Rotate(0f, turnSpeed * (baseScreen.IsOpen ? 2.5f : 1f) * Time.deltaTime, 0f);
            // Clicar no vazio tira a seleção; sem isto o teclado e o controle parariam de funcionar.
            if (!settings.IsOpen && EventSystem.current.currentSelectedGameObject == null && buttons.gameObject.activeSelf) MenuKit.Select(first);
        }

        private void Play(GameMode mode, bool tutorial)
        {
            buttons.gameObject.SetActive(false);
            loading.gameObject.SetActive(true);
            GameSession.Load(GameSession.GameScene, mode, tutorial);
        }

        private void OpenBase()
        {
            buttons.gameObject.SetActive(false);
            baseScreen.Open(canvas, () =>
            {
                buttons.gameObject.SetActive(true);
                MenuKit.Select(baseButton);
            }, mode => Play(mode, false));
        }

        private void OpenSettings()
        {
            buttons.gameObject.SetActive(false);
            settings.Open(() =>
            {
                buttons.gameObject.SetActive(true);
                MenuKit.Select(settingsButton);
            });
        }

        private void OpenCredits()
        {
            buttons.gameObject.SetActive(false);
            credits.Open(() =>
            {
                buttons.gameObject.SetActive(true);
                MenuKit.Select(creditsButton);
            });
        }

        private void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
