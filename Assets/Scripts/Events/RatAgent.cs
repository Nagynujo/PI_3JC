using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Um rato: perseguir -> avisar (windup) -> investir -> empurrar -> correr pela sala -> perseguir...
/// Detecta qualquer objeto com Collider via SphereCast/OverlapSphere sem depender de NavMesh visivel no cenario.
/// </summary>
public class RatAgent : MonoBehaviour
{
    private enum S { Chase, Windup, Dash, Scatter }

    [Tooltip("Objeto filho (ex.: ícone '!' ou brilho vermelho) ligado durante o aviso de investida.")]
    [SerializeField] private GameObject warningIndicator;

    [Header("Colisao e Desvio de Obstaculos")]
    [SerializeField] private float raioColisao = 0.25f;
    [SerializeField] private float distanciaDeteccao = 1.1f;
    [SerializeField] private float alturaCentro = 0.30f;
    [SerializeField] private LayerMask mascaraObstaculos = ~0;

    [Header("Rotação e Animação de Andar")]
    [Tooltip("Velocidade de giro para olhar na direção do movimento.")]
    [SerializeField] private float velocidadeRotacao = 15f;
    [Tooltip("Ajuste em graus no eixo Y caso o focinho do modelo 3D não aponte para +Z (ex.: 90, -90, 180).")]
    [SerializeField] private float offsetRotacaoModeloY = 0f;
    [SerializeField] private float frequenciaPassos = 16f;
    [SerializeField] private float alturaPuloPasso = 0.08f;
    [SerializeField] private float anguloBalançoPasso = 10f;

    private RatsEvent owner;
    private Transform target;
    private PlayerPushReceiver receiver;
    private Transform visual;
    private Vector3 visualBasePos;
    private Vector3 visualBaseScale;
    private Quaternion visualBaseRot;

    private S state;
    private float stateTimer, wanderTimer, stuckTimer, walkPhase;
    private bool active;
    private bool isStopped;
    private float currentSpeed;
    private Vector3 currentVelocity;
    private Vector3 scatterTarget;
    private float fixedY;

