using UnityEngine;

/// <summary>
/// Mesa vazia onde o jogador pode apoiar qualquer item (ingrediente cru,
/// processado, poção engarrafada ou garrafa vazia) e pegar de volta com E.
/// </summary>
public class MesaVazia : MonoBehaviour, IInteractable
{
    [Header("Configuração")]
    [Tooltip("Ponto (objeto vazio filho da mesa) onde o item fica sentado visualmente. Se deixar vazio, usa deslocamento padrão.")]
    public Transform pontoDoItem;

    [Header("Estado (só leitura, pra debug)")]
    public IngredientBase itemAtual;
    public bool estaOcupada;

    public void Interact(PlayerController player)
    {
        if (player == null) return;

        if (itemAtual == null) estaOcupada = false;

        if (!estaOcupada && player.HeldIngredient != null)
        {
            itemAtual = player.ReleaseHand();
            IngredientBase.IgualarEscalaDaMao(itemAtual, player.HandSlotTransform);
            PosicionarItemNaBancada(itemAtual);
            estaOcupada = true;
            return;
        }

        if (estaOcupada && itemAtual != null && player.HeldIngredient == null)
        {
            player.PickUpIngredient(itemAtual);
            itemAtual = null;
            estaOcupada = false;
        }
    }

    private void PosicionarItemNaBancada(IngredientBase item)
    {
        if (pontoDoItem != null)
        {
            item.transform.position = pontoDoItem.position;
            item.transform.rotation = pontoDoItem.rotation;
        }
        else
        {
            item.transform.position = transform.position + Vector3.up * 0.5f;
            item.transform.rotation = Quaternion.identity;
        }
    }

    public void RestaurarItem(IngredientBase item)
    {
        if (item == null) return;
        itemAtual = item;
        IngredientBase.IgualarEscalaDaMao(itemAtual, null);
        PosicionarItemNaBancada(itemAtual);
        estaOcupada = true;
    }
}
