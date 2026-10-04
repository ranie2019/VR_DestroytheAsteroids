using UnityEngine;

public class BulletExplosao : MonoBehaviour
{
    [Header("Configurações de Perseguição")]
    [Tooltip("Velocidade da bala enquanto persegue o alvo.")]
    [SerializeField] private float velocidade = 20f;

    [Tooltip("Tag do alvo que será perseguido.")]
    [SerializeField] private string tagAlvo = "Asteroid";

    [Header("Configurações de Explosão")]
    [Tooltip("Prefab dos fragmentos gerados na explosão.")]
    [SerializeField] private GameObject prefabFragmento;

    [Tooltip("Número de fragmentos gerados na explosão.")]
    [SerializeField] private int quantidadeFragmentos = 5;

    [Tooltip("Força aplicada aos fragmentos ao serem criados.")]
    [SerializeField] private float forcaFragmentos = 5f;

    [Tooltip("Tempo de vida da bala em segundos.")]
    [SerializeField] private float tempoDeVida = 5f;

    private const float IntervaloBusca = 0.25f;

    private Transform alvo;
    private Rigidbody rb;
    private bool usaFisica;
    private bool explodiu;
    private float proximaBusca;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Com Rigidbody dinâmico, move por física (colisão confiável).
        // Sem Rigidbody (ou kinematic), mantém o movimento original por transform.
        usaFisica = rb != null && !rb.isKinematic;

        if (rb != null)
        {
            rb.useGravity = false;
            rb.collisionDetectionMode = usaFisica
                ? CollisionDetectionMode.ContinuousDynamic
                : rb.collisionDetectionMode;
        }
    }

    private void Start()
    {
        // Encontra o alvo mais próximo com a tag especificada
        alvo = EncontrarAlvoMaisProximo();

        // Destrói a bala após o tempo de vida
        Destroy(gameObject, tempoDeVida);
    }

    private void Update()
    {
        if (alvo == null)
        {
            // Caso o alvo seja destruído, tenta encontrar outro (com intervalo)
            BuscarNovoAlvoSeNecessario();
            return;
        }

        if (usaFisica) return;

        // Movimento por transform (fallback sem física)
        Vector3 direcao = (alvo.position - transform.position).normalized;
        transform.position += direcao * velocidade * Time.deltaTime;
        transform.LookAt(alvo);
    }

    private void FixedUpdate()
    {
        if (!usaFisica) return;

        if (alvo == null)
        {
            BuscarNovoAlvoSeNecessario();
            return;
        }

        Vector3 direcao = (alvo.position - transform.position).normalized;
        rb.linearVelocity = direcao * velocidade;

        if (direcao.sqrMagnitude > 0.0001f)
            rb.MoveRotation(Quaternion.LookRotation(direcao, Vector3.up));
    }

    private void BuscarNovoAlvoSeNecessario()
    {
        if (Time.time < proximaBusca) return;

        proximaBusca = Time.time + IntervaloBusca;
        alvo = EncontrarAlvoMaisProximo();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (explodiu) return;

        // Verifica se a bala colidiu com um alvo válido
        if (collision.gameObject.CompareTag(tagAlvo))
        {
            explodiu = true;

            Explodir();

            Destroy(gameObject);
        }
    }

    private void Explodir()
    {
        if (prefabFragmento == null)
        {
            Debug.LogWarning("[BulletExplosao] prefabFragmento não foi atribuído; a explosão não gerou fragmentos.", this);
            return;
        }

        for (int i = 0; i < quantidadeFragmentos; i++)
        {
            // Cria um fragmento no local da explosão
            GameObject fragmento = Instantiate(prefabFragmento, transform.position, Quaternion.identity);

            // Nome único para depuração
            fragmento.name = $"Fragmento_{i + 1}";

            // Adiciona uma força aleatória ao fragmento
            if (fragmento.TryGetComponent(out Rigidbody fragRb))
            {
                Vector3 direcaoAleatoria = Random.onUnitSphere;
                fragRb.AddForce(direcaoAleatoria * forcaFragmentos, ForceMode.Impulse);
            }

            // Tempo de vida dos fragmentos para evitar excesso na cena
            Destroy(fragmento, 5f);
        }
    }

    private Transform EncontrarAlvoMaisProximo()
    {
        GameObject[] alvos = GameObject.FindGameObjectsWithTag(tagAlvo);
        Transform alvoMaisProximo = null;
        float menorDistSqr = float.MaxValue;
        Vector3 pos = transform.position;

        foreach (GameObject obj in alvos)
        {
            if (obj == null || !obj.activeInHierarchy) continue;

            float distSqr = (obj.transform.position - pos).sqrMagnitude;
            if (distSqr < menorDistSqr)
            {
                menorDistSqr = distSqr;
                alvoMaisProximo = obj.transform;
            }
        }

        return alvoMaisProximo;
    }
}