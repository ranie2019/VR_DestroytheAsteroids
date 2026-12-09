using UnityEngine;
using System.Collections;

public class Inativo : MonoBehaviour
{
    [Header("Configura��es de Inatividade")]
    [Tooltip("Tempo de inatividade antes da ativa��o.")]
    [SerializeField] private float tempoDeInatividade = 5f;

    [Header("Travamento absoluto")]
    [Tooltip("Enquanto o jogo n�o come�ar, trava totalmente posi��o e rota��o.")]
    [SerializeField] private bool travarTransformTotalmente = true;

    [Tooltip("Se true, trava tamb�m o Rigidbody enquanto estiver inativo.")]
    [SerializeField] private bool travarRigidbody = true;

    [Header("Filhos")]
    [Tooltip("Se true, ao ativar s� reativa os filhos que estavam ativos no in�cio. Se false, reativa todos (comportamento antigo).")]
    [SerializeField] private bool restaurarEstadoOriginalDosFilhos = true;

    private bool jogoFinalizado = false;
    private bool jogoIniciado = false;
    private float spawnTimer;
    private bool contagemEmAndamento = false;
    private Coroutine contagemCoroutine;

    private MeshRenderer meshRenderer;
    private BoxCollider boxCollider;
    private Canvas canvasFilho;
    private Transform[] filhos;
    private bool[] estadoOriginalFilhos;

    [Header("Configura��o de �udio")]
    [Tooltip("�udio reproduzido quando o tempo de inatividade chega a zero.")]
    [SerializeField] private AudioClip ativacaoSound;
    private AudioSource audioSource;

    private Rigidbody rb;

    private Vector3 posicaoInicial;
    private Quaternion rotacaoInicial;

    private RigidbodyConstraints rbConstraintsOriginais;
    private bool rbKinematicOriginal;

    private void Awake()
    {
        InicializarComponentes();
        bool exibirNaveEmEspera = TryGetComponent(out NaveMae naveMae) && naveMae.PrepararPosicaoDeEspera();

        posicaoInicial = transform.position;
        rotacaoInicial = transform.rotation;

        if (rb != null)
        {
            rbConstraintsOriginais = rb.constraints;
            rbKinematicOriginal = rb.isKinematic;
        }

        if (!exibirNaveEmEspera)
            DesativarObjetos();
        else if (boxCollider != null)
            boxCollider.enabled = false;

        AplicarTravamentoTotal();
    }

    private void OnDisable()
    {
        // Corrotinas param quando o objeto � desativado; sem isso a contagem ficaria "presa"
        PararContagem();
    }

    private void InicializarComponentes()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        boxCollider = GetComponent<BoxCollider>();
        canvasFilho = GetComponentInChildren<Canvas>(true);

        if (!TryGetComponent(out audioSource))
            audioSource = gameObject.AddComponent<AudioSource>();

        rb = GetComponent<Rigidbody>();

        filhos = GetComponentsInChildren<Transform>(true);

        // Guarda o estado original ANTES de desativar
        estadoOriginalFilhos = new bool[filhos.Length];
        for (int i = 0; i < filhos.Length; i++)
            estadoOriginalFilhos[i] = filhos[i].gameObject.activeSelf;
    }

    private void DesativarObjetos()
    {
        if (meshRenderer != null) meshRenderer.enabled = false;
        if (boxCollider != null) boxCollider.enabled = false;
        if (canvasFilho != null) canvasFilho.enabled = false;

        for (int i = 0; i < filhos.Length; i++)
        {
            if (filhos[i] != transform)
                filhos[i].gameObject.SetActive(false);
        }
    }

    private void AtivarObjetos()
    {
        if (meshRenderer != null) meshRenderer.enabled = true;
        if (boxCollider != null) boxCollider.enabled = true;
        if (canvasFilho != null) canvasFilho.enabled = true;

        for (int i = 0; i < filhos.Length; i++)
        {
            if (filhos[i] == transform) continue;

            bool ativar = restaurarEstadoOriginalDosFilhos ? estadoOriginalFilhos[i] : true;
            filhos[i].gameObject.SetActive(ativar);
        }

        LiberarTravamentoTotal();
        PlayActivationSound();
    }

    private void AplicarTravamentoTotal()
    {
        jogoIniciado = false;

        if (travarTransformTotalmente)
        {
            transform.position = posicaoInicial;
            transform.rotation = rotacaoInicial;
        }

        if (rb != null && travarRigidbody)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.isKinematic = true;
            rb.constraints = RigidbodyConstraints.FreezeAll;
        }
    }

    private void LiberarTravamentoTotal()
    {
        jogoIniciado = true;

        if (rb != null && travarRigidbody)
        {
            rb.isKinematic = rbKinematicOriginal;
            rb.constraints = rbConstraintsOriginais;

            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    private void LateUpdate()
    {
        if (!jogoIniciado && travarTransformTotalmente)
        {
            transform.position = posicaoInicial;
            transform.rotation = rotacaoInicial;
        }
    }

    public void Configurar(float tempo)
    {
        tempoDeInatividade = tempo;
    }

    public void IniciarContagem()
    {
        if (!gameObject.activeInHierarchy || jogoFinalizado || contagemEmAndamento)
            return;

        contagemEmAndamento = true;
        spawnTimer = tempoDeInatividade;
        contagemCoroutine = StartCoroutine(ContagemRegressiva());
    }

    private void PararContagem()
    {
        if (contagemCoroutine != null)
        {
            StopCoroutine(contagemCoroutine);
            contagemCoroutine = null;
        }

        contagemEmAndamento = false;
    }

    private IEnumerator ContagemRegressiva()
    {
        while (spawnTimer > 0 && !jogoFinalizado)
        {
            spawnTimer -= Time.deltaTime;
            yield return null;
        }

        if (!jogoFinalizado)
        {
            AtivarObjetos();
        }

        contagemEmAndamento = false;
        contagemCoroutine = null;
    }

    private void PlayActivationSound()
    {
        if (audioSource != null && ativacaoSound != null)
        {
            audioSource.PlayOneShot(ativacaoSound);
        }
    }

    public void NotificarInicioDoJogo()
    {
        if (TryGetComponent(out NaveMae naveMae)) naveMae.ResetarOndasDeDrones();

        jogoFinalizado = false;
        IniciarContagem();
    }

    public void CongelarTempoDeInatividade()
    {
        if (TryGetComponent(out NaveMae naveMae)) naveMae.PararLiberacaoDeDrones();

        jogoFinalizado = true;
        PararContagem();
        AplicarTravamentoTotal();
    }

    public void ReiniciarTempoDeInatividade()
    {
        jogoFinalizado = false;
        PararContagem();
        AplicarTravamentoTotal();
        IniciarContagem();
    }

    public void GameOverStart()
    {
        jogoFinalizado = false;
        PararContagem();
        AplicarTravamentoTotal();
        IniciarContagem();
    }
}