    private static readonly float[] FeelerAngles = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 135f, -135f };
    private readonly Collider[] _overlapBuffer = new Collider[16];

    public void Init(RatsEvent ownerEvent, Transform player, PlayerPushReceiver pushReceiver)
    {
        // Desativa NavMeshAgent antigo caso ainda exista no prefab, sem precisar editar o prefab
        var oldAgent = GetComponent<NavMeshAgent>();
        if (oldAgent != null) oldAgent.enabled = false;

        owner = ownerEvent;
        target = player;
        receiver = pushReceiver;
        fixedY = transform.position.y;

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
        if (!active || target == null) return;
        float dist = Vector3.Distance(Flat(transform.position), Flat(target.position));
        float dt = Time.deltaTime;

        Vector3 desiredDir = Vector3.zero;

        switch (state)
        {
            case S.Chase:
                desiredDir = Flat(target.position - transform.position).normalized;
                if (dist <= owner.attackRange) EnterWindup();
                break;

            case S.Windup:
                FaceTarget(dt);
                stateTimer -= dt;
                if (stateTimer <= 0f) EnterDash();
                break;

            case S.Dash:
                stateTimer -= dt;
                desiredDir = Flat(target.position - transform.position).normalized;
                if (dist <= owner.hitDistance) Hit();
                else if (stateTimer <= 0f) EnterScatter();
                break;

            case S.Scatter:
                stateTimer -= dt;
                wanderTimer -= dt;
                Vector3 toScatter = Flat(scatterTarget - transform.position);
                if (wanderTimer <= 0f || toScatter.magnitude <= 0.45f)
                    PickScatterPoint();
                desiredDir = Flat(scatterTarget - transform.position).normalized;
                if (stateTimer <= 0f) EnterChase();
                break;
        }

        if (!isStopped && desiredDir.sqrMagnitude > 0.001f)
            MoveWithColliderAvoidance(desiredDir, dt);
        else
            currentVelocity = Vector3.zero;

        UpdateStuck(dt);
        if (state != S.Windup) FaceMovementDirection(dt);
        UpdateWalkAnimation(dt);
    }

    private void MoveWithColliderAvoidance(Vector3 desiredDir, float dt)
    {
        Vector3 steerDir = FindClearDirection(desiredDir);
        Vector3 prevPos = transform.position;
        Vector3 step = steerDir * (currentSpeed * dt);
        Vector3 nextPos = prevPos + step;
        nextPos.y = fixedY;

        // Resolve qualquer penetracao em colliders (mesas, caixas, paredes, caldeirao...)
        Vector3 sphereCenter = nextPos + Vector3.up * alturaCentro;
        int count = Physics.OverlapSphereNonAlloc(sphereCenter, raioColisao, _overlapBuffer, mascaraObstaculos, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider col = _overlapBuffer[i];
            if (ShouldIgnoreCollider(col)) continue;

            if (Physics.ComputePenetration(
                col, col.transform.position, col.transform.rotation,
                GetDummySphere(), nextPos, Quaternion.identity,
                out Vector3 _, out float _))
            {
                // Empurra o rato para fora do collider no plano XZ
                Vector3 closest = col.ClosestPoint(sphereCenter);
                Vector3 push = Flat(sphereCenter - closest);
                if (push.sqrMagnitude > 0.00001f)
                {
                    float pushDist = raioColisao - push.magnitude;
                    if (pushDist > 0f)
                        nextPos += push.normalized * pushDist;
                }
            }
            else
            {
                Vector3 closest = col.ClosestPoint(sphereCenter);
                Vector3 push = Flat(sphereCenter - closest);
                float d = push.magnitude;
                if (d > 0.0001f && d < raioColisao)
                    nextPos += push.normalized * (raioColisao - d);
            }
        }

        nextPos.y = fixedY;
        transform.position = nextPos;
        currentVelocity = dt > 0.0001f ? (nextPos - prevPos) / dt : Vector3.zero;
    }

    private SphereCollider _dummySphere;
    private SphereCollider GetDummySphere()
    {
        if (_dummySphere == null)
        {
            _dummySphere = gameObject.GetComponent<SphereCollider>();
            if (_dummySphere == null)
            {
                _dummySphere = gameObject.AddComponent<SphereCollider>();
                _dummySphere.isTrigger = true;
            }
            _dummySphere.radius = raioColisao;
            _dummySphere.center = Vector3.up * alturaCentro;
        }
        return _dummySphere;
    }

    private Vector3 FindClearDirection(Vector3 desiredDir)
    {
        Vector3 origin = transform.position + Vector3.up * alturaCentro;
        foreach (float angle in FeelerAngles)
        {
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * desiredDir;
            if (!HitsSolidObstacle(origin, dir, distanciaDeteccao))
                return dir;
        }
        return -desiredDir;
    }

    private bool HitsSolidObstacle(Vector3 origin, Vector3 dir, float dist)
    {
        RaycastHit[] hits = Physics.SphereCastAll(origin, raioColisao * 0.85f, dir, dist, mascaraObstaculos, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            if (!ShouldIgnoreCollider(hits[i].collider))
                return true;
        }
        return false;
    }

    private bool ShouldIgnoreCollider(Collider col)
    {
        if (col == null) return true;
        if (col.transform.IsChildOf(transform) || transform.IsChildOf(col.transform)) return true;
        if (target != null && (col.transform.IsChildOf(target) || target.IsChildOf(col.transform))) return true;
        if (col.GetComponentInParent<RatAgent>() != null) return true;
        // Ignora o chao abaixo dos pes do rato
        if (col.bounds.max.y <= transform.position.y + 0.08f) return true;
        return false;
    }

    private void EnterChase()
    {
        state = S.Chase;
        stuckTimer = 0f;
        isStopped = false;
        currentSpeed = owner.chaseSpeed;
    }

    private void EnterWindup()
    {
        state = S.Windup;
        stateTimer = owner.windupTime;
        isStopped = true;
        if (warningIndicator != null) warningIndicator.SetActive(true);
    }

    private void EnterDash()
    {
        state = S.Dash;
        stateTimer = owner.dashDuration;
        if (warningIndicator != null) warningIndicator.SetActive(false);
        isStopped = false;
        currentSpeed = owner.dashSpeed;
    }

    private void Hit()
    {
        Vector2 r = Random.insideUnitCircle;
        if (r.sqrMagnitude < 0.01f) r = Vector2.up;
        Vector3 dir = new Vector3(r.x, 0f, r.y).normalized;
        if (receiver != null) receiver.ApplyPush(dir, owner.pushForce);
        EnterScatter();
    }

    private void EnterScatter()
    {
        state = S.Scatter;
        stuckTimer = 0f;
        stateTimer = Random.Range(owner.scatterTimeMin, owner.scatterTimeMax);
        isStopped = false;
        currentSpeed = owner.scatterSpeed;
        PickScatterPoint();
    }

    private void PickScatterPoint()
    {
        wanderTimer = Random.Range(0.6f, 1.4f);
        Vector3 center = owner.RoomCenter;
        for (int i = 0; i < 8; i++)
        {
            Vector2 c = Random.insideUnitCircle * owner.roomRadius;
            Vector3 p = new Vector3(center.x + c.x, fixedY, center.z + c.y);
            if (Vector3.Distance(Flat(p), Flat(target.position)) > owner.minSeparation * 2f &&
                !IsBlockedAt(p))
            {
                scatterTarget = p;
                return;
            }
        }
        scatterTarget = new Vector3(center.x, fixedY, center.z);
    }

    private bool IsBlockedAt(Vector3 pos)
    {
        int count = Physics.OverlapSphereNonAlloc(pos + Vector3.up * alturaCentro, raioColisao, _overlapBuffer, mascaraObstaculos, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (!ShouldIgnoreCollider(_overlapBuffer[i])) return true;
        }
        return false;
    }

    private void UpdateStuck(float dt)
    {
        if (state == S.Windup || isStopped) { stuckTimer = 0f; return; }
        if (currentVelocity.sqrMagnitude < owner.stuckSpeed * owner.stuckSpeed)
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
        Vector3 dir = Flat(currentVelocity);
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
            float tremor = Mathf.Sin(Time.time * 45f) * 0.03f;
            visual.localPosition = visualBasePos + new Vector3(tremor, -0.02f, 0f);
            visual.localScale = Vector3.Scale(visualBaseScale, new Vector3(1.12f, 0.82f, 1.12f));
            visual.localRotation = visualBaseRot;
            return;
        }

        float vel = Flat(currentVelocity).magnitude;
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

    public void Disperse(float duration, GameObject vfxPrefab)
    {
        active = false;
        isStopped = true;
        if (warningIndicator != null) warningIndicator.SetActive(false);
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
