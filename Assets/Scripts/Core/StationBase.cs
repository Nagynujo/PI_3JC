using UnityEngine;


public class StationBase : MonoBehaviour, IInteractable, IProgressAction
{
    [Header("Configuração")]
    [Tooltip("Qual tipo de ingrediente essa estação aceita")]
    public ProcessType tipoAceito;

    [Tooltip("Quanto tempo (segundos) a estação leva para processar após apertar E")]
    public float tempoDeProcesso = 2f;

    [Tooltip("Ponto (objeto vazio filho da estação) onde o ingrediente fica sentado visualmente em cima dela. Se deixar vazio, usa um deslocamento padrão pra cima.")]
    public Transform pontoDoItem;

    [Tooltip("Largura e altura máximas do ingrediente na estação. Se ambas forem positivas, o ponto do item indica a superfície de apoio.")]
    [SerializeField] private Vector2 tamanhoVisualMaximo;

    [Tooltip("Rotação do ingrediente cru em relação ao ponto do item. O ingrediente processado usa a rotação do ponto.")]
    [SerializeField] private Vector3 rotacaoVisualDoItemCru;

    [Header("Áudio")]
    [Tooltip("Componente StationAudio desta estação (loop enquanto processa). Pode deixar vazio se a estação ainda não tem som.")]
    public StationAudio audioProcesso;

    [Header("Estado (só leitura, pra debug)")]
    public IngredientBase itemAtual;
    public bool estaOcupada;
    public bool estaProcessando;
    [Range(0f, 1f)] public float progresso;

    private float tempoDecorrido;

    public bool EstaEmAndamento => estaProcessando || (estaOcupada && itemAtual != null && !itemAtual.EstaProcessado && progresso > 0f);
    public float Progresso01 => progresso;
    public float TempoDecorrido => tempoDecorrido;

    public virtual void Interact(PlayerController player)
    {
        if (estaProcessando) return;

        if (!estaOcupada && player.HeldIngredient != null)
        {
            TentarReceberItem(player);
            return;
        }


        if (estaOcupada && itemAtual != null && !itemAtual.EstaProcessado
            && player.HeldIngredient == null)
        {
            IniciarProcessamento();
            player.PlayActionAnimation(1.1f);
            Debug.Log($"{gameObject.name}: começou a processar");
            return;
        }


        if (estaOcupada && itemAtual != null && itemAtual.EstaProcessado && player.HeldIngredient == null)
        {
            player.PickUpIngredient(itemAtual);
            itemAtual = null;
            estaOcupada = false;
            Debug.Log($"{gameObject.name}: jogador pegou o item processado de volta");
        }
    }

    private void IniciarProcessamento()
    {
        estaProcessando = true;
        if (audioProcesso != null)
            audioProcesso.Begin();
    }

    private void TentarReceberItem(PlayerController player)
    {
        IngredientBase held = player.HeldIngredient;

        if (held.ehGarrafaVazia)
        {
            Debug.Log("Não dá pra processar uma garrafa vazia");
            return;
        }


        if (held.potionType != PotionType.None)
        {
            Debug.Log("Isso é uma poção, não dá pra moer/cortar");
            return;
        }

        if (held.tipoDeProcesso == tipoAceito)
        {
            itemAtual = player.ReleaseHand();
            IngredientBase.IgualarEscalaDaMao(itemAtual, player.HandSlotTransform);
            PosicionarItemNaBancada(itemAtual);
            tempoDecorrido = 0f;
            progresso = 0f;
            estaOcupada = true;
            Debug.Log($"{gameObject.name} recebeu {itemAtual.name}");
        }
        else
        {
            Debug.Log("Ingrediente errado pra essa estação");
        }
    }

    /// <summary>
    /// Coloca o item visualmente sentado em cima da bancada, em vez de deixar
    /// ele onde a mão do player estava. Usa 'pontoDoItem' se estiver configurado.
    /// </summary>
    private void PosicionarItemNaBancada(IngredientBase item)
    {
        if (pontoDoItem != null)
        {
            item.transform.position = pontoDoItem.position;
            item.transform.rotation = item.EstaProcessado
                ? pontoDoItem.rotation
                : pontoDoItem.rotation * Quaternion.Euler(rotacaoVisualDoItemCru);
            if (tamanhoVisualMaximo.x > 0f && tamanhoVisualMaximo.y > 0f)
                EncaixarItemNaSuperficie(item);
        }
        else
        {
            // -----------------------------------------------------------------------
            // [ALTERADO] Fallback agora usa coordenadas de MUNDO.
            //
            // Antes: item.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            //   -> o 0.5 era LOCAL, então ele era multiplicado pelo scale da mesa.
            //      Mesa com scale 5 => item a 2.5 unidades de altura ("no céu").
            //
            // Agora: 0.5 unidade de mundo acima da origem da estação,
            //   independente do scale da mesa.
            // -----------------------------------------------------------------------
            item.transform.position = transform.position + Vector3.up * 0.5f;
            item.transform.rotation = Quaternion.identity;
        }
    }

    private void EncaixarItemNaSuperficie(IngredientBase item)
    {
        var visual = item.GetComponent<MeshRenderer>();
        Bounds bounds = visual.bounds;
        float largura = Mathf.Max(bounds.size.x, bounds.size.z);
        if (largura > 0f && bounds.size.y > 0f)
        {
            float escala = Mathf.Min(1f, tamanhoVisualMaximo.x / largura, tamanhoVisualMaximo.y / bounds.size.y);
            item.transform.localScale *= escala;
            bounds = visual.bounds;
        }

        Vector3 baseDoItem = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        item.transform.position += pontoDoItem.position - baseDoItem;
    }

    void Update()
    {
        if (!estaProcessando) return;

        tempoDecorrido += Time.deltaTime * EventModifiers.ActionSpeedMultiplier;
        progresso = Mathf.Clamp01(tempoDecorrido / tempoDeProcesso);

        if (tempoDecorrido >= tempoDeProcesso)
            FinishProcessing();
    }

    private void FinishProcessing()
    {
        estaProcessando = false;
        progresso = 0f;
        tempoDecorrido = 0f;

        if (audioProcesso != null)
        {
            audioProcesso.End(true);
        }

        itemAtual.MarcarComoProcessado();
        IngredientBase.IgualarEscalaDaMao(itemAtual, null);
        PosicionarItemNaBancada(itemAtual);
        TutorialManager.NotificarAcao("preparar_ingrediente");
        Debug.Log($"{gameObject.name}: {itemAtual.name} processado!");
    }

    public void RestaurarItem(IngredientBase item, float progressoSalvo, float tempoDecorridoSalvo, bool processando = false)
    {
        if (item == null) return;
        itemAtual = item;
        IngredientBase.IgualarEscalaDaMao(itemAtual, null);
        PosicionarItemNaBancada(itemAtual);
        tempoDecorrido = Mathf.Max(0f, tempoDecorridoSalvo);
        progresso = Mathf.Clamp01(progressoSalvo);
        estaOcupada = true;
        estaProcessando = false;
        if (processando && !item.EstaProcessado)
            IniciarProcessamento();
    }
}
