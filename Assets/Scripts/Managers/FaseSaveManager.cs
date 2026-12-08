using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Salva e restaura automaticamente todo o progresso em andamento da fase
/// (pontuação, tempo restante, pedidos, item na mão, bancadas, mesas vazias,
/// estante de poções e caldeirões) ao sair no meio da partida ou fechar o jogo.
/// </summary>
public class FaseSaveManager : MonoBehaviour
{
    private const string PrefsPrefix = "ProgressoFase_";
    private const float AutosaveInterval = 5f;

    public static FaseSaveManager Instance { get; private set; }

    [Serializable]
    private class ItemDados
    {
        public bool existe;
        public IngredientKind kind;
        public bool processado;
        public bool garrafaVazia;
        public bool engarrafada;
        public PotionType potionType;
    }

    [Serializable]
    private class EstacaoDados
    {
        public string nome;
        public ItemDados item;
        public float progresso;
        public float tempoSegurando; // Mantém a chave usada pelos saves anteriores.
        public bool processando;
    }

    [Serializable]
    private class MesaVaziaDados
    {
        public string nome;
        public ItemDados item;
    }

    [Serializable]
    private class EstanteDados
    {
        public string nome;
        public List<PotionType> pocoes = new List<PotionType>();
    }

    [Serializable]
    private class CaldeiraoDados
    {
        public string nome;
        public List<ItemDados> ingredientes = new List<ItemDados>();
        public bool fervendo;
        public float tempoDecorrido;
        public bool potionPronta;
        public PotionType potionProntaTipo;
    }

    [Serializable]
    private class PedidoDados
    {
        public PotionType tipo;
        public float tempoTotal;
        public float tempoRestante;
    }

    [Serializable]
    private class FaseSaveData
    {
        public float tempoRestante;
        public int pontuacao;
        public int pedidosEntregues;
        public int pedidosExpirados;
        public Vector3 playerPos;
        public Quaternion playerRot;
        public ItemDados itemNaMao;
        public List<EstacaoDados> estacoes = new List<EstacaoDados>();
        public List<MesaVaziaDados> mesasVazias = new List<MesaVaziaDados>();
        public List<EstanteDados> estantes = new List<EstanteDados>();
        public List<CaldeiraoDados> caldeiroes = new List<CaldeiraoDados>();
        public List<PedidoDados> pedidos = new List<PedidoDados>();
        public int totalPedidosCriados;
    }

    private float timerAutosave;
    private bool bloqueadoPorFimOuReset;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AnexarNaCenaSeNecessario()
    {
        if (GameManager.Instance == null || ScoreManager.Instance == null) return;
        if (Instance != null) return;

        GameObject go = new GameObject("FaseSaveManager");
        go.AddComponent<FaseSaveManager>();
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        CarregarSeExistir();
    }

