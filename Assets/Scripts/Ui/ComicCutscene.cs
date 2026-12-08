using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cutscene em formato de quadrinhos (3 quadros verticais) exibida antes do Tutorial.
/// Fluxo: mostra os 3 quadros -> clique na seta dá zoom no 1º -> clique passa pro 2º ->
/// clique passa pro 3º -> clique inicia o jogo.
/// </summary>
public class ComicCutscene : MonoBehaviour
{
    public static bool EstaAtiva { get; private set; }

    [Header("Imagens da Cutscene (em ordem)")]
    [SerializeField] private Sprite[] quadros = new Sprite[3];
    [SerializeField] private Sprite fundoLivro;

    [Header("Animação")]
    [SerializeField] private float zoomNoQuadro = 2.6f;
    [SerializeField] private float velocidadeTransicao = 7.5f;
    [SerializeField] private float espacamentoVertical = 295f;
    [SerializeField] private float posicaoHorizontalPagEsq = -420f;

    private const string PrefsComicVista = "ComicCutscene_Vista";

    private RectTransform containerQuadrinhos;
    private CanvasGroup canvasGroup;
    private int etapa; // 0 = visão geral, 1 = quadro 1, 2 = quadro 2, 3 = quadro 3, 4 = encerrando
    private Vector2 alvoPos;
    private Vector3 alvoEscala = Vector3.one;
    private float tempoTimeScaleAnterior = 1f;

    private void Awake()
    {
        if (PlayerPrefs.GetInt(PrefsComicVista, 0) == 1)
        {
            EstaAtiva = false;
            gameObject.SetActive(false);
            return;
        }

        EstaAtiva = true;
        tempoTimeScaleAnterior = Time.timeScale;
        Time.timeScale = 0f;

        ConstruirUI();
        AplicarAlvoEtapa();

        if (containerQuadrinhos != null)
        {
            containerQuadrinhos.anchoredPosition = alvoPos;
            containerQuadrinhos.localScale = alvoEscala;
        }
    }

    private void OnDestroy()
    {
        if (EstaAtiva)
        {
            EstaAtiva = false;
            Time.timeScale = tempoTimeScaleAnterior > 0f ? tempoTimeScaleAnterior : 1f;
        }
    }

    private void Update()
    {
        if (!EstaAtiva) return;

        float dt = Time.unscaledDeltaTime;
        float lerp = 1f - Mathf.Exp(-velocidadeTransicao * dt);

        if (containerQuadrinhos != null)
        {
            containerQuadrinhos.anchoredPosition = Vector2.Lerp(containerQuadrinhos.anchoredPosition, alvoPos, lerp);
            containerQuadrinhos.localScale = Vector3.Lerp(containerQuadrinhos.localScale, alvoEscala, lerp);
        }

        if (etapa >= 4 && canvasGroup != null)
        {
            canvasGroup.alpha -= dt * 3.5f;
            if (canvasGroup.alpha <= 0.01f)
            {
                FinalizarCutscene();
            }
        }
    }

    public void AvancarCutscene()
    {
        if (!EstaAtiva || etapa >= 4) return;
        etapa++;
        if (etapa <= 3)
        {
            AplicarAlvoEtapa();
        }
    }

    private void AplicarAlvoEtapa()
    {
        if (etapa == 0)
        {
            alvoEscala = Vector3.one;
            alvoPos = Vector2.zero;
        }
        else
        {
            // Etapa 1 -> topo (+espacamento), Etapa 2 -> centro (0), Etapa 3 -> baixo (-espacamento)
            float yQuadro = (2 - etapa) * espacamentoVertical;
            alvoEscala = new Vector3(zoomNoQuadro, zoomNoQuadro, 1f);
            alvoPos = new Vector2(-posicaoHorizontalPagEsq * zoomNoQuadro, -yQuadro * zoomNoQuadro);
        }
    }

    private void FinalizarCutscene()
    {
        PlayerPrefs.SetInt(PrefsComicVista, 1);
        PlayerPrefs.Save();
        EstaAtiva = false;
        Time.timeScale = tempoTimeScaleAnterior > 0f ? tempoTimeScaleAnterior : 1f;
        gameObject.SetActive(false);
    }

    private void ConstruirUI()
    {
        Canvas canvas = gameObject.GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (gameObject.GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        canvasGroup = gameObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;

        // Fundo estilo livro aberto (ou escuro caso não tenha sprite)
        GameObject fundo = new GameObject("FundoCutscene", typeof(RectTransform), typeof(Image));
        fundo.transform.SetParent(transform, false);
        RectTransform fundoRt = fundo.GetComponent<RectTransform>();
        fundoRt.anchorMin = Vector2.zero;
        fundoRt.anchorMax = Vector2.one;
        fundoRt.offsetMin = Vector2.zero;
        fundoRt.offsetMax = Vector2.zero;
        Image fundoImg = fundo.GetComponent<Image>();
        if (fundoLivro != null)
        {
            fundoImg.sprite = fundoLivro;
            fundoImg.color = Color.white;
        }
        else
        {
            fundoImg.color = new Color(0.07f, 0.04f, 0.09f, 1f);
        }

        // Container que recebe zoom e movimento
        GameObject contGo = new GameObject("ContainerQuadrinhos", typeof(RectTransform));
        contGo.transform.SetParent(transform, false);
        containerQuadrinhos = contGo.GetComponent<RectTransform>();
        containerQuadrinhos.anchorMin = new Vector2(0.5f, 0.5f);
        containerQuadrinhos.anchorMax = new Vector2(0.5f, 0.5f);
        containerQuadrinhos.anchoredPosition = Vector2.zero;
        containerQuadrinhos.sizeDelta = new Vector2(600f, 950f);

        for (int i = 0; i < 3; i++)
        {
            float y = (1 - i) * espacamentoVertical;

            // Arte do quadrinho diretamente na página esquerda (sem fundo/moldura marrom)
            GameObject arte = new GameObject($"Quadro_{i + 1}", typeof(RectTransform), typeof(Image));
            arte.transform.SetParent(containerQuadrinhos, false);
            RectTransform arteRt = arte.GetComponent<RectTransform>();
            arteRt.anchorMin = new Vector2(0.5f, 0.5f);
            arteRt.anchorMax = new Vector2(0.5f, 0.5f);
            arteRt.anchoredPosition = new Vector2(posicaoHorizontalPagEsq, y);
            arteRt.sizeDelta = new Vector2(520f, 272f);

            Image arteImg = arte.GetComponent<Image>();
            arteImg.sprite = i < quadros.Length ? quadros[i] : null;
            arteImg.preserveAspect = true;
            arteImg.color = Color.white;
            arteImg.raycastTarget = false;
        }

        // Botão de seta no canto inferior direito
        GameObject btnGo = new GameObject("BotaoSeta", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(transform, false);
        RectTransform btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(1f, 0f);
        btnRt.anchorMax = new Vector2(1f, 0f);
        btnRt.pivot = new Vector2(1f, 0f);
        btnRt.anchoredPosition = new Vector2(-50f, 45f);
        btnRt.sizeDelta = new Vector2(115f, 82f);

        Image btnImg = btnGo.GetComponent<Image>();
        btnImg.color = new Color(0.85f, 0.65f, 0.24f, 1f);

        Button btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = btnImg;
        btn.onClick.AddListener(AvancarCutscene);

        GameObject txtGo = new GameObject("Seta", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(btnGo.transform, false);
        RectTransform txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = ">>";
        tmp.fontSize = 44;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(0.18f, 0.10f, 0.12f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }
}
