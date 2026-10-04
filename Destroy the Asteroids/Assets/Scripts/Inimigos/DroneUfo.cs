using UnityEngine;
using System.Linq;

public class DroneUfo : MonoBehaviour
{
    [Header("Pontos do caminho (Transforms)")]
    public Transform[] pontos;

    [Header("Auto-herdar pontos (para clones)")]
    [Tooltip("Se true, quando o clone nascer e estiver sem pontos, ele tenta herdar automaticamente.")]
    public bool autoHerdarPontos = true;

    [Tooltip("Nome do objeto na cena que contém os pontos como filhos (ex: 'Drone Caminho').")]
    public string nomeDoCaminhoNaCena = "Drone Caminho";

    [Header("Movimento")]
    public float velocidade = 5f;
    public float distanciaParaChegar = 0.2f;

    [Header("Rotação (opcional)")]
    public bool rotacionarParaDirecao = true;
    public float velocidadeRotacao = 8f;

    [Header("Regras de escolha")]
    public bool evitarRepetirMesmoPonto = true;

    [Tooltip("Evita escolher um novo ponto muito perto da posição atual do drone.")]
    public float distanciaMinimaNovoAlvo = 1f;

    [Tooltip("Número máximo de tentativas para achar um ponto melhor.")]
    public int maxTentativasEscolha = 10;

    // Intervalo (s) entre novas tentativas de herdar pontos quando o drone ainda está sem caminho
    private const float IntervaloNovaTentativaPontos = 1f;

    private int indiceAtual = -1;
    private Transform alvo;
    private float proximaTentativaPontos;

    // Cache global: se um Drone tiver pontos preenchidos, os clones usam.
    private static Transform[] pontosCache;

    // Com "Enter Play Mode" sem recarregar o domínio, os estáticos não são zerados sozinhos
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarEstaticos()
    {
        pontosCache = null;
    }

    private void Awake()
    {
        PrepararPontosSePrecisar();
    }

    private void OnEnable()
    {
        PrepararPontosSePrecisar();
    }

    private void Start()
    {
        if (pontos != null && pontos.Length > 0)
            EscolherNovoAlvo();
    }

    private void Update()
    {
        if (pontos == null || pontos.Length == 0)
        {
            // Se o caminho ainda não existia quando o drone nasceu, tenta de novo de tempos em tempos
            if (autoHerdarPontos && Time.time >= proximaTentativaPontos)
            {
                proximaTentativaPontos = Time.time + IntervaloNovaTentativaPontos;
                PrepararPontosSePrecisar();

                if (pontos != null && pontos.Length > 0)
                    EscolherNovoAlvo();
            }

            return;
        }

        if (alvo == null)
        {
            EscolherNovoAlvo();
            if (alvo == null) return;
        }

        Vector3 direcao = alvo.position - transform.position;
        float dist = direcao.magnitude;

        // Se chegou, escolhe outro alvo
        if (dist <= distanciaParaChegar)
        {
            EscolherNovoAlvo();

            if (alvo == null) return;

            direcao = alvo.position - transform.position;
            dist = direcao.magnitude;

            // Se ainda assim estiver colado no novo alvo, sai
            if (dist <= 0.0001f) return;
        }

        // Move sem passar do alvo
        transform.position = Vector3.MoveTowards(
            transform.position,
            alvo.position,
            velocidade * Time.deltaTime
        );

        if (rotacionarParaDirecao && direcao.sqrMagnitude > 0.0001f)
        {
            Quaternion rot = Quaternion.LookRotation(direcao.normalized, Vector3.up);
            float fator = Mathf.Clamp01(velocidadeRotacao * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, fator);
        }
    }

