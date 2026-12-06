using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class RecipeBookUI : MonoBehaviour
{
    [System.Serializable]
    public class IngredienteIconeEntry
    {
        public IngredientKind tipo;
        public Sprite icone;
    }

    [System.Serializable]
    public class PotionIconeEntry
    {
        public PotionType tipo;
        public Sprite icone;
    }

    [Header("Referências (arrastar na cena)")]
    [Tooltip("O Canvas/Painel do livro de receitas. Fica desativado até apertar a tecla.")]
    public GameObject painel;

    [Tooltip("O mesmo asset de receitas usado pelo Caldeirão")]
    public LivroDeReceitasSO livroDeReceitas;

    [Header("Modo com ícones (preenche isso pra usar imagens)")]
    [Tooltip("Onde as linhas (RecipeRowUI) são instanciadas, uma por receita")]
    public Transform containerReceitas;
    [Tooltip("Prefab de uma linha de receita (com RecipeRowUI)")]
    public RecipeRowUI linhaPrefab;
    public List<IngredienteIconeEntry> iconesIngredientes;
    public List<PotionIconeEntry> iconesPocoes;

    [Header("Modo texto (fallback - usado só se não preencher o modo com ícones acima)")]
    [Tooltip("Opcional - um texto único onde a lista de receitas é escrita automaticamente")]
    public TextMeshProUGUI textoReceitas;

    [Header("Página 2 — Contratempos")]
    public Sprite iconeRatoProibido;
    public Sprite iconeOlhaoProibido;
    public Sprite iconeGeloProibido;

    public static bool EstaAberto { get; private set; }
    public static event System.Action<bool> OnLivroMudou;

    private InputAction toggleAction;
    private bool aberto;
    private bool linhasMontadas;
    private int paginaAtual;
    private readonly List<GameObject> itensPagina1 = new List<GameObject>();
    private GameObject pagina2Go;
    private TextMeshProUGUI textoSetaPagina;

    void Awake()
    {
        toggleAction = new InputAction("AbrirLivroDeReceitas", InputActionType.Button, binding: "<Keyboard>/tab");
        toggleAction.AddBinding("<Gamepad>/select");

        if (painel != null) painel.SetActive(false);
    }

    void OnEnable()
    {
        toggleAction.Enable();
        MontarLivro();
    }

    void OnDisable()
    {
        toggleAction.Disable();
    }

    void OnDestroy()
    {
        EstaAberto = false;
        OnLivroMudou?.Invoke(false);
    }

    void Update()
    {
        if (toggleAction.WasPressedThisFrame())
        {
            aberto = !aberto;
            EstaAberto = aberto;
            if (aberto) MostrarPagina(0);
            if (painel != null) painel.SetActive(aberto);
            OnLivroMudou?.Invoke(aberto);
        }
    }

    private void MontarLivro()
    {
        if (linhasMontadas) return; // só monta uma vez, não precisa refazer toda hora que abre
        linhasMontadas = true;

        if (livroDeReceitas == null)
        {
            if (textoReceitas != null) textoReceitas.text = "(nenhum Livro De Receitas configurado)";
            Debug.LogWarning("RecipeBookUI: nenhum 'Livro De Receitas' configurado. Arraste o asset LivroDeReceitasSO no Inspector.");
            return;
        }

        bool modoIconesConfigurado = containerReceitas != null && linhaPrefab != null;

        if (modoIconesConfigurado)
        {
            MontarComIcones();
        }
        else
        {
            MontarComoTexto();
        }

        MontarPaginaContratempos();
        CriarBotaoTrocarPagina();
        MostrarPagina(0);
    }

    private void MontarComIcones()
    {
        foreach (ReceitaPocao r in livroDeReceitas.receitas)
        {
            RecipeRowUI linha = Instantiate(linhaPrefab, containerReceitas);
            linha.Configurar(
                GetIconeIngrediente(r.ingrediente1),
                GetIconeIngrediente(r.ingrediente2),
                GetIconePocao(r.resultado),
                PotionNomes.EmPortugues(r.resultado)
            );
            itensPagina1.Add(linha.gameObject);
        }
    }

    private void MontarPaginaContratempos()
    {
        if (painel == null) return;

        pagina2Go = new GameObject("PaginaContratempos", typeof(RectTransform), typeof(LayoutElement));
        pagina2Go.transform.SetParent(painel.transform, false);
        pagina2Go.GetComponent<LayoutElement>().ignoreLayout = true;

        RectTransform p2Rt = pagina2Go.GetComponent<RectTransform>();
        p2Rt.anchorMin = Vector2.zero;
        p2Rt.anchorMax = Vector2.one;
        p2Rt.offsetMin = Vector2.zero;
        p2Rt.offsetMax = Vector2.zero;

        CriarTextoLivro(pagina2Go.transform, "TituloContratempos", "CONTRATEMPOS", 52f,
            new Vector2(0f, 340f), new Vector2(800f, 75f), TextAlignmentOptions.Center);

        CriarLinhaContratempo(pagina2Go.transform, "LinhaRatos", iconeRatoProibido, PotionType.Poison, 165f);
        CriarLinhaContratempo(pagina2Go.transform, "LinhaOlhao", iconeOlhaoProibido, PotionType.Invisibility, -25f);
        CriarLinhaContratempo(pagina2Go.transform, "LinhaGelo", iconeGeloProibido, PotionType.Fire, -215f);

        pagina2Go.SetActive(false);
    }

    private void CriarLinhaContratempo(Transform pai, string nome, Sprite iconeContratempo, PotionType pocao, float posY)
    {
        GameObject row = new GameObject(nome, typeof(RectTransform));
        row.transform.SetParent(pai, false);
        RectTransform rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0.5f, 0.5f);
        rowRt.anchorMax = new Vector2(0.5f, 0.5f);
        rowRt.anchoredPosition = new Vector2(0f, posY);
        rowRt.sizeDelta = new Vector2(1200f, 164f);

        // Ícone do contratempo (proibido) — mesmo tamanho da página de receitas
        CriarIconeLivro(row.transform, "IconeContratempo", iconeContratempo, new Vector2(-310f, 0f), new Vector2(142f, 142f));

        // Sinal de igual "="
        CriarTextoLivro(row.transform, "Igual", "=", 68f, new Vector2(-115f, 0f), new Vector2(90f, 90f), TextAlignmentOptions.Center);

        // Ícone da poção (o mesmo da página de receitas)
        CriarIconeLivro(row.transform, "IconePocao", GetIconePocao(pocao), new Vector2(85f, 0f), new Vector2(138f, 138f));

        // Nome da poção
        CriarTextoLivro(row.transform, "NomePocao", PotionNomes.EmPortugues(pocao), 36f,
            new Vector2(315f, 0f), new Vector2(280f, 70f), TextAlignmentOptions.Left);
    }

    private void CriarIconeLivro(Transform pai, string nome, Sprite sprite, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(pai, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = sprite != null ? Color.white : Color.clear;
        img.raycastTarget = false;
    }

    private TextMeshProUGUI CriarTextoLivro(Transform pai, string nome, string conteudo, float tamanho,
        Vector2 pos, Vector2 size, TextAlignmentOptions alinhamento)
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
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(0.18f, 0.10f, 0.06f, 1f);
        tmp.alignment = alinhamento;
        tmp.raycastTarget = false;
        return tmp;
    }

    private void CriarBotaoTrocarPagina()
    {
        if (painel == null) return;

        GameObject btnGo = new GameObject("BotaoSetaPagina", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnGo.transform.SetParent(painel.transform, false);
        btnGo.GetComponent<LayoutElement>().ignoreLayout = true;

        RectTransform rt = btnGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-45f, 40f);
        rt.sizeDelta = new Vector2(92f, 64f);

        Image img = btnGo.GetComponent<Image>();
        img.color = new Color(0.80f, 0.58f, 0.20f, 0.95f);

        Button btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(AlternarPagina);

        textoSetaPagina = CriarTextoLivro(btnGo.transform, "Seta", ">>", 36f,
            Vector2.zero, new Vector2(92f, 64f), TextAlignmentOptions.Center);
        RectTransform trt = textoSetaPagina.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
    }

    public void AlternarPagina()
    {
        MostrarPagina(paginaAtual == 0 ? 1 : 0);
    }

    private void MostrarPagina(int pagina)
    {
        paginaAtual = pagina;
        bool pag1 = pagina == 0;

        for (int i = 0; i < itensPagina1.Count; i++)
        {
            if (itensPagina1[i] != null)
                itensPagina1[i].SetActive(pag1);
        }

        if (textoReceitas != null)
            textoReceitas.gameObject.SetActive(pag1);

        if (pagina2Go != null)
            pagina2Go.SetActive(!pag1);

        if (textoSetaPagina != null)
            textoSetaPagina.text = pag1 ? ">>" : "<<";
    }

    private void MontarComoTexto()
    {
        if (textoReceitas == null) return;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (ReceitaPocao r in livroDeReceitas.receitas)
        {
            sb.AppendLine($"{r.ingrediente1} + {r.ingrediente2}  →  {PotionNomes.EmPortugues(r.resultado)}");
        }
        textoReceitas.text = sb.ToString();
    }

    private Sprite GetIconeIngrediente(IngredientKind tipo)
    {
        foreach (var entry in iconesIngredientes)
        {
            if (entry.tipo == tipo) return entry.icone;
        }
        return null;
    }

    private Sprite GetIconePocao(PotionType tipo)
    {
        foreach (var entry in iconesPocoes)
        {
            if (entry.tipo == tipo) return entry.icone;
        }
        return null;
    }
}
