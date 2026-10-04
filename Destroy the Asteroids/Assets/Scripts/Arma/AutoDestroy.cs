using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class AutoDestroy : MonoBehaviour
{
    [Header("Tempo de Vida do Objeto (em segundos)")]
    public float lifeTime = 5.0f;

    [Header("Velocidade da Bala")]
    public float velocidade = 2000f;

    private Rigidbody rb;
    private Vector3 direcaoInicial;
    private bool direcaoDefinida = false;
    private bool destruida = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Evita rotação aleatória causada pela física
        rb.freezeRotation = true;

        // Bala muito rápida: evita atravessar colliders (tunneling)
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    private void Start()
    {
        // Se ninguém definiu a direção, usa fallback (segurança)
        if (!direcaoDefinida)
        {
            direcaoInicial = transform.forward;
        }

        AplicarVelocidade();

        Destroy(gameObject, lifeTime);
    }

    public void DefinirDirecao(Vector3 direcao)
    {
        if (direcao.sqrMagnitude < 0.0001f)
            return;

        direcaoInicial = direcao.normalized;
        direcaoDefinida = true;
    }

    private void AplicarVelocidade()
    {
        // Garante que não tem lixo de física
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Aplica velocidade correta
        rb.linearVelocity = direcaoInicial * velocidade;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (destruida) return;
        destruida = true;

        Destroy(gameObject);
    }
}