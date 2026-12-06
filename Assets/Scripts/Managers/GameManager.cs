using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Configuração da fase")]
    [Tooltip("Identificador único dessa fase, usado pra salvar/ler as estrelas. Recomendo usar o mesmo nome da cena (ex: 'Fase1').")]
    public string idFase;
    public float duracaoDaFase = 420f;
    [Tooltip("Se ativo, o jogador ganha automaticamente assim que atingir a pontuação para 3 estrelas.")]
    public bool vencerAoAtingir3Estrelas = true;

    [Header("Metas de estrelas (pontuação mínima)")]
    [Tooltip("Pontuação mínima pra ganhar 2 estrelas. Abaixo disso, 1 estrela.")]
    public int pontuacaoPara2Estrelas = 300;
    [Tooltip("Pontuação mínima pra ganhar 3 estrelas.")]
    public int pontuacaoPara3Estrelas = 900;

    [Header("Estado (só leitura, pra debug)")]
    public float tempoRestante;
    public bool faseAcabou;

    public event Action<float> OnTempoAtualizado;
    public event Action<int> OnFaseAcabou;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private ScoreManager scoreManager;
    private int ultimoSegundoNotificado = -1;

    void Start()
    {
        tempoRestante = duracaoDaFase;
        ultimoSegundoNotificado = Mathf.CeilToInt(tempoRestante);
        OnTempoAtualizado?.Invoke(tempoRestante);

        if (ScoreManager.Instance != null)
        {
            scoreManager = ScoreManager.Instance;
            scoreManager.OnPontuacaoAlterada += HandlePontuacaoAlterada;
        }
    }

    void OnDestroy()
    {
        if (scoreManager != null)
            scoreManager.OnPontuacaoAlterada -= HandlePontuacaoAlterada;
    }

    private void HandlePontuacaoAlterada(int novaPontuacao)
    {
        if (vencerAoAtingir3Estrelas && !faseAcabou && novaPontuacao >= pontuacaoPara3Estrelas)
        {
            TerminarFase();
        }
    }

    void Update()
    {
        if (faseAcabou) return;

        tempoRestante -= Time.deltaTime;
        int segundoAtual = Mathf.CeilToInt(Mathf.Max(0f, tempoRestante));
        if (segundoAtual != ultimoSegundoNotificado)
        {
            ultimoSegundoNotificado = segundoAtual;
            OnTempoAtualizado?.Invoke(tempoRestante);
        }

        if (tempoRestante <= 0f)
        {
            tempoRestante = 0f;
            TerminarFase();
        }
    }

    
    public void TerminarFase()
    {
        if (faseAcabou) return;
        faseAcabou = true;

        if (OrderManager.Instance != null)
            OrderManager.Instance.PausarPedidos();

        int estrelas = CalcularEstrelas();
        int pontuacao = ScoreManager.Instance != null ? ScoreManager.Instance.pontuacao : 0;
        Debug.Log($"Fase acabou! Pontuação: {pontuacao} -> {estrelas} estrela(s)");

        ProgressoSalvo.SalvarEstrelas(idFase, estrelas);
        FaseSaveManager.LimparProgressoAtual();

        OnFaseAcabou?.Invoke(estrelas);
    }

    private int CalcularEstrelas()
    {
        int pontuacao = ScoreManager.Instance != null ? ScoreManager.Instance.pontuacao : 0;

        if (pontuacao >= pontuacaoPara3Estrelas) return 3;
        if (pontuacao >= pontuacaoPara2Estrelas) return 2;
        return 1;
    }
}
