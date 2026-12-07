using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Exibe indicadores leves na UI (sobre o Canvas existente, sem Canvas extra nem shaders pesados):
/// - [U] Usar: ao lado da poção na mão do jogador
/// - [E] Entregar: quando o jogador chega perto da bancada de entrega com uma poção na mão
/// </summary>
public class PotionPromptUI : MonoBehaviour
{
    private PlayerController player;
    private Camera cam;
    private GameObject badgeUsar;
    private GameObject badgeEntregar;
    private GameObject avisoGo;
    private RectTransform rtUsar;
    private RectTransform rtEntregar;
    private float avisoTimer;

    public void Inicializar(PlayerController dono)
    {
        player = dono;
        cam = Camera.main;
        CriarBadges();
    }

    public void MostrarAvisoPocaoErrada()
    {
        if (avisoGo == null) return;
        avisoGo.SetActive(true);
        avisoTimer = 5f;
    }

    private GameObject canvasGo;

    private void CriarBadges()
    {
        canvasGo = new GameObject("PotionPromptCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        badgeUsar = CriarBadge(canvas.transform, "PromptUsar_U", "U", "Usar",
            new Color(0.24f, 0.14f, 0.28f, 0.94f), new Color(0.95f, 0.78f, 0.30f, 1f), out rtUsar);

        badgeEntregar = CriarBadge(canvas.transform, "PromptEntregar_E", "E", "Entregar",
            new Color(0.82f, 0.58f, 0.18f, 0.96f), new Color(0.18f, 0.10f, 0.06f, 1f), out rtEntregar);

        badgeUsar.SetActive(false);
        badgeEntregar.SetActive(false);

        CriarAvisoAcimaDoOrderPanel(canvas.transform);
    }

    private void CriarAvisoAcimaDoOrderPanel(Transform canvasTr)
    {
        avisoGo = new GameObject("AvisoPocaoErrada", typeof(RectTransform), typeof(Image));
        avisoGo.transform.SetParent(canvasTr, false);
        RectTransform rt = avisoGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 245f);
        rt.sizeDelta = new Vector2(780f, 52f);

        Image bg = avisoGo.GetComponent<Image>();
        bg.color = new Color(0.24f, 0.08f, 0.12f, 0.94f);
        bg.raycastTarget = false;

        CriarTexto(avisoGo.transform, "Não pode ser usada, use a poção certa na hora certa!", 22f,
            new Color(1f, 0.92f, 0.72f, 1f), Vector2.zero, new Vector2(760f, 48f), TextAlignmentOptions.Center);

        avisoGo.SetActive(false);
    }

    private GameObject CriarBadge(Transform pai, string nome, string tecla, string acao,
        Color corFundo, Color corTecla, out RectTransform rtOut)
    {
        GameObject root = new GameObject(nome, typeof(RectTransform), typeof(Image));
        root.transform.SetParent(pai, false);
        rtOut = root.GetComponent<RectTransform>();
        rtOut.sizeDelta = new Vector2(118f, 38f);

        Image bg = root.GetComponent<Image>();
        bg.color = corFundo;
        bg.raycastTarget = false;

        // Caixinha da tecla
        GameObject keyGo = new GameObject("Tecla", typeof(RectTransform), typeof(Image));
        keyGo.transform.SetParent(root.transform, false);
        RectTransform keyRt = keyGo.GetComponent<RectTransform>();
        keyRt.anchorMin = new Vector2(0f, 0.5f);
        keyRt.anchorMax = new Vector2(0f, 0.5f);
        keyRt.anchoredPosition = new Vector2(20f, 0f);
        keyRt.sizeDelta = new Vector2(28f, 28f);
        Image keyImg = keyGo.GetComponent<Image>();
        keyImg.color = corTecla;
        keyImg.raycastTarget = false;

        CriarTexto(keyGo.transform, tecla, 18f,
            corFundo.r > 0.5f ? Color.white : new Color(0.16f, 0.08f, 0.12f, 1f),
            Vector2.zero, new Vector2(28f, 28f), TextAlignmentOptions.Center);

        // Texto da ação ("Usar" / "Entregar")
        GameObject txtGo = new GameObject("Acao", typeof(RectTransform));
        txtGo.transform.SetParent(root.transform, false);
        RectTransform txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.anchorMin = new Vector2(0f, 0f);
        txtRt.anchorMax = new Vector2(1f, 1f);
        txtRt.offsetMin = new Vector2(38f, 0f);
        txtRt.offsetMax = new Vector2(-6f, 0f);

        TextMeshProUGUI tmp = txtGo.AddComponent<TextMeshProUGUI>();
        tmp.text = acao;
        tmp.fontSize = 17f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = corFundo.r > 0.5f ? new Color(0.18f, 0.10f, 0.05f, 1f) : new Color(1f, 0.95f, 0.85f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        return root;
    }

    private void CriarTexto(Transform pai, string conteudo, float tamanho, Color cor,
        Vector2 pos, Vector2 size, TextAlignmentOptions alinhamento)
    {
        GameObject go = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(pai, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = conteudo;
        tmp.fontSize = tamanho;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = cor;
        tmp.alignment = alinhamento;
        tmp.raycastTarget = false;
    }

    private void LateUpdate()
    {
        if (avisoTimer > 0f)
        {
            avisoTimer -= Time.deltaTime;
            if (avisoTimer <= 0f && avisoGo != null)
                avisoGo.SetActive(false);
        }

        if (player == null || badgeUsar == null) return;

        bool mostrarUsar = player.SegurandoPocao;
        if (badgeUsar.activeSelf != mostrarUsar)
            badgeUsar.SetActive(mostrarUsar);

        bool mostrarEntregar = mostrarUsar && player.PertoDaEntrega;
        if (badgeEntregar.activeSelf != mostrarEntregar)
            badgeEntregar.SetActive(mostrarEntregar);

        if (!mostrarUsar) return;

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Transform alvo = player.HandSlotTransform != null ? player.HandSlotTransform : player.transform;
        Vector3 tela = cam.WorldToScreenPoint(alvo.position + new Vector3(0f, 0.35f, 0f));
        float bob = Mathf.Sin(Time.time * 4f) * 4f;

        rtUsar.position = new Vector3(tela.x + 58f, tela.y + bob, 0f);

        if (mostrarEntregar)
        {
            rtEntregar.position = new Vector3(tela.x + 58f, tela.y + 44f + bob, 0f);
        }
    }

    private void OnDestroy()
    {
        if (badgeUsar != null) Destroy(badgeUsar);
        if (badgeEntregar != null) Destroy(badgeEntregar);
        if (avisoGo != null) Destroy(avisoGo);
        if (canvasGo != null) Destroy(canvasGo);
    }
}
