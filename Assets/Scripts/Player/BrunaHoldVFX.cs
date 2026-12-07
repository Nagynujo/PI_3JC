using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Partículas brancas leves ao redor da Bruna enquanto ela segura qualquer item.
/// Usa 1 ParticleSystem nativo (C++), 1 Material (1 draw call) e custo zero quando sem item.
/// </summary>
public class BrunaHoldVFX : MonoBehaviour
{
    [Header("Configuração")]
    [SerializeField] private Color corParticula = new Color(1f, 1f, 1f, 0.9f);
    [SerializeField] private Vector3 posicaoLocal = new Vector3(0f, -0.45f, 0f);
    [SerializeField] private float raioAoRedor = 0.58f;
    [SerializeField] private float velocidadeOrbita = 2.0f;
    [SerializeField] private float velocidadeSubida = 0.65f;
    [SerializeField] private int maxParticulas = 16;

    private ParticleSystem ps;
    private Material materialParticula;
    private Texture2D texturaCircular;
    private bool ativo;

    private void Awake()
    {
        CriarMaterial();
        CriarSistema();
    }

    private void OnDestroy()
    {
        if (materialParticula != null) Destroy(materialParticula);
        if (texturaCircular != null) Destroy(texturaCircular);
    }

    public void SetAtivo(bool ligar)
    {
        if (ativo == ligar) return;
        ativo = ligar;

        if (ps == null) return;
        if (ligar)
            ps.Play();
        else
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void CriarMaterial()
    {
        texturaCircular = new Texture2D(32, 32, TextureFormat.RGBA32, false)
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
        texturaCircular.SetPixels(pixels);
        texturaCircular.Apply(false, true);

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) return;

        materialParticula = new Material(shader)
        {
            mainTexture = texturaCircular
        };

        if (materialParticula.HasProperty("_Surface"))
            materialParticula.SetFloat("_Surface", 1f);
        if (materialParticula.HasProperty("_Blend"))
            materialParticula.SetFloat("_Blend", 2f);
        materialParticula.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        materialParticula.SetInt("_DstBlend", (int)BlendMode.One);
        materialParticula.SetInt("_ZWrite", 0);
        materialParticula.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        materialParticula.renderQueue = 3000;
    }

    private void CriarSistema()
    {
        GameObject go = new GameObject("BrunaHoldVFX_Particles");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = posicaoLocal;

        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.15f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
        main.startColor = corParticula;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = maxParticulas;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 12f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = raioAoRedor;
        shape.radiusThickness = 0.35f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.orbitalY = velocidadeOrbita;
        vel.y = velocidadeSubida;

        ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve curva = new AnimationCurve(
            new Keyframe(0f, 0.25f),
            new Keyframe(0.25f, 1f),
            new Keyframe(1f, 0f)
        );
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curva);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = materialParticula;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
    }
}
