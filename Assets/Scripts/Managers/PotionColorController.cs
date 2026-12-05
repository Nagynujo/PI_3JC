using UnityEngine;

public class PotionColorController : MonoBehaviour
{
    [Header("Objetos da poção")]
    [SerializeField] private Renderer liquidRenderer;
    [SerializeField] private ParticleSystem bubbleParticles;

    private static readonly int ColorLightId = Shader.PropertyToID("_ColorLight");
    private static readonly int ColorDarkId = Shader.PropertyToID("_ColorDark");
    private static readonly int StarColorId = Shader.PropertyToID("_StarColor");
    private static readonly int SpecColorId = Shader.PropertyToID("_SpecColor2");
    private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
    private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");

    private MaterialPropertyBlock propBlock;
    private PotionType ultimoTipoAplicado = PotionType.None;
    private bool temCorAplicada;

    private void Awake()
    {
        if (liquidRenderer == null)
            liquidRenderer = GetComponent<Renderer>();

        propBlock = new MaterialPropertyBlock();
    }

    public void SetLiquidRenderer(Renderer renderer)
    {
        liquidRenderer = renderer;
        if (propBlock == null) propBlock = new MaterialPropertyBlock();
    }

    /// <summary>
    /// Aplica a cor correspondente ao PotionType usando MaterialPropertyBlock (sem instanciar Material).
    /// </summary>
    public void SetPotionType(PotionType tipo)
    {
        if (temCorAplicada && ultimoTipoAplicado == tipo) return;

        ultimoTipoAplicado = tipo;
        temCorAplicada = true;

        if (tipo == PotionType.None)
        {
            ResetToDefault();
            return;
        }

        SetPotionColor(GetColorForPotion(tipo));
    }

    public void ResetToDefault()
    {
        ultimoTipoAplicado = PotionType.None;
        temCorAplicada = false;

        if (liquidRenderer != null)
        {
            if (propBlock == null) propBlock = new MaterialPropertyBlock();
            propBlock.Clear();
            liquidRenderer.SetPropertyBlock(propBlock);
        }

        if (bubbleParticles != null)
        {
            var main = bubbleParticles.main;
            main.startColor = Color.white;
        }
    }

    public void SetPotionColor(Color color)
    {
        if (liquidRenderer != null)
        {
            if (propBlock == null) propBlock = new MaterialPropertyBlock();

            liquidRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(ColorLightId, color);
            propBlock.SetColor(ColorDarkId, Color.Lerp(color, Color.black, 0.45f));
            propBlock.SetColor(StarColorId, Color.Lerp(color, Color.white, 0.55f));
            propBlock.SetColor(SpecColorId, Color.Lerp(color, Color.white, 0.4f));
            propBlock.SetColor(RimColorId, color);
            propBlock.SetColor(EdgeColorId, Color.Lerp(color, Color.black, 0.45f));
            liquidRenderer.SetPropertyBlock(propBlock);
        }

        if (bubbleParticles != null)
        {
            var main = bubbleParticles.main;
            main.startColor = Color.Lerp(color, Color.white, 0.4f);
        }
    }

    public static Color GetColorForPotion(PotionType tipo)
    {
        switch (tipo)
        {
            case PotionType.Fire:         return new Color(0.92f, 0.16f, 0.06f, 1f);
            case PotionType.Acid:         return new Color(0.49f, 1.00f, 0.08f, 1f);
            case PotionType.Poison:       return new Color(0.55f, 0.12f, 0.95f, 1f);
            case PotionType.Invisibility: return new Color(0.58f, 0.75f, 0.72f, 1f);
            case PotionType.Cure:         return new Color(1.00f, 0.62f, 0.82f, 1f);
            case PotionType.Fast:         return new Color(1.00f, 0.86f, 0.08f, 1f);
            default:                      return new Color(0.96f, 0.96f, 0.98f, 1f);
        }
    }

    public void SetHealingPotion() => SetPotionType(PotionType.Cure);
    public void SetManaPotion() => SetPotionType(PotionType.Invisibility);
    public void SetLovePotion() => SetPotionType(PotionType.Cure);
}
