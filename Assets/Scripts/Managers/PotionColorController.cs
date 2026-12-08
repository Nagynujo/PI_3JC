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
    private static readonly int GlowIntensityId = Shader.PropertyToID("_GlowIntensity");
    private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
    private static readonly int DensityId = Shader.PropertyToID("_Density");
    private static readonly int BubbleAmountId = Shader.PropertyToID("_BubbleAmount");
    private static readonly int BubbleDensityId = Shader.PropertyToID("_BubbleDensity");
    private static readonly int StarDensityId = Shader.PropertyToID("_StarDensity");
    private static readonly int DustDensityId = Shader.PropertyToID("_DustDensity");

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

        if (tipo == PotionType.Failed)
        {
            AplicarCorDePocaoEstragada();
            return;
        }

        SetPotionColor(GetColorForPotion(tipo));
    }

    /// <summary>
    /// Líquido quase preto, sem brilhos coloridos, para a mistura de dois ingredientes iguais.
    /// </summary>
    private void AplicarCorDePocaoEstragada()
    {
        if (liquidRenderer != null)
        {
            if (propBlock == null) propBlock = new MaterialPropertyBlock();
            propBlock.Clear();
            propBlock.SetColor(ColorLightId, new Color(0.016f, 0.012f, 0.022f, 1f));
            propBlock.SetColor(ColorDarkId, new Color(0.002f, 0.002f, 0.004f, 1f));
            propBlock.SetColor(StarColorId, new Color(0.025f, 0.02f, 0.04f, 1f));
            propBlock.SetColor(SpecColorId, new Color(0.09f, 0.075f, 0.12f, 1f));
            propBlock.SetColor(RimColorId, new Color(0.045f, 0.038f, 0.07f, 1f));
            propBlock.SetColor(EdgeColorId, Color.black);
            propBlock.SetFloat(GlowIntensityId, 0.3f);
            propBlock.SetFloat(BrightnessId, 0.8f);
            propBlock.SetFloat(DensityId, 0.9f);
            // Remove as bolhas/brilhos procedurais do líquido enquanto a poção está estragada.
            propBlock.SetFloat(BubbleAmountId, 0f);
            propBlock.SetFloat(BubbleDensityId, 0f);
            propBlock.SetFloat(StarDensityId, 0f);
            propBlock.SetFloat(DustDensityId, 0f);
            liquidRenderer.SetPropertyBlock(propBlock);
        }

        if (bubbleParticles != null)
        {
            var main = bubbleParticles.main;
            main.startColor = new Color(0.08f, 0.06f, 0.1f, 1f);
        }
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
            case PotionType.Failed:       return new Color(0.02f, 0.015f, 0.03f, 1f);
            default:                      return new Color(0.96f, 0.96f, 0.98f, 1f);
        }
    }

    public void SetHealingPotion() => SetPotionType(PotionType.Cure);
    public void SetManaPotion() => SetPotionType(PotionType.Invisibility);
    public void SetLovePotion() => SetPotionType(PotionType.Cure);
}
