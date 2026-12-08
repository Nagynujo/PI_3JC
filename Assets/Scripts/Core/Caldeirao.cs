using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

public class Caldeirao : MonoBehaviour, IInteractable, IProgressAction
{
    [System.Serializable]
    public class PotionPrefabEntry
    {
        public PotionType tipo;
        [Tooltip("Prefab usado só como referência de mesh/material (nunca é instanciado)")]
        public GameObject prefab;
    }

    [Header("Configuração")]
    public float tempoDeFervura = 5f;
    [Tooltip("Um prefab de poção pra cada PotionType (Fire, Acid, Poison, Invisibility, Cure, Fast) — usado só pra pegar mesh/material na hora de engarrafar")]
    public List<PotionPrefabEntry> potionPrefabs;

    [Tooltip("O mesmo asset de receitas usado pelo livro de receitas (RecipeBookUI)")]
    public LivroDeReceitasSO livroDeReceitas;

    [Tooltip("Pontos (objetos vazios filhos do Caldeirão) onde os 2 ingredientes ficam sentados visualmente. Se deixar vazio, usa deslocamentos padrão.")]
    public List<Transform> pontosDosIngredientes;

    [Header("Efeitos")]
    [Tooltip("Partícula tocada enquanto o caldeirão está fervendo (bolhas/vapor)")]
    public ParticleSystem particulaFervura;
    [Tooltip("Opcional: arraste o PotionColorController ou o Renderer do líquido (CaldeiraoLiquido). Se vazio, encontra automaticamente o mais próximo.")]
    public PotionColorController liquidColorController;
    public Renderer liquidRenderer;

    [Header("Fumaça da poção estragada")]
    [Tooltip("Material do shader Custom/FumacaPocaoRuim. Se vazio, tenta encontrar o shader em runtime.")]
    public Material materialFumacaRuim;
    [Tooltip("Altura acima do centro do líquido onde a fumaça nasce.")]
    public float alturaFumacaRuim = 0.35f;
    [Tooltip("Particle System da fumaça. Se vazio, é criado automaticamente em runtime.")]
    public ParticleSystem particulaFumacaRuim;

    [Header("Colher")]
    [Tooltip("Transform da colher (ou pivô) dentro do caldeirão. Fica parada quando ociosa e gira enquanto mistura.")]
    public Transform colherTransform;
    [Tooltip("Partícula branca que circula a colher durante a mistura (se vazio, busca nos filhos de Colher Transform).")]
    public ParticleSystem particulaColher;
    [Tooltip("Velocidade de rotação da colher ao misturar (graus por segundo)")]
    public float velocidadeColher = 240f;
    [Tooltip("Oscilação suave de inclinação durante a mistura (graus)")]
    public float inclinacaoMistura = 5f;

    [Header("Flutuação dos Ingredientes")]
    [Tooltip("Amplitude vertical da flutuação na água (em unidades locais)")]
    public float flutuarAmplitude = 0.04f;
    [Tooltip("Velocidade da flutuação (radianos/s)")]
    public float flutuarVelocidade = 1.6f;
    [Tooltip("Velocidade de rotação lenta dos ingredientes na água (graus/s)")]
    public float flutuarRotacaoY = 22f;
    [Tooltip("Inclinação suave de balanço na água (graus)")]
    public float flutuarInclinacao = 6f;

    [Header("Áudio")]
    [Tooltip("Componente StationAudio deste caldeirão (loop da fervura)")]
    public StationAudio audioFervura;

    [Tooltip("Som tocado uma vez quando a garrafa é enchida com a poção (gota)")]
    public EventReference somEngarrafar;

    [Header("Estado (só leitura, pra debug)")]
    public List<IngredientBase> ingredientesDentro = new List<IngredientBase>();
    public bool estaFervendo;
    public bool potionPronta;
    [Range(0f, 1f)] public float progresso;

    private float tempoDecorrido;
    private PotionType potionProntaTipo = PotionType.None;
    private Quaternion colherRotacaoBase;
    private bool temColherRotacaoBase;
    private float anguloColher;
    private readonly Vector3[] basePosIngrediente = new Vector3[2];
    private readonly Quaternion[] baseRotIngrediente = new Quaternion[2];
    private readonly List<ParticleSystem> bolhasDoCaldeirao = new List<ParticleSystem>();
    private readonly List<CozyPotionRisingBubbles> emissoresDeBolhas = new List<CozyPotionRisingBubbles>();

