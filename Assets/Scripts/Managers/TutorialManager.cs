using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[Serializable]
public class TutorialStep
{
    [Tooltip("Identificador único. Ex.: intro_mover, ratos, gelo, olhao")]
    public string id;
    public string title;
    [TextArea(2, 6)] public string description;
    [Tooltip("Imagem opcional para ilustrar o tutorial.")]
    public Sprite image;
    [Tooltip("Se marcado, o jogo pausa (e o cronômetro para) enquanto o tutorial está aberto.")]
    public bool pauseGame = true;
}

/// <summary>
/// Sistema híbrido de tutorial:
///  - CARDS (pop-up): introdução e primeira aparição de cada contratempo (ratos, gelo, olhão).
///  - OBJETIVO GUIADO (HUD): barra discreta no topo que acompanha as 5 ações principais
///    do jogo em tempo real (andar -> pegar -> cortar/moer -> caldeirão -> entregar).
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [SerializeField] private List<TutorialStep> steps = new List<TutorialStep>();

    [Header("Tutorial inicial (aparece sozinho ao começar)")]
    [Tooltip("Ids na ordem em que devem aparecer ao iniciar.")]
    [SerializeField] private List<string> introIds = new List<string>();
    [Tooltip("Se marcado, o tutorial inicial aparece toda vez que a cena começa.")]
    [SerializeField] private bool showIntroEveryTime = true;

    [Header("UI do Card (Pop-up)")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Image illustration;
    [SerializeField] private Button closeButton;
    [Tooltip("Opcional: texto do botão. Mostra 'Próximo' enquanto há mais tutoriais na fila e 'Entendi' no último.")]
    [SerializeField] private TMP_Text closeButtonText;

    [Header("Tutorial Guiado (HUD em tempo real)")]
    [SerializeField] private bool ativarGuiaPassoAPasso = true;

    [Header("Opções")]
    [Tooltip("Se marcado, tutoriais de evento já vistos não aparecem de novo nem ao fechar e abrir o jogo.")]
    [SerializeField] private bool rememberBetweenSessions = false;

    private const string PrefsPrefix = "Tutorial_";

    private readonly HashSet<string> shown = new HashSet<string>();
    private readonly Queue<TutorialStep> queue = new Queue<TutorialStep>();
    private TutorialStep current;
    private float timeScaleBeforeTutorial = 1f;
    private float podeFecharCardEm = 0f;

    // --- HUD Guiado Passo a Passo ---
    private struct GuiaPasso
    {
        public string acaoId;
        public string titulo;
        public string instrucao;
    }

    private static readonly GuiaPasso[] PassosGuiados = new[]
    {
        new GuiaPasso { acaoId = "mover", titulo = "1. Movimentar", instrucao = "Use WASD para andar pela loja." },
        new GuiaPasso { acaoId = "pegar_ingrediente", titulo = "2. Pegar Ingrediente", instrucao = "Vá até uma caixa de ingredientes e aperte E." },
        new GuiaPasso { acaoId = "preparar_ingrediente", titulo = "3. Cortar ou Moer", instrucao = "Coloque na bancada (E) e aperte E uma vez para preparar." },
        new GuiaPasso { acaoId = "ferver_caldeirao", titulo = "4. Misturar no Caldeirão", instrucao = "Coloque os ingredientes no Caldeirão (E) e aperte E para mexer." },
        new GuiaPasso { acaoId = "entregar_pocao", titulo = "5. Engarrafar e Entregar", instrucao = "Pegue uma garrafa vazia, encha no Caldeirão (E) e entregue no balcão (E)." },
        new GuiaPasso { acaoId = "usar_estante", titulo = "6. Estante de Poções", instrucao = "Guarde poções extras na Estante (E). Para pegar uma específica, aponte com o mouse e clique (ou aperte E)!" }
    };

    private int indiceGuiaAtual = 0;
    private float tempoMovendo = 0f;
    private bool guiaConcluido = false;
    private Sprite cardBgSprite;
    private GameObject hudGuiaRoot;
    private TMP_Text hudGuiaPassoTxt;
    private TMP_Text hudGuiaTituloTxt;
    private TMP_Text hudGuiaDescTxt;

    /// <summary>True enquanto um card de tutorial está na tela. Use para bloquear andar/interagir.</summary>
    public bool IsOpen => current != null;

    private void Awake()
    {
        Instance = this;

        EndOfPhaseUI endUi = FindFirstObjectByType<EndOfPhaseUI>(FindObjectsInactive.Include);
        if (endUi != null) cardBgSprite = endUi.cardBackground;

        if (panel != null)
        {
            ConfigurarVisualCardPopUp();
            panel.SetActive(false);
        }

        GarantirPassosPadrao();

        if (ativarGuiaPassoAPasso)
            CriarHudGuiado();

        foreach (string id in introIds)
        {
            if (!string.IsNullOrWhiteSpace(id))
                Trigger(id, force: showIntroEveryTime);
        }

        AtualizarVisibilidadeHudGuiado();
        PauseManager.OnPauseMudou += HandleHudVisibilityChanged;
        RecipeBookUI.OnLivroMudou += HandleHudVisibilityChanged;
    }

    private void Update()
    {
        if (IsOpen)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && Time.unscaledTime >= podeFecharCardEm)
            {
                if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    CloseCurrent();
                }
            }
            return;
        }

        // Passo 1 do guia interativo: detectar movimentação com WASD
        if (ativarGuiaPassoAPasso && !guiaConcluido && indiceGuiaAtual == 0)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed))
            {
                tempoMovendo += Time.deltaTime;
                if (tempoMovendo >= 0.45f)
                {
                    AvancarGuia("mover");
                }
            }
        }
    }

    private void OnDestroy()
    {
        PauseManager.OnPauseMudou -= HandleHudVisibilityChanged;
        RecipeBookUI.OnLivroMudou -= HandleHudVisibilityChanged;
        if (current != null) Time.timeScale = timeScaleBeforeTutorial;
        if (Instance == this) Instance = null;
    }

    private void HandleHudVisibilityChanged(bool _)
    {
        AtualizarVisibilidadeHudGuiado();
    }

    /// <summary>Chame quando uma ação real de gameplay acontecer para avançar o guia passo a passo.</summary>
    public static void NotificarAcao(string acaoId)
    {
        if (Instance != null)
            Instance.AvancarGuia(acaoId);
    }

    /// <summary>Chame quando o evento acontecer. Só mostra se ainda não foi visto.</summary>
    public void Trigger(string id, bool force = false)
    {
        if (string.IsNullOrWhiteSpace(id)) return;
        if (!force && HasBeenShown(id)) return;

        TutorialStep step = steps.Find(s => s.id == id);
        if (step == null)
        {
            Debug.LogWarning($"[Tutorial] Nenhum tutorial com o id '{id}'.");
            return;
        }

        MarkAsShown(id);
        queue.Enqueue(step);

        if (current == null) ShowNext();
    }

    /// <summary>Reabre um tutorial mesmo já visto (ex.: botão "?" ou "Ajuda").</summary>
    public void Show(string id) => Trigger(id, force: true);

    public void PularGuia()
    {
        guiaConcluido = true;
        AtualizarVisibilidadeHudGuiado();
        PauseManager.OnPauseMudou += HandleHudVisibilityChanged;
        RecipeBookUI.OnLivroMudou += HandleHudVisibilityChanged;
    }

    private void AvancarGuia(string acaoId)
    {
        if (!ativarGuiaPassoAPasso || guiaConcluido || string.IsNullOrEmpty(acaoId)) return;

        // Se o jogador executou o passo atual ou já adiantou um passo futuro, avança até depois dele.
        for (int i = indiceGuiaAtual; i < PassosGuiados.Length; i++)
        {
            if (PassosGuiados[i].acaoId == acaoId)
            {
                indiceGuiaAtual = i + 1;
                if (indiceGuiaAtual >= PassosGuiados.Length)
                    guiaConcluido = true;

                AtualizarTextoHudGuiado();
                AtualizarVisibilidadeHudGuiado();
                return;
            }
        }
    }

    private void GarantirPassosPadrao()
    {
        TutorialStep intro = steps.Find(s => s.id == "intro_mover");
        if (intro != null && (string.IsNullOrEmpty(intro.title) || intro.title == "Andar" || intro.title == "Bem-vinda à Loja de Poções!" || intro.title == "Bem-vinda!"))
        {
            intro.title = "";
            intro.description = "Mova-se com WASD e use E para interagir com caixas, bancadas, caldeirão e balcão.\n\nAperte TAB para abrir e fechar o livro de receitas e siga os objetivos acima da barra de pedidos para preparar e entregar sua primeira poção!";
        }

        AdicionarPassoSeAusente(
            "intro_mover",
            "",
            "Mova-se com WASD e use E para interagir com caixas, bancadas, caldeirão e balcão.\n\nAperte TAB para abrir e fechar o livro de receitas e siga os objetivos acima da barra de pedidos para preparar e entregar sua primeira poção!",
            true);

        AdicionarPassoSeAusente(
            "ratos",
            "",
            "Ratos invadiram a loja e podem atrapalhar seu caminho!\n\nPrepare uma poção de VENENO ou ÁCIDO e aperte U perto deles para espantá-los.",
            true);

        AdicionarPassoSeAusente(
            "gelo",
            "",
            "O frio deixou a Bruna mais lenta!\n\nPrepare uma poção de FOGO e aperte U para derreter o gelo.",
            true);

        AdicionarPassoSeAusente(
            "olhao",
            "",
            "O Olhão está patrulhando a loja!\n\nPrepare uma poção de INVISIBILIDADE e aperte U para ficar invisível e evitar ser paralisada.",
            true);
    }

    private void AdicionarPassoSeAusente(string id, string title, string description, bool pauseGame)
    {
        if (steps.Exists(s => s.id == id)) return;
        steps.Add(new TutorialStep
        {
            id = id,
            title = title,
            description = description,
            pauseGame = pauseGame
        });
    }

    private void ShowNext()
    {
        if (queue.Count == 0 || panel == null)
        {
            current = null;
            if (panel != null) panel.SetActive(false);
            Time.timeScale = timeScaleBeforeTutorial;
            AtualizarVisibilidadeHudGuiado();
            return;
        }

        if (!panel.activeSelf) timeScaleBeforeTutorial = Time.timeScale;

        current = queue.Dequeue();
        if (titleText != null) titleText.text = current.title;
        if (descriptionText != null) descriptionText.text = current.description;

        if (illustration != null)
        {
            illustration.gameObject.SetActive(current.image != null);
            illustration.sprite = current.image;
        }

        if (closeButtonText != null)
            closeButtonText.text = queue.Count > 0 ? "Próximo (E)" : "Entendi (E)";

        podeFecharCardEm = Time.unscaledTime + 0.15f;
        panel.transform.SetAsLastSibling();
        panel.SetActive(true);
        Time.timeScale = current.pauseGame ? 0f : timeScaleBeforeTutorial;
        AtualizarVisibilidadeHudGuiado();
        PauseManager.OnPauseMudou += HandleHudVisibilityChanged;
        RecipeBookUI.OnLivroMudou += HandleHudVisibilityChanged;
    }

    private void ConfigurarVisualCardPopUp()
    {
        // Fundo do painel escurecido para destacar a carta
        Image backdrop = panel.GetComponent<Image>();
        if (backdrop == null) backdrop = panel.AddComponent<Image>();
        backdrop.sprite = null;
        backdrop.color = new Color(0.08f, 0.04f, 0.11f, 0.68f);

        // Desativa os filhos antigos mal posicionados da cena para evitar texto preto fora do lugar
        for (int i = 0; i < panel.transform.childCount; i++)
        {
            Transform child = panel.transform.GetChild(i);
            if (child.name != "TutorialCardCentral")
                child.gameObject.SetActive(false);
        }

        GameObject card = new GameObject("TutorialCardCentral");
        card.transform.SetParent(panel.transform, false);
        RectTransform cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0f);
        cardRt.anchorMax = new Vector2(0.5f, 0f);
        cardRt.pivot = new Vector2(0.5f, 0f);
        cardRt.anchoredPosition = new Vector2(0f, CalcularTopoOrderPanel() + 18f);
        cardRt.sizeDelta = new Vector2(640f, 380f);

        Image cardBg = card.AddComponent<Image>();
        if (cardBgSprite != null)
        {
            cardBg.sprite = cardBgSprite;
            cardBg.color = Color.white;
        }
        else
        {
            cardBg.color = new Color(0.95f, 0.89f, 0.75f, 0.98f);
        }

        Outline cardOutline = card.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0.32f, 0.18f, 0.09f, 1f);
        cardOutline.effectDistance = new Vector2(3f, -3f);

        // Título no topo (estilo VictoryCardBg)
        Color corTitulo = cardBgSprite != null ? new Color(1f, 0.95f, 0.84f, 1f) : new Color(0.32f, 0.18f, 0.09f, 1f);
        Color corTexto = new Color(0.24f, 0.13f, 0.06f, 1f);

        titleText = CriarTextoHud(card.transform, "CardTitulo", new Vector2(215f, -45f), new Vector2(210f, 30f), 19, FontStyles.Bold, corTitulo, TextAlignmentOptions.Center);
        titleText.enableAutoSizing = true;
        titleText.fontSizeMin = 12f;
        titleText.fontSizeMax = 19f;

        // Ilustração opcional (oculta quando não há sprite)
        GameObject imgGo = new GameObject("CardIlustracao");
        imgGo.transform.SetParent(card.transform, false);
        RectTransform imgRt = imgGo.AddComponent<RectTransform>();
        imgRt.anchorMin = new Vector2(0.5f, 1f);
        imgRt.anchorMax = new Vector2(0.5f, 1f);
        imgRt.pivot = new Vector2(0.5f, 1f);
        imgRt.anchoredPosition = new Vector2(0f, -84f);
        imgRt.sizeDelta = new Vector2(100f, 70f);
        illustration = imgGo.AddComponent<Image>();
        illustration.preserveAspect = true;
        imgGo.SetActive(false);

        // Descrição em tinta marrom escura centralizada dentro do pergaminho
        descriptionText = CriarTextoHud(card.transform, "CardDescricao", new Vector2(105f, -104f), new Vector2(430f, 166f), 19, FontStyles.Normal, corTexto, TextAlignmentOptions.Center);
        descriptionText.enableAutoSizing = true;
        descriptionText.fontSizeMin = 14f;
        descriptionText.fontSizeMax = 19f;

        // Botão Entendi / Próximo centralizado dentro da área inferior do pergaminho
        GameObject btnGo = new GameObject("CardBtnContinuar");
        btnGo.transform.SetParent(card.transform, false);
        RectTransform btnRt = btnGo.AddComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0f);
        btnRt.anchorMax = new Vector2(0.5f, 0f);
        btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 44f);
        btnRt.sizeDelta = new Vector2(200f, 40f);

        Image btnImg = btnGo.AddComponent<Image>();
        btnImg.color = new Color(0.45f, 0.25f, 0.11f, 1f);

        Outline btnOutline = btnGo.AddComponent<Outline>();
        btnOutline.effectColor = new Color(0.86f, 0.65f, 0.25f, 1f);
        btnOutline.effectDistance = new Vector2(2f, -2f);

        closeButton = btnGo.AddComponent<Button>();
        closeButton.onClick.AddListener(CloseCurrent);

        closeButtonText = CriarTextoHud(btnGo.transform, "CardBtnTexto", Vector2.zero, Vector2.zero, 20, FontStyles.Bold, new Color(1f, 0.95f, 0.84f, 1f), TextAlignmentOptions.Center);
        RectTransform btnTxtRt = closeButtonText.rectTransform;
        btnTxtRt.anchorMin = Vector2.zero;
        btnTxtRt.anchorMax = Vector2.one;
        btnTxtRt.offsetMin = Vector2.zero;
        btnTxtRt.offsetMax = Vector2.zero;
        closeButtonText.text = "Entendi (E)";
    }

    private float CalcularTopoOrderPanel()
    {
        OrderUIManager orderUi = FindFirstObjectByType<OrderUIManager>(FindObjectsInactive.Include);

        if (orderUi != null && orderUi.container != null)
        {
            RectTransform orderRt = orderUi.container;
            Canvas canvas = orderRt.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                Vector3[] corners = new Vector3[4];
                orderRt.GetWorldCorners(corners);
                RectTransform canvasRt = canvas.GetComponent<RectTransform>();
                Vector2 localTop = canvasRt.InverseTransformPoint(corners[1]);
                return Mathf.Max(140f, localTop.y - canvasRt.rect.yMin);
            }
        }
        return 190f;
    }

    private void CloseCurrent()
    {
        ShowNext();
    }

    private void CriarHudGuiado()
    {
        Canvas canvas = panel != null ? panel.GetComponentInParent<Canvas>() : FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("TutorialGuiaCanvas");
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();
        }

        hudGuiaRoot = new GameObject("TutorialGuiaHUD");
        hudGuiaRoot.transform.SetParent(canvas.transform, false);

        RectTransform rt = hudGuiaRoot.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, CalcularTopoOrderPanel() + 12f);
        rt.sizeDelta = new Vector2(580f, 88f);

        Image bg = hudGuiaRoot.AddComponent<Image>();
        bg.color = new Color(0.95f, 0.89f, 0.75f, 0.95f);

        Outline outline = hudGuiaRoot.AddComponent<Outline>();
        outline.effectColor = new Color(0.32f, 0.18f, 0.09f, 1f);
        outline.effectDistance = new Vector2(3f, -3f);

        hudGuiaPassoTxt = CriarTextoHud(hudGuiaRoot.transform, "Passo", new Vector2(16f, -10f), new Vector2(135f, 24f), 14, FontStyles.Bold, new Color(0.58f, 0.34f, 0.08f, 1f), TextAlignmentOptions.Left);
        hudGuiaTituloTxt = CriarTextoHud(hudGuiaRoot.transform, "Titulo", new Vector2(145f, -10f), new Vector2(335f, 24f), 17, FontStyles.Bold, new Color(0.24f, 0.13f, 0.06f, 1f), TextAlignmentOptions.Left);
        hudGuiaDescTxt = CriarTextoHud(hudGuiaRoot.transform, "Descricao", new Vector2(16f, -36f), new Vector2(548f, 44f), 15, FontStyles.Normal, new Color(0.28f, 0.16f, 0.08f, 1f), TextAlignmentOptions.TopLeft);

        // Botão Pular no canto superior direito do card
        GameObject btnGo = new GameObject("BtnPularTutorial");
        btnGo.transform.SetParent(hudGuiaRoot.transform, false);
        RectTransform btnRt = btnGo.AddComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(1f, 1f);
        btnRt.anchorMax = new Vector2(1f, 1f);
        btnRt.pivot = new Vector2(1f, 1f);
        btnRt.anchoredPosition = new Vector2(-10f, -8f);
        btnRt.sizeDelta = new Vector2(76f, 24f);

        Image btnImg = btnGo.AddComponent<Image>();
        btnImg.color = new Color(0.45f, 0.25f, 0.11f, 1f);

        Button btn = btnGo.AddComponent<Button>();
        btn.onClick.AddListener(PularGuia);

        TMP_Text btnTxt = CriarTextoHud(btnGo.transform, "TextoPular", Vector2.zero, Vector2.zero, 13, FontStyles.Bold, new Color(1f, 0.9f, 0.75f, 1f), TextAlignmentOptions.Center);
        RectTransform btnTxtRt = btnTxt.rectTransform;
        btnTxtRt.anchorMin = Vector2.zero;
        btnTxtRt.anchorMax = Vector2.one;
        btnTxtRt.offsetMin = Vector2.zero;
        btnTxtRt.offsetMax = Vector2.zero;
        btnTxt.text = "Pular";

        AtualizarTextoHudGuiado();
    }

    private TMP_Text CriarTextoHud(Transform parent, string nome, Vector2 pos, Vector2 size, float fontSize, FontStyles style, Color cor, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI txt = go.AddComponent<TextMeshProUGUI>();
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = cor;
        txt.alignment = align;
        txt.textWrappingMode = TextWrappingModes.Normal;
        return txt;
    }

    private void AtualizarTextoHudGuiado()
    {
        if (guiaConcluido || indiceGuiaAtual >= PassosGuiados.Length) return;

        GuiaPasso passo = PassosGuiados[indiceGuiaAtual];
        if (hudGuiaPassoTxt != null) hudGuiaPassoTxt.text = $"TUTORIAL {indiceGuiaAtual + 1}/{PassosGuiados.Length}";
        if (hudGuiaTituloTxt != null) hudGuiaTituloTxt.text = passo.titulo;
        if (hudGuiaDescTxt != null) hudGuiaDescTxt.text = passo.instrucao;
    }

    private void AtualizarVisibilidadeHudGuiado()
    {
        if (hudGuiaRoot != null)
            hudGuiaRoot.SetActive(ativarGuiaPassoAPasso && !guiaConcluido && !IsOpen && !PauseManager.EstaPausado && !RecipeBookUI.EstaAberto);
    }

    private bool HasBeenShown(string id)
    {
        if (shown.Contains(id)) return true;
        return rememberBetweenSessions && PlayerPrefs.GetInt(PrefsPrefix + id, 0) == 1;
    }

    private void MarkAsShown(string id)
    {
        shown.Add(id);
        if (rememberBetweenSessions)
        {
            PlayerPrefs.SetInt(PrefsPrefix + id, 1);
            PlayerPrefs.Save();
        }
    }

    [ContextMenu("Resetar tutoriais vistos")]
    private void ResetSeenTutorials()
    {
        shown.Clear();
        foreach (var s in steps) PlayerPrefs.DeleteKey(PrefsPrefix + s.id);
        PlayerPrefs.Save();
    }
}
