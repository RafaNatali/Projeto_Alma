using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TesteFPS
{
    // Tela inicial.
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private AudioSource music;

        [Header("Fundo: a colônia da Lua numa TV antiga")]
        [SerializeField] private Transform view;
        [Tooltip("Onde a câmera fica na abertura. Depois ela anda até o lugar dela no menu.")]
        [SerializeField] private Transform titleView;
        [Tooltip("Quanto a câmera leva para ir da abertura ao menu (s).")]
        [SerializeField] private float viewTime = 2.2f;
        [Tooltip("Filtro de TV de tubo, escuro e sem contraste, em cima da colônia.")]
        [SerializeField] private Volume titleVolume;
        [Tooltip("Quanto desse efeito continua no menu (0 a 1).")]
        [SerializeField, Range(0f, 1f)] private float menuTube = 1f;

        [Header("Abertura")]
        [SerializeField] private Sprite logo;
        [SerializeField] private Texture2D titleBackground;

        [SerializeField] private TextAsset creditsText;
        [SerializeField] private BaseScreen baseScreen;
        [SerializeField] private ContractScreen contracts;

        private MenuKit kit;
        private RectTransform buttons;
        private Text loading;
        private HudLabel info;
        private Button quitButton;
        private bool confirmQuit;
        private GameObject lastSelected;
        private readonly System.Collections.Generic.List<Button> items = new System.Collections.Generic.List<Button>();
        private readonly System.Collections.Generic.Dictionary<GameObject, string> infos = new System.Collections.Generic.Dictionary<GameObject, string>();
        private SettingsPanel settings;
        private CreditsPanel credits;
        private Button first, contractButton, baseButton, tutorialButton, settingsButton, creditsButton;
        private RectTransform canvas;
        private Vector3 viewHome;
        private Quaternion viewHomeTurn;
        private float viewStep = 1f; // 0 = abertura, 1 = menu
        private bool onTitle;

        private void Start()
        {
            kit = MenuKit.Instance;
            kit.Input.SetGameplayEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            viewHome = view.position;
            viewHomeTurn = view.rotation;

            canvas = kit.NewCanvas("Menu", 10);
            UIGrid.Create(canvas, HudStyle.Fade(kit.Style.Line, 0.22f));
            buttons = HudUI.NewRect("Botões", canvas, new Vector2(-560f, 0f));
            HudUI.NewImage("Logo", buttons, logo, Color.white, new Vector2(360f, 140f), new Vector2(-40f, 330f)).preserveAspect = true;
            HudUI.AddEdge(kit.NewText(buttons, "VERSÃO DE TESTE", new Vector2(1420f, 480f), 22, TextAnchor.MiddleRight), 1f);
            first = contractButton = Item("CONTRATO", 160f, () => OpenContracts(ReturnFromContracts), "Escolher o lugar, a duração e a ameaça da próxima missão.");
            baseButton = Item("BASE", 80f, OpenBase, "Trocar equipamento, abrir engramas, comprar melhorias e pagar a dívida.");
            Item("TREINO", 0f, () => Play(GameMode.Treino, false), "Arena livre para testar movimento e tiro. Não vale dinheiro.");
            tutorialButton = Item("TUTORIAL", -80f, () => Play(GameMode.Treino, true), "Aprenda os comandos, um de cada vez.");
            settingsButton = Item("CONFIGURAÇÕES", -160f, OpenSettings, "Controles, teclas, gráficos, áudio e opções de leitura.");
            creditsButton = Item("CRÉDITOS", -240f, OpenCredits, "Autores dos modelos, sons, músicas e ícones.");
            quitButton = Item("SAIR", -320f, Quit, "Fechar o jogo. Seu progresso já está salvo.");
            MenuKit.LinkColumn(items);
            info = new HudLabel("Descrição", buttons, kit.Style, new Vector2(-220f, -468f), 22, false);
            info.rect.pivot = new Vector2(0f, 0.5f);
            MenuHints.Create(buttons, new Vector2(1180f, -500f), "SETAS|CRUZ|Escolher", "ENTER|A|Confirmar");
            // Quem nunca jogou começa pelo tutorial. Nada fica bloqueado.
            if (SaveSystem.Current.runs == 0 && !SaveSystem.Current.tutorialDone) first = tutorialButton;
            ShowBadges();
            MenuFade.Play(buttons);
            loading = kit.NewText(canvas, "CARREGANDO...", Vector2.zero, 34, TextAnchor.MiddleCenter, true);
            loading.gameObject.SetActive(false);
            settings = SettingsPanel.Create(canvas);
            credits = CreditsPanel.Create(canvas, creditsText.text);
            music.Play();
            if (GameSession.OpenBase) OpenBase();
            else if (TitleScreen.Seen) MenuKit.Select(first);
            else ShowTitle();
            GameSession.OpenBase = false;
        }

        // A abertura cobre tudo. O menu só aparece depois que a pessoa aperta um botão.
        private void ShowTitle()
        {
            onTitle = true;
            viewStep = 0f;
            buttons.gameObject.SetActive(false);
            TitleScreen.Create(canvas, logo, titleBackground, () =>
            {
                onTitle = false;
                buttons.gameObject.SetActive(true);
                MenuFade.Play(buttons);
                MenuKit.Select(first);
            });
        }

        private Button Item(string label, float y, System.Action onClick, string about)
        {
            Button button = kit.NewButton(buttons, label, new Vector2(0f, y), new Vector2(440f, 74f), onClick, TextAnchor.MiddleLeft);
            items.Add(button);
            infos.Add(button.gameObject, about);
            return button;
        }

        // Lembra que há engramas esperando na Oficina.
        private void ShowBadges()
        {
            SaveData save = SaveSystem.Current;
            const string start = "   <size=19><color=#B4FFEE>COMECE AQUI</color></size>";
            tutorialButton.GetComponentInChildren<Text>().text = "TUTORIAL" + (save.runs == 0 && !save.tutorialDone ? start : "");
            contractButton.GetComponentInChildren<Text>().text = "CONTRATO" + (save.runs == 0 && save.tutorialDone ? start : "");
            int engrams = SaveSystem.Current.engrams.Count;
            baseButton.GetComponentInChildren<Text>().text = engrams == 0 ? "BASE" : "BASE   <size=19><color=#B4FFEE>" + engrams + (engrams == 1 ? " ENGRAMA" : " ENGRAMAS") + "</color></size>";
        }

        private void ShowInfo()
        {
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected == lastSelected) return;
            lastSelected = selected;
            info.Set(selected != null && infos.TryGetValue(selected, out string about) ? about : "", kit.Style.Neutral);
            if (!confirmQuit || selected == quitButton.gameObject) return;
            confirmQuit = false; // mudou de ideia
            quitButton.GetComponentInChildren<Text>().text = "SAIR";
        }

        private void Update()
        {
            if (!baseScreen.ShowsShip) MoveView();
            if (loading.gameObject.activeSelf) loading.text = "CARREGANDO" + new string('.', 1 + Mathf.FloorToInt(Time.unscaledTime * 3f) % 3);
            if (buttons.gameObject.activeSelf) ShowInfo();
            // Clicar no vazio tira a seleção; sem isto o teclado e o controle parariam de funcionar.
            if (!settings.IsOpen && EventSystem.current.currentSelectedGameObject == null && buttons.gameObject.activeSelf) MenuKit.Select(first);
        }

        // A câmera anda da abertura até o menu e fica balançando de leve.
        private void MoveView()
        {
            if (!onTitle) viewStep = Mathf.MoveTowards(viewStep, 1f, Time.deltaTime / viewTime);
            float eased = Mathf.SmoothStep(0f, 1f, viewStep);
            titleVolume.weight = Mathf.Lerp(1f, menuTube, eased);
            Vector3 drift = new Vector3(Mathf.Sin(Time.time * 0.13f) * 0.12f, Mathf.Sin(Time.time * 0.17f) * 0.06f, 0f);
            view.SetPositionAndRotation(Vector3.Lerp(titleView.position, viewHome, eased) + drift, Quaternion.Slerp(titleView.rotation, viewHomeTurn, eased));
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
                ShowBadges();
                MenuFade.Play(buttons);
                MenuKit.Select(baseButton);
            }, OpenContracts);
        }

        // whenClosed: o que fazer se a pessoa voltar sem aceitar. A base usa a mesma tela.
        private void OpenContracts(System.Action whenClosed)
        {
            buttons.gameObject.SetActive(false);
            contracts.Open(canvas, whenClosed, mode => Play(mode, false));
        }

        private void ReturnFromContracts()
        {
            buttons.gameObject.SetActive(true);
            MenuFade.Play(buttons);
            MenuKit.Select(contractButton);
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
            if (!confirmQuit)
            {
                confirmQuit = true;
                quitButton.GetComponentInChildren<Text>().text = "CONFIRMAR: SAIR";
                return;
            }
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
