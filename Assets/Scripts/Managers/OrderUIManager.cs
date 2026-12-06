using System.Collections.Generic;
using UnityEngine;

public class OrderUIManager : MonoBehaviour
{
    [System.Serializable]
    public class PotionIconEntry
    {
        public PotionType tipo;
        public Sprite icone;
    }

    [Header("Configuração")]
    [Tooltip("RectTransform do painel embaixo da tela. NÃO precisa de Layout Group — a posição de cada card é calculada manualmente, em fileira.")]
    public RectTransform container;
    public OrderSlotUI slotPrefab;
    public List<PotionIconEntry> icones;

    [Header("Layout em fileira (estilo Overcooked)")]
    [Tooltip("Espaço horizontal (em pixels) entre um pedido e o próximo (usado se 'Ajustar Ao Container' estiver desligado)")]
    public float espacamentoHorizontal = 160f;
    [Tooltip("O primeiro pedido (mais antigo) fica à esquerda (-1) ou pode inverter pra direita (1)")]
    public float direcao = 1f;

    [Header("Encaixe automático no OrderPanel")]
    [Tooltip("Ajusta posição e escala dos slots para preencher a área interna da imagem do OrderPanel em vez de começar só no meio.")]
    public bool ajustarAoContainer = true;
    [Range(0f, 0.3f)] public float paddingHorizontal = 0.07f;
    [Range(0f, 0.35f)] public float paddingVertical = 0.22f;
    [Tooltip("Espaço livre (em pixels) entre as bordas de dois cards vizinhos")]
    public float espacamentoEntreSlots = 24f;
    [Tooltip("Escala máxima do card dentro do painel")]
    public float escalaMaxima = 1.45f;
    [Tooltip("Se marcado, centraliza os pedidos ativos no painel; se desmarcado, alinha da esquerda pra direita (estilo Overcooked).")]
    public bool centralizarGrupo = false;

    [Header("Som")]
    public AudioSource audioSource;
    public AudioClip somNovoPedido;

    private readonly List<Order> pedidosNaOrdem = new List<Order>();
    private readonly List<OrderSlotUI> slotsNaOrdem = new List<OrderSlotUI>();
    private readonly Dictionary<Order, OrderSlotUI> slots = new Dictionary<Order, OrderSlotUI>();

    void Start()
    {
        if (OrderManager.Instance == null)
        {
            Debug.LogWarning("OrderUIManager: não achei o OrderManager na cena. Confere se tem um GameObject com o script OrderManager.");
            return;
        }

        OrderManager.Instance.OnPedidoCriado += HandlePedidoCriado;
        OrderManager.Instance.OnPedidoEntregue += HandlePedidoRemovido;
        OrderManager.Instance.OnPedidoExpirado += HandlePedidoRemovido;

        // Caso já existam pedidos ativos antes desse objeto acordar (sem tocar som pros que já existiam)
        foreach (Order pedido in OrderManager.Instance.pedidosAtivos)
        {
            HandlePedidoCriado(pedido, tocarSom: false);
        }
    }

    void OnDestroy()
    {
        if (OrderManager.Instance == null) return;
        OrderManager.Instance.OnPedidoCriado -= HandlePedidoCriado;
        OrderManager.Instance.OnPedidoEntregue -= HandlePedidoRemovido;
        OrderManager.Instance.OnPedidoExpirado -= HandlePedidoRemovido;
    }

    void Update()
    {
        int count = pedidosNaOrdem.Count;
        if (count == 0) return;

        for (int i = 0; i < count; i++)
        {
            Order pedido = pedidosNaOrdem[i];
            OrderSlotUI slot = slotsNaOrdem[i];
            if (slot != null)
            {
                slot.AtualizarProgresso(pedido.Progresso01, pedido.tempoRestante);
            }
        }
    }

    private void HandlePedidoCriado(Order pedido) => HandlePedidoCriado(pedido, tocarSom: true);

