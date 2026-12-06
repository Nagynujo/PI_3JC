using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerenciador central: sorteia e ativa UM evento por vez, em intervalos configuráveis.
/// Usa Time.deltaTime (tempo normal da fase) — nunca altera Time.timeScale.
/// </summary>
public class GameEventManager : MonoBehaviour
{
    public static GameEventManager Instance { get; private set; }

    [Header("Eventos disponíveis (Rats, Iced, Olhão)")]
    [SerializeField] private List<GameEventBase> events = new List<GameEventBase>();

    [Header("Intervalo entre eventos no início da fase (segundos de jogo)")]
    [SerializeField, Min(0f)] private float minInterval = 18f;
    [SerializeField, Min(0f)] private float maxInterval = 28f;

    [Header("Intervalo perto do fim da fase (diminui conforme o tempo acaba)")]
    [SerializeField, Min(0f)] private float minIntervalFimDaFase = 8f;
    [SerializeField, Min(0f)] private float maxIntervalFimDaFase = 14f;

    [Header("Sobreposição de contratempos")]
    [Tooltip("Quantidade de contratempos que precisam ser ativados antes de permitir sobreposição (Ratos + Gelo ou Ratos + Olhão).")]
    [SerializeField, Min(0)] private int contratemposAntesDeSobrepor = 3;
    [SerializeField] private bool autoStart = true;
    [Tooltip("Se ativo, o 1º contratempo só começa a contar depois que o jogador entregar o 1º pedido.")]
    [SerializeField] private bool aguardarPrimeiroPedidoEntregue = true;
    [Tooltip("Tempo fixo (segundos) após a entrega do 1º pedido para forçar o 1º contratempo a aparecer.")]
    [SerializeField, Min(0f)] private float atrasoAposPrimeiroPedido = 5f;
    [SerializeField] private bool debugLogs = true;

    private GameManager gm;
    private OrderManager om;
    private readonly List<GameEventBase> activeEvents = new List<GameEventBase>();
    private int eventosAtivadosCount;
    private bool running;
    private bool primeiroPedidoEntregue;
    private float timer;
    private readonly List<GameEventBase> candidates = new List<GameEventBase>();

    public GameEventBase CurrentEvent => activeEvents.Count > 0 ? activeEvents[0] : null;
    public bool HasActiveEvent => activeEvents.Count > 0;
    public IReadOnlyList<GameEventBase> ActiveEvents => activeEvents;
    public event System.Action<GameEventBase> EventStarted;
    public event System.Action<GameEventBase> EventEnded;

    private void Reset() { events.AddRange(GetComponentsInChildren<GameEventBase>(true)); }
    private void OnValidate()
    {
        if (maxInterval < minInterval) maxInterval = minInterval;
        if (maxIntervalFimDaFase < minIntervalFimDaFase) maxIntervalFimDaFase = minIntervalFimDaFase;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        foreach (var e in events)
        {
            if (e == null) continue;
            e.Ended += HandleEnded;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (gm != null) gm.OnFaseAcabou -= HandleFaseAcabou;
        if (om != null) om.OnPedidoEntregue -= HandlePrimeiroPedidoEntregue;
        foreach (var e in events) if (e != null) e.Ended -= HandleEnded;
    }

    private void Start()
    {
        // Integra com o GameManager existente: o cronômetro da fase continua dele;
        // quando a fase acaba, todos os eventos são encerrados e revertidos.
        if (GameManager.Instance != null)
        {
            gm = GameManager.Instance;
            gm.OnFaseAcabou += HandleFaseAcabou;
        }

        if (aguardarPrimeiroPedidoEntregue && OrderManager.Instance != null)
        {
            om = OrderManager.Instance;
            om.OnPedidoEntregue += HandlePrimeiroPedidoEntregue;
            primeiroPedidoEntregue = false;
        }
        else
        {
            primeiroPedidoEntregue = true;
        }

        if (autoStart) StartSystem();
    }

    private void HandlePrimeiroPedidoEntregue(Order _)
    {
        if (primeiroPedidoEntregue) return;
        primeiroPedidoEntregue = true;
        if (om != null) om.OnPedidoEntregue -= HandlePrimeiroPedidoEntregue;
        if (running && activeEvents.Count == 0)
        {
            timer = atrasoAposPrimeiroPedido;
            if (debugLogs) Debug.Log($"[GameEventManager] 1º pedido entregue! 1º contratempo em {timer:0.0}s.");
        }
    }

    private void HandleFaseAcabou(int estrelas) { StopSystem(); }

    private void Update()
    {
        if (!running || !primeiroPedidoEntregue) return;
        if (activeEvents.Count > 0 && eventosAtivadosCount < contratemposAntesDeSobrepor) return;

        timer -= Time.deltaTime;
        if (timer <= 0f) TryStartRandomEvent();
    }

    /// <summary>Fase começa SEM evento ativo e aguarda um intervalo aleatório.</summary>
    public void StartSystem()
    {
        if (gm != null && gm.faseAcabou) return;
        running = true;
        eventosAtivadosCount = 0;
        ScheduleNext();
    }

    /// <summary>Chamar no fim da fase / game over / pausa definitiva. Reverte tudo.</summary>
    public void StopSystem()
    {
        running = false;
        for (int i = activeEvents.Count - 1; i >= 0; i--)
        {
            var e = activeEvents[i];
            if (e != null) e.ForceEnd();
        }
        activeEvents.Clear();
    }

    public bool TryStartRandomEvent()
    {
        bool podeSobrepor = eventosAtivadosCount >= contratemposAntesDeSobrepor;
        if (activeEvents.Count > 0 && !podeSobrepor) return false;

        candidates.Clear();
        for (int i = 0; i < events.Count; i++)
        {
            var e = events[i];
            if (e == null || !e.isActiveAndEnabled || e.IsBusy) continue;
            if (!PodeCoexistirComAtivos(e)) continue;
            candidates.Add(e);
        }

        if (candidates.Count == 0)
        {
            ScheduleNext();
            return false;
        }

        var chosen = candidates[Random.Range(0, candidates.Count)];
        activeEvents.Add(chosen); // marca ANTES de ativar: bloqueia chamadas reentrantes
        if (!chosen.TryActivate())
        {
            activeEvents.Remove(chosen);
            ScheduleNext();
            return false;
        }

        eventosAtivadosCount++;
        if (eventosAtivadosCount >= contratemposAntesDeSobrepor)
            ScheduleNext();

        EventStarted?.Invoke(chosen);
        if (debugLogs) Debug.Log($"[GameEventManager] Contratempo iniciado ({eventosAtivadosCount}): {chosen.EventName}");
        return true;
    }

    private bool PodeCoexistirComAtivos(GameEventBase candidato)
    {
        for (int i = 0; i < activeEvents.Count; i++)
        {
            var ativo = activeEvents[i];
            if (ativo == null) continue;

            // Olhão e Gelo nunca podem ficar ativos ao mesmo tempo; apenas Ratos pode sobrepor.
            if ((candidato is OlhaoEvent && ativo is IcedEvent) ||
                (candidato is IcedEvent && ativo is OlhaoEvent))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Resolve o evento atual se a poção for a correta. Normalmente chamado pelo
    /// EventPotionTarget (alvo onde a Bruna aplica a poção).
    /// </summary>
    public bool TryResolveCurrent(PotionType potion)
    {
        for (int i = activeEvents.Count - 1; i >= 0; i--)
        {
            var e = activeEvents[i];
            if (e != null && e.TryResolveWithPotion(potion))
                return true;
        }
        return false;
    }

    private void HandleEnded(GameEventBase e)
    {
        if (!activeEvents.Remove(e)) return;
        EventEnded?.Invoke(e);
        if (activeEvents.Count == 0 || eventosAtivadosCount < contratemposAntesDeSobrepor)
            ScheduleNext();
        if (debugLogs) Debug.Log($"[GameEventManager] Contratempo encerrado: {e.EventName}. Próximo em {timer:0.0}s.");
    }

    private void ScheduleNext()
    {
        float progressoFase = 0f;
        if (gm != null && gm.duracaoDaFase > 0f)
        {
            progressoFase = Mathf.Clamp01(1f - (gm.tempoRestante / gm.duracaoDaFase));
        }

        float minAtual = Mathf.Lerp(minInterval, Mathf.Min(minInterval, minIntervalFimDaFase), progressoFase);
        float maxAtual = Mathf.Lerp(maxInterval, Mathf.Min(maxInterval, maxIntervalFimDaFase), progressoFase);
        timer = Random.Range(minAtual, Mathf.Max(minAtual, maxAtual));
    }

    // ---- Testes no Editor (clique direito no componente, em Play Mode) ----
    [ContextMenu("DEBUG/Sortear evento agora")] private void DebugStart() { TryStartRandomEvent(); }
    [ContextMenu("DEBUG/Aplicar poção Poison")] private void DebugPoison() { Debug.Log("Poison resolveu? " + TryResolveCurrent(PotionType.Poison)); }
    [ContextMenu("DEBUG/Aplicar poção Fire")] private void DebugFire() { Debug.Log("Fire resolveu? " + TryResolveCurrent(PotionType.Fire)); }
    [ContextMenu("DEBUG/Parar sistema")] private void DebugStop() { StopSystem(); }
}
