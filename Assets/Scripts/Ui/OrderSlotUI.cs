using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OrderSlotUI : MonoBehaviour
{
    [Header("Referências (arrastar no prefab do slot)")]
    public Image iconePotion;

    [Tooltip("Texto no topo do card com o nome da poção pedida (ex: 'Fogo')")]
    public TextMeshProUGUI textoNomePocao;

    [Tooltip("Image com Image Type = Filled, Fill Method = Horizontal (ou Radial 360)")]
    public Image barraTempo;

    [Tooltip("Opcional - número de segundos restantes")]
    public TextMeshProUGUI textoTempo;

    [Tooltip("Opcional - um contorno/destaque mostrado só no pedido mais urgente (o mais antigo)")]
    public GameObject destaqueBorda;

    [Header("Animação cartoon de entrada")]
    public bool animarEntrada = true;
    public float duracaoEntrada = 0.42f;
    public float inclinacaoInicial = 14f;

    private int ultimoSegundoExibido = -1;
    private Vector3 escalaAlvo = Vector3.one;
    private Coroutine animacaoEntrada;

    public void Configurar(Sprite icone, string nomePocao)
    {
        ultimoSegundoExibido = -1;

        if (iconePotion != null)
            iconePotion.sprite = icone;

        if (textoNomePocao != null)
            textoNomePocao.text = nomePocao;
    }

    public void AtualizarProgresso(float progresso01, float tempoRestante)
    {
        if (barraTempo != null)
            barraTempo.fillAmount = progresso01;

        if (textoTempo != null)
        {
            int segundos = Mathf.CeilToInt(Mathf.Max(0f, tempoRestante));
            if (segundos != ultimoSegundoExibido)
            {
                ultimoSegundoExibido = segundos;
                textoTempo.SetText("{0}", segundos);
            }
        }
    }

    /// <summary>
    /// Todos os pedidos na fileira mostram ícone/nome/tempo normalmente — isso só
    /// liga um destaque visual (se configurado) no pedido mais urgente (o mais antigo).
    /// </summary>
    public void DefinirComoUrgente(bool urgente)
    {
        if (destaqueBorda != null) destaqueBorda.SetActive(urgente);
    }

    public void DefinirEscalaAlvo(float escala)
    {
        escalaAlvo = new Vector3(escala, escala, 1f);
        if (animacaoEntrada == null)
            transform.localScale = escalaAlvo;
    }

    public void TocarAnimacaoEntrada()
    {
        if (!animarEntrada || !gameObject.activeInHierarchy)
        {
            transform.localScale = escalaAlvo;
            transform.localRotation = Quaternion.identity;
            return;
        }

        if (animacaoEntrada != null) StopCoroutine(animacaoEntrada);
        animacaoEntrada = StartCoroutine(AnimarEntradaCartoon());
    }

    private IEnumerator AnimarEntradaCartoon()
    {
        float duracao = Mathf.Max(0.1f, duracaoEntrada);
        float p1 = duracao * 0.34f; // estica e esmaga no impacto
        float p2 = duracao * 0.30f; // rebote elástico
        float p3 = duracao * 0.36f; // assenta no lugar

        Vector3 s0 = new Vector3(0.15f, 1.45f, 1f);
        Vector3 s1 = new Vector3(1.28f, 0.78f, 1f);
        Vector3 s2 = new Vector3(0.92f, 1.12f, 1f);

        float r0 = inclinacaoInicial;
        float r1 = -inclinacaoInicial * 0.6f;
        float r2 = inclinacaoInicial * 0.25f;

        float t = 0f;
        while (t < p1)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / p1));
            transform.localScale = Vector3.Scale(escalaAlvo, Vector3.LerpUnclamped(s0, s1, k));
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(r0, r1, k));
            yield return null;
        }

        t = 0f;
        while (t < p2)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / p2));
            transform.localScale = Vector3.Scale(escalaAlvo, Vector3.LerpUnclamped(s1, s2, k));
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(r1, r2, k));
            yield return null;
        }

        t = 0f;
        while (t < p3)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / p3));
            transform.localScale = Vector3.Scale(escalaAlvo, Vector3.LerpUnclamped(s2, Vector3.one, k));
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(r2, 0f, k));
            yield return null;
        }

        transform.localScale = escalaAlvo;
        transform.localRotation = Quaternion.identity;
        animacaoEntrada = null;
    }
}
