using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Um rato: perseguir -> avisar (windup) -> investir -> empurrar -> correr pela sala -> perseguir...
/// Usa NavMeshAgent (respeita obstáculos). Parâmetros vêm do RatsEvent.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class RatAgent : MonoBehaviour
{
    private enum S { Chase, Windup, Dash, Scatter }

    [Tooltip("Objeto filho (ex.: ícone '!' ou brilho vermelho) ligado durante o aviso de investida.")]
    [SerializeField] private GameObject warningIndicator;

    [Header("Rotação e Animação de Andar")]
    [Tooltip("Velocidade de giro para olhar na direção do movimento.")]
    [SerializeField] private float velocidadeRotacao = 15f;
    [Tooltip("Ajuste em graus no eixo Y caso o focinho do modelo 3D não aponte para +Z (ex.: 90, -90, 180).")]
    [SerializeField] private float offsetRotacaoModeloY = 0f;
    [SerializeField] private float frequenciaPassos = 16f;
    [SerializeField] private float alturaPuloPasso = 0.08f;
    [SerializeField] private float anguloBalançoPasso = 10f;

    private NavMeshAgent agent;
    private RatsEvent owner;
    private Transform target;
    private PlayerPushReceiver receiver;
    private Transform visual;
    private Vector3 visualBasePos;
    private Vector3 visualBaseScale;
    private Quaternion visualBaseRot;
    private S state;
    private float stateTimer, repathTimer, wanderTimer, stuckTimer, walkPhase;
    private bool active;

    public void Init(RatsEvent ownerEvent, Transform player, PlayerPushReceiver pushReceiver)
    {
        agent = GetComponent<NavMeshAgent>();
        owner = ownerEvent; target = player; receiver = pushReceiver;
        agent.stoppingDistance = 0.4f;
        agent.updateRotation = false;

        if (visual == null && transform.childCount > 0)
        {
            visual = transform.GetChild(0);
            visualBasePos = visual.localPosition;
            visualBaseScale = visual.localScale;
            visualBaseRot = visual.localRotation;
        }

        if (warningIndicator != null) warningIndicator.SetActive(false);
        active = true;
        EnterChase();
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    private void Update()
    {
        if (!active || target == null || !agent.isOnNavMesh) return;
        float dist = Vector3.Distance(Flat(transform.position), Flat(target.position));
        float dt = Time.deltaTime;

        switch (state)
        {
            case S.Chase:
                repathTimer -= dt;
                if (repathTimer <= 0f) { agent.SetDestination(target.position); repathTimer = 0.2f; }
                if (dist <= owner.attackRange) EnterWindup();
                break;

            case S.Windup:
                FaceTarget(dt);
                stateTimer -= dt;
                if (stateTimer <= 0f) EnterDash();
                break;

            case S.Dash:
                stateTimer -= dt;
                agent.SetDestination(target.position);
                if (dist <= owner.hitDistance) Hit();
                else if (stateTimer <= 0f) EnterScatter();
                break;

            case S.Scatter:
                stateTimer -= dt; wanderTimer -= dt;
                if (wanderTimer <= 0f || (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f))
                    PickScatterPoint();
                if (stateTimer <= 0f) EnterChase();
                break;
        }
        UpdateStuck(dt);
        if (state != S.Windup) FaceMovementDirection(dt);
        UpdateWalkAnimation(dt);
    }

    private void EnterChase()
    {
        state = S.Chase; repathTimer = 0f; stuckTimer = 0f;
        agent.isStopped = false; agent.speed = owner.chaseSpeed;
    }

    private void EnterWindup()
    {
        state = S.Windup; stateTimer = owner.windupTime;
        agent.isStopped = true;
        if (warningIndicator != null) warningIndicator.SetActive(true); // jogador percebe a investida
    }

    private void EnterDash()
    {
        state = S.Dash; stateTimer = owner.dashDuration;
        if (warningIndicator != null) warningIndicator.SetActive(false);
        agent.isStopped = false; agent.speed = owner.dashSpeed;
    }

    private void Hit()
    {
        Vector2 r = Random.insideUnitCircle;
        if (r.sqrMagnitude < 0.01f) r = Vector2.up;
        Vector3 dir = new Vector3(r.x, 0f, r.y).normalized; // direção aleatória
        if (receiver != null) receiver.ApplyPush(dir, owner.pushForce);
        EnterScatter();
    }

    private void EnterScatter()
    {
        state = S.Scatter; stuckTimer = 0f;
        stateTimer = Random.Range(owner.scatterTimeMin, owner.scatterTimeMax);
        agent.isStopped = false; agent.speed = owner.scatterSpeed;
        PickScatterPoint();
    }

    private void PickScatterPoint()
    {
        wanderTimer = Random.Range(0.6f, 1.4f);
        Vector3 center = owner.RoomCenter;
        for (int i = 0; i < 6; i++)
        {
            Vector2 c = Random.insideUnitCircle * owner.roomRadius;
            Vector3 p = center + new Vector3(c.x, 0f, c.y);
            if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas) &&
                Vector3.Distance(Flat(hit.position), Flat(target.position)) > owner.minSeparation * 2f)
            {
                agent.SetDestination(hit.position);
                return;
            }
        }
    }

    // Evita rato preso em obstáculo ou colado na personagem.
    private void UpdateStuck(float dt)
    {
        if (state == S.Windup || agent.isStopped) { stuckTimer = 0f; return; }
        if (agent.velocity.sqrMagnitude < owner.stuckSpeed * owner.stuckSpeed)
        {
            stuckTimer += dt;
            if (stuckTimer > owner.stuckTime)
            {
                stuckTimer = 0f;
                if (state == S.Scatter) PickScatterPoint(); else EnterScatter();
            }
        }
        else stuckTimer = 0f;
    }

    private void FaceMovementDirection(float dt)
    {
        Vector3 dir = Flat(agent.velocity);
        if (dir.sqrMagnitude < 0.01f) dir = Flat(agent.desiredVelocity);
        if (dir.sqrMagnitude < 0.01f) return;

        Quaternion alvo = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, offsetRotacaoModeloY, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, alvo, velocidadeRotacao * dt);
    }

    private void FaceTarget(float dt)
    {
        Vector3 d = Flat(target.position - transform.position);
        if (d.sqrMagnitude < 0.001f) return;
        Quaternion alvo = Quaternion.LookRotation(d) * Quaternion.Euler(0f, offsetRotacaoModeloY, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, alvo, velocidadeRotacao * dt);
    }

    private void UpdateWalkAnimation(float dt)
    {
        if (visual == null) return;

        if (state == S.Windup)
        {
            // Abaixa e dá uma tremidinha antes da investida
            float tremor = Mathf.Sin(Time.time * 45f) * 0.03f;
            visual.localPosition = visualBasePos + new Vector3(tremor, -0.02f, 0f);
            visual.localScale = Vector3.Scale(visualBaseScale, new Vector3(1.12f, 0.82f, 1.12f));
            visual.localRotation = visualBaseRot;
            return;
        }

        float vel = Flat(agent.velocity).magnitude;
        if (vel > 0.15f)
        {
            float fatorVel = Mathf.Clamp(vel / Mathf.Max(0.1f, owner.chaseSpeed), 0.6f, 2.2f);
            walkPhase += dt * frequenciaPassos * fatorVel;

            float hop = Mathf.Abs(Mathf.Sin(walkPhase)) * alturaPuloPasso;
            float waddle = Mathf.Sin(walkPhase) * anguloBalançoPasso;
            float stretch = Mathf.Sin(walkPhase * 2f) * 0.08f;

            visual.localPosition = visualBasePos + new Vector3(0f, hop, 0f);
            visual.localScale = Vector3.Scale(visualBaseScale, new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f - stretch * 0.5f));
            visual.localRotation = visualBaseRot * Quaternion.Euler(0f, 0f, waddle);
        }
        else
        {
            visual.localPosition = Vector3.Lerp(visual.localPosition, visualBasePos, 10f * dt);
            visual.localScale = Vector3.Lerp(visual.localScale, visualBaseScale, 10f * dt);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, visualBaseRot, 10f * dt);
        }
    }

    /// <summary>Para o comportamento e encolhe o rato antes de removê-lo.</summary>
    public void Disperse(float duration, GameObject vfxPrefab)
    {
        active = false;
        if (warningIndicator != null) warningIndicator.SetActive(false);
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
        if (vfxPrefab != null) Destroy(Instantiate(vfxPrefab, transform.position, Quaternion.identity), 3f);
        StartCoroutine(Shrink(duration));
    }

    private IEnumerator Shrink(float duration)
    {
        Vector3 start = transform.localScale;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(start, Vector3.zero, t / duration);
            yield return null;
        }
        Destroy(gameObject);
    }
}
