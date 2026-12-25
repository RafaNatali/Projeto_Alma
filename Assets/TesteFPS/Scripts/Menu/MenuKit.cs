using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TesteFPS
{
    // Existe um em cada cena. Cria as peças dos menus (no estilo do HUD) e aplica as configurações salvas.
    [DefaultExecutionOrder(-40)]
    public class MenuKit : MonoBehaviour
    {
        public static MenuKit Instance { get; private set; }

        [Header("Componentes")]
        [SerializeField] private HudStyle style;
        [SerializeField] private GameInput gameInput;
        [Tooltip("Prefab do jogador: é dele que saem os valores padrão de FOV.")]
        [SerializeField] private CameraFeel cameraDefaults;
        [Tooltip("Só na cena do jogo. No menu inicial fica vazio.")]
        [SerializeField] private ThirdPersonCameraController look;

        [Tooltip("Linhas de varredura das imagens.")]
        [SerializeField] private Texture2D scanLines;

        [Header("Som")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup interfaceGroup;
        [SerializeField] private AudioClip moveSound;
        [SerializeField] private AudioClip confirmSound;
        [SerializeField] private AudioClip deniedSound;
        [SerializeField] [Range(0f, 1f)] private float soundVolume = 0.25f;

        // Parâmetros expostos no Mixer_Teste.
        private const string MasterVolume = "VolumeGeral";
        private const string MusicVolume = "VolumeMusica";
        private static readonly string[] EffectVolumes = { "VolumeArmas", "VolumeInimigos", "VolumeExplosoes", "VolumeInterface", "VolumeMovimento" };
        private static readonly Dictionary<string, float> MixerDefaults = new Dictionary<string, float>();
        // Valores originais do URP, para a qualidade Alta ser exatamente a do projeto.
        private static float defaultShadowDistance = -1f;
        private static int defaultMsaa;

        public HudStyle Style => style;
        public GameInput Input => gameInput;
        public Texture2D ScanLines => scanLines;
        public AudioMixerGroup InterfaceGroup => interfaceGroup;
        public float DefaultFovTps => cameraDefaults.TpsFov;

        private AudioSource source;
        private AudioSource backSource; // o mesmo clique, mais grave
        private MenuToast toast;
        private bool silent; // a seleção feita pelo código não faz som

        // -1 ou 1 quando a pessoa pede a aba anterior ou a próxima: Q e E no teclado, LB e RB no controle.
        public static int TabStep
        {
            get
            {
                Keyboard keys = Keyboard.current;
                Gamepad pad = Gamepad.current;
                if ((keys != null && keys.qKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame)) return -1;
                if ((keys != null && keys.eKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame)) return 1;
                return 0;
            }
        }

        public static bool CancelPressed =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

        private void Awake()
        {
            Instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.ignoreListenerPause = true; // os menus fazem som com o jogo pausado
            source.outputAudioMixerGroup = interfaceGroup;
            backSource = gameObject.AddComponent<AudioSource>();
            backSource.playOnAwake = false;
            backSource.ignoreListenerPause = true;
            backSource.outputAudioMixerGroup = interfaceGroup;
            backSource.pitch = 0.72f;
            toast = MenuToast.Create(this);
            FpsMeter.Create(this);

            GameObject events = new GameObject("EventSystem", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private void OnEnable() => GameSettings.OnChanged += Apply;
        private void OnDisable() => GameSettings.OnChanged -= Apply;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            Apply();
            ApplyResolution();
        }

        private void Apply()
        {
            GameSettings.Data data = GameSettings.Current;

            gameInput.Actions.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(data.bindings)) gameInput.Actions.LoadBindingOverridesFromJson(data.bindings);
            if (look != null)
            {
                look.MouseScale = data.mouse;
                look.GamepadScale = data.gamepad;
                look.InvertY = data.invertY;
            }

            SetVolume(MasterVolume, data.master);
            SetVolume(MusicVolume, data.music);
            foreach (string parameter in EffectVolumes) SetVolume(parameter, data.effects);

            QualitySettings.vSyncCount = data.vsync ? 1 : 0;
            Application.targetFrameRate = data.fpsLimit > 0 ? data.fpsLimit : -1;
            FilmFeature.LensStrength = data.film;
            FilmFeature.Simple = data.quality == 0;
            EffectSwitches.Apply(data);
            ApplyQuality(data.quality);
        }

        // Soma ao volume que o grupo já tem no mixer. 100% = o volume da mixagem.
        private void SetVolume(string parameter, float value)
        {
            if (!MixerDefaults.TryGetValue(parameter, out float decibels))
            {
                mixer.GetFloat(parameter, out decibels);
                MixerDefaults[parameter] = decibels;
            }
            mixer.SetFloat(parameter, value <= 0.001f ? -80f : Mathf.Max(-80f, decibels + 20f * Mathf.Log10(value)));
        }

        // No editor não faz nada: mudaria o arquivo de configuração do URP do projeto.
        private static void ApplyQuality(int quality)
        {
            if (Application.isEditor || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return;
            if (defaultShadowDistance < 0f)
            {
                defaultShadowDistance = urp.shadowDistance;
                defaultMsaa = urp.msaaSampleCount;
            }
            urp.renderScale = quality == 0 ? 0.7f : quality == 1 ? 0.85f : 1f;
            urp.shadowDistance = defaultShadowDistance * (quality == 0 ? 0.5f : quality == 1 ? 0.75f : 1f);
            urp.msaaSampleCount = quality == 0 ? 1 : defaultMsaa;
        }

        public static void ApplyResolution()
        {
            if (Application.isEditor) return;
            GameSettings.Data data = GameSettings.Current;
            FullScreenMode mode = data.windowMode == 1 ? FullScreenMode.ExclusiveFullScreen : data.windowMode == 2 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            int width = data.width > 0 ? data.width : Display.main.systemWidth;
            int height = data.height > 0 ? data.height : Display.main.systemHeight;
            if (Screen.width != width || Screen.height != height || Screen.fullScreenMode != mode) Screen.SetResolution(width, height, mode);
        }

        public void PlayMove()
        {
            if (!silent) source.PlayOneShot(moveSound, soundVolume * 0.6f);
        }

        public void PlayBack() => backSource.PlayOneShot(confirmSound, soundVolume);

        // Aviso do que aconteceu.
        public void PlaceToast(Vector2 position) => toast.Place = position;

        public void Toast(string text) => toast.Show(text, false);

        // Aviso de que não deu, com o motivo.
        public void Deny(string reason)
        {
            source.PlayOneShot(deniedSound, soundVolume * 1.4f);
            toast.Show(reason, true);
        }

        // Botão que não pode ser usado agora. Continua no caminho do direcional e, ao clicar, diz o motivo.
        public void Block(Button button, string reason)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => Deny(reason));
            ColorBlock colors = button.colors;
            colors.normalColor = colors.highlightedColor = HudStyle.Fade(style.Row, 0.4f);
            button.colors = colors;
            foreach (Text text in button.GetComponentsInChildren<Text>()) text.color = HudStyle.Fade(text.color, 0.45f);
        }

        public void PlayConfirm() => source.PlayOneShot(confirmSound, soundVolume);

        // ---------- Peças ----------

        public RectTransform NewCanvas(string label, int order)
        {
            GameObject canvasObject = new GameObject(label, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, HudUI.ScreenHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // em telas menos largas o menu encolhe em vez de cortar
            return canvasObject.GetComponent<RectTransform>();
        }

        // Escurece a tela inteira e impede cliques no que está atrás.
        public Image NewShade(Transform parent, float alpha)
        {
            Image shade = HudUI.NewImage("Fundo", parent, null, new Color(0f, 0.012f, 0.012f, alpha), Vector2.zero);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.raycastTarget = true;
            UIGrid.Create(shade.transform, HudStyle.Fade(style.Line, 0.3f));
            return shade;
        }

        // A fonte dos títulos é estreita: um pouco maior ela ocupa o mesmo espaço e lê melhor.
        public Text NewText(Transform parent, string content, Vector2 position, int size, TextAnchor anchor, bool bold = false) =>
            HudUI.NewText(parent, bold ? style.Bold : style.Regular, content, position, bold ? Mathf.RoundToInt(size * 1.15f) : size, anchor, style.Neutral);

        public Text NewNumber(Transform parent, string content, Vector2 position, int size, TextAnchor anchor) =>
            HudUI.NewText(parent, style.Mono, content, position, size, anchor, style.Neutral);

        // Ação principal da tela: a única placa cheia.
        public void Primary(Button button)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = colors.highlightedColor = style.Accent;
            button.colors = colors;
            button.GetComponentInChildren<Text>().color = style.Ink;
        }

        // Botão que apaga, vende ou abandona: texto vermelho, e placa vermelha quando escolhido.
        public void Warn(Button button)
        {
            button.GetComponentInChildren<Text>().color = style.DangerText;
            ColorBlock colors = button.colors;
            colors.selectedColor = style.Danger;
            button.colors = colors;
        }

        // Placa grande, com muita coisa colorida dentro: quando escolhida só acende o contorno, sem inverter.
        public void KeepColors(Button button, Color selected)
        {
            ColorBlock colors = button.colors;
            colors.selectedColor = selected;
            button.colors = colors;
            button.GetComponent<MenuHover>().KeepsColors = true;
        }

        public Color SoftSelection => HudStyle.Fade(Color.Lerp(style.Ink, style.Focus, 0.22f), 0.94f);

        public Button NewButton(Transform parent, string label, Vector2 position, Vector2 size, Action onClick, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            Button button = NewCard(parent, label, position, size, onClick);
            float x = anchor == TextAnchor.MiddleLeft ? -size.x * 0.5f + 26f : 0f;
            NewText(button.transform, label, new Vector2(x, 0f), 26, anchor, true);
            return button;
        }

        // Placa clicável vazia. Quem usa põe o conteúdo dentro.
        public Button NewCard(Transform parent, string label, Vector2 position, Vector2 size, Action onClick)
        {
            Image plate = NewPlate(parent, label, position, size);
            Button button = plate.gameObject.AddComponent<Button>();
            Setup(button, plate, plate.gameObject);
            button.onClick.AddListener(() =>
            {
                PlayConfirm();
                onClick();
            });
            return button;
        }

        // Barra de valor. Funciona arrastando, com as setas e com o direcional do controle.
        public Slider NewSlider(Transform parent, string label, Vector2 position, float width, float min, float max, float step, float value, Func<float, string> format, Action<float> onChange)
        {
            Image row = NewPlate(parent, label, position, new Vector2(width, 54f));
            NewText(row.transform, label, new Vector2(-width * 0.5f + 24f, 0f), 24, TextAnchor.MiddleLeft);
            Text number = NewNumber(row.transform, format(value), new Vector2(width * 0.5f - 24f, 0f), 24, TextAnchor.MiddleRight);

            // Área clicável mais alta que a barra desenhada.
            Image area = HudUI.NewImage("Barra", row.transform, null, Color.clear, new Vector2(330f, 44f), new Vector2(width * 0.5f - 310f, 0f));
            area.raycastTarget = true;
            Image fill = HudUI.NewBar("Trilho", area.transform, style.Track, style.Focus, new Vector2(330f, 12f), Vector2.zero);
            Slider slider = area.gameObject.AddComponent<Slider>();
            Setup(slider, row, row.gameObject);
            slider.fillRect = fill.rectTransform;
            slider.wholeNumbers = true; // cada passo da barra vale "step"
            slider.minValue = Mathf.Round(min / step);
            slider.maxValue = Mathf.Round(max / step);
            slider.SetValueWithoutNotify(Mathf.Round(value / step));
            slider.onValueChanged.AddListener(steps =>
            {
                number.text = format(steps * step);
                onChange(steps * step);
            });
            return slider;
        }

        public MenuChoice NewChoice(Transform parent, string label, Vector2 position, float width, string[] options, int index, Action<int> onChange, float area = 400f)
        {
            Image row = NewPlate(parent, label, position, new Vector2(width, 54f));
            NewText(row.transform, label, new Vector2(-width * 0.5f + 24f, 0f), 24, TextAnchor.MiddleLeft);
            float center = width * 0.5f - 30f - area * 0.5f; // area: largura das opções, de "<" até ">"
            Text value = NewText(row.transform, "", new Vector2(center, 0f), 24, TextAnchor.MiddleCenter, true);
            NewText(row.transform, "<", new Vector2(center - area * 0.5f, 0f), 26, TextAnchor.MiddleCenter, true);
            NewText(row.transform, ">", new Vector2(center + area * 0.5f, 0f), 26, TextAnchor.MiddleCenter, true);
            MenuChoice choice = row.gameObject.AddComponent<MenuChoice>();
            Setup(choice, row, row.gameObject);
            choice.Init(options, index, value, center, onChange);
            return choice;
        }

        private Image NewPlate(Transform parent, string label, Vector2 position, Vector2 size)
        {
            Image plate = HudUI.NewPlate(label, parent, style, size, position);
            plate.color = Color.white; // quem dá a cor é o estado do botão
            plate.raycastTarget = true;
            return plate;
        }

        private void Setup(Selectable selectable, Image plate, GameObject hoverArea)
        {
            selectable.targetGraphic = plate;
            ColorBlock colors = selectable.colors;
            colors.normalColor = style.Row;
            colors.highlightedColor = colors.normalColor; // passar o mouse já seleciona: só a seleção muda de cor
            colors.selectedColor = style.Focus;
            colors.pressedColor = Color.Lerp(style.Focus, Color.white, 0.5f);
            colors.disabledColor = HudStyle.Fade(style.Plate, 0.4f);
            colors.fadeDuration = 0.06f;
            selectable.colors = colors;
            AddHover(hoverArea, selectable, plate);
            if (selectable.gameObject != hoverArea) AddHover(selectable.gameObject, selectable, plate);
        }

        private static void AddHover(GameObject area, Selectable selectable, Image plate)
        {
            MenuHover hover = area.AddComponent<MenuHover>();
            hover.Target = selectable;
            hover.Plate = plate.rectTransform;
        }

        // Coluna de botões em que descer do último volta para o primeiro.
        public static void LinkColumn(System.Collections.Generic.IList<Button> items)
        {
            for (int i = 0; i < items.Count; i++)
                items[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = items[(i + items.Count - 1) % items.Count], selectOnDown = items[(i + 1) % items.Count] };
        }

        public static void Select(Selectable selectable)
        {
            Instance.silent = true;
            EventSystem.current.SetSelectedGameObject(null);
            if (selectable != null) EventSystem.current.SetSelectedGameObject(selectable.gameObject);
            Instance.silent = false;
        }
    }
}
