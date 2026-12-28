using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TesteFPS
{
    // Seleção de contrato: o mapa do Sistema Solar à esquerda e o lugar escolhido à direita.
    // O Pátio S01 e a Órbita têm contrato. Os outros lugares aparecem com o motivo de estarem fechados.
    public class ContractScreen : MonoBehaviour
    {
        // Um lugar do mapa. Os textos e as imagens ficam no Inspector.
        [Serializable]
        public class Place
        {
            public string title;
            public string region;
            [Tooltip("Tipo de missão.")]
            public string mission;
            public string gravity;
            [Tooltip("O que torna o lugar perigoso.")]
            public string hazard;
            [TextArea] public string about;
            public Sprite picture;
            [Tooltip("Desenho no mapa. Vazio = só o marcador.")]
            public Sprite body;
            public Vector2 position;
            public float size = 80f;
            [Tooltip("Tem contrato nesta versão.")]
            public bool open;
            [Tooltip("Arena em que o contrato acontece.")]
            public ContractPlace arena;
        }

        // Desenho que não se escolhe: Júpiter, Saturno e a colônia.
        [Serializable]
        public class Decor
        {
            public string title;
            public Sprite picture;
            public Vector2 position;
            public Vector2 size;
        }

        [SerializeField] private Place[] places;
        [SerializeField] private Decor[] decor;
        [Tooltip("Raio das órbitas em volta do Sol (px).")]
        [SerializeField] private float[] orbits;
        [SerializeField] private Vector2 sun = new Vector2(-1290f, -20f);
        [SerializeField] private Sprite lockIcon;

        private const float CardX = 652f, CardWidth = 560f;
        private const float CardLeft = -CardWidth * 0.5f + 28f;

        private MenuKit kit;
        private RectTransform root, card;
        private Action onClose;
        private Action<GameMode> onPlay;
        private readonly List<Button> nodes = new List<Button>();
        private readonly List<GameObject> marks = new List<GameObject>(); // anel do lugar que está no cartão
        private int shown = -1;
        private GameMode mode = GameMode.Contrato; // o que está escolhido no cartão
        private Button accept;
        private Text rules;
        private GameObject lastSelected;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Open(RectTransform canvas, Action whenClosed, Action<GameMode> play)
        {
            onClose = whenClosed;
            onPlay = play;
            kit = MenuKit.Instance;
            if (root == null) Build(canvas);
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            if (SaveSystem.Current.runs == 0) mode = GameMode.ContratoCurto; // quem começa agora vê o contrato de 5 minutos primeiro
            int first = Array.FindIndex(places, place => place.open && place.arena == ContractPlace.Patio);
            Show(first);
            MenuKit.Select(nodes[first]);
            lastSelected = nodes[first].gameObject;
            MenuFade.Play(root);
        }

        // ---------- Mapa ----------

        private void Build(RectTransform canvas)
        {
            root = HudUI.NewRect("Seleção de contrato", canvas);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            kit.NewShade(root, 1f);
            DrawStars();
            foreach (float radius in orbits) Circle(root, "Órbita", sun, radius, 1.5f, 0.2f);
            foreach (Decor item in decor)
            {
                HudUI.NewImage(item.title, root, item.picture, Color.white, item.size, item.position).preserveAspect = true;
                if (item.title != "") kit.NewText(root, item.title, item.position + Vector2.up * (item.size.y * 0.5f + 16f), 18, TextAnchor.MiddleCenter).color = kit.Style.Label;
            }
            for (int i = 0; i < places.Length; i++) DrawNode(i);

            HudUI.AddEdge(kit.NewText(root, "SELEÇÃO DE CONTRATO", new Vector2(-905f, 478f), 44, TextAnchor.MiddleLeft, true), 2f);
            kit.NewText(root, "Escolha um lugar no mapa. Distâncias fora de escala.", new Vector2(-903f, 434f), 20, TextAnchor.MiddleLeft).color = kit.Style.Label;
            Button back = kit.NewButton(root, "VOLTAR", new Vector2(-765f, -470f), new Vector2(280f, 64f), Close);
            LinkNodes(back);
            MenuHints.Create(root, new Vector2(-280f, -470f), "SETAS|CRUZ|Escolher", "ENTER|A|Confirmar", "ESC|B|Voltar");
        }

        private void DrawStars()
        {
            RadarDots stars = HudUI.NewRect("Estrelas", root).gameObject.AddComponent<RadarDots>();
            stars.raycastTarget = false;
            System.Random random = new System.Random(4); // sempre o mesmo céu
            for (int i = 0; i < 260; i++)
            {
                Vector2 point = new Vector2((float)random.NextDouble() * 2400f - 1200f, (float)random.NextDouble() * 1080f - 540f);
                stars.Add(point, 0.8f + (float)random.NextDouble() * 1.3f, HudStyle.Fade(kit.Style.Neutral, 0.15f + (float)random.NextDouble() * 0.5f), 4);
            }
            stars.Draw();
        }

        private UIArc Circle(Transform parent, string label, Vector2 position, float radius, float thickness, float alpha)
        {
            UIArc arc = HudUI.NewArc(label, parent, HudStyle.Fade(kit.Style.Neutral, alpha), radius, thickness, 0f, 360f);
            arc.rectTransform.anchoredPosition = position;
            return arc;
        }

        // Um lugar: desenho em cima e placa com o nome embaixo. Clicar em qualquer um dos dois funciona.
        private void DrawNode(int index)
        {
            Place place = places[index];
            float drop = place.size * 0.5f + 24f;
            Button button = kit.NewCard(root, place.title, place.position + Vector2.down * drop, new Vector2(100f, 34f), () => Click(index));
            Text label = kit.NewText(button.transform, place.title, Vector2.zero, 18, TextAnchor.MiddleCenter, true);
            float width = label.preferredWidth + (place.open ? 24f : 50f);
            ((RectTransform)button.transform).sizeDelta = new Vector2(width, 34f);
            if (place.open) label.color = kit.Style.Accent;
            else
            {
                label.color = kit.Style.Label;
                label.rectTransform.anchoredPosition = new Vector2(11f, 0f);
                HudUI.NewImage("Fechado", button.transform, lockIcon, kit.Style.Label, Vector2.one * 18f, new Vector2(-width * 0.5f + 17f, 0f)).preserveAspect = true;
            }

            Image body = HudUI.NewImage("Desenho", button.transform, place.body, place.body == null ? Color.clear : Color.white, Vector2.one * place.size, Vector2.up * drop);
            body.preserveAspect = true;
            body.raycastTarget = true;
            if (place.body == null)
            {
                UIArc dot = HudUI.NewArc("Marcador", body.transform, place.open ? kit.Style.Accent : kit.Style.Label, 6f, 12f, 0f, 360f, 0.8f);
                dot.rectTransform.anchoredPosition = Vector2.zero;
            }
            UIArc mark = HudUI.NewArc("Escolhido", body.transform, kit.Style.Accent, place.size * 0.5f + 7f, 3f, 0f, 360f, 0.6f);
            mark.gameObject.SetActive(false);
            marks.Add(mark.gameObject);
            nodes.Add(button);
        }

        // O direcional vai para o lugar mais próximo naquela direção. Abaixo do último lugar fica o VOLTAR.
        private void LinkNodes(Button back)
        {
            Button lowest = nodes[0];
            foreach (Button node in nodes) if (node.transform.localPosition.y < lowest.transform.localPosition.y) lowest = node;
            for (int i = 0; i < nodes.Count; i++)
            {
                Button down = Nearest(i, Vector2.down);
                nodes[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = Nearest(i, Vector2.up),
                    selectOnDown = down != null ? down : back,
                    selectOnLeft = Nearest(i, Vector2.left),
                    selectOnRight = Nearest(i, Vector2.right)
                };
            }
            back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = lowest, selectOnRight = lowest };
        }

        private Button Nearest(int from, Vector2 direction)
        {
            Button best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < places.Length; i++)
            {
                Vector2 offset = places[i].position - places[from].position;
                float ahead = Vector2.Dot(offset, direction);
                if (i == from || ahead < 10f) continue;
                float side = (offset - direction * ahead).magnitude;
                float score = ahead + side * 2f;
                if (side > ahead * 2.5f || score >= bestScore) continue;
                bestScore = score;
                best = nodes[i];
            }
            return best;
        }

        // ---------- Cartão ----------

        private void Click(int index)
        {
            if (shown != index)
            {
                Show(index);
                return;
            }
            if (places[index].open) MenuKit.Select(accept);
            else kit.Deny("SEM CONTRATO ABERTO EM " + places[index].title);
        }

        private void Show(int index)
        {
            shown = index;
            for (int i = 0; i < marks.Count; i++) marks[i].SetActive(i == index);
            if (card != null)
            {
                card.gameObject.SetActive(false); // some já: o Destroy só apaga no fim do quadro
                Destroy(card.gameObject);
            }
            Place place = places[index];
            card = HudUI.NewPlate("Lugar", root, kit.Style, new Vector2(CardWidth, 1000f), new Vector2(CardX, 0f)).rectTransform;
            Image picture = HudUI.NewImage("Imagem", card, place.picture, place.open ? new Color(0.78f, 1f, 0.92f) : new Color(0.42f, 0.6f, 0.55f), new Vector2(CardWidth, 315f), new Vector2(0f, 342f));
            HudUI.AddScan(picture, kit.ScanLines, CardWidth, 315f);
            HudUI.NewImage("Faixa", picture.transform, null, place.open ? kit.Style.Accent : kit.Style.Label, new Vector2(CardWidth, 5f), new Vector2(0f, -157f));
            kit.NewText(card, place.title, new Vector2(CardLeft, 146f), 38, TextAnchor.MiddleLeft, true);
            kit.NewText(card, place.region, new Vector2(CardLeft, 110f), 20, TextAnchor.MiddleLeft).color = kit.Style.Label;
            Row("MISSÃO", place.mission, 66f);
            Row("GRAVIDADE", place.gravity, 34f);
            Row("RISCO", place.hazard, 2f);
            Text about = kit.NewText(card, place.about, Vector2.zero, 21, TextAnchor.UpperLeft);
            about.horizontalOverflow = HorizontalWrapMode.Wrap;
            about.lineSpacing = 1.1f;
            about.rectTransform.pivot = new Vector2(0f, 1f);
            about.rectTransform.sizeDelta = new Vector2(CardWidth - 56f, 150f);
            about.rectTransform.anchoredPosition = new Vector2(CardLeft, -30f);
            if (place.open) DrawContract();
            else DrawClosed();
        }

        private void Row(string label, string value, float y)
        {
            kit.NewText(card, label, new Vector2(CardLeft, y), 18, TextAnchor.MiddleLeft).color = kit.Style.Label;
            kit.NewText(card, value, new Vector2(CardLeft + 130f, y), 20, TextAnchor.MiddleLeft, true);
        }

        private void DrawClosed()
        {
            HudUI.NewImage("Cadeado", card, lockIcon, kit.Style.Label, Vector2.one * 60f, new Vector2(0f, -270f)).preserveAspect = true;
            kit.NewText(card, "SEM CONTRATO ABERTO", new Vector2(0f, -328f), 28, TextAnchor.MiddleCenter, true);
            kit.NewText(card, "Este lugar ainda não é jogável nesta versão.", new Vector2(0f, -364f), 20, TextAnchor.MiddleCenter).color = kit.Style.Label;
        }

        // Duração, ameaça e aceitar.
        private void DrawContract()
        {
            SaveData save = SaveSystem.Current;
            float width = CardWidth - 40f;
            // A Incursão só existe no Pátio.
            bool hasIncursion = places[shown].arena == ContractPlace.Patio;
            if (!hasIncursion && mode == GameMode.Incursao) mode = GameMode.ContratoCurto;
            GameMode[] modes = { GameMode.Contrato, GameMode.ContratoCurto, GameMode.Incursao };
            string[] names = hasIncursion ? new[] { "20 MINUTOS", "5 MINUTOS", "INCURSÃO" } : new[] { "20 MINUTOS", "5 MINUTOS" };
            MenuChoice time = kit.NewChoice(card, hasIncursion ? "MODO" : "DURAÇÃO", new Vector2(0f, -232f), width, names, Array.IndexOf(modes, mode), index =>
            {
                mode = modes[index];
                ShowRules();
            }, 320f);
            // Só aparecem os níveis já liberados. Cada vitória no contrato longo abre mais um.
            string[] levels = new string[save.threatMax + 1];
            for (int i = 0; i < levels.Length; i++) levels[i] = "NÍVEL " + Threat.Of(i).name;
            MenuChoice threat = kit.NewChoice(card, "AMEAÇA", new Vector2(0f, -294f), width, levels, Threat.Chosen, index =>
            {
                if (save.threatMax == 0) kit.Deny("VENÇA O CONTRATO DE 20 MINUTOS PARA LIBERAR");
                save.threat = index;
                ShowRules();
            }, 320f);
            rules = kit.NewText(card, "", new Vector2(0f, -354f), 18, TextAnchor.MiddleCenter);
            rules.color = kit.Style.Label;
            accept = kit.NewButton(card, "ACEITAR CONTRATO", new Vector2(0f, -432f), new Vector2(width, 78f), Accept);
            kit.Primary(accept);

            // Esquerda e direita trocam as opções; a partir do botão, a esquerda volta para o mapa.
            Button node = nodes[shown];
            time.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = accept, selectOnDown = threat };
            threat.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = time, selectOnDown = accept };
            accept.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = threat, selectOnDown = time, selectOnLeft = node };
            ShowRules();
        }

        private void ShowRules()
        {
            if (mode == GameMode.Incursao) rules.text = "5 minutos, dois acampamentos e um portal que não fecha.\nSair paga o que você limpou. Vencer o chefe paga tudo.";
            else if (mode == GameMode.ContratoCurto) rules.text = "Um chefe e uma extração no meio.\nPaga menos, morrer custa menos. Sem nível de ameaça.";
            else if (Threat.Chosen > 0) rules.text = "Horda até o chefe final. Dá para extrair antes.\n" + Threat.Describe(Threat.Chosen);
            else rules.text = "Horda até o chefe final.\nDá para extrair antes e receber só uma parte.";
        }

        private void Accept()
        {
            SaveSystem.Save();
            root.gameObject.SetActive(false);
            GameSession.Place = places[shown].arena;
            onPlay(mode);
        }

        private void Update()
        {
            if (!IsOpen || GameSession.IsLoading) return;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null) MenuKit.Select(nodes[shown]);
            else if (selected != lastSelected)
            {
                lastSelected = selected;
                int index = nodes.FindIndex(node => node.gameObject == selected);
                // No mouse só o clique troca o cartão: senão ele mudaria no caminho até o botão de aceitar.
                bool mouse = Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0f;
                if (index >= 0 && index != shown && !mouse) Show(index);
            }
            if (!MenuKit.CancelPressed) return;
            if (selected == nodes[shown].gameObject || !places[shown].open || !selected.transform.IsChildOf(card)) Close();
            else
            {
                kit.PlayBack();
                MenuKit.Select(nodes[shown]);
            }
        }

        private void Close()
        {
            kit.PlayBack();
            SaveSystem.Save();
            root.gameObject.SetActive(false);
            onClose();
        }
    }
}
