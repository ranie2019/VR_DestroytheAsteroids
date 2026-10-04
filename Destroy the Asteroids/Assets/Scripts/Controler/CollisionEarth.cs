using UnityEngine;

public class CollisionEarth : MonoBehaviour
{
    [Header("Área de Atração")]
    [Tooltip("Raio da área de atração em que a Terra atrai os asteroides.")]
    [SerializeField] private float attractionRadius = 10f;

    [Header("Força de Atração")]
    [Tooltip("A força com que a Terra atrai os asteroides.")]
    [SerializeField] private float attractionForce = 5f;

    [Header("Multiplicador de Gravidade")]
    [Tooltip("Multiplicador para ajustar a força de atração simulando gravidade.")]
    [SerializeField] private float gravityMultiplier = 1f;

    [Header("Suavização da Atração")]
    [Tooltip("Valor para suavizar a velocidade de atração dos asteroides.")]
    [SerializeField] private float attractionSmoothing = 0.5f;

    [Header("Velocidade Máxima")]
    [Tooltip("Limite máximo de velocidade que os asteroides podem alcançar.")]
    [SerializeField] private float maxSpeed = 10f;

    [Header("Tag")]
    [SerializeField] private string asteroidTag = "Asteroid";

    // Evita divisão por (quase) zero quando o asteroide está em cima da Terra
    private const float DistanciaMinima = 0.1f;

    // Buffer reutilizado a cada passo de física (sem alocar memória)
    private readonly Collider[] colisoes = new Collider[256];

    // Física no FixedUpdate (antes rodava no Update, atrelado ao framerate)
    private void FixedUpdate()
    {
        AttractAsteroids();
    }

    private void AttractAsteroids()
    {
        int quantidade = Physics.OverlapSphereNonAlloc(transform.position, attractionRadius, colisoes);

        // Fator de suavização limitado a 0..1 para nunca "ultrapassar" a velocidade alvo
        float suavizacao = Mathf.Clamp01(attractionSmoothing * Time.fixedDeltaTime);

        for (int i = 0; i < quantidade; i++)
        {
            Collider col = colisoes[i];

            if (col == null || !col.CompareTag(asteroidTag))
                continue;

            if (!col.TryGetComponent(out Rigidbody asteroidRigidbody) || asteroidRigidbody.isKinematic)
                continue;

            // Calcula a direção e aplica a força de atração
            Vector3 paraTerra = transform.position - col.transform.position;
            float distanciaReal = paraTerra.magnitude;
            Vector3 directionToEarth = distanciaReal > 0.0001f ? paraTerra / distanciaReal : Vector3.zero;
            float distanceToEarth = Mathf.Max(distanciaReal, DistanciaMinima);

            // Escalona a força com a distância para simular gravidade
            float scaledForce = attractionForce / (distanceToEarth * distanceToEarth) * gravityMultiplier;

            Vector3 velocidadeAlvo = directionToEarth * scaledForce;
            Vector3 novaVelocidade = Vector3.Lerp(asteroidRigidbody.linearVelocity, velocidadeAlvo, suavizacao);

            // Limita a velocidade do asteroide
            asteroidRigidbody.linearVelocity = Vector3.ClampMagnitude(novaVelocidade, maxSpeed);
        }
    }

    private void OnValidate()
    {
        attractionRadius = Mathf.Max(attractionRadius, 0f);
        attractionForce = Mathf.Max(attractionForce, 0f);
        gravityMultiplier = Mathf.Max(gravityMultiplier, 0f);
        attractionSmoothing = Mathf.Max(attractionSmoothing, 0f);
        maxSpeed = Mathf.Max(maxSpeed, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        // Desenha uma esfera na área de atração para visualização no editor
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, attractionRadius);
    }
}