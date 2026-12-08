using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class IngredientBase : MonoBehaviour
{
    [Header("Se for um ingrediente cru (preencher isso)")]
    public IngredientKind kind;
    public ProcessType tipoDeProcesso;

    [Header("Visual quando processado (opcional)")]
    public Mesh meshProcessado;
    public Material materialProcessado;

    [Header("Se for uma garrafa vazia (preencher isso, ignorar o resto)")]
    public bool ehGarrafaVazia;

    [Header("Poção (preenchido automaticamente ao engarrafar no Caldeirão)")]
    public PotionType potionType = PotionType.None;
    public bool estaEngarrafada;

    public bool EstaProcessado { get; private set; }

    public Mesh GetIngredientMesh()
    {
        return GetComponent<MeshFilter>().sharedMesh;
    }

    public Material GetIngredientMaterial()
    {
        return GetComponent<MeshRenderer>().sharedMaterial;
    }

    public void MarcarComoProcessado()
    {
        EstaProcessado = true;

        if (meshProcessado != null)
            GetComponent<MeshFilter>().sharedMesh = meshProcessado;

        if (materialProcessado != null)
            GetComponent<MeshRenderer>().sharedMaterial = materialProcessado;
    }

    public void PreencherComoPotion(PotionType tipo, Mesh mesh, Material material)
    {
        potionType = tipo;
        estaEngarrafada = true;

        if (mesh != null)
            GetComponent<MeshFilter>().sharedMesh = mesh;

        if (material != null)
            GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    /// <summary>
    /// Retorna o multiplicador de escala desejado para este item (na mão e na mesa).
    /// Mantém tamanho padrão (1) para flor crua/cortada, garrafas e poções,
    /// reduz os ingredientes processados (olho cortado, escama moída e milho moído),
    /// e mantém os demais ingredientes crus maiores.
    /// </summary>
    public float ObterMultiplicadorEscala(bool naMao = false)
    {
        if (ehGarrafaVazia || potionType != PotionType.None)
            return 1f;

        if (kind == IngredientKind.Camomila)
            return 1f;

        if (EstaProcessado)
        {
            if (kind == IngredientKind.MilhoDePipoca)
                return 0.75f;

            if (kind == IngredientKind.OlhoDeSalamandra)
                return naMao ? 0.86f : 1.3f;

            if (kind == IngredientKind.EscamaDeDragao)
                return 1.3f;
        }

        return 1.8f;
    }

    /// <summary>
    /// Desvincula o item de pais com escala não uniforme e aplica a escala padronizada do ingrediente.
    /// </summary>
    public static void IgualarEscalaDaMao(IngredientBase item, Transform handSlot)
    {
        if (item == null) return;

        Vector3 baseScale = (handSlot != null && handSlot.parent != null)
            ? handSlot.parent.lossyScale
            : Vector3.one;

        item.transform.SetParent(null, true);
        item.transform.localScale = baseScale * item.ObterMultiplicadorEscala();
    }
}
