using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TesteFPS
{
    // Tela de configurações, usada pelo menu inicial e pelo pause. Tudo vale na hora e já fica salvo.
    public class SettingsPanel : MonoBehaviour
    {
        private const float RowWidth = 1060f;
        private const float RowStep = 62f;
        private static readonly string[] Tabs = { "CONTROLES", "TECLAS", "GRÁFICOS", "EFEITOS", "ÁUDIO", "JOGABILIDADE" };
        private static readonly int[] FpsLimits = { 0, 30, 60, 120, 144, 165, 240 };
        private static readonly string[] OnOff = { "Desligado", "Ligado" };

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        private MenuKit kit;
        private RectTransform root, page;
        private readonly List<Button> tabButtons = new List<Button>();
        private readonly List<Image> tabMarks = new List<Image>();
        // Linhas da página aberta, de cima para baixo. A segunda coluna só existe na aba de teclas.
        private readonly List<Selectable[]> rows = new List<Selectable[]>();
        private Button defaultsButton, backButton;
        private Action onClose;
        private int tab;
        private float rowY;
        private float resolutionTimer = -1f; // espera a pessoa parar de trocar antes de mudar a tela
        private InputActionRebindingExtensions.RebindingOperation rebinding;
        private int rebindEndFrame = -1;

        public static SettingsPanel Create(Transform canvas)
        {
            SettingsPanel panel = canvas.gameObject.AddComponent<SettingsPanel>();
            panel.Build(canvas);
            return panel;
        }

        private void Build(Transform canvas)
        {
            kit = MenuKit.Instance;
            root = HudUI.NewRect("Configurações", canvas);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            kit.NewShade(root, 0.62f);
            kit.NewText(root, "CONFIGURAÇÕES", new Vector2(-RowWidth * 0.5f, 455f), 44, TextAnchor.MiddleLeft, true);
            float width = RowWidth / Tabs.Length;
            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                Vector2 position = new Vector2(-RowWidth * 0.5f + width * (i + 0.5f), 380f);
                Button button = kit.NewButton(root, Tabs[i], position, new Vector2(width - 8f, 58f), () => ShowTab(index));
                tabButtons.Add(button);
                tabMarks.Add(HudUI.NewImage("Aba aberta", button.transform, null, kit.Style.Accent, new Vector2(width - 8f, 6f), new Vector2(0f, -26f)));
            }
            defaultsButton = kit.NewButton(root, "RESTAURAR PADRÕES", new Vector2(-RowWidth * 0.5f + 175f, -455f), new Vector2(350f, 62f), RestoreDefaults);
            backButton = kit.NewButton(root, "VOLTAR", new Vector2(RowWidth * 0.5f - 130f, -455f), new Vector2(260f, 62f), Close);
            MenuHints.Create(root, new Vector2(40f, -455f), "Q  E|LB  RB|Aba", "SETAS|CRUZ|Mudar", "ESC|B|Voltar");
            root.gameObject.SetActive(false);
        }

        public void Open(Action closed)
        {
            onClose = closed;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            MenuFade.Play(root);
            ShowTab(tab);
            MenuKit.Select(tabButtons[tab]);
        }

        public void Close()
        {
            if (rebinding != null) return;
            if (resolutionTimer >= 0f) ApplyResolution();
            PlayerPrefs.Save();
            kit.PlayBack();
            root.gameObject.SetActive(false);
            onClose?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (resolutionTimer >= 0f)
            {
                resolutionTimer -= Time.unscaledDeltaTime;
                if (resolutionTimer < 0f) ApplyResolution();
            }
            int step = rebinding == null && Time.frameCount > rebindEndFrame + 1 ? MenuKit.TabStep : 0;
            if (step != 0)
            {
                ShowTab((tab + step + Tabs.Length) % Tabs.Length);
                MenuKit.Select(tabButtons[tab]);
                kit.PlayConfirm();
            }
            // Esc também cancela a troca de tecla: nesse caso não fecha a tela.
            if (rebinding == null && Time.frameCount > rebindEndFrame + 1 && MenuKit.CancelPressed) Close();
        }

        private void OnDestroy() => rebinding?.Dispose();

        private void ApplyResolution()
        {
            resolutionTimer = -1f;
            MenuKit.ApplyResolution();
        }

        private void RestoreDefaults()
        {
            if (rebinding != null) return;
            GameSettings.ResetAll();
            kit.Toast("PADRÕES RESTAURADOS");
            resolutionTimer = 0f;
            ShowTab(tab);
        }

        private void ShowTab(int index)
        {
            if (rebinding != null) return;
            tab = index;
            if (page != null) Destroy(page.gameObject);
            page = HudUI.NewRect("Página", root);
            rowY = 300f;
            rows.Clear();
            for (int i = 0; i < tabMarks.Count; i++)
            {
                tabMarks[i].enabled = i == index;
                tabButtons[i].GetComponentInChildren<Text>().color = i == index ? kit.Style.Accent : kit.Style.Neutral;
            }
            if (index == 0) BuildControls();
            else if (index == 1) BuildKeys();
            else if (index == 2) BuildGraphics();
            else if (index == 3) BuildEffects();
            else if (index == 4) BuildAudio();
            else BuildGameplay();
            LinkNavigation();
            // As linhas entram uma depois da outra.
            for (int i = 0; i < rows.Count; i++)
            {
                Transform line = rows[i][0].transform;
                while (line.parent != page) line = line.parent;
                MenuFade.Play((RectTransform)line, i * 0.025f, 10f);
            }
        }

        // Teclado e controle: abas em cima, linhas no meio, botões embaixo. A navegação automática da Unity pulava linhas.
        private void LinkNavigation()
        {
            for (int i = 0; i < tabButtons.Count; i++)
                Link(tabButtons[i], null, rows[0][0], i > 0 ? tabButtons[i - 1] : null, i + 1 < tabButtons.Count ? tabButtons[i + 1] : null);
            for (int r = 0; r < rows.Count; r++)
                for (int c = 0; c < rows[r].Length; c++)
                {
                    Selectable up = r > 0 ? Column(r - 1, c) : tabButtons[tab];
                    Selectable down = r + 1 < rows.Count ? Column(r + 1, c) : backButton;
                    Link(rows[r][c], up, down, c > 0 ? rows[r][c - 1] : null, c + 1 < rows[r].Length ? rows[r][c + 1] : null);
                }
            Selectable last = rows[rows.Count - 1][0];
            Link(defaultsButton, last, null, null, backButton);
            Link(backButton, last, null, defaultsButton, null);
        }

        private Selectable Column(int row, int column) => rows[row][Mathf.Min(column, rows[row].Length - 1)];

        private static void Link(Selectable item, Selectable up, Selectable down, Selectable left, Selectable right) =>
            item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        // ---------- Páginas ----------

        private void BuildControls()
        {
            GameSettings.Data data = GameSettings.Current;
            Percent("Sensibilidade do mouse", 0.1f, 4f, data.mouse, v => data.mouse = v);
            Percent("Sensibilidade do controle", 0.1f, 4f, data.gamepad, v => data.gamepad = v);
            Choice("Inverter eixo vertical", OnOff, data.invertY ? 1 : 0, i => data.invertY = i == 1);
            Percent("Vibração do controle", 0f, 1f, data.vibration, v => data.vibration = v);
        }

        private void BuildGraphics()
        {
            GameSettings.Data data = GameSettings.Current;
            List<Vector2Int> sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct().OrderBy(r => r.x * r.y).ToList();
            List<string> names = sizes.Select(r => r.x + " x " + r.y).ToList();
            sizes.Insert(0, Vector2Int.zero);
            names.Insert(0, "Do monitor");
            Choice("Resolução", names.ToArray(), Mathf.Max(0, sizes.IndexOf(new Vector2Int(data.width, data.height))), i =>
            {
                data.width = sizes[i].x;
                data.height = sizes[i].y;
                resolutionTimer = 0.9f;
            });
            Choice("Modo de tela", new[] { "Tela cheia sem borda", "Tela cheia exclusiva", "Janela" }, data.windowMode, i =>
            {
                data.windowMode = i;
                resolutionTimer = 0.9f;
            });
            Choice("Qualidade", new[] { "Baixa", "Média", "Alta" }, data.quality, i => data.quality = i);
            Choice("VSync", OnOff, data.vsync ? 1 : 0, i => data.vsync = i == 1);
            string[] limits = FpsLimits.Select(f => f == 0 ? "Sem limite" : f + " fps").ToArray();
            Choice("Limite de quadros (com VSync desligado)", limits, Mathf.Max(0, Array.IndexOf(FpsLimits, data.fpsLimit)), i => data.fpsLimit = FpsLimits[i]);
            Toggle("Medidor de FPS na tela", data.showFps, on => data.showFps = on);
        }

        // Do mais pesado para o mais leve.
        private void BuildEffects()
        {
            GameSettings.Data data = GameSettings.Current;
            Choice("Névoa com feixes de luz (pesado)", new[] { "Desligada", "Leve", "Cheia" }, data.mist, i => data.mist = i);
            Toggle("Luz que rebate nas paredes (pesado)", data.bounceLight, on => data.bounceLight = on);
            Toggle("Reflexos no chão molhado (pesado)", data.reflections, on => data.reflections = on);
            Toggle("Sombras de contato", data.contactShadows, on => data.contactShadows = on);
            Toggle("Brilho das luzes (bloom)", data.bloom, on => data.bloom = on);
            Toggle("Halo quente de filme", data.halo, on => data.halo = on);
            Toggle("Riscos de luz na lente", data.flare, on => data.flare = on);
            Toggle("Desfoque de fundo na base", data.depthBlur, on => data.depthBlur = on);
            Toggle("Desfoque de movimento", data.motionBlur, on => data.motionBlur = on);
            Percent("Efeito de filme (grão e bordas da tela)", 0f, 1f, data.film, v => data.film = v);
        }

        private void Toggle(string label, bool value, Action<bool> set) => Choice(label, OnOff, value ? 1 : 0, i => set(i == 1));

        private void BuildAudio()
        {
            GameSettings.Data data = GameSettings.Current;
            Percent("Volume geral", 0f, 1f, data.master, v => data.master = v);
            Percent("Música", 0f, 1f, data.music, v => data.music = v);
            Percent("Efeitos", 0f, 1f, data.effects, v => data.effects = v);
        }

        private void BuildGameplay()
        {
            GameSettings.Data data = GameSettings.Current;
            Degrees("Campo de visão", 40f, 70f, kit.DefaultFovTps + data.fovTps, v => data.fovTps = v - kit.DefaultFovTps);
            Percent("Tremor de tela", 0f, 2f, data.shake, v => data.shake = v);
            Percent("Efeitos de câmera (dash e clarões)", 0f, 1f, data.cameraEffects, v => data.cameraEffects = v);
            Choice("Assistência ao mirar", OnOff, data.aimAssist ? 1 : 0, i => data.aimAssist = i == 1);
            Percent("Tamanho dos números de dano", 0.5f, 2f, data.numberSize, v => data.numberSize = v);
            Choice("Efeitos da horda", new[] { "Todos", "Reduzidos" }, data.fewerEffects ? 1 : 0, i => data.fewerEffects = i == 1);
            Choice("Cor dos avisos no chão", new[] { "Laranja", "Magenta" }, data.altWarning ? 1 : 0, i => data.altWarning = i == 1);
        }

        private void BuildKeys()
        {
            InputActionAsset actions = kit.Input.Actions;
            kit.NewText(page, "TECLADO E MOUSE", new Vector2(110f, 305f), 20, TextAnchor.MiddleCenter);
            kit.NewText(page, "CONTROLE", new Vector2(400f, 305f), 20, TextAnchor.MiddleCenter);
            rowY = 258f;
            KeyRow("Andar para a frente", actions["Move"], "up");
            KeyRow("Andar para trás", actions["Move"], "down");
            KeyRow("Andar para a esquerda", actions["Move"], "left");
            KeyRow("Andar para a direita", actions["Move"], "right");
            KeyRow("Pular e planar", actions["Jump"]);
            KeyRow("Descer / descida com impacto", actions["Descend"]);
            KeyRow("Dash", actions["Dash"]);
            KeyRow("Atirar", actions["Fire"]);
            KeyRow("Mirar", actions["Aim"]);
            KeyRow("Mísseis", actions["Missile"]);
        }

        // ---------- Linhas ----------

        private Vector2 NextRow()
        {
            Vector2 position = new Vector2(0f, rowY);
            rowY -= RowStep;
            return position;
        }

        private void Percent(string label, float min, float max, float value, Action<float> set) =>
            rows.Add(new Selectable[] { kit.NewSlider(page, label, NextRow(), RowWidth, min, max, 0.05f, value, v => Mathf.RoundToInt(v * 100f) + "%", v => { set(v); GameSettings.Save(); }) });

        private void Degrees(string label, float min, float max, float value, Action<float> set) =>
            rows.Add(new Selectable[] { kit.NewSlider(page, label, NextRow(), RowWidth, min, max, 1f, value, v => Mathf.RoundToInt(v) + "°", v => { set(v); GameSettings.Save(); }) });

        private void Choice(string label, string[] options, int index, Action<int> set) =>
            rows.Add(new Selectable[] { kit.NewChoice(page, label, NextRow(), RowWidth, options, index, i => { set(i); GameSettings.Save(); }) });

        // ---------- Troca de teclas ----------

        private void KeyRow(string label, InputAction action, string part = null)
        {
            Vector2 position = NextRow();
            kit.NewText(page, label, new Vector2(-RowWidth * 0.5f + 24f, position.y), 24, TextAnchor.MiddleLeft);
            Button key = KeyButton(action, part, false, new Vector2(110f, position.y));
            if (part == null)
            {
                rows.Add(new Selectable[] { key, KeyButton(action, null, true, new Vector2(400f, position.y)) });
                return;
            }
            rows.Add(new Selectable[] { key });
            kit.NewText(page, "Analógico esquerdo", new Vector2(400f, position.y), 20, TextAnchor.MiddleCenter);
        }

        private Button KeyButton(InputAction action, string part, bool gamepad, Vector2 position)
        {
            Button button = null;
            button = kit.NewButton(page, BindingNames.Get(action, gamepad, part), position, new Vector2(270f, 54f),
                () => StartRebind(action, BindingNames.Find(action, gamepad, part), gamepad, button.GetComponentInChildren<Text>()));
            button.name = action.name + part + (gamepad ? " controle" : " teclado");
            return button;
        }

        private void StartRebind(InputAction action, int binding, bool gamepad, Text label)
        {
            if (rebinding != null) return;
            label.text = gamepad ? "APERTE UM BOTÃO" : "APERTE UMA TECLA";
            string oldPath = action.bindings[binding].effectivePath;
            EventSystem.current.currentInputModule.enabled = false; // a tecla nova não pode mexer no menu
            rebinding = action.PerformInteractiveRebinding(binding)
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Gamepad>/start")
                .WithControlsExcluding("<Gamepad>/leftStick")
                .WithControlsExcluding("<Gamepad>/rightStick")
                .WithTimeout(8f)
                .OnMatchWaitForAnother(0.05f)
                .OnComplete(operation => EndRebind(action, binding, oldPath))
                .OnCancel(operation => EndRebind(action, binding, null));
            rebinding.WithControlsHavingToMatchPath(gamepad ? "<Gamepad>" : "<Keyboard>");
            if (!gamepad) rebinding.WithControlsHavingToMatchPath("<Mouse>");
            rebinding.Start();
        }

        private void EndRebind(InputAction action, int binding, string oldPath)
        {
            rebinding.Dispose();
            rebinding = null;
            rebindEndFrame = Time.frameCount;
            if (oldPath != null)
            {
                Swap(action, binding, oldPath);
                GameSettings.Current.bindings = kit.Input.Actions.SaveBindingOverridesAsJson();
                GameSettings.Save();
            }
            EventSystem.current.GetComponent<BaseInputModule>().enabled = true;
            string selected = EventSystem.current.currentSelectedGameObject != null ? EventSystem.current.currentSelectedGameObject.name : "";
            ShowTab(tab);
            foreach (Button button in page.GetComponentsInChildren<Button>())
                if (button.name == selected) MenuKit.Select(button);
        }

        // Se a tecla nova já era de outra ação, a outra ação fica com a tecla antiga.
        private void Swap(InputAction changed, int binding, string oldPath)
        {
            string newPath = changed.bindings[binding].effectivePath;
            foreach (InputAction action in kit.Input.Actions)
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (action == changed && i == binding) continue;
                    if (!action.bindings[i].isComposite && action.bindings[i].effectivePath == newPath) action.ApplyBindingOverride(i, oldPath);
                }
        }
    }
}