    private void Update()
    {
        if (bloqueadoPorFimOuReset) return;
        if (GameManager.Instance != null && GameManager.Instance.faseAcabou) return;

        timerAutosave += Time.unscaledDeltaTime;
        if (timerAutosave >= AutosaveInterval)
        {
            timerAutosave = 0f;
            Salvar();
        }
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause) Salvar();
    }

    private void OnApplicationQuit()
    {
        Salvar();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void SalvarAgora()
    {
        if (Instance != null)
            Instance.Salvar();
    }

    public static void LimparProgressoAtual()
    {
        if (Instance != null)
            Instance.bloqueadoPorFimOuReset = true;

        string key = ObterChaveCena();
        if (PlayerPrefs.HasKey(key))
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    private static string ObterChaveCena()
    {
        return PrefsPrefix + SceneManager.GetActiveScene().name;
    }

    private void Salvar()
    {
        if (bloqueadoPorFimOuReset) return;
        if (GameManager.Instance == null || GameManager.Instance.faseAcabou) return;

        FaseSaveData data = new FaseSaveData();
        data.tempoRestante = GameManager.Instance.tempoRestante;

        if (ScoreManager.Instance != null)
        {
            data.pontuacao = ScoreManager.Instance.pontuacao;
            data.pedidosEntregues = ScoreManager.Instance.pedidosEntregues;
            data.pedidosExpirados = ScoreManager.Instance.pedidosExpirados;
        }

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            data.playerPos = player.transform.position;
            data.playerRot = player.transform.rotation;
            data.itemNaMao = SerializarItem(player.HeldIngredient);
        }

        StationBase[] estacoes = FindObjectsByType<StationBase>(FindObjectsSortMode.None);
        Array.Sort(estacoes, CompararPorNomeEPosicao);
        foreach (StationBase st in estacoes)
        {
            data.estacoes.Add(new EstacaoDados
            {
                nome = st.gameObject.name,
                item = SerializarItem(st.itemAtual),
                progresso = st.progresso,
                tempoSegurando = st.TempoDecorrido,
                processando = st.estaProcessando
            });
        }

        MesaVazia[] mesas = FindObjectsByType<MesaVazia>(FindObjectsSortMode.None);
        Array.Sort(mesas, CompararPorNomeEPosicao);
        foreach (MesaVazia mesa in mesas)
        {
            data.mesasVazias.Add(new MesaVaziaDados
            {
                nome = mesa.gameObject.name,
                item = SerializarItem(mesa.itemAtual)
            });
        }

        Estante[] estantes = FindObjectsByType<Estante>(FindObjectsSortMode.None);
        Array.Sort(estantes, CompararPorNomeEPosicao);
        foreach (Estante est in estantes)
        {
            EstanteDados ed = new EstanteDados { nome = est.gameObject.name };
            foreach (IngredientBase p in est.PocoesGuardadas)
            {
                if (p != null) ed.pocoes.Add(p.potionType);
            }
            data.estantes.Add(ed);
        }

        Caldeirao[] caldeiroes = FindObjectsByType<Caldeirao>(FindObjectsSortMode.None);
        Array.Sort(caldeiroes, CompararPorNomeEPosicao);
        foreach (Caldeirao cald in caldeiroes)
        {
            CaldeiraoDados cd = new CaldeiraoDados
            {
                nome = cald.gameObject.name,
                fervendo = cald.estaFervendo,
                tempoDecorrido = cald.TempoDecorrido,
                potionPronta = cald.potionPronta,
                potionProntaTipo = cald.PotionProntaTipo
            };
            foreach (IngredientBase ing in cald.ingredientesDentro)
            {
                if (ing != null) cd.ingredientes.Add(SerializarItem(ing));
            }
            data.caldeiroes.Add(cd);
        }

        if (OrderManager.Instance != null)
        {
            data.totalPedidosCriados = OrderManager.Instance.TotalDePedidosCriados;
            foreach (Order o in OrderManager.Instance.pedidosAtivos)
            {
                if (o == null) continue;
                data.pedidos.Add(new PedidoDados
                {
                    tipo = o.tipo,
                    tempoTotal = o.tempoTotal,
                    tempoRestante = o.tempoRestante
                });
            }
        }

        PlayerPrefs.SetString(ObterChaveCena(), JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    private void CarregarSeExistir()
    {
        string key = ObterChaveCena();
        if (!PlayerPrefs.HasKey(key)) return;

        string json = PlayerPrefs.GetString(key, string.Empty);
        if (string.IsNullOrEmpty(json)) return;

        FaseSaveData data = JsonUtility.FromJson<FaseSaveData>(json);
        if (data == null) return;

        if (GameManager.Instance != null && data.tempoRestante > 0f)
            GameManager.Instance.tempoRestante = data.tempoRestante;

        if (ScoreManager.Instance != null)
            ScoreManager.Instance.DefinirEstado(data.pontuacao, data.pedidosEntregues, data.pedidosExpirados);

        Dictionary<IngredientKind, GameObject> prefabsIngrediente = new Dictionary<IngredientKind, GameObject>();
        GameObject prefabGarrafa = null;
        foreach (IngredientBox box in FindObjectsByType<IngredientBox>(FindObjectsSortMode.None))
        {
            if (box.ingredientPrefab == null) continue;
            IngredientBase ib = box.ingredientPrefab.GetComponent<IngredientBase>();
            if (ib == null) continue;

            if (ib.ehGarrafaVazia)
            {
                if (prefabGarrafa == null) prefabGarrafa = box.ingredientPrefab;
            }
            else if (!prefabsIngrediente.ContainsKey(ib.kind))
            {
                prefabsIngrediente[ib.kind] = box.ingredientPrefab;
            }
        }

        Caldeirao[] caldeiroes = FindObjectsByType<Caldeirao>(FindObjectsSortMode.None);
        Array.Sort(caldeiroes, CompararPorNomeEPosicao);

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.SetPositionAndRotation(data.playerPos, data.playerRot);
            if (cc != null) cc.enabled = true;

            IngredientBase itemMao = InstanciarItem(data.itemNaMao, prefabsIngrediente, prefabGarrafa, caldeiroes);
            if (itemMao != null)
                player.PickUpIngredient(itemMao);
        }

        StationBase[] estacoes = FindObjectsByType<StationBase>(FindObjectsSortMode.None);
        Array.Sort(estacoes, CompararPorNomeEPosicao);
        for (int i = 0; i < estacoes.Length && i < data.estacoes.Count; i++)
        {
            EstacaoDados ed = data.estacoes[i];
            IngredientBase item = InstanciarItem(ed.item, prefabsIngrediente, prefabGarrafa, caldeiroes);
            if (item != null)
                estacoes[i].RestaurarItem(item, ed.progresso, ed.tempoSegurando, ed.processando);
        }

        MesaVazia[] mesas = FindObjectsByType<MesaVazia>(FindObjectsSortMode.None);
        Array.Sort(mesas, CompararPorNomeEPosicao);
        for (int i = 0; i < mesas.Length && i < data.mesasVazias.Count; i++)
        {
            IngredientBase item = InstanciarItem(data.mesasVazias[i].item, prefabsIngrediente, prefabGarrafa, caldeiroes);
            if (item != null)
                mesas[i].RestaurarItem(item);
        }

        Estante[] estantes = FindObjectsByType<Estante>(FindObjectsSortMode.None);
        Array.Sort(estantes, CompararPorNomeEPosicao);
        for (int i = 0; i < estantes.Length && i < data.estantes.Count; i++)
        {
            foreach (PotionType tipo in data.estantes[i].pocoes)
            {
                IngredientBase pocao = InstanciarPocao(tipo, prefabGarrafa, caldeiroes);
                if (pocao != null)
                    estantes[i].RestaurarPocao(pocao);
            }
        }

        for (int i = 0; i < caldeiroes.Length && i < data.caldeiroes.Count; i++)
        {
            CaldeiraoDados cd = data.caldeiroes[i];
            List<IngredientBase> ings = new List<IngredientBase>();
            foreach (ItemDados id in cd.ingredientes)
            {
                IngredientBase ing = InstanciarItem(id, prefabsIngrediente, prefabGarrafa, caldeiroes);
                if (ing != null) ings.Add(ing);
            }
            caldeiroes[i].RestaurarEstado(ings, cd.fervendo, cd.tempoDecorrido, cd.potionPronta, cd.potionProntaTipo);
        }

        if (OrderManager.Instance != null && data.pedidos != null && data.pedidos.Count > 0)
        {
            List<Order> pedidosRestaurados = new List<Order>();
            foreach (PedidoDados pd in data.pedidos)
            {
                Order o = new Order(pd.tipo, pd.tempoTotal);
                o.tempoRestante = pd.tempoRestante;
                pedidosRestaurados.Add(o);
            }
            OrderManager.Instance.RestaurarPedidos(pedidosRestaurados, data.totalPedidosCriados);
        }
    }

    private static ItemDados SerializarItem(IngredientBase item)
    {
        if (item == null) return new ItemDados { existe = false };
        return new ItemDados
        {
            existe = true,
            kind = item.kind,
            processado = item.EstaProcessado,
            garrafaVazia = item.ehGarrafaVazia,
            engarrafada = item.estaEngarrafada,
            potionType = item.potionType
        };
    }

    private static IngredientBase InstanciarItem(
        ItemDados dados,
        Dictionary<IngredientKind, GameObject> prefabsIngrediente,
        GameObject prefabGarrafa,
        Caldeirao[] caldeiroes)
    {
        if (dados == null || !dados.existe) return null;

        if (dados.engarrafada && dados.potionType != PotionType.None)
            return InstanciarPocao(dados.potionType, prefabGarrafa, caldeiroes);

        if (dados.garrafaVazia)
        {
            if (prefabGarrafa == null) return null;
            return Instantiate(prefabGarrafa).GetComponent<IngredientBase>();
        }

        if (!prefabsIngrediente.TryGetValue(dados.kind, out GameObject prefab) || prefab == null)
            return null;

        IngredientBase inst = Instantiate(prefab).GetComponent<IngredientBase>();
        if (inst != null && dados.processado)
            inst.MarcarComoProcessado();

        return inst;
    }

    private static IngredientBase InstanciarPocao(PotionType tipo, GameObject prefabGarrafa, Caldeirao[] caldeiroes)
    {
        if (tipo == PotionType.None) return null;

        GameObject prefabPocao = null;
        if (caldeiroes != null)
        {
            foreach (Caldeirao c in caldeiroes)
            {
                if (c == null || c.potionPrefabs == null) continue;
                foreach (var entry in c.potionPrefabs)
                {
                    if (entry != null && entry.tipo == tipo && entry.prefab != null)
                    {
                        prefabPocao = entry.prefab;
                        break;
                    }
                }
                if (prefabPocao != null) break;
            }
        }

        if (prefabGarrafa != null)
        {
            IngredientBase garrafa = Instantiate(prefabGarrafa).GetComponent<IngredientBase>();
            if (garrafa != null && prefabPocao != null)
            {
                MeshFilter mf = prefabPocao.GetComponentInChildren<MeshFilter>();
                MeshRenderer mr = prefabPocao.GetComponentInChildren<MeshRenderer>();
                garrafa.PreencherComoPotion(
                    tipo,
                    mf != null ? mf.sharedMesh : null,
                    mr != null ? mr.sharedMaterial : null);
                return garrafa;
            }
        }

        if (prefabPocao != null)
        {
            IngredientBase direto = Instantiate(prefabPocao).GetComponent<IngredientBase>();
            if (direto != null)
            {
                direto.potionType = tipo;
                direto.estaEngarrafada = true;
                return direto;
            }
        }

        return null;
    }

    private static int CompararPorNomeEPosicao(Component a, Component b)
    {
        int cmp = string.CompareOrdinal(a.gameObject.name, b.gameObject.name);
        if (cmp != 0) return cmp;
        int xCmp = a.transform.position.x.CompareTo(b.transform.position.x);
        if (xCmp != 0) return xCmp;
        return a.transform.position.z.CompareTo(b.transform.position.z);
    }
}