    public bool EstaEmAndamento => estaFervendo;
    public float Progresso01 => progresso;
    public PotionType PotionProntaTipo => potionProntaTipo;
    public float TempoDecorrido => tempoDecorrido;

    private void Awake()
    {
        InicializarCorLiquido();
        ColetarBolhasDoCaldeirao();
        if (colherTransform != null)
        {
            colherRotacaoBase = colherTransform.localRotation;
            temColherRotacaoBase = true;
            if (particulaColher == null)
                particulaColher = colherTransform.GetComponentInChildren<ParticleSystem>(true);
        }
        if (particulaColher != null)
        {
            particulaColher.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        PararFumacaRuim();
    }

    public void Interact(PlayerController player)
    {
        if (potionPronta)
        {
            TentarEngarrafar(player);
            return;
        }

        if (estaFervendo) return;

        IngredientBase held = player.HeldIngredient;

        if (held != null)
        {
            if (held.ehGarrafaVazia)
            {
                Debug.Log("Isso é uma garrafa vazia, não é ingrediente");
                return;
            }

            if (held.potionType != PotionType.None)
            {
                Debug.Log("Isso já é uma poção, não dá pra colocar de volta no caldeirão");
                return;
            }

            if (!held.EstaProcessado)
            {
                Debug.Log("Esse ingrediente ainda não foi moído/cortado");
                return;
            }

            if (ingredientesDentro.Count >= 2)
            {
                Debug.Log("Caldeirão já tem os 2 ingredientes, pode começar a ferver");
                return;
            }

            IngredientBase item = player.ReleaseHand();
            item.transform.SetParent(transform);
            PosicionarIngredienteNoCaldeirao(item, ingredientesDentro.Count);
            ingredientesDentro.Add(item);
            Debug.Log($"Caldeirão: {ingredientesDentro.Count}/2 ingredientes");
            return;
        }

        if (ingredientesDentro.Count == 2)
        {
            estaFervendo = true;
            tempoDecorrido = 0f;
            progresso = 0f;

            if (particulaFervura != null)
            {
                particulaFervura.Play();
            }

            if (particulaColher != null)
            {
                particulaColher.Play();
            }

            if (audioFervura != null)
            {
                audioFervura.Begin();
            }

            player.PlayActionAnimation(1.1f);
            Debug.Log("Começou a ferver...");
        }
        else
        {
            Debug.Log($"Precisa de 2 ingredientes (tem {ingredientesDentro.Count})");
        }
    }

    private void TentarEngarrafar(PlayerController player)
    {
        IngredientBase held = player.HeldIngredient;

        if (held == null)
        {
            Debug.Log("Pega uma garrafa vazia pra encher a poção");
            return;
        }

        if (!held.ehGarrafaVazia || held.estaEngarrafada)
        {
            Debug.Log("Precisa estar segurando uma garrafa vazia pra encher");
            return;
        }

        GameObject prefab = GetPrefabFor(potionProntaTipo);
        if (prefab == null)
        {
            Debug.LogWarning($"Nenhum prefab configurado pra poção {potionProntaTipo}");
            return;
        }

        MeshFilter prefabMeshFilter = prefab.GetComponent<MeshFilter>();
        MeshRenderer prefabRenderer = prefab.GetComponent<MeshRenderer>();
        Mesh mesh = prefabMeshFilter != null ? prefabMeshFilter.sharedMesh : null;
        Material mat = prefabRenderer != null ? prefabRenderer.sharedMaterial : null;

        held.PreencherComoPotion(potionProntaTipo, mesh, mat);
        player.RefreshHeldVisual();

        if (!somEngarrafar.IsNull)
        {
            RuntimeManager.PlayOneShot(somEngarrafar, transform.position);
        }

        PararFumacaRuim();
        DefinirBolhasAtivas(true);
        potionPronta = false;
        potionProntaTipo = PotionType.None;
        AtualizarCorLiquido(PotionType.None);
        Debug.Log("Garrafa engarrafada com a poção!");
    }

    void Update()
    {
        if (ingredientesDentro.Count > 0)
        {
            AtualizarFlutuacaoIngredientes();
        }

        if (!estaFervendo) return;

        float dt = Time.deltaTime * EventModifiers.ActionSpeedMultiplier;
        tempoDecorrido += dt;
        progresso = Mathf.Clamp01(tempoDecorrido / tempoDeFervura);
        AtualizarColher(dt);

        if (tempoDecorrido >= tempoDeFervura)
        {
            FinishFervura();
        }
    }

    private void FinishFervura()
    {
        estaFervendo = false;
        progresso = 0f;
        PararColher();

        if (particulaFervura != null)
        {
            particulaFervura.Stop();
        }

        PotionType resultado = DeterminePotion();
        bool estragada = resultado == PotionType.Failed;

        if (audioFervura != null)
        {
            audioFervura.End(resultado != PotionType.None && !estragada);
        }

        if (resultado != PotionType.None && !estragada)
        {
            TutorialManager.NotificarAcao("ferver_caldeirao");
        }

        foreach (IngredientBase ing in ingredientesDentro)
        {
            Destroy(ing.gameObject);
        }
        ingredientesDentro.Clear();

        if (resultado == PotionType.None)
        {
            PararFumacaRuim();
            DefinirBolhasAtivas(true);
            AtualizarCorLiquido(PotionType.None);
            Debug.Log("Combinação inválida - poção falhou");
            return;
        }

        potionProntaTipo = resultado;
        potionPronta = true;
        AtualizarCorLiquido(resultado);

        if (estragada)
        {
            DefinirBolhasAtivas(false);
            AtivarFumacaRuim();
            Debug.Log("Dois ingredientes iguais estragaram a mistura. Engarrafe para limpar o caldeirão.");
        }
        else
        {
            DefinirBolhasAtivas(true);
            PararFumacaRuim();
            Debug.Log($"Poção pronta: {resultado}! Segura uma garrafa vazia e aperta E pra encher");
        }
    }

    private PotionType DeterminePotion()
    {
        if (ingredientesDentro.Count != 2) return PotionType.None;

        IngredientKind a = ingredientesDentro[0].kind;
        IngredientKind b = ingredientesDentro[1].kind;

        // Misturar o mesmo ingrediente duas vezes sempre estraga a poção,
        // mesmo que o livro de receitas tivesse alguma combinação para ele.
        if (a == b) return PotionType.Failed;

        if (livroDeReceitas == null)
        {
            Debug.LogWarning("Caldeirao: nenhum 'Livro De Receitas' configurado. Arraste o asset LivroDeReceitasSO no Inspector.");
            return PotionType.None;
        }

        return livroDeReceitas.Combinar(a, b);
    }

    /// <summary>
    /// Coloca o ingrediente visualmente sentado num dos pontos do caldeirão, em vez de
    /// deixar ele onde a mão do player estava (o que fazia ele "reaparecer" na estação
    /// anterior). 'indice' é a posição na lista (0 = primeiro ingrediente, 1 = segundo).
    /// </summary>
    private void PosicionarIngredienteNoCaldeirao(IngredientBase item, int indice)
    {
        if (pontosDosIngredientes != null && indice < pontosDosIngredientes.Count && pontosDosIngredientes[indice] != null)
        {
            item.transform.position = pontosDosIngredientes[indice].position;
            item.transform.rotation = pontosDosIngredientes[indice].rotation;
        }
        else
        {
            // Fallback: um deslocamento pequeno pra cada ingrediente não ficar
            // exatamente sobreposto ao outro.
            float deslocamentoX = indice == 0 ? -0.2f : 0.2f;
            item.transform.localPosition = new Vector3(deslocamentoX, 0.5f, 0f);
            item.transform.localRotation = Quaternion.identity;
        }

        if (indice >= 0 && indice < basePosIngrediente.Length)
        {
            basePosIngrediente[indice] = item.transform.localPosition;
            baseRotIngrediente[indice] = item.transform.localRotation;
        }
    }

    private void AtualizarFlutuacaoIngredientes()
    {
        float t = Time.time;
        int count = Mathf.Min(ingredientesDentro.Count, basePosIngrediente.Length);

        for (int i = 0; i < count; i++)
        {
            IngredientBase ing = ingredientesDentro[i];
            if (ing == null) continue;

            float fase = i * 2.1f;
            float bobY = Mathf.Sin(t * flutuarVelocidade + fase) * flutuarAmplitude;
            float tiltX = Mathf.Sin(t * (flutuarVelocidade * 0.75f) + fase) * flutuarInclinacao;
            float tiltZ = Mathf.Cos(t * (flutuarVelocidade * 0.68f) + fase) * flutuarInclinacao;
            float rotY = (t * flutuarRotacaoY + i * 90f) % 360f;

            Vector3 basePos = basePosIngrediente[i];
            Transform tr = ing.transform;
            tr.localPosition = new Vector3(basePos.x, basePos.y + bobY, basePos.z);
            tr.localRotation = baseRotIngrediente[i] * Quaternion.Euler(tiltX, rotY, tiltZ);
        }
    }


    private GameObject GetPrefabFor(PotionType tipo)
    {
        foreach (var entry in potionPrefabs)
        {
            if (entry.tipo == tipo) return entry.prefab;
        }
        return null;
    }

    private void InicializarCorLiquido()
    {
        if (liquidColorController != null) return;

        // Procura pelo renderer "CaldeiraoLiquido" mais próximo no mundo (evita erro se o líquido estiver como filho do caldeirão errado na hierarquia).
        if (liquidRenderer == null)
        {
            Renderer[] todos = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            float menorDistSqr = float.MaxValue;
            Vector3 pos = transform.position;
            for (int i = 0; i < todos.Length; i++)
            {
                if (todos[i].name.IndexOf("caldeiraoliquido", System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                float distSqr = (todos[i].transform.position - pos).sqrMagnitude;
                if (distSqr < menorDistSqr)
                {
                    menorDistSqr = distSqr;
                    liquidRenderer = todos[i];
                }
            }
        }

        if (liquidRenderer == null)
            liquidColorController = GetComponentInChildren<PotionColorController>();

        if (liquidColorController == null && liquidRenderer != null)
        {
            liquidColorController = liquidRenderer.GetComponent<PotionColorController>();
            if (liquidColorController == null)
                liquidColorController = liquidRenderer.gameObject.AddComponent<PotionColorController>();
            liquidColorController.SetLiquidRenderer(liquidRenderer);
        }
    }

    private void AtualizarColher(float dt)
    {
        if (colherTransform == null) return;

        if (!temColherRotacaoBase)
        {
            colherRotacaoBase = colherTransform.localRotation;
            temColherRotacaoBase = true;
        }

        anguloColher = (anguloColher + velocidadeColher * dt) % 360f;
        float wobble = inclinacaoMistura != 0f
            ? Mathf.Sin(tempoDecorrido * 6f) * inclinacaoMistura
            : 0f;

        colherTransform.localRotation = colherRotacaoBase * Quaternion.Euler(wobble, anguloColher, 0f);
    }

    private void PararColher()
    {
        if (particulaColher != null)
        {
            particulaColher.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (colherTransform == null || !temColherRotacaoBase) return;
        colherTransform.localRotation = colherRotacaoBase * Quaternion.Euler(0f, anguloColher, 0f);
    }

    private void AtualizarCorLiquido(PotionType tipo)
    {
        if (liquidColorController != null)
            liquidColorController.SetPotionType(tipo);
    }

    private void ColetarBolhasDoCaldeirao()
    {
        bolhasDoCaldeirao.Clear();
        emissoresDeBolhas.Clear();

        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>(true))
        {
            string nome = ps.gameObject.name;
            if (NomeDeBolha(nome))
                bolhasDoCaldeirao.Add(ps);
        }

        foreach (CozyPotionRisingBubbles emissor in GetComponentsInChildren<CozyPotionRisingBubbles>(true))
            emissoresDeBolhas.Add(emissor);
    }

    private static bool NomeDeBolha(string nome)
    {
        return !string.IsNullOrEmpty(nome)
            && (nome.IndexOf("bubble", System.StringComparison.OrdinalIgnoreCase) >= 0
                || nome.IndexOf("bolha", System.StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private void DefinirBolhasAtivas(bool ativas)
    {
        // As bolhas que sobem podem ser criadas em tempo de execução (Start),
        // então recoletamos sempre que a lista estiver vazia.
        if (bolhasDoCaldeirao.Count == 0 && emissoresDeBolhas.Count == 0)
            ColetarBolhasDoCaldeirao();

        foreach (CozyPotionRisingBubbles emissor in emissoresDeBolhas)
        {
            if (emissor != null)
                emissor.enabled = ativas;
        }

        foreach (ParticleSystem ps in bolhasDoCaldeirao)
        {
            if (ps == null) continue;

            if (ativas)
            {
                if (!ps.isPlaying) ps.Play();
            }
            else
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    private void AtivarFumacaRuim()
    {
        if (particulaFumacaRuim == null)
            particulaFumacaRuim = CriarFumacaRuim();

        if (particulaFumacaRuim != null && !particulaFumacaRuim.isPlaying)
            particulaFumacaRuim.Play();
    }

    private void PararFumacaRuim()
    {
        if (particulaFumacaRuim != null)
            particulaFumacaRuim.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    /// <summary>
    /// Cria a fumaça procedural em runtime para não depender de um prefab na cena.
    /// O material serializado usa o shader Custom/FumacaPocaoRuim.
    /// </summary>
    private ParticleSystem CriarFumacaRuim()
    {
        GameObject fumaca = new GameObject("FumacaPocaoRuim");
        fumaca.transform.SetParent(transform, false);

        Vector3 posicaoMundo = liquidRenderer != null
            ? liquidRenderer.bounds.center
            : transform.position;
        fumaca.transform.position = posicaoMundo + Vector3.up * alturaFumacaRuim;
        // O cone do Particle System emite no +Z local; rotacionar -90 em X faz subir.
        fumaca.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        ParticleSystem ps = fumaca.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.52f);
        main.startColor = Color.white;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.maxParticles = 90;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.015f;

        var emission = ps.emission;
        emission.rateOverTime = 14f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 20f;
        shape.radius = 0.3f;
        shape.radiusThickness = 0.6f;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        AnimationCurve curvaTamanho = new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.35f, 0.85f),
            new Keyframe(1f, 1.35f));
        size.size = new ParticleSystem.MinMaxCurve(1f, curvaTamanho);

        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient gradiente = new Gradient();
        gradiente.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.85f, 0.25f),
                new GradientAlphaKey(0.5f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = new ParticleSystem.MinMaxGradient(gradiente);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.18f;
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.22f;
        noise.quality = ParticleSystemNoiseQuality.Low;

        ParticleSystemRenderer renderer = fumaca.GetComponent<ParticleSystemRenderer>();
        Material material = materialFumacaRuim;
        if (material == null)
        {
            Shader shader = Shader.Find("Custom/FumacaPocaoRuim");
            if (shader != null) material = new Material(shader);
        }
        if (material != null) renderer.material = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingFudge = 10f;

        return ps;
    }

    public void RestaurarEstado(List<IngredientBase> ings, bool fervendo, float tempoFervendo, bool pronta, PotionType tipoPronta)
    {
        foreach (IngredientBase old in ingredientesDentro)
        {
            if (old != null) Destroy(old.gameObject);
        }
        ingredientesDentro.Clear();

        if (ings != null)
        {
            for (int i = 0; i < ings.Count; i++)
            {
                if (ings[i] == null) continue;
                ings[i].transform.SetParent(transform);
                PosicionarIngredienteNoCaldeirao(ings[i], ingredientesDentro.Count);
                ingredientesDentro.Add(ings[i]);
            }
        }

        estaFervendo = fervendo;
        tempoDecorrido = Mathf.Max(0f, tempoFervendo);
        progresso = fervendo && tempoDeFervura > 0f ? Mathf.Clamp01(tempoDecorrido / tempoDeFervura) : 0f;
        potionPronta = pronta;
        potionProntaTipo = pronta ? tipoPronta : PotionType.None;

        if (fervendo)
        {
            if (particulaFervura != null) particulaFervura.Play();
            if (particulaColher != null) particulaColher.Play();
            if (audioFervura != null) audioFervura.Begin();
        }
        else
        {
            if (particulaFervura != null) particulaFervura.Stop();
            PararColher();
        }

        AtualizarCorLiquido(potionPronta ? potionProntaTipo : PotionType.None);

        if (potionPronta && potionProntaTipo == PotionType.Failed)
        {
            DefinirBolhasAtivas(false);
            AtivarFumacaRuim();
        }
        else
        {
            DefinirBolhasAtivas(true);
            PararFumacaRuim();
        }
    }
}