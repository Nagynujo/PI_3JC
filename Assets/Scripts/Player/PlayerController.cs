using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimento")]
    public float speed = 5f;
    public float rotationSpeed = 10f;

    [Header("Áudio de Passos")]
    [Tooltip("Componente PlayerWalkAudio (FMOD) no mesmo objeto do jogador")]
    public PlayerWalkAudio audioPassos;

    [Header("Mão (equivalente ao HeldItemMesh)")]
    public Transform handSlot;
    [Tooltip("Desvincula o handSlot do osso animado e posiciona fixo na frente do corpo da Bruna.")]
    [SerializeField] private bool forcarMaoNaFrenteDoCorpo = true;
    [SerializeField] private Vector3 handLocalOffset = new Vector3(0f, -0.15f, 0.62f);

    public IngredientBase HeldIngredient { get; private set; }
    public bool SegurandoPocao => HeldIngredient != null
        && HeldIngredient.estaEngarrafada
        && HeldIngredient.potionType != PotionType.None
        && HeldIngredient.potionType != PotionType.Failed;
    public bool PertoDaEntrega => currentInteractable is DeliveryStation;
    public bool EstaInvisivel => invisibilidadeTimer > 0f;
    public Transform HandSlotTransform => handSlot;

    private CharacterController controller;
    private SphereCollider interactionSensor;
    private MeshFilter handMeshFilter;
    private MeshRenderer handRenderer;
    private IInteractable currentInteractable;
    private Collider[] nearbyColliders = new Collider[32];
    private const float AlcanceExtraCaldeirao = 1.05f;
    private const float AlcanceExtraMesaMontagem = 0.25f;
    private Animator animator; // 1. Referência ao Animator
    private BrunaMagicHandsVFX magicHandsVFX;
    private BrunaHoldVFX holdVFX;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsInteractingHash = Animator.StringToHash("IsInteracting");
    private static readonly int IsHoldingHash = Animator.StringToHash("IsHolding");
    private float actionAnimTimer;
    private float ultimoSpeedAnimator = -1f;
    private float ultimaVelocidadeAnimator = -1f;

    [Header("Efeitos de Poções (U)")]
    [Tooltip("Duração da opacidade reduzida ao usar poção de Invisibilidade (usa automaticamente o tempo do Olhão na cena, se > 0).")]
    [SerializeField] private float duracaoInvisibilidade = 20f;
    [Tooltip("Opacidade da Bruna durante a Invisibilidade.")]
    [Range(0.1f, 0.9f)]
    [SerializeField] private float opacidadeInvisibilidade = 0.35f;
    [Tooltip("Duração do bônus de velocidade ao usar poção Fast (segundos).")]
    [SerializeField] private float duracaoVelocidadePocao = 7f;
    [Tooltip("Multiplicador de velocidade ao usar poção Fast.")]
    [SerializeField] private float multiplicadorVelocidadePocao = 1.65f;

    private InputAction moveAction;
    private InputAction interactAction;
    private InputAction usePotionAction;
    private PotionPromptUI promptUI;
    private PotionConfettiVFX confettiVFX;

    private readonly object speedBuffKey = new object();
    private float speedBuffTimer;
    private float invisibilidadeTimer;
    private readonly List<Renderer> brunaRenderers = new List<Renderer>();
    private readonly List<Material[]> materiaisOriginais = new List<Material[]>();
    private readonly List<Material[]> materiaisInvisiveis = new List<Material[]>();
    private readonly List<Material> materiaisCriados = new List<Material>();
    private bool estaInvisivelVisual;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        interactionSensor = GetComponent<SphereCollider>();


        animator = GetComponentInChildren<Animator>();
        magicHandsVFX = GetComponent<BrunaMagicHandsVFX>();
        if (magicHandsVFX == null) magicHandsVFX = gameObject.AddComponent<BrunaMagicHandsVFX>();

        holdVFX = GetComponent<BrunaHoldVFX>();
        if (holdVFX == null) holdVFX = gameObject.AddComponent<BrunaHoldVFX>();

        if (handSlot != null)
        {
            if (forcarMaoNaFrenteDoCorpo)
            {
                handSlot.SetParent(transform, false);
                handSlot.localPosition = handLocalOffset;
                handSlot.localRotation = Quaternion.identity;
                handSlot.localScale = Vector3.one;
            }

            handMeshFilter = handSlot.GetComponent<MeshFilter>();
            handRenderer = handSlot.GetComponent<MeshRenderer>();
        }

        moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");

        interactAction = new InputAction("Interact", InputActionType.Button, binding: "<Keyboard>/e");
        interactAction.AddBinding("<Gamepad>/buttonSouth");

        usePotionAction = new InputAction("UsePotion", InputActionType.Button, binding: "<Keyboard>/u");

        promptUI = GetComponent<PotionPromptUI>();
        if (promptUI == null) promptUI = gameObject.AddComponent<PotionPromptUI>();
        promptUI.Inicializar(this);

        confettiVFX = GetComponent<PotionConfettiVFX>();
        if (confettiVFX == null) confettiVFX = gameObject.AddComponent<PotionConfettiVFX>();

        OlhaoEvent olhao = FindFirstObjectByType<OlhaoEvent>(FindObjectsInactive.Include);
        if (olhao != null && olhao.autoEndAfter > 0f)
            duracaoInvisibilidade = olhao.autoEndAfter;

        PrepararMateriaisInvisibilidade();
    }

    private void OnDestroy()
    {
        EventModifiers.RemoveAll(speedBuffKey);
        for (int i = 0; i < materiaisCriados.Count; i++)
        {
            if (materiaisCriados[i] != null) Destroy(materiaisCriados[i]);
        }
        materiaisCriados.Clear();
    }

    void OnEnable()
    {
        moveAction.Enable();
        interactAction.Enable();
        usePotionAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        interactAction.Disable();
        usePotionAction.Disable();
        currentInteractable = null;
    }

    void Update()
    {
        if (actionAnimTimer > 0f)
        {
            actionAnimTimer -= Time.deltaTime;
            if (actionAnimTimer <= 0f)
            {
                SetInteractingAnimation(false);
            }
        }

        AtualizarTimersPocoes();

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsOpen)
        {
            if (audioPassos != null) audioPassos.SetWalking(false);
            return;
        }

        HandleMovement();
        AtualizarAlvoDeInteracao();

        if (interactAction.WasPressedThisFrame() && currentInteractable != null && !EventModifiers.IsParalyzed)
        {
            currentInteractable.Interact(this);
        }

        if (usePotionAction.WasPressedThisFrame() && SegurandoPocao && !EventModifiers.IsParalyzed)
        {
            UsarPocaoEmContratempo();
        }
    }

    private void UsarPocaoEmContratempo()
    {
        if (HeldIngredient == null)
        {
            promptUI?.MostrarAvisoPocaoErrada();
            return;
        }

        PotionType tipo = HeldIngredient.potionType;

        // Poção estragada não pode ser usada; não mostramos aviso para ela.
        if (tipo == PotionType.Failed)
            return;

        if (tipo == PotionType.Invisibility)
        {
            if (GameEventManager.Instance != null)
                GameEventManager.Instance.TryResolveCurrent(PotionType.Invisibility);

            AtivarInvisibilidadeVisual();
            PlayActionAnimation(0.5f);
            confettiVFX?.PlayBurst();
            ClearHand();
            return;
        }

        if (tipo == PotionType.Fast)
        {
            AtivarVelocidadePocao();
            PlayActionAnimation(0.5f);
            confettiVFX?.PlayBurst();
            ClearHand();
            return;
        }

        if (GameEventManager.Instance != null && GameEventManager.Instance.TryResolveCurrent(tipo))
        {
            PlayActionAnimation(0.5f);
            confettiVFX?.PlayBurst();
            ClearHand();
        }
        else
        {
            promptUI?.MostrarAvisoPocaoErrada();
            Debug.Log($"Nenhum contratempo ativo pode ser removido com {tipo}");
        }
    }

    private void AtualizarTimersPocoes()
    {
        if (speedBuffTimer > 0f)
        {
            speedBuffTimer -= Time.deltaTime;
            if (speedBuffTimer <= 0f)
            {
                speedBuffTimer = 0f;
                EventModifiers.RemoveAll(speedBuffKey);
            }
        }

        if (invisibilidadeTimer > 0f)
        {
            invisibilidadeTimer -= Time.deltaTime;
            if (invisibilidadeTimer <= 0f)
            {
                invisibilidadeTimer = 0f;
                DefinirInvisibilidadeVisual(false);
            }
        }
    }

    private void AtivarVelocidadePocao()
    {
        speedBuffTimer = duracaoVelocidadePocao;
        EventModifiers.SetMove(speedBuffKey, multiplicadorVelocidadePocao);
    }

    private void AtivarInvisibilidadeVisual()
    {
        invisibilidadeTimer = duracaoInvisibilidade;
        DefinirInvisibilidadeVisual(true);
    }

    private void DefinirInvisibilidadeVisual(bool ativo)
    {
        if (estaInvisivelVisual == ativo) return;
        estaInvisivelVisual = ativo;

        for (int i = 0; i < brunaRenderers.Count; i++)
        {
            Renderer r = brunaRenderers[i];
            if (r == null) continue;
            r.sharedMaterials = ativo ? materiaisInvisiveis[i] : materiaisOriginais[i];
        }
    }

    private void PrepararMateriaisInvisibilidade()
    {
        Renderer[] todos = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < todos.Length; i++)
        {
            Renderer r = todos[i];
            if (r == null || r == handRenderer || r is ParticleSystemRenderer) continue;

            // Mantém o chapéu sempre opaco
            if (r.name.IndexOf("chapeu", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                r.name.IndexOf("hat", System.StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            Material[] orig = r.sharedMaterials;
            Material[] inv = new Material[orig.Length];

            for (int m = 0; m < orig.Length; m++)
            {
                if (orig[m] == null) continue;
                Material copy = new Material(orig[m]);
                copy.name = orig[m].name + "_Invis";
                copy.SetFloat("_Surface", 1f);
                copy.SetFloat("_Blend", 0f);
                copy.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                copy.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                copy.SetInt("_ZWrite", 0);
                copy.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                copy.renderQueue = (int)RenderQueue.Transparent;

                if (copy.HasProperty("_BaseColor"))
                {
                    Color c = copy.GetColor("_BaseColor");
                    c.a = opacidadeInvisibilidade;
                    copy.SetColor("_BaseColor", c);
                }
                else if (copy.HasProperty("_Color"))
                {
                    Color c = copy.GetColor("_Color");
                    c.a = opacidadeInvisibilidade;
                    copy.SetColor("_Color", c);
                }

                inv[m] = copy;
                materiaisCriados.Add(copy);
            }

            brunaRenderers.Add(r);
            materiaisOriginais.Add(orig);
            materiaisInvisiveis.Add(inv);
        }
    }

    public void TocarConfeteAcerto()
    {
        confettiVFX?.PlayBurst();
    }

    public void MostrarAvisoPocaoErrada()
    {
        promptUI?.MostrarAvisoPocaoErrada();
    }

    public void SetInteractingAnimation(bool ativo)
    {
        if (!ativo) actionAnimTimer = 0f;
        if (animator != null) animator.SetBool(IsInteractingHash, ativo);
        if (magicHandsVFX != null) magicHandsVFX.SetAtivo(ativo);
    }

    public void PlayActionAnimation(float duracao)
    {
        actionAnimTimer = Mathf.Max(actionAnimTimer, duracao);
        if (animator != null) animator.SetBool(IsInteractingHash, true);
        if (magicHandsVFX != null) magicHandsVFX.SetAtivo(true);
    }

    void HandleMovement()
    {

        if (EventModifiers.IsParalyzed)
        {
            if (animator != null)
            {
                if (!Mathf.Approximately(ultimoSpeedAnimator, 0f))
                {
                    ultimoSpeedAnimator = 0f;
                    animator.SetFloat(SpeedHash, 0f);
                }
                if (!Mathf.Approximately(ultimaVelocidadeAnimator, 0f))
                {
                    ultimaVelocidadeAnimator = 0f;
                    animator.speed = 0f;
                }
            }
            if (audioPassos != null) audioPassos.SetWalking(false);
            return;
        }

        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 move = new Vector3(input.x, 0f, input.y);
        float inputMagnitude = move.sqrMagnitude;


        if (animator != null)
        {
            if (!Mathf.Approximately(ultimoSpeedAnimator, inputMagnitude))
            {
                ultimoSpeedAnimator = inputMagnitude;
                animator.SetFloat(SpeedHash, inputMagnitude);
            }
            // Evento Iced: animação mais lenta também (1 = normal; sem evento nada muda)
            float mult = EventModifiers.MoveSpeedMultiplier;
            if (!Mathf.Approximately(ultimaVelocidadeAnimator, mult))
            {
                ultimaVelocidadeAnimator = mult;
                animator.speed = mult;
            }
        }

        if (inputMagnitude > 0.01f)
        {
            controller.SimpleMove(move.normalized * speed * EventModifiers.MoveSpeedMultiplier);
            Quaternion targetRot = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

            // Liga o som dos passos (FMOD)
            if (audioPassos != null) audioPassos.SetWalking(true);
        }
        else
        {
            // Desliga o som dos passos (FMOD)
            if (audioPassos != null) audioPassos.SetWalking(false);
        }
    }

    public void PickUpIngredient(IngredientBase ingredient)
    {
        HeldIngredient = ingredient;
        handMeshFilter.mesh = ingredient.GetIngredientMesh();
        handRenderer.material = ingredient.GetIngredientMaterial();
        if (handSlot != null) handSlot.localScale = Vector3.one * ingredient.ObterMultiplicadorEscala(naMao: true);
        ingredient.gameObject.SetActive(false);
        if (animator != null) animator.SetBool(IsHoldingHash, true);
        if (holdVFX != null) holdVFX.SetAtivo(true);
    }

    public void RefreshHeldVisual()
    {
        if (HeldIngredient == null) return;
        handMeshFilter.mesh = HeldIngredient.GetIngredientMesh();
        handRenderer.material = HeldIngredient.GetIngredientMaterial();
        if (handSlot != null) handSlot.localScale = Vector3.one * HeldIngredient.ObterMultiplicadorEscala(naMao: true);
    }

    public IngredientBase ReleaseHand()
    {
        IngredientBase released = HeldIngredient;
        HeldIngredient = null;
        handMeshFilter.mesh = null;
        if (handSlot != null) handSlot.localScale = Vector3.one;

        if (released != null)
            released.gameObject.SetActive(true);

        if (animator != null) animator.SetBool(IsHoldingHash, false);
        if (holdVFX != null) holdVFX.SetAtivo(false);
        return released;
    }

    public void ClearHand()
    {
        if (HeldIngredient != null)
        {
            Destroy(HeldIngredient.gameObject);
        }
        HeldIngredient = null;
        handMeshFilter.mesh = null;
        if (handSlot != null) handSlot.localScale = Vector3.one;
        if (animator != null) animator.SetBool(IsHoldingHash, false);
        if (holdVFX != null) holdVFX.SetAtivo(false);
    }

    private void AtualizarAlvoDeInteracao()
    {
        currentInteractable = null;
        if (interactionSensor == null || !interactionSensor.enabled) return;

        Vector3 center = interactionSensor.transform.TransformPoint(interactionSensor.center);
        Vector3 scale = interactionSensor.transform.lossyScale;
        float maxScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        float radius = interactionSensor.radius * maxScale;
        // Usa o centro da estação para que uma área de alcance grande não esconda a bancada ao lado.
        Vector3 focus = center + transform.forward * radius * 0.5f;
        float bestDistance = float.PositiveInfinity;

        AvaliarAlvosDeInteracao(center, focus, radius, false, ref bestDistance);
        AvaliarAlvosDeInteracao(center, focus, radius, true, ref bestDistance);
    }

    private void AvaliarAlvosDeInteracao(Vector3 center, Vector3 focus, float radius, bool alcanceExtra, ref float bestDistance)
    {
        float queryRadius = alcanceExtra ? radius + AlcanceExtraCaldeirao : radius;
        int count = Physics.OverlapSphereNonAlloc(center, queryRadius, nearbyColliders, Physics.AllLayers, QueryTriggerInteraction.Collide);
        while (count == nearbyColliders.Length)
        {
            System.Array.Resize(ref nearbyColliders, nearbyColliders.Length * 2);
            count = Physics.OverlapSphereNonAlloc(center, queryRadius, nearbyColliders, Physics.AllLayers, QueryTriggerInteraction.Collide);
        }

        float alcanceMesa = radius + AlcanceExtraMesaMontagem;
        for (int i = 0; i < count; i++)
        {
            Collider candidate = nearbyColliders[i];
            if (Physics.GetIgnoreLayerCollision(gameObject.layer, candidate.gameObject.layer) ||
                !candidate.TryGetComponent<IInteractable>(out var interactable))
                continue;

            if (interactable is Behaviour behaviour && !behaviour.isActiveAndEnabled)
                continue;

            // O alcance adicional passa pela borda das pedras sem alterar a colisão física.
            if (alcanceExtra && interactable is not Caldeirao &&
                (interactable is not MesaVazia || (candidate.ClosestPoint(center) - center).sqrMagnitude > alcanceMesa * alcanceMesa))
                continue;

            if (interactable is EventPotionTarget potionTarget &&
                (!SegurandoPocao || potionTarget.targetEvent == null || !potionTarget.targetEvent.IsActive))
                continue;

            Vector3 offset = candidate.bounds.center - focus;
            offset.y = 0f;
            float distance = offset.sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            currentInteractable = interactable;
        }
    }
}
