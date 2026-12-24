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
            MenuKit.Select(first);
            music.Play();
            if (GameSession.OpenBase) OpenBase();
            GameSession.OpenBase = false;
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
            const string start = "   <size=19><color=#FFC857>COMECE AQUI</color></size>";
            tutorialButton.GetComponentInChildren<Text>().text = "TUTORIAL" + (save.runs == 0 && !save.tutorialDone ? start : "");
            contractButton.GetComponentInChildren<Text>().text = "CONTRATO" + (save.runs == 0 && save.tutorialDone ? start : "");
            int engrams = SaveSystem.Current.engrams.Count;
            baseButton.GetComponentInChildren<Text>().text = engrams == 0 ? "BASE" : "BASE   <size=19><color=#FFC857>" + engrams + (engrams == 1 ? " ENGRAMA" : " ENGRAMAS") + "</color></size>";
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
            if (!baseScreen.ShowsShip) mecha.transform.parent.Rotate(0f, turnSpeed * (baseScreen.IsOpen ? 2.5f : 1f) * Time.deltaTime, 0f);
            if (loading.gameObject.activeSelf) loading.text = "CARREGANDO" + new string('.', 1 + Mathf.FloorToInt(Time.unscaledTime * 3f) % 3);
            if (buttons.gameObject.activeSelf) ShowInfo();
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