    // ====== IMPORTANTE: clones herdam pontos aqui ======
    private void PrepararPontosSePrecisar()
    {
        // Se este Drone já tem pontos válidos, salva no cache e pronto.
        if (TemPontosValidos(pontos))
        {
            pontosCache = pontos;
            return;
        }

        if (!autoHerdarPontos) return;

        // 1) Tenta usar cache
        if (TemPontosValidos(pontosCache))
        {
            pontos = pontosCache;
            return;
        }

        // 2) Tenta copiar de outro DroneUfo na cena que tenha pontos
        var outros = FindObjectsByType<DroneUfo>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        DroneUfo outro = null;

        for (int i = 0; i < outros.Length; i++)
        {
            if (outros[i] != this && TemPontosValidos(outros[i].pontos))
            {
                outro = outros[i];
                break;
            }
        }

        if (outro != null)
        {
            pontos = outro.pontos;
            pontosCache = pontos;
            return;
        }

        // 3) Tenta pegar do objeto "Drone Caminho" (filhos viram pontos)
        var caminho = GameObject.Find(nomeDoCaminhoNaCena);
        if (caminho != null)
        {
            var filhos = caminho.GetComponentsInChildren<Transform>(true)
                .Where(t => t != caminho.transform)
                .OrderBy(t => NomeParaNumero(t.name))
                .ToArray();

            if (TemPontosValidos(filhos))
            {
                pontos = filhos;
                pontosCache = pontos;
            }
        }
    }

    private bool TemPontosValidos(Transform[] arr)
    {
        if (arr == null || arr.Length == 0) return false;

        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] == null) return false;
        }

        return true;
    }

    private int NomeParaNumero(string nome)
    {
        int n;
        if (int.TryParse(nome, out n)) return n;
        return int.MaxValue;
    }

    private void EscolherNovoAlvo()
    {
        if (pontos == null || pontos.Length == 0) return;

        Transform melhorPonto = null;
        int melhorIndice = -1;

        int tentativas = Mathf.Max(1, maxTentativasEscolha);

        for (int tentativa = 0; tentativa < tentativas; tentativa++)
        {
            int novoIndice = Random.Range(0, pontos.Length);

            if (evitarRepetirMesmoPonto && pontos.Length > 1 && novoIndice == indiceAtual)
                continue;

            Transform candidato = pontos[novoIndice];
            if (candidato == null) continue;

            float distDoDrone = Vector3.Distance(transform.position, candidato.position);

            // tenta evitar pontos muito perto
            if (distDoDrone >= distanciaMinimaNovoAlvo)
            {
                melhorPonto = candidato;
                melhorIndice = novoIndice;
                break;
            }

            // guarda pelo menos alguma opção caso não ache uma ideal
            if (melhorPonto == null)
            {
                melhorPonto = candidato;
                melhorIndice = novoIndice;
            }
        }

        // Se todas as tentativas foram descartadas (sorteou sempre o mesmo ponto ou pontos nulos),
        // pega o primeiro ponto válido em vez de ficar sem alvo
        if (melhorPonto == null)
        {
            for (int i = 0; i < pontos.Length; i++)
            {
                if (pontos[i] == null) continue;
                if (evitarRepetirMesmoPonto && pontos.Length > 1 && i == indiceAtual) continue;

                melhorPonto = pontos[i];
                melhorIndice = i;
                break;
            }
        }

        if (melhorPonto != null)
        {
            indiceAtual = melhorIndice;
            alvo = melhorPonto;
        }
    }

    // Opcional: se você quiser setar via spawner também
    public void SetPontos(Transform[] novosPontos)
    {
        pontos = novosPontos;

        if (TemPontosValidos(pontos))
        {
            pontosCache = pontos;
            EscolherNovoAlvo();
        }
    }

    private void OnValidate()
    {
        velocidade = Mathf.Max(velocidade, 0f);
        distanciaParaChegar = Mathf.Max(distanciaParaChegar, 0.01f);
        velocidadeRotacao = Mathf.Max(velocidadeRotacao, 0f);
        distanciaMinimaNovoAlvo = Mathf.Max(distanciaMinimaNovoAlvo, 0f);
        maxTentativasEscolha = Mathf.Max(maxTentativasEscolha, 1);
    }
}