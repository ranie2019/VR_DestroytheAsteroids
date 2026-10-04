using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BulletPersegue : MonoBehaviour
{
    [Header("Alvo")]
    [Tooltip("Tag do alvo que a bala deve perseguir.")]
    [SerializeField] private string tagAlvo = "Asteroid";

    [Header("Configurações")]
    [Tooltip("Tempo máximo de vida da bala (se não colidir, ela se destrói sozinha).")]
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
    {
        GameObject[] alvos = GameObject.FindGameObjectsWithTag(tagAlvo);

        Transform melhor = null;
        float menorDistSqr = float.MaxValue;
        Vector3 pos = transform.position;

        foreach (var obj in alvos)
        {
            if (!obj || !obj.activeInHierarchy) continue;

            float distSqr = (obj.transform.position - pos).sqrMagnitude;
            if (distSqr < menorDistSqr)
            {
                menorDistSqr = distSqr;
                melhor = obj.transform;
            }
        }

        return melhor;
    }

    private void OnTriggerEnter(Collider other)
    {
        Impactar(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        Impactar(collision.gameObject);
    }

    // Trigger e colisão usam a mesma lógica; a flag evita processar duas vezes
    private void Impactar(GameObject outro)
    {
        if (destruida) return;
        if (outro == gameObject) return;

        destruida = true;

        // Se for o alvo: destrói alvo + bala
        if (outro.CompareTag(tagAlvo))
        {
            Destroy(outro);
        }

        // Qualquer colisão: bala se destrói
        Destroy(gameObject);
    }
}