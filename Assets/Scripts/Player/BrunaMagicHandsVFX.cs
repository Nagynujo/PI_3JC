using UnityEngine;

/// <summary>
/// Partículas leves que orbitam ao redor das mãos da Bruna apenas durante a animação BrunaHandsUp.
/// Usa ParticleSystem nativo (C++), 1 único Material compartilhado (1 draw call) e fica parado (0 custo) fora da ação.
/// </summary>
public class BrunaMagicHandsVFX : MonoBehaviour
{
    [Header("Configuração")]
    [SerializeField] private Color corPrincipal = new Color(0.75f, 0.35f, 1f, 0.95f);
    [SerializeField] private Color corSecundaria = new Color(0.35f, 0.95f, 1f, 0.85f);
    [Tooltip("Posição fixa acima das mãos levantadas (abaixo do chapéu, sem seguir o movimento dos braços)")]
    [SerializeField] private Vector3 posicaoLocalDireita = new Vector3(0.05f, 0.82f, -0.18f);
    [SerializeField] private Vector3 posicaoLocalEsquerda = new Vector3(0.05f, 0.82f, 0.18f);
    [SerializeField] private float raioOrbita = 0.16f;
    [SerializeField] private float velocidadeOrbita = 6f;
    [SerializeField] private int maxParticulasPorMao = 14;

    private ParticleSystem psDireita;
    private ParticleSystem psEsquerda;
    private Material materialCompartilhado;
    private Texture2D texturaCircular;
    private bool ativo;

    private void Awake()
    {
        Animator anim = GetComponentInChildren<Animator>();
        Transform raiz = anim != null ? anim.transform : transform;

        CriarMaterialCompartilhado();
        psDireita = CriarSistemaMao(raiz, "MagicVFX_MaoDireita", posicaoLocalDireita);
        psEsquerda = CriarSistemaMao(raiz, "MagicVFX_MaoEsquerda", posicaoLocalEsquerda);
    }

    private void OnDestroy()
    {
        if (materialCompartilhado != null) Destroy(materialCompartilhado);
        if (texturaCircular != null) Destroy(texturaCircular);
    }

    public void SetAtivo(bool ligar)
    {
        if (ativo == ligar) return;
        ativo = ligar;

        ControlarSistema(psDireita, ligar);
        ControlarSistema(psEsquerda, ligar);
    }

    private static void ControlarSistema(ParticleSystem ps, bool ligar)
    {
        if (ps == null) return;
        if (ligar)
            ps.Play();
        else
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void CriarMaterialCompartilhado()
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

        materialCompartilhado = new Material(shader)
        {
            mainTexture = texturaCircular
        };

        // Configura blend Additive para brilho mágico leve em URP
        if (materialCompartilhado.HasProperty("_Surface"))
            materialCompartilhado.SetFloat("_Surface", 1f);
        if (materialCompartilhado.HasProperty("_Blend"))
            materialCompartilhado.SetFloat("_Blend", 2f);
        materialCompartilhado.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        materialCompartilhado.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        materialCompartilhado.SetInt("_ZWrite", 0);
        materialCompartilhado.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        materialCompartilhado.renderQueue = 3000;
    }

    private ParticleSystem CriarSistemaMao(Transform pai, string nome, Vector3 posicaoLocal)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.localPosition = posicaoLocal;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = 0.55f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
        main.startColor = new ParticleSystem.MinMaxGradient(corPrincipal, corSecundaria);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = maxParticulasPorMao;

        var emission = ps.emission;
        emission.rateOverTime = 18f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = raioOrbita;
        shape.radiusThickness = 0.25f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.orbitalY = velocidadeOrbita;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve curva = new AnimationCurve(
            new Keyframe(0f, 0.3f),
            new Keyframe(0.25f, 1f),
            new Keyframe(1f, 0f)
        );
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curva);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = materialCompartilhado;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

        return ps;
    }
}
