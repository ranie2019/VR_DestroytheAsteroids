using UnityEngine;

public class BulletExplosao : MonoBehaviour
{
    [Header("Configura��es de Persegui��o")]
    [Tooltip("Velocidade da bala enquanto persegue o alvo.")]
    [SerializeField] private float velocidade = 20f;

    [Tooltip("Tag do alvo que ser� perseguido.")]
    [SerializeField] private string tagAlvo = "Asteroid";

    [Header("Configura��es de Explos�o")]
    [Tooltip("Prefab dos fragmentos gerados na explos�o.")]
    [SerializeField] private GameObject prefabFragmento;

    [Tooltip("N�mero de fragmentos gerados na explos�o.")]
    [SerializeField] private int quantidadeFragmentos = 5;

    [Tooltip("For�a aplicada aos fragmentos ao serem criados.")]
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

        // Com Rigidbody din�mico, move por f�sica (colis�o confi�vel).
        // Sem Rigidbody (ou kinematic), mant�m o movimento original por transform.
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
        // Encontra o alvo mais pr�ximo com a tag especificada
        alvo = EncontrarAlvoMaisProximo();
        proximaBusca = Time.time + IntervaloBusca;

        // Destr�i a bala ap�s o tempo de vida
        Destroy(gameObject, tempoDeVida);
    }

    private void Update()
    {
        if (usaFisica) return;

        if (alvo == null)
        {
            // Caso o alvo seja destru�do, tenta encontrar outro (com intervalo)
            BuscarNovoAlvoSeNecessario();
            return;
        }

        // Movimento por transform (fallback sem f�sica)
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

        // Verifica se a bala colidiu com um alvo v�lido
        if (collision.gameObject.CompareTag(tagAlvo))
        {
            explodiu = true;

            AsteroidHit.DestruirAlvo(collision.gameObject);
            Explodir();

            Destroy(gameObject);
        }
    }

    private void Explodir()
    {
        if (prefabFragmento == null)
        {
            Debug.LogWarning("[BulletExplosao] prefabFragmento n�o foi atribu�do; a explos�o n�o gerou fragmentos.", this);
            return;
        }

        for (int i = 0; i < quantidadeFragmentos; i++)
        {
            // Cria um fragmento no local da explos�o
            GameObject fragmento = Instantiate(prefabFragmento, transform.position, Quaternion.identity);

            // Nome �nico para depura��o
            fragmento.name = $"Fragmento_{i + 1}";

            // Adiciona uma for�a aleat�ria ao fragmento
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
        => AsteroidHit.EncontrarAlvo(tagAlvo, transform.position);
}