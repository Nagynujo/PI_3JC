
using UnityEngine;

public class PotionColorController : MonoBehaviour
{
    [Header("Objetos da poção")]
    [SerializeField] private Renderer liquidRenderer;
    [SerializeField] private ParticleSystem bubbleParticles;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int SwirlColorId = Shader.PropertyToID("_SwirlColor");
    private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
    private static readonly int BubbleColorId = Shader.PropertyToID("_BubbleColor");
    private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");

    private Material liquidMaterial;

    private void Awake()
    {
        if (liquidRenderer != null)
            liquidMaterial = liquidRenderer.material;
    }

    public void SetPotionColor(Color color)
    {
        if (liquidMaterial != null)
        {
            liquidMaterial.SetColor(BaseColorId, color);

            liquidMaterial.SetColor(
                SwirlColorId,
                Color.Lerp(color, Color.white, 0.35f)
            );

            liquidMaterial.SetColor(
                DeepColorId,
                Color.Lerp(color, Color.black, 0.4f)
            );

            liquidMaterial.SetColor(
                BubbleColorId,
                Color.Lerp(color, Color.white, 0.5f)
            );

            liquidMaterial.SetColor(
                GlowColorId,
                Color.Lerp(color, Color.white, 0.7f)
            );
        }

        if (bubbleParticles != null)
        {
            var main = bubbleParticles.main;

            main.startColor = Color.Lerp(
                color,
                Color.white,
                0.4f
            );
        }
    }

    public void SetHealingPotion()
    {
        SetPotionColor(new Color(0.4f, 0.95f, 0.6f));
    }

    public void SetManaPotion()
    {
        SetPotionColor(new Color(0.35f, 0.65f, 1f));
    }

    public void SetLovePotion()
    {
        SetPotionColor(new Color(1f, 0.45f, 0.75f));
    }
}
