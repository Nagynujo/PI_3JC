using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class EndOfPhaseUI : MonoBehaviour
{
    [Header("Referências (arrastar na cena)")]
    public GameObject painel;

    [Tooltip("Arraste as 3 imagens de estrela, na ordem 1ª/2ª/3ª")]
    public Image[] estrelas;
    public Sprite estrelaPreenchida;
    public Sprite estrelaVazia;

    [Tooltip("Opcional")]
    public TextMeshProUGUI textoPontuacao;

    [Header("Visual Fofo (opcional)")]
    public Sprite cardBackground;
    public string tituloVitoria = "";

    [Header("Navegação (botões do painel de fim de fase)")]
    [Tooltip("Nome exato da cena do menu inicial, igual aparece em File > Build Settings")]
    public string nomeCenaMenu = "MainMenu";

    void Awake()
    {
        OrganizarVisualFofo();
        if (painel != null) painel.SetActive(false);
    }

    void Start()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("EndOfPhaseUI: não achei o GameManager na cena.");
            return;
        }
        GameManager.Instance.OnFaseAcabou += MostrarResultado;
    }

    void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnFaseAcabou -= MostrarResultado;
    }

    private void MostrarResultado(int quantidadeEstrelas)
    {
        if (painel != null) painel.SetActive(true);

        for (int i = 0; i < estrelas.Length; i++)
        {
            if (estrelas[i] == null) continue;
            estrelas[i].sprite = i < quantidadeEstrelas ? estrelaPreenchida : estrelaVazia;
            estrelas[i].preserveAspect = true;
        }

        if (textoPontuacao != null && ScoreManager.Instance != null)
            textoPontuacao.text = $"{ScoreManager.Instance.pontuacao} pontos";
    }

    private void OrganizarVisualFofo()
    {
        if (painel == null) return;

        Image fundo = painel.GetComponent<Image>();
        if (fundo != null)
        {
            fundo.color = new Color(0.08f, 0.04f, 0.11f, 0.82f);
            fundo.sprite = null;
        }

        if (cardBackground == null) return;

        // Fundo em tela cheia usando VictoryCardBg
        GameObject cartao = new GameObject("CartaoVitoria", typeof(RectTransform), typeof(Image));
        cartao.transform.SetParent(painel.transform, false);
        RectTransform cartaoRt = cartao.GetComponent<RectTransform>();
        cartaoRt.anchorMin = Vector2.zero;
        cartaoRt.anchorMax = Vector2.one;
        cartaoRt.offsetMin = Vector2.zero;
        cartaoRt.offsetMax = Vector2.zero;
        cartaoRt.localScale = Vector3.one;

        Image cartaoImg = cartao.GetComponent<Image>();
        cartaoImg.sprite = cardBackground;
        cartaoImg.preserveAspect = false;
        cartaoImg.color = Color.white;
        cartaoImg.raycastTarget = false;

        // Título no banner do topo do cartão (somente se houver texto)
        if (!string.IsNullOrWhiteSpace(tituloVitoria))
        {
            GameObject tituloGo = new GameObject("TituloVitoria", typeof(RectTransform), typeof(TextMeshProUGUI));
            tituloGo.transform.SetParent(cartao.transform, false);
            RectTransform tituloRt = tituloGo.GetComponent<RectTransform>();
            tituloRt.anchorMin = new Vector2(0.5f, 0.5f);
            tituloRt.anchorMax = new Vector2(0.5f, 0.5f);
            tituloRt.anchoredPosition = new Vector2(0f, 365f);
            tituloRt.sizeDelta = new Vector2(620f, 70f);
            tituloRt.localScale = Vector3.one;

            TextMeshProUGUI tituloTmp = tituloGo.GetComponent<TextMeshProUGUI>();
            tituloTmp.text = tituloVitoria;
            tituloTmp.fontSize = 42;
            tituloTmp.fontStyle = FontStyles.Bold;
            tituloTmp.color = new Color(1f, 0.95f, 0.84f, 1f);
            tituloTmp.alignment = TextAlignmentOptions.Center;
            tituloTmp.raycastTarget = false;
        }

        // Posiciona as 3 estrelas em arco fofo
        Vector2[] posEstrelas = { new Vector2(-150f, 125f), new Vector2(0f, 152f), new Vector2(150f, 125f) };
        Vector2[] tamEstrelas = { new Vector2(110f, 110f), new Vector2(132f, 132f), new Vector2(110f, 110f) };
        if (estrelas != null)
        {
            for (int i = 0; i < estrelas.Length && i < 3; i++)
            {
                if (estrelas[i] == null) continue;
                RectTransform ert = estrelas[i].GetComponent<RectTransform>();
                ert.SetParent(cartao.transform, false);
                ert.anchorMin = new Vector2(0.5f, 0.5f);
                ert.anchorMax = new Vector2(0.5f, 0.5f);
                ert.anchoredPosition = posEstrelas[i];
                ert.sizeDelta = tamEstrelas[i];
                ert.localScale = Vector3.one;
                estrelas[i].preserveAspect = true;
            }
        }

        // Pontuação centralizada em tinta marrom escura sobre o pergaminho
        if (textoPontuacao != null)
        {
            RectTransform prt = textoPontuacao.GetComponent<RectTransform>();
            prt.SetParent(cartao.transform, false);
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0f, -20f);
            prt.sizeDelta = new Vector2(560f, 70f);
            prt.localScale = Vector3.one;

            textoPontuacao.fontSize = 48;
            textoPontuacao.fontStyle = FontStyles.Bold;
            textoPontuacao.color = new Color(0.24f, 0.13f, 0.07f, 1f);
            textoPontuacao.alignment = TextAlignmentOptions.Center;
        }

        // Organiza e estiliza os botões existentes lado a lado (resetando scale!)
        Button[] botoes = painel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < botoes.Length && i < 2; i++)
        {
            Button btn = botoes[i];
            if (btn == null) continue;

            RectTransform brt = btn.GetComponent<RectTransform>();
            brt.SetParent(cartao.transform, false);
            brt.anchorMin = new Vector2(0.5f, 0.5f);
            brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(i == 0 ? -165f : 165f, -175f);
            brt.sizeDelta = new Vector2(260f, 72f);
            brt.localScale = Vector3.one;

            Image bimg = btn.GetComponent<Image>();
            if (bimg != null)
                bimg.color = i == 0 ? new Color(0.80f, 0.56f, 0.18f, 1f) : new Color(0.30f, 0.17f, 0.28f, 1f);

            TextMeshProUGUI btxt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (btxt != null)
            {
                RectTransform btrt = btxt.GetComponent<RectTransform>();
                btrt.anchorMin = Vector2.zero;
                btrt.anchorMax = Vector2.one;
                btrt.offsetMin = new Vector2(10f, 6f);
                btrt.offsetMax = new Vector2(-10f, -6f);
                btrt.localScale = Vector3.one;

                btxt.fontSize = 24;
                btxt.fontStyle = FontStyles.Bold;
                btxt.color = i == 0 ? new Color(0.20f, 0.10f, 0.05f, 1f) : new Color(1f, 0.94f, 0.84f, 1f);
                btxt.alignment = TextAlignmentOptions.Center;
            }
        }
    }

    public void JogarNovamente()
    {
        Time.timeScale = 1f;
        FaseSaveManager.LimparProgressoAtual();
        if (ScoreManager.Instance != null)
            ScoreManager.Instance.DefinirEstado(0, 0, 0);
        if (GameManager.Instance != null)
            ProgressoSalvo.LimparEstrelas(GameManager.Instance.idFase);
        Scene cenaAtual = SceneManager.GetActiveScene();
        SceneManager.LoadScene(cenaAtual.name);
    }

    public void VoltarAoMenu()
    {
        Time.timeScale = 1f;
        string cenaDestino = nomeCenaMenu;
        if (!Application.CanStreamedLevelBeLoaded(cenaDestino) && Application.CanStreamedLevelBeLoaded("Menu"))
            cenaDestino = "Menu";
        SceneManager.LoadScene(cenaDestino);
    }
}
