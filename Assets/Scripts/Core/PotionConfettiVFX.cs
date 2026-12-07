using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Efeito leve de confetes brancos disparado quando a poção certa elimina um contratempo.
/// Usa ParticleSystem nativo, shader procedural sem textura e custo zero quando ocioso.
/// </summary>
public class PotionConfettiVFX : MonoBehaviour
{
    [SerializeField] private int quantidadeConfetes = 26;
    [SerializeField] private Vector3 offsetLocal = new Vector3(0f, 1.1f, 0f);

    private static Material materialCompartilhado;
    private static Texture2D texturaCompartilhada;
    private static int instanciasAtivas;

    private ParticleSystem ps;
    private bool usouMaterialCompartilhado;

    private void Awake()
    {
        CriarSistemaParticulas();
    }

    private void OnDestroy()
    {
        if (usouMaterialCompartilhado)
        {
            instanciasAtivas = Mathf.Max(0, instanciasAtivas - 1);
            if (instanciasAtivas == 0)
            {
                if (materialCompartilhado != null)
                {
                    Destroy(materialCompartilhado);
                    materialCompartilhado = null;
                }
                if (texturaCompartilhada != null)
                {
                    Destroy(texturaCompartilhada);
                    texturaCompartilhada = null;
                }
            }
        }
    }

    public void PlayBurst()
    {
        if (ps == null) return;
        ps.Emit(quantidadeConfetes);
    }

    private void CriarSistemaParticulas()
    {
        GameObject go = new GameObject("PotionConfettiVFX_Particles");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = offsetLocal;

        ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1.2f;
        main.maxParticles = Mathf.Max(32, quantidadeConfetes * 2);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, 5.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.20f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(1f, 1f, 1f, 0.95f);
        main.gravityModifier = 0.55f;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 58f;
        shape.radius = 0.35f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient alphaGrad = new Gradient();
        alphaGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = new ParticleSystem.MinMaxGradient(alphaGrad);

        var rotLife = ps.rotationOverLifetime;
        rotLife.enabled = true;
        rotLife.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = ObterOuCriarMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private Material ObterOuCriarMaterial()
    {
        if (materialCompartilhado == null)
        {
            texturaCompartilhada = new Texture2D(32, 32, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[32 * 32];
            Vector2 centro = new Vector2(15.5f, 15.5f);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), centro) / 15.5f;
                    float alpha = Mathf.Clamp01(1f - d);
                    alpha *= alpha;
                    pixels[y * 32 + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texturaCompartilhada.SetPixels(pixels);
            texturaCompartilhada.Apply(false, true);

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            materialCompartilhado = new Material(shader)
            {
                name = "PotionBrilhinhos_Shared",
                mainTexture = texturaCompartilhada
            };

            if (materialCompartilhado.HasProperty("_Surface"))
                materialCompartilhado.SetFloat("_Surface", 1f);
            if (materialCompartilhado.HasProperty("_Blend"))
                materialCompartilhado.SetFloat("_Blend", 2f);
            materialCompartilhado.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            materialCompartilhado.SetInt("_DstBlend", (int)BlendMode.One);
            materialCompartilhado.SetInt("_ZWrite", 0);
            materialCompartilhado.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            materialCompartilhado.renderQueue = 3000;
        }

        usouMaterialCompartilhado = true;
        instanciasAtivas++;
        return materialCompartilhado;
    }
}