    private void HandlePedidoCriado(Order pedido, bool tocarSom)
    {
        if (slotPrefab == null || container == null) return;

        OrderSlotUI slot = Instantiate(slotPrefab, container);
        slot.Configurar(GetIcone(pedido.tipo), PotionNomes.EmPortugues(pedido.tipo));
        slots[pedido] = slot;
        pedidosNaOrdem.Add(pedido);
        slotsNaOrdem.Add(slot);

        if (tocarSom && audioSource != null && somNovoPedido != null)
            audioSource.PlayOneShot(somNovoPedido);

        ReconstruirFileira();
        slot.TocarAnimacaoEntrada();
    }

    private void HandlePedidoRemovido(Order pedido)
    {
        if (slots.TryGetValue(pedido, out OrderSlotUI slot))
        {
            if (slot != null) Destroy(slot.gameObject);
            slots.Remove(pedido);
        }
        int idx = pedidosNaOrdem.IndexOf(pedido);
        if (idx >= 0)
        {
            pedidosNaOrdem.RemoveAt(idx);
            slotsNaOrdem.RemoveAt(idx);
        }

        ReconstruirFileira();
    }

    /// <summary>
    /// Reposiciona todos os pedidos em fileira: o mais antigo primeiro, os
    /// seguintes do lado, todos em tamanho normal e totalmente visíveis —
    /// igual o Overcooked, pra dar pra ver o que vem a seguir.
    /// </summary>
    private void ReconstruirFileira()
    {
        int count = pedidosNaOrdem.Count;
        if (count == 0) return;

            if (!ajustarAoContainer || container == null)
        {
            for (int i = 0; i < count; i++)
            {
                Order pedido = pedidosNaOrdem[i];
                if (!slots.TryGetValue(pedido, out OrderSlotUI slot) || slot == null) continue;

                RectTransform rect = slot.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(espacamentoHorizontal * i * direcao, 0f);
                slot.DefinirEscalaAlvo(1f);

                slot.DefinirComoUrgente(i == 0);
                slot.transform.SetSiblingIndex(i);
            }
            return;
        }

        Rect panelRect = container.rect;
        float usableWidth = Mathf.Max(1f, panelRect.width * (1f - paddingHorizontal * 2f));
        float usableHeight = Mathf.Max(1f, panelRect.height * (1f - paddingVertical * 2f));

        RectTransform primeiroRect = null;
        for (int i = 0; i < count; i++)
        {
            if (slots.TryGetValue(pedidosNaOrdem[i], out OrderSlotUI s) && s != null)
            {
                primeiroRect = s.GetComponent<RectTransform>();
                break;
            }
        }
        if (primeiroRect == null) return;

        float baseW = Mathf.Max(1f, primeiroRect.rect.width);
        float baseH = Mathf.Max(1f, primeiroRect.rect.height);

        float scale = Mathf.Min(escalaMaxima, usableHeight / baseH);
        float totalGap = espacamentoEntreSlots * Mathf.Max(0, count - 1);
        float maxScaleByWidth = (usableWidth - totalGap) / (baseW * count);
        if (maxScaleByWidth > 0f)
            scale = Mathf.Min(scale, maxScaleByWidth);

        float slotW = baseW * scale;
        float step = slotW + espacamentoEntreSlots;
        float totalGroupWidth = slotW * count + totalGap;

        float startX = centralizarGrupo
            ? -totalGroupWidth * 0.5f + slotW * 0.5f
            : -usableWidth * 0.5f + slotW * 0.5f;

        if (direcao < 0f)
            startX = -startX;

        for (int i = 0; i < count; i++)
        {
            Order pedido = pedidosNaOrdem[i];
            if (!slots.TryGetValue(pedido, out OrderSlotUI slot) || slot == null) continue;

            RectTransform rect = slot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            slot.DefinirEscalaAlvo(scale);
            rect.anchoredPosition = new Vector2(startX + step * i * direcao, 0f);

            slot.DefinirComoUrgente(i == 0);
            slot.transform.SetSiblingIndex(i);
        }
    }

    private Sprite GetIcone(PotionType tipo)
    {
        foreach (var entry in icones)
        {
            if (entry.tipo == tipo) return entry.icone;
        }
        return null;
    }
}
