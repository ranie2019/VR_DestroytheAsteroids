using System.Collections.Generic;
using UnityEngine;

public class BuracoNegro : MonoBehaviour
{
    [Header("Configuração de Áudio")]
    [Tooltip("Áudio reproduzido ao colidir com um asteroide.")]
    [SerializeField] private AudioClip collisionSound;

    [Header("Tempo de Vida")]
    [Tooltip("Tempo em segundos antes que o objeto seja destruído.")]
    [SerializeField] private float lifeTime = 10f;

    [Header("Configuração de Movimento")]
    [Tooltip("Direção do movimento do objeto.")]
    [SerializeField] private Vector3 movementDirection = Vector3.forward;
    [Tooltip("Velocidade de movimento do objeto.")]
    [SerializeField] private float movementSpeed = 5f;

    [Header("Configuração de Atração")]
    [Tooltip("Raio de atração do buraco negro.")]
    [SerializeField] private float attractionRadius = 10f;
    [Tooltip("Aceleração (m/s²) aplicada nos asteroides em direção ao centro.")]
    [SerializeField] private float attractionForce = 50f;

    private const float IntervaloBuscaAtracao = 0.2f;

    private PontoController gameController;
    private AudioSource audioSource;

    // Asteroides dentro do raio (atualizado a cada 0.2s); a força é aplicada no FixedUpdate
    private readonly List<Rigidbody> asteroidesAtraidos = new List<Rigidbody>();

    private void Start()
    {
        gameController = FindFirstObjectByType<PontoController>();
        if (gameController == null)
        {
            Debug.LogError("GameController não encontrado! Certifique-se de que há um GameController na cena.", this);
        }

        // Obs.: "??" não funciona corretamente com objetos Unity, por isso TryGetComponent
        if (!TryGetComponent(out audioSource))
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        Destroy(gameObject, lifeTime);

        // Busca de asteroides com intervalo otimizado
        InvokeRepeating(nameof(AttractAsteroids), 0f, IntervaloBuscaAtracao);
    }

    private void Update()
    {
        MoveObject();
    }

    private void FixedUpdate()
    {
        AplicarAtracao();
    }

    private void MoveObject()
    {
        transform.Translate(movementDirection * movementSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Asteroid"))
        {
            DestroyAsteroid(other.gameObject);
        }
    }

    private void DestroyAsteroid(GameObject asteroid)
    {
        if (asteroid != null)
        {
            PlayCollisionSound();

            if (gameController != null)
                gameController.UpdatePlayerScore(50);

            Destroy(asteroid);
        }
    }

    private void PlayCollisionSound()
    {
        if (audioSource != null && collisionSound != null)
        {
            audioSource.PlayOneShot(collisionSound);
        }
    }

    // Atualiza a lista de asteroides ao alcance (chamado via InvokeRepeating)
    private void AttractAsteroids()
    {
        asteroidesAtraidos.Clear();

        Collider[] colliders = Physics.OverlapSphere(transform.position, attractionRadius);

        foreach (Collider col in colliders)
        {
            if (col.CompareTag("Asteroid") && col.TryGetComponent(out Rigidbody asteroidRigidbody))
            {
                asteroidesAtraidos.Add(asteroidRigidbody);
            }
        }
    }

    // Força aplicada a cada passo de física. Antes ela era multiplicada por Time.deltaTime
    // e aplicada só a cada 0.2s, o que tornava a atração praticamente nula.
    private void AplicarAtracao()
    {
        for (int i = 0; i < asteroidesAtraidos.Count; i++)
        {
            Rigidbody asteroide = asteroidesAtraidos[i];

            // Asteroide destruído desde a última busca
            if (asteroide == null) continue;

            Vector3 directionToCenter = (transform.position - asteroide.position).normalized;
            asteroide.AddForce(directionToCenter * attractionForce, ForceMode.Acceleration);
        }
    }

    private void OnValidate()
    {
        lifeTime = Mathf.Max(0.1f, lifeTime);
        movementSpeed = Mathf.Max(0f, movementSpeed);
        attractionRadius = Mathf.Max(0f, attractionRadius);
        attractionForce = Mathf.Max(0f, attractionForce);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0, 0, 1, 0.3f); // Azul transparente
        Gizmos.DrawSphere(transform.position, attractionRadius);
    }
}