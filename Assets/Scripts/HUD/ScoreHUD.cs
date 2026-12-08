using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScoreHUD : MonoBehaviour
{
    [Header("Referência antiga (desativada automaticamente para não exibir texto)")]
    public TextMeshProUGUI textoPontuacao;

    [Header("Estrelas no topo central (opcional; busca do EndOfPhaseUI se vazio)")]
    public Sprite estrelaPreenchida;
    public Sprite estrelaVazia;

    private GameObject containerEstrelas;
    private readonly RectTransform[] estrelaContainers = new RectTransform[3];
    private readonly Image[] estrelasFundo = new Image[3];
    private readonly Image[] estrelasPreenchidas = new Image[3];
    private readonly Coroutine[] animacoesEstrelas = new Coroutine[3];
    private int estrelasCompletas = 0;
    private bool faseAcabou = false;

    void Start()
    {
        if (textoPontuacao != null)
            textoPontuacao.gameObject.SetActive(false);

        CarregarSpritesSeNecessario();
        CriarEstrelasNoTopo();

        if (ScoreManager.Instance == null)
        {
            Debug.LogWarning("ScoreHUD: não achei o ScoreManager na cena.");
            AtualizarEstrelas(0);
            return;
        }

        AtualizarEstrelas(ScoreManager.Instance.pontuacao);
        ScoreManager.Instance.OnPontuacaoAlterada += AtualizarEstrelas;
        PauseManager.OnPauseMudou += HandleHudVisibilityChanged;
        RecipeBookUI.OnLivroMudou += HandleHudVisibilityChanged;
        if (GameManager.Instance != null)
        {
            faseAcabou = GameManager.Instance.faseAcabou;
            GameManager.Instance.OnFaseAcabou += HandleFaseAcabou;
        }
        AtualizarVisibilidade();
    }

    void OnDestroy()
    {
        PauseManager.OnPauseMudou -= HandleHudVisibilityChanged;
        RecipeBookUI.OnLivroMudou -= HandleHudVisibilityChanged;
        if (GameManager.Instance != null)
            GameManager.Instance.OnFaseAcabou -= HandleFaseAcabou;
        if (ScoreManager.Instance == null) return;
        ScoreManager.Instance.OnPontuacaoAlterada -= AtualizarEstrelas;
    }

    private void HandleHudVisibilityChanged(bool _)
    {
        AtualizarVisibilidade();
    }

    private void HandleFaseAcabou(int _)
    {
        faseAcabou = true;
        AtualizarVisibilidade();
    }

    private void AtualizarVisibilidade()
    {
        if (containerEstrelas != null)
            containerEstrelas.SetActive(!faseAcabou && !PauseManager.EstaPausado && !RecipeBookUI.EstaAberto);
    }

    private void CarregarSpritesSeNecessario()
    {
        if (estrelaPreenchida != null && estrelaVazia != null) return;

        EndOfPhaseUI endUi = FindFirstObjectByType<EndOfPhaseUI>(FindObjectsInactive.Include);
        if (endUi == null) return;

        if (estrelaPreenchida == null) estrelaPreenchida = endUi.estrelaPreenchida;
        if (estrelaVazia == null) estrelaVazia = endUi.estrelaVazia;
    }

    private void CriarEstrelasNoTopo()
    {
        Canvas canvas = textoPontuacao != null
            ? textoPontuacao.GetComponentInParent<Canvas>()
            : FindFirstObjectByType<Canvas>();

        if (canvas == null) return;

        GameObject container = new GameObject("ScoreEstrelasTopo", typeof(RectTransform));
        container.transform.SetParent(canvas.transform, false);
        containerEstrelas = container;

        RectTransform rt = container.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -14f);
        rt.sizeDelta = new Vector2(180f, 52f);

        float[] posX = { -56f, 0f, 56f };
        for (int i = 0; i < 3; i++)
        {
            GameObject starSlot = new GameObject($"EstrelaHUD_{i + 1}", typeof(RectTransform));
            starSlot.transform.SetParent(container.transform, false);

            RectTransform slotRt = starSlot.GetComponent<RectTransform>();
            slotRt.anchorMin = new Vector2(0.5f, 0.5f);
            slotRt.anchorMax = new Vector2(0.5f, 0.5f);
            slotRt.pivot = new Vector2(0.5f, 0.5f);
            slotRt.anchoredPosition = new Vector2(posX[i], 0f);
            slotRt.sizeDelta = new Vector2(46f, 46f);
            estrelaContainers[i] = slotRt;

            // Fundo: estrela vazia
            GameObject bgGo = new GameObject("Vazia", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(starSlot.transform, false);
            ConfigurarRectCheio(bgGo.GetComponent<RectTransform>());
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = estrelaVazia;
            bgImg.preserveAspect = true;
            bgImg.raycastTarget = false;
            bgImg.color = estrelaVazia != null ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.6f);
            estrelasFundo[i] = bgImg;

            // Frente: estrela preenchida gradualmente de baixo para cima
            GameObject fillGo = new GameObject("Preenchida", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(starSlot.transform, false);
            ConfigurarRectCheio(fillGo.GetComponent<RectTransform>());
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.sprite = estrelaPreenchida != null ? estrelaPreenchida : estrelaVazia;
            fillImg.preserveAspect = true;
            fillImg.raycastTarget = false;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Vertical;
            fillImg.fillOrigin = (int)Image.OriginVertical.Bottom;
            fillImg.fillAmount = 0f;
            fillImg.color = estrelaPreenchida != null ? Color.white : new Color(1f, 0.84f, 0.2f, 1f);
            estrelasPreenchidas[i] = fillImg;
        }
    }

    private static void ConfigurarRectCheio(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private void AtualizarEstrelas(int novaPontuacao)
    {
        float metaMaxima = GameManager.Instance != null
            ? Mathf.Max(3f, GameManager.Instance.pontuacaoPara3Estrelas)
            : 900f;

        float pontosPorEstrela = metaMaxima / 3f;
        int completasAgora = 0;

        for (int i = 0; i < 3; i++)
        {
            if (estrelasPreenchidas[i] == null) continue;

            float inicio = i * pontosPorEstrela;
            float progresso = Mathf.Clamp01((novaPontuacao - inicio) / pontosPorEstrela);
            estrelasPreenchidas[i].fillAmount = progresso;

            if (progresso >= 1f)
                completasAgora = i + 1;
        }

        int anterior = estrelasCompletas;
        estrelasCompletas = completasAgora;

        for (int i = anterior; i < completasAgora && i < 3; i++)
        {
            if (estrelaContainers[i] == null || estrelasPreenchidas[i] == null) continue;
            if (animacoesEstrelas[i] != null) StopCoroutine(animacoesEstrelas[i]);
            animacoesEstrelas[i] = StartCoroutine(AnimarEstrelaCompleta(i, estrelaContainers[i], estrelasPreenchidas[i]));
        }
    }

    private IEnumerator AnimarEstrelaCompleta(int indice, RectTransform rt, Image starImg)
    {
        CriarFaiscasEstrela(rt);

        float duracao = 0.45f;
        float t = 0f;
        Color corFinal = estrelaPreenchida != null ? Color.white : new Color(1f, 0.84f, 0.2f, 1f);
        Color corBrilho = new Color(1f, 0.96f, 0.55f, 1f);

        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracao);

            float scale = p < 0.35f
                ? Mathf.Lerp(0.85f, 1.45f, Mathf.Sin((p / 0.35f) * Mathf.PI * 0.5f))
                : Mathf.Lerp(1.45f, 1f, 1f - Mathf.Pow(1f - (p - 0.35f) / 0.65f, 2f));

            float angulo = Mathf.Sin(p * Mathf.PI * 2f) * (1f - p) * 14f;

            rt.localScale = Vector3.one * scale;
            rt.localRotation = Quaternion.Euler(0f, 0f, angulo);
            starImg.color = Color.Lerp(corBrilho, corFinal, p);

            yield return null;
        }

        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        starImg.color = corFinal;
        animacoesEstrelas[indice] = null;
    }

    private void CriarFaiscasEstrela(RectTransform starRt)
    {
        const int total = 6;
        for (int i = 0; i < total; i++)
        {
            float ang = (i / (float)total) * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));

            GameObject spark = new GameObject("EstrelaFaisca", typeof(RectTransform), typeof(Image));
            spark.transform.SetParent(starRt, false);

            RectTransform srt = spark.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = dir * 10f;
            srt.sizeDelta = new Vector2(9f, 9f);

            Image simg = spark.GetComponent<Image>();
            simg.color = new Color(1f, 0.9f, 0.35f, 1f);
            simg.raycastTarget = false;

            StartCoroutine(AnimarFaisca(srt, simg, dir));
        }
    }

    private IEnumerator AnimarFaisca(RectTransform srt, Image simg, Vector2 dir)
    {
        float duracao = 0.4f;
        float t = 0f;
        Vector2 inicio = dir * 10f;
        Vector2 fim = dir * 38f;

        while (t < duracao && srt != null)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracao);
            float ease = 1f - Mathf.Pow(1f - p, 2f);

            srt.anchoredPosition = Vector2.Lerp(inicio, fim, ease);
            srt.localScale = Vector3.one * (1f - p * 0.7f);
            simg.color = new Color(1f, 0.9f, 0.35f, 1f - p);
            yield return null;
        }

        if (srt != null) Destroy(srt.gameObject);
    }
}
