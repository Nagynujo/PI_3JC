using UnityEngine;

/// <summary>
/// Dispara um tutorial sem precisar escrever código.
///  - "Fire On Start" marcado: dispara quando este objeto é ativado pela primeira vez (ex.: prefab do rato).
///  - "Fire On Start" desmarcado: dispara quando o jogador entra na área (Collider com Is Trigger).
///    O script PRECISA estar no mesmo GameObject do Collider.
///  - Fire() também pode ser ligado em UnityEvents (botões etc.).
/// </summary>
public class TutorialTrigger : MonoBehaviour
{
    [SerializeField] private string tutorialId;
    [SerializeField] private bool fireOnStart = true;
    [SerializeField] private string triggerTag = "Player";
    [Tooltip("Escreve no Console quando algo entra na área. Útil para achar por que não dispara.")]
    [SerializeField] private bool debugLogs = true;

    private void Start()
    {
        if (fireOnStart) Fire();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (fireOnStart) return;

        bool isTarget = IsTarget(other);
        if (debugLogs)
            Debug.Log($"[TutorialTrigger:{name}] '{other.name}' entrou na área (tag '{other.tag}'). É o alvo? {isTarget}", this);

        if (isTarget) Fire();
    }

    private bool IsTarget(Collider other)
    {
        if (other.CompareTag(triggerTag)) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(triggerTag)) return true;
        return other.transform.root.CompareTag(triggerTag);
    }

    public void Fire()
    {
        if (TutorialManager.Instance == null)
        {
            Debug.LogWarning($"[TutorialTrigger:{name}] Não existe TutorialManager ativo na cena.", this);
            return;
        }
        TutorialManager.Instance.Trigger(tutorialId);
    }
}
