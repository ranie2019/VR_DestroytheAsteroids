using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class AsteroidMovement : MonoBehaviour
{
    [Header("Control the speed of the Asteroid")]
    [Tooltip("Initial speed of the asteroid.")]
    public float initialSpeed = 1f;

    [Tooltip("Maximum speed of the asteroid.")]
    public float maxSpeed = 10f;

    [Tooltip("Rate at which the speed increases.")]
    public float speedIncreaseRate = 0.5f;

    [Header("Control the rotational speed")]
    [Tooltip("Minimum rotational speed.")]
    public float rotationalSpeedMin = 5f;

    [Tooltip("Maximum rotational speed.")]
    public float rotationalSpeedMax = 15f;

    [Header("Movement Direction")]
    [Tooltip("Direction in which the asteroid moves.")]
    public Vector3 movementDirection = Vector3.back;

    private float multiplicadorDeVelocidade = 1f;
    public void AjustarDificuldade(float multiplicador) => multiplicadorDeVelocidade = Mathf.Max(1f, multiplicador);

    private float rotationalSpeed;
    private float asteroidSpeed;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Configura��o recomendada para objeto espacial (feita cedo, antes de qualquer simula��o)
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearDamping = 0f;
        rb.angularDamping = 0f;
    }

    private void Start()
    {
        // A velocidade inicial nunca passa da m�xima (antes era cortada no primeiro FixedUpdate)
        asteroidSpeed = Mathf.Clamp(initialSpeed, 0f, Mathf.Max(maxSpeed, 0f));

        transform.rotation = Random.rotation;

        rotationalSpeed = Random.Range(rotationalSpeedMin, rotationalSpeedMax);

        if (movementDirection.sqrMagnitude <= 0.0001f)
            movementDirection = Vector3.back;

        movementDirection = movementDirection.normalized;

        // Velocidade inicial
        rb.linearVelocity = movementDirection * (asteroidSpeed * multiplicadorDeVelocidade);
    }

    private void FixedUpdate()
    {
        if (rb.isKinematic) return;

        asteroidSpeed = Mathf.Clamp(
            asteroidSpeed + speedIncreaseRate * Time.fixedDeltaTime,
            0f,
            maxSpeed
        );

        Vector3 direcaoAtual = rb.linearVelocity.sqrMagnitude > 0.0001f
            ? rb.linearVelocity.normalized
            : movementDirection;

        rb.linearVelocity = direcaoAtual * (asteroidSpeed * multiplicadorDeVelocidade);

        // Mesma rota��o de antes (eixo local (1,1,1) a rotationalSpeed graus/s por eixo),
        // mas feita pela f�sica em vez de transform.Rotate, o que evita jitter e colis�es inconsistentes.
        rb.angularVelocity = (rb.rotation * Vector3.one) * (rotationalSpeed * Mathf.Deg2Rad);
    }

    private void OnValidate()
    {
        initialSpeed = Mathf.Max(initialSpeed, 0f);
        maxSpeed = Mathf.Max(maxSpeed, 0f);
        rotationalSpeedMin = Mathf.Max(rotationalSpeedMin, 0f);
        rotationalSpeedMax = Mathf.Max(rotationalSpeedMax, rotationalSpeedMin);
    }
}