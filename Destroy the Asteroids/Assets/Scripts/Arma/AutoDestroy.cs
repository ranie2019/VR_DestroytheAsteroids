using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class AutoDestroy : MonoBehaviour
{
    [Header("Tempo de Vida do Objeto (em segundos)")]
    public float lifeTime = 5.0f;

    [Header("Velocidade da Bala")]
    public float velocidade = 2000f;
    [SerializeField] private bool manterTrajetoriaReta;

    private Rigidbody rb;
    private PontoController rodadaVinculada;
    private int versaoDaRodada;
    private Vector3 direcaoInicial;
    private bool direcaoDefinida = false;
    private bool destruida = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Evita rota��o aleat�ria causada pela f�sica
        rb.freezeRotation = true;

        // Bala muito r�pida: evita atravessar colliders (tunneling)
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        if (manterTrajetoriaReta)
        {
            rb.useGravity = false;
            rb.linearDamping = 0f;
            rb.maxLinearVelocity = Mathf.Max(rb.maxLinearVelocity, velocidade);
        }
    }

    private void Start()
    {
        // Se ningu�m definiu a dire��o, usa fallback (seguran�a)
        if (!direcaoDefinida)
        {
            direcaoInicial = transform.forward;
        }

        AplicarVelocidade();

        Destroy(gameObject, lifeTime);
    }

    public void VincularARodada(PontoController rodada)
    {
        rodadaVinculada = rodada;
        versaoDaRodada = rodada.VersaoDaRodada;
    }

    private void FixedUpdate()
    {
        if (rodadaVinculada != null && (rodadaVinculada.RodadaEncerrada || rodadaVinculada.VersaoDaRodada != versaoDaRodada))
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }
        if (manterTrajetoriaReta && !destruida)
            rb.linearVelocity = direcaoInicial * velocidade;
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
        // Garante que n�o tem lixo de f�sica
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