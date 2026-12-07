using System.Collections;
using UnityEngine;

/// <summary>
/// Evento Iced. Lentidão via EventModifiers (sem Time.timeScale). Resolvido apenas com Fire.
/// Os valores originais de movimento/ações nunca são sobrescritos: removemos só o NOSSO multiplicador.
/// </summary>
public class IcedEvent : GameEventBase
{
    [Header("Lentidão (multiplicadores)")]
    [Range(0.1f, 1f)] public float moveSpeedMultiplier = 0.55f;
    [Tooltip("Menor = ações mais demoradas. 0.5 => levam o dobro do tempo.")]
    [Range(0.1f, 1f)] public float actionSpeedMultiplier = 0.5f;

    [Header("Resolução (alvo da poção Fire)")]
    [Tooltip("Objeto com Collider (Is Trigger) + EventPotionTarget (Target Event = este IcedEvent), ex.: uma lareira/braseiro. Ativado só durante o evento.")]
    public GameObject fireTarget;

    [Header("Feedback visual")]
    [Tooltip("Pai com partículas de neve/névoa/cristais. Ligado durante o evento.")]
    public GameObject coldVisualRoot;
    [Tooltip("Imagem azulada em tela cheia (UI). Opcional.")]
    public CanvasGroup coldOverlay;
    [Range(0f, 1f)] public float overlayMaxAlpha = 0.9f;
    [Tooltip("Escala inicial do overlay. Maior que 1 = o gelo 'avança' dos cantos para dentro enquanto aparece.")]
    public float overlayStartScale = 1.3f;
    [Tooltip("Efeito de gelo nas estações de trabalho. Opcional.")]
    public GameObject[] stationFrostEffects;
    [Tooltip("Indicador de lentidão na Bruna (aura azul, vapor, ícone). Opcional.")]
    public GameObject playerColdIndicator;

    [Header("Tonalidade do ambiente (RenderSettings)")]
    public bool tintAmbient = true;
    public Color coldAmbientColor = new Color(0.45f, 0.62f, 0.9f);
    public bool tintFog = true;
    public Color coldFogColor = new Color(0.7f, 0.85f, 1f);
    public float coldFogDensity = 0.03f;
    [Tooltip("Segundos para o gelo aparecer por completo (gradual) e para derreter.")]
    public float transitionDuration = 5f;

    [Header("Encerramento")]
    [Tooltip("0 = só termina com a poção Fire. Valor > 0 = termina sozinho após esse tempo (segundos).")]
    public float autoEndAfter = 20f;

    // valores originais capturados na ativação
    private Color origAmbient, origFogColor;
    private bool origFog;
    private FogMode origFogMode;
    private float origFogDensity;
    private float t; // 0 = normal, 1 = congelado
    private Coroutine transition;
    private Coroutine autoEndRoutine;

    protected override void OnActivated()
    {
        origAmbient = RenderSettings.ambientLight;
        origFog = RenderSettings.fog; origFogColor = RenderSettings.fogColor;
        origFogMode = RenderSettings.fogMode; origFogDensity = RenderSettings.fogDensity;

        EventModifiers.SetMove(this, moveSpeedMultiplier);
        EventModifiers.SetAction(this, actionSpeedMultiplier);

        SetVisuals(true);
        if (tintFog) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; }
        transition = StartCoroutine(Transition(1f));
        if (autoEndAfter > 0f) autoEndRoutine = StartCoroutine(AutoEnd());

        if (TutorialManager.Instance != null)
            TutorialManager.Instance.Trigger("gelo");
    }

    private IEnumerator AutoEnd()
    {
        yield return new WaitForSeconds(autoEndAfter);
        autoEndRoutine = null;
        Resolve();
    }

    protected override IEnumerator OnResolving()
    {
        if (autoEndRoutine != null) { StopCoroutine(autoEndRoutine); autoEndRoutine = null; }
        if (fireTarget != null) fireTarget.SetActive(false);
        // Velocidade e duração voltam IMEDIATAMENTE ao aplicar Fire; o visual derrete suavemente.
        EventModifiers.RemoveAll(this);
        if (transition != null) StopCoroutine(transition);
        yield return StartCoroutine(Transition(0f));
        RestoreEnvironment();
        SetVisuals(false);
    }

    protected override void OnForceEnded()
    {
        if (autoEndRoutine != null) { StopCoroutine(autoEndRoutine); autoEndRoutine = null; }
        EventModifiers.RemoveAll(this);
        RestoreEnvironment();
        SetVisuals(false);
    }

    private IEnumerator Transition(float to)
    {
        float from = t;
        float dur = Mathf.Max(0.01f, transitionDuration);
        for (float e = 0f; e < dur; e += Time.deltaTime)
        {
            t = Mathf.Lerp(from, to, e / dur);
            Apply();
            yield return null;
        }
        t = to; Apply();
    }

    private void Awake()
    {
        if (fireTarget != null)
        {
            foreach (var col in fireTarget.GetComponentsInChildren<Collider>(true))
                col.isTrigger = true;
            fireTarget.SetActive(false);
        }
    }

    private void Apply()
    {
        if (tintAmbient) RenderSettings.ambientLight = Color.Lerp(origAmbient, coldAmbientColor, t);
        if (tintFog)
        {
            RenderSettings.fogColor = Color.Lerp(origFogColor, coldFogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(origFogDensity, coldFogDensity, t);
        }
        if (coldOverlay != null)
        {
            float k = Mathf.SmoothStep(0f, 1f, t); // começa devagar, termina suave
            coldOverlay.alpha = overlayMaxAlpha * k;
            coldOverlay.transform.localScale = Vector3.one * Mathf.Lerp(overlayStartScale, 1f, k);
        }
    }

    private void RestoreEnvironment()
    {
        t = 0f;
        RenderSettings.ambientLight = origAmbient;
        RenderSettings.fog = origFog; RenderSettings.fogColor = origFogColor;
        RenderSettings.fogMode = origFogMode; RenderSettings.fogDensity = origFogDensity;
        if (coldOverlay != null) { coldOverlay.alpha = 0f; coldOverlay.transform.localScale = Vector3.one; }
    }

    private void SetVisuals(bool on)
    {
        if (coldVisualRoot != null) coldVisualRoot.SetActive(on);
        if (playerColdIndicator != null) playerColdIndicator.SetActive(on);
        if (stationFrostEffects != null)
        {
            foreach (var g in stationFrostEffects)
            {
                if (g == null) continue;
                // Nunca desativa estações de gameplay caso tenham sido arrastadas aqui por engano
                if (g.GetComponent<Caldeirao>() != null ||
                    g.GetComponent<StationBase>() != null ||
                    g.GetComponent<Estante>() != null ||
                    g.GetComponent<DeliveryStation>() != null)
                {
                    continue;
                }
                g.SetActive(on);
            }
        }
        if (fireTarget != null) fireTarget.SetActive(on);
    }
}
