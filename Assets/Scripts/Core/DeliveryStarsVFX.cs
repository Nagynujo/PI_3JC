using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Efeito leve de estrelas que saem do balcão ao entregar uma poção.
/// Usa ParticleSystem nativo (C++), shader procedural sem textura (0 alocação de textura),
/// 1 único Material compartilhado (1 draw call) e custo zero quando ocioso.
/// </summary>
public class DeliveryStarsVFX : MonoBehaviour
{
    [Header("Burst de Entrega")]
    [SerializeField] private int quantidadeEstrelas = 14;
    [SerializeField] private Vector3 offsetLocal = new Vector3(0f, 0.9f, 0f);
    [SerializeField] private Color corPrimaria = new Color(1f, 0.86f, 0.28f, 1f);
    [SerializeField] private Color corSecundaria = new Color(0.85f, 0.55f, 1f, 1f);

    [Header("Movimento e Tamanho")]
    [SerializeField] private float velocidadeMin = 2.0f;
    [SerializeField] private float velocidadeMax = 3.8f;
    [SerializeField] private float tamanhoMin = 0.22f;
    [SerializeField] private float tamanhoMax = 0.42f;
    [SerializeField] private float duracaoMin = 0.55f;
    [SerializeField] private float duracaoMax = 0.95f;

    [Header("Opcional")]
    [Tooltip("Se vazio, cria automaticamente usando o shader procedural Custom/DeliveryStarGlow.")]
    [SerializeField] private Material materialCustomizado;

    private static Material materialCompartilhado;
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
            if (instanciasAtivas == 0 && materialCompartilhado != null)
            {
                Destroy(materialCompartilhado);
                materialCompartilhado = null;
            }
        }
    }

    /// <summary>Dispara um burst único de estrelas sem alocar memória.</summary>
    public void PlayBurst()
    {
        if (ps == null) return;
        ps.Emit(quantidadeEstrelas);
    }

    private void CriarSistemaParticulas()
    {
        GameObject go = new GameObject("DeliveryStarsVFX_Particles");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = offsetLocal;

        ps = go.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.maxParticles = Mathf.Max(24, quantidadeEstrelas * 2);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(duracaoMin, duracaoMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidadeMin, velocidadeMax);
        main.startSize = new ParticleSystem.MinMaxCurve(tamanhoMin, tamanhoMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(corPrimaria, corSecundaria);
        main.gravityModifier = 0.45f;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 32f;
        shape.radius = 0.3f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        ParticleSystem.ColorOverLifetimeModule colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient alphaGrad = new Gradient();
        alphaGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = new ParticleSystem.MinMaxGradient(alphaGrad);

        ParticleSystem.SizeOverLifetimeModule sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.18f, 1.05f),
            new Keyframe(0.65f, 0.85f),
            new Keyframe(1f, 0f)
        );
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        ParticleSystem.RotationOverLifetimeModule rotLife = ps.rotationOverLifetime;
        rotLife.enabled = true;
        rotLife.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);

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
        if (materialCustomizado != null) return materialCustomizado;

        if (materialCompartilhado == null)
        {
            Shader shader = Resources.Load<Shader>("DeliveryStarGlow");
            if (shader == null) shader = Shader.Find("Custom/DeliveryStarGlow");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            materialCompartilhado = new Material(shader)
            {
                name = "DeliveryStarGlow_Shared"
            };
        }

        usouMaterialCompartilhado = true;
        instanciasAtivas++;
        return materialCompartilhado;
    }
}
