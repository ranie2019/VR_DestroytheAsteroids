using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BulletPersegue : MonoBehaviour
{
    [Header("Alvo")]
    [Tooltip("Tag do alvo que a bala deve perseguir.")]
    [SerializeField] private string tagAlvo = "Asteroid";

    [Header("Configura��es")]
    [Tooltip("Tempo m�ximo de vida da bala (se n�o colidir, ela se destr�i sozinha).")]
    [SerializeField] private float tempoDeVida = 5f;

    [Tooltip("Velocidade da bala (m/s).")]
    [SerializeField] private float velocidade = 10f;

    private const float IntervaloBusca = 0.25f;

    private Rigidbody rb;
    private Transform alvo;
    private bool destruida;
    private float proximaBusca;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        tempoDeVida = Mathf.Max(tempoDeVida, 0.1f);
        velocidade = Mathf.Max(velocidade, 0.01f);

        Destroy(gameObject, tempoDeVida);

        alvo = EncontrarAlvoMaisProximo();
        proximaBusca = Time.time + IntervaloBusca;
    }

    private void FixedUpdate()
    {
        if (alvo == null && Time.time >= proximaBusca)
        {
            proximaBusca = Time.time + IntervaloBusca;
            alvo = EncontrarAlvoMaisProximo();
        }

        if (alvo == null)
        {
            rb.linearVelocity = transform.forward * velocidade;
            return;
        }

        Vector3 direcao = (alvo.position - transform.position).normalized;

        if (direcao.sqrMagnitude < 0.0001f)
            return;

        rb.linearVelocity = direcao * velocidade;
        rb.MoveRotation(Quaternion.LookRotation(direcao, Vector3.up));
    }

    private Transform EncontrarAlvoMaisProximo()
        => AsteroidHit.EncontrarAlvo(tagAlvo, transform.position);

    private void OnTriggerEnter(Collider other)
    {
        Impactar(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        Impactar(collision.gameObject);
    }

    // Trigger e colis�o usam a mesma l�gica; a flag evita processar duas vezes
    private void Impactar(GameObject outro)
    {
        if (destruida) return;
        if (outro == gameObject) return;

        destruida = true;

        // Se for o alvo: destr�i alvo + bala
        if (outro.CompareTag(tagAlvo))
        {
            AsteroidHit.DestruirAlvo(outro);
        }

        // Qualquer colis�o: bala se destr�i
        Destroy(gameObject);
    }
}