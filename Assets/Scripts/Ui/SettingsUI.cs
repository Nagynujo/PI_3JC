using System.Collections.Generic;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tela de Configurações: Volume (0%–100%), Brilho (0%–100%) e Modo de Luzes
/// (Todas / Máximas = só vagalumes / Mínimas = sem vagalumes).
/// </summary>
public class SettingsUI : MonoBehaviour
{
    public enum ModoLuz
    {
        Todas = 0,
        Maximas = 1,
        Minimas = 2
    }

    [Header("Sliders (0% a 100%)")]
    public Slider sliderVolume;
    public Slider sliderBrilho;

    [Header("Textos de porcentagem (opcional)")]
    public TextMeshProUGUI textoVolume;
    public TextMeshProUGUI textoBrilho;

    [Header("Botões de Luzes (opcional — criados automaticamente se vazios)")]
    public Button botaoLuzTodas;
    public Button botaoLuzMaximas;
    public Button botaoLuzMinimas;

    private const string ChaveVolume = "VolumeGeral";
    private const string ChaveBrilho = "BrilhoGeral";
    private const string ChaveModoLuz = "ModoLuz";
    private const float MultiplicadorGanhoAudio = 1.2f;

    private static readonly Color CorBotaoAtivo = new Color(0.76f, 0.54f, 0.16f, 1f);
    private static readonly Color CorBotaoInativo = new Color(0.28f, 0.17f, 0.12f, 0.92f);
    private static readonly Color CorTextoClaro = new Color(1f, 0.95f, 0.85f, 1f);
    private static readonly Color CorTextoEscuro = new Color(0.22f, 0.12f, 0.07f, 1f);

    private readonly List<Light> luzesDaCena = new List<Light>();
    private readonly List<FireflySwarm> vagalumes = new List<FireflySwarm>();
    private Image brilhoOverlay;
    private bool inicializado;

    private void Awake()
    {
        Inicializar();
    }

    public void Inicializar()
    {
        if (inicializado) return;
        inicializado = true;

        CachearLuzesEVagalumes();
        CriarOverlayBrilho();
        ConstruirLayoutSeNecessario();

        float volumeSalvo = Mathf.Clamp01(PlayerPrefs.GetFloat(ChaveVolume, 1f));
        float brilhoSalvo = Mathf.Clamp01(PlayerPrefs.GetFloat(ChaveBrilho, 1f));
        int modoSalvo = Mathf.Clamp(PlayerPrefs.GetInt(ChaveModoLuz, 0), 0, 2);

        if (sliderVolume != null)
        {
            sliderVolume.minValue = 0f;
            sliderVolume.maxValue = 1f;
            sliderVolume.SetValueWithoutNotify(volumeSalvo);
            sliderVolume.onValueChanged.AddListener(DefinirVolume);
        }
        DefinirVolume(volumeSalvo);

        if (sliderBrilho != null)
        {
            sliderBrilho.minValue = 0f;
            sliderBrilho.maxValue = 1f;
            sliderBrilho.SetValueWithoutNotify(brilhoSalvo);
            sliderBrilho.onValueChanged.AddListener(DefinirBrilho);
        }
        DefinirBrilho(brilhoSalvo);

        if (botaoLuzTodas != null) botaoLuzTodas.onClick.AddListener(() => DefinirModoLuz(0));
        if (botaoLuzMaximas != null) botaoLuzMaximas.onClick.AddListener(() => DefinirModoLuz(1));
        if (botaoLuzMinimas != null) botaoLuzMinimas.onClick.AddListener(() => DefinirModoLuz(2));
        DefinirModoLuz(modoSalvo);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AplicarVolumeSalvoAoIniciar()
    {
        float volumeSalvo = Mathf.Clamp01(PlayerPrefs.GetFloat(ChaveVolume, 1f));
        AplicarVolumeGlobal(volumeSalvo);
    }

    public static void AplicarVolumeGlobal(float valorNormalizado)
    {
        float volumeFinal = Mathf.Clamp01(valorNormalizado) * MultiplicadorGanhoAudio;
        AudioListener.volume = volumeFinal;

        try
        {
            RuntimeManager.GetBus("bus:/").setVolume(volumeFinal);
        }
        catch
        {
            // Ignora caso o FMOD ainda não tenha sido inicializado em uma cena isolada.
        }
    }

    public void DefinirVolume(float valor)
    {
        valor = Mathf.Clamp01(valor);
        AplicarVolumeGlobal(valor);

        if (textoVolume != null)
            textoVolume.text = $"{Mathf.RoundToInt(valor * 100f)}%";

        PlayerPrefs.SetFloat(ChaveVolume, valor);
    }

    public void DefinirBrilho(float valor)
    {
        valor = Mathf.Clamp01(valor);

        if (brilhoOverlay != null)
            brilhoOverlay.color = new Color(0f, 0f, 0f, (1f - valor) * 0.78f);

        if (textoBrilho != null)
            textoBrilho.text = $"{Mathf.RoundToInt(valor * 100f)}%";

        PlayerPrefs.SetFloat(ChaveBrilho, valor);
    }

    public void DefinirModoLuz(int indiceModo)
    {
        ModoLuz modo = (ModoLuz)Mathf.Clamp(indiceModo, 0, 2);

        bool ligarLuzes = modo != ModoLuz.Maximas;
        bool ligarVagalumes = modo != ModoLuz.Minimas;

        for (int i = 0; i < luzesDaCena.Count; i++)
        {
            if (luzesDaCena[i] != null)
                luzesDaCena[i].enabled = ligarLuzes;
        }

        for (int i = 0; i < vagalumes.Count; i++)
        {
            if (vagalumes[i] != null)
                vagalumes[i].gameObject.SetActive(ligarVagalumes);
        }

        AtualizarVisualBotao(botaoLuzTodas, modo == ModoLuz.Todas);
        AtualizarVisualBotao(botaoLuzMaximas, modo == ModoLuz.Maximas);
        AtualizarVisualBotao(botaoLuzMinimas, modo == ModoLuz.Minimas);

        PlayerPrefs.SetInt(ChaveModoLuz, (int)modo);
    }

    private void CachearLuzesEVagalumes()
    {
        luzesDaCena.Clear();
        Light[] todasLuzes = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < todasLuzes.Length; i++)
        {
            Light l = todasLuzes[i];
            if (l == null || !l.enabled) continue;
            if (l.type == LightType.Directional) continue;
            if (l.GetComponentInParent<OlhaoEvent>(true) != null) continue;
            luzesDaCena.Add(l);
        }

        vagalumes.Clear();
        FireflySwarm[] swarms = FindObjectsByType<FireflySwarm>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < swarms.Length; i++)
        {
            if (swarms[i] != null && swarms[i].gameObject.activeSelf)
                vagalumes.Add(swarms[i]);
        }
    }

    private void CriarOverlayBrilho()
    {
        GameObject overlayCanvasGo = new GameObject("BrilhoOverlayCanvas");
        Canvas c = overlayCanvasGo.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 999;

        GameObject imgGo = new GameObject("BrilhoOverlay");
        imgGo.transform.SetParent(overlayCanvasGo.transform, false);
        RectTransform rt = imgGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        brilhoOverlay = imgGo.AddComponent<Image>();
        brilhoOverlay.raycastTarget = false;
        brilhoOverlay.color = Color.clear;
    }

    private void ConstruirLayoutSeNecessario()
    {
        Image bg = GetComponent<Image>();
        if (bg != null)
        {
            bg.color = Color.clear;
            bg.raycastTarget = false;
        }

        // Container transparente sobre as duas páginas do livro aberto (não bloqueia o botão BACK)
        GameObject card = new GameObject("CardConfiguracoes", typeof(RectTransform));
        card.transform.SetParent(transform, false);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.anchoredPosition = Vector2.zero;
        cardRt.sizeDelta = new Vector2(1600f, 800f);

        // === PÁGINA ESQUERDA (Audio & Brilho) ===
        const float paginaEsqX = -410f;

        CriarTexto(card.transform, "TituloGeral", "CONFIGURACOES", 42, FontStyles.Bold, CorTextoEscuro,
            new Vector2(paginaEsqX, 240f), new Vector2(520f, 60f), TextAlignmentOptions.Center);

        // Volume
        CriarTexto(card.transform, "LabelVolume", "VOLUME", 28, FontStyles.Bold, CorTextoEscuro,
            new Vector2(paginaEsqX - 115f, 130f), new Vector2(240f, 45f), TextAlignmentOptions.Left);

        if (textoVolume == null)
        {
            textoVolume = CriarTexto(card.transform, "ValorVolume", "100%", 26, FontStyles.Bold, CorTextoEscuro,
                new Vector2(paginaEsqX + 145f, 130f), new Vector2(180f, 45f), TextAlignmentOptions.Right);
        }

        if (sliderVolume != null)
        {
            RectTransform volRt = sliderVolume.GetComponent<RectTransform>();
            volRt.SetParent(card.transform, false);
            volRt.anchorMin = new Vector2(0.5f, 0.5f);
            volRt.anchorMax = new Vector2(0.5f, 0.5f);
            volRt.anchoredPosition = new Vector2(paginaEsqX, 75f);
            volRt.sizeDelta = new Vector2(460f, 46f);
        }

        // Brilho
        CriarTexto(card.transform, "LabelBrilho", "BRILHO", 28, FontStyles.Bold, CorTextoEscuro,
            new Vector2(paginaEsqX - 115f, -35f), new Vector2(240f, 45f), TextAlignmentOptions.Left);

        if (textoBrilho == null)
        {
            textoBrilho = CriarTexto(card.transform, "ValorBrilho", "100%", 26, FontStyles.Bold, CorTextoEscuro,
                new Vector2(paginaEsqX + 145f, -35f), new Vector2(180f, 45f), TextAlignmentOptions.Right);
        }

        if (sliderBrilho == null && sliderVolume != null)
        {
            sliderBrilho = Instantiate(sliderVolume, card.transform);
            sliderBrilho.name = "SliderBrilho";
            RectTransform briRt = sliderBrilho.GetComponent<RectTransform>();
            briRt.anchorMin = new Vector2(0.5f, 0.5f);
            briRt.anchorMax = new Vector2(0.5f, 0.5f);
            briRt.anchoredPosition = new Vector2(paginaEsqX, -90f);
            briRt.sizeDelta = new Vector2(460f, 46f);
        }

        // === PÁGINA DIREITA (Luzes da Cena) ===
        const float paginaDirX = 410f;

        CriarTexto(card.transform, "LabelLuzes", "LUZES DA CENA", 40, FontStyles.Bold, CorTextoEscuro,
            new Vector2(paginaDirX, 240f), new Vector2(520f, 60f), TextAlignmentOptions.Center);

        if (botaoLuzTodas == null)
            botaoLuzTodas = CriarBotao(card.transform, "BtnLuzTodas", "Todas", new Vector2(paginaDirX, 110f));

        if (botaoLuzMaximas == null)
            botaoLuzMaximas = CriarBotao(card.transform, "BtnLuzMaximas", "Maximas", new Vector2(paginaDirX, 10f));

        if (botaoLuzMinimas == null)
            botaoLuzMinimas = CriarBotao(card.transform, "BtnLuzMinimas", "Minimas", new Vector2(paginaDirX, -90f));
    }

    private TextMeshProUGUI CriarTexto(Transform pai, string nome, string conteudo, float tamanho,
        FontStyles estilo, Color cor, Vector2 pos, Vector2 size, TextAlignmentOptions alinhamento)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(pai, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = conteudo;
        tmp.fontSize = tamanho;
        tmp.fontStyle = estilo;
        tmp.color = cor;
        tmp.alignment = alinhamento;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CriarBotao(Transform pai, string nome, string rotulo, Vector2 pos)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(pai, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(320f, 72f);

        Image img = go.GetComponent<Image>();
        img.color = CorBotaoInativo;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        CriarTexto(go.transform, "Texto", rotulo, 26, FontStyles.Bold, CorTextoClaro,
            Vector2.zero, new Vector2(300f, 64f), TextAlignmentOptions.Center);

        return btn;
    }

    private void AtualizarVisualBotao(Button btn, bool ativo)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
            img.color = ativo ? CorBotaoAtivo : CorBotaoInativo;

        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
            tmp.color = ativo ? CorTextoEscuro : CorTextoClaro;
    }
}
