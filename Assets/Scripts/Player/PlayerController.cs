using UnityEngine;
using UnityEngine.InputSystem;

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
    public bool IsInteractKeyHeld => interactAction.IsPressed();

    private CharacterController controller;
    private MeshFilter handMeshFilter;
    private MeshRenderer handRenderer;
    private IInteractable currentInteractable;
    private readonly System.Collections.Generic.List<(Collider col, IInteractable interactable)> nearbyInteractables = new();
    private Animator animator; // 1. Referência ao Animator
    private BrunaMagicHandsVFX magicHandsVFX;
    private BrunaHoldVFX holdVFX;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsInteractingHash = Animator.StringToHash("IsInteracting");
    private static readonly int IsHoldingHash = Animator.StringToHash("IsHolding");
    private float actionAnimTimer;

    private InputAction moveAction;
    private InputAction interactAction;

    void Awake()
    {
        controller = GetComponent<CharacterController>();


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
    }

    void OnEnable()
    {
        moveAction.Enable();
        interactAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        interactAction.Disable();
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

        HandleMovement();

        if (interactAction.WasPressedThisFrame() && currentInteractable != null && !EventModifiers.IsParalyzed)
        {
            currentInteractable.Interact(this);
        }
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
            if (animator) { animator.SetFloat(SpeedHash, 0f); animator.speed = 0f; }
            if (audioPassos != null) audioPassos.SetWalking(false);
            return;
        }

        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 move = new Vector3(input.x, 0f, input.y);
        float inputMagnitude = move.sqrMagnitude;


        if (animator != null)
        {
            animator.SetFloat(SpeedHash, inputMagnitude);
            // Evento Iced: animação mais lenta também (1 = normal; sem evento nada muda)
            animator.speed = EventModifiers.MoveSpeedMultiplier;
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
        ingredient.gameObject.SetActive(false);
        if (animator != null) animator.SetBool(IsHoldingHash, true);
        if (holdVFX != null) holdVFX.SetAtivo(true);
    }

    public void RefreshHeldVisual()
    {
        if (HeldIngredient == null) return;
        handMeshFilter.mesh = HeldIngredient.GetIngredientMesh();
        handRenderer.material = HeldIngredient.GetIngredientMaterial();
    }

    public IngredientBase ReleaseHand()
    {
        IngredientBase released = HeldIngredient;
        HeldIngredient = null;
        handMeshFilter.mesh = null;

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
        if (animator != null) animator.SetBool(IsHoldingHash, false);
        if (holdVFX != null) holdVFX.SetAtivo(false);
    }

    void OnTriggerEnter(Collider other)
    {
        IInteractable interactable = other.GetComponent<IInteractable>();
        if (interactable == null) return;

        for (int i = 0; i < nearbyInteractables.Count; i++)
        {
            if (nearbyInteractables[i].col == other)
            {
                currentInteractable = interactable;
                return;
            }
        }

        nearbyInteractables.Add((other, interactable));
        currentInteractable = interactable;
    }

    void OnTriggerExit(Collider other)
    {
        for (int i = nearbyInteractables.Count - 1; i >= 0; i--)
        {
            if (nearbyInteractables[i].col == other || nearbyInteractables[i].col == null)
            {
                nearbyInteractables.RemoveAt(i);
            }
        }

        currentInteractable = nearbyInteractables.Count > 0
            ? nearbyInteractables[nearbyInteractables.Count - 1].interactable
            : null;
    }
}