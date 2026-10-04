using UnityEngine;
using System.Collections;

public class TorrentControl : MonoBehaviour
{
    [Header("Detecção do Alvo")]
    [Tooltip("Tag dos alvos que a torreta pode detectar e atacar.")]
    [SerializeField] private string tagAlvo = "Asteroid";

    [Tooltip("Alcance máximo da torreta.")]
    [SerializeField] private float alcance = 50f;

    [Tooltip("Intervalo (segundos) para procurar o alvo novamente (evita custo todo frame).")]
    [SerializeField] private float intervaloBuscaAlvo = 0.25f;

    [Header("Partes da Torreta")]
    [Tooltip("Base que gira no eixo Y.")]
    [SerializeField] private Transform baseY;

    [Tooltip("Cabeça/cano que gira no eixo X.")]
    [SerializeField] private Transform cabecaX;

    [Tooltip("Pontos de disparo (múltiplos canos).")]
    [SerializeField] private Transform[] pontosDisparo;

    [Header("Disparo")]
    [Tooltip("Prefab do projétil.")]
    [SerializeField] private GameObject projetilPrefab;

    [Tooltip("Tiros por segundo.")]
    [SerializeField] private float taxaDisparo = 5f;

    [Tooltip("Velocidade do projétil (m/s).")]
    [SerializeField] private float velocidadeProjetil = 25f;

    [Tooltip("Segundos até destruir cada projétil. 0 = não destrói (o prefab cuida disso, como antes).")]
    [SerializeField] private float tempoDeVidaProjetil = 0f;

    [Tooltip("Velocidade de rotação da base (graus/s).")]
    [SerializeField] private float velocidadeRotacaoBase = 180f;

    [Tooltip("Velocidade de rotação da cabeça (graus/s).")]
    [SerializeField] private float velocidadeRotacaoCabeca = 180f;

    [Header("Animação")]
    [Tooltip("Tempo (s) que a animação de disparo fica ligada a cada tiro.")]
    [SerializeField] private float duracaoAnimDisparo = 0.15f;

    [Header("Áudio")]
    [SerializeField] private AudioClip laserSFX;

    private AudioSource audioSource;
    private TurrentAnimator anim;
    private Coroutine rotinaAnim;

    private Transform alvoAtual;
    private bool tinhaAlvo;
    private bool avisouTagInexistente;
    private int indicePonto = 0;
    private float proximoDisparoEm = 0f;
    private float proximaBuscaEm = 0f;

    private void Awake()
    {
        // Não usar "?? AddComponent": o operador ?? ignora o "null falso" do Unity no Editor
        if (!TryGetComponent(out audioSource))
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;

        anim = GetComponentInChildren<TurrentAnimator>();

        // Escalona a primeira busca para várias torretas não procurarem todas no mesmo frame
        proximaBuscaEm = Time.time + Random.Range(0f, Mathf.Max(0f, intervaloBuscaAlvo));
    }

    private void OnDisable()
    {
        // Se a torreta for desligada no meio da animação, a coroutine morre e o laser ficaria ligado
        rotinaAnim = null;
        if (anim != null) anim.DeactivateFireAnimation();
    }

    private void Update()
    {
        // Alvo destruído, desativado ou fora do alcance: solta e procura outro já, sem esperar o intervalo
        if (tinhaAlvo && (alvoAtual == null || !AlvoValido(alvoAtual)))
        {
            alvoAtual = null;
            tinhaAlvo = false;
            proximaBuscaEm = 0f;
        }

        // Buscar alvo em intervalos (evita custo todo frame)
        if (Time.time >= proximaBuscaEm)
        {
            proximaBuscaEm = Time.time + intervaloBuscaAlvo;
            alvoAtual = EncontrarAlvoMaisProximo();
            tinhaAlvo = alvoAtual != null;
        }

        // Se tem alvo, mirar e atirar
        if (alvoAtual != null)
        {
            MirarNoAlvo(alvoAtual);

            if (Time.time >= proximoDisparoEm)
            {
                proximoDisparoEm = Time.time + (1f / Mathf.Max(0.01f, taxaDisparo));
                Disparar();
            }
        }
    }

    private bool AlvoValido(Transform alvo)
    {
        if (!alvo.gameObject.activeInHierarchy) return false;

        return (alvo.position - transform.position).sqrMagnitude <= alcance * alcance;
    }

    private Transform EncontrarAlvoMaisProximo()
    {
        GameObject[] alvos;

        try
        {
            alvos = GameObject.FindGameObjectsWithTag(tagAlvo);
        }
        catch (UnityException)
        {
            // Tag não existe no projeto: avisa uma vez só em vez de lançar exceção a cada busca
            if (!avisouTagInexistente)
            {
                avisouTagInexistente = true;
                Debug.LogWarning("TorrentControl: a tag '" + tagAlvo + "' não está definida no projeto (Edit > Project Settings > Tags and Layers).", this);
            }
            return null;
        }

        Transform melhor = null;
        float melhorDistSqr = float.MaxValue;

        Vector3 origem = transform.position;
        float alcanceSqr = alcance * alcance;

        for (int i = 0; i < alvos.Length; i++)
        {
            GameObject go = alvos[i];
            if (!go || !go.activeInHierarchy) continue;

            float distSqr = (go.transform.position - origem).sqrMagnitude;
            if (distSqr <= alcanceSqr && distSqr < melhorDistSqr)
            {
                melhorDistSqr = distSqr;
                melhor = go.transform;
            }
        }

        return melhor;
    }

    private void MirarNoAlvo(Transform alvo)
    {
        if (!baseY || !cabecaX) return;

        Vector3 alvoPos = alvo.position;

        // Base: gira só no Y
        Vector3 dirBase = alvoPos - baseY.position;
        dirBase.y = 0f;

        if (dirBase.sqrMagnitude > 0.0001f)
        {
            Quaternion rotBaseDesejada = Quaternion.LookRotation(dirBase.normalized, Vector3.up);
            baseY.rotation = Quaternion.RotateTowards(
                baseY.rotation,
                rotBaseDesejada,
                velocidadeRotacaoBase * Time.deltaTime
            );
        }

        // Cabeça: gira no X (pitch)
        Vector3 dirLocal = baseY.InverseTransformDirection((alvoPos - cabecaX.position).normalized);

        // inversão do pitch resolve cabeça apontando para baixo (eixo do modelo invertido)
        float pitch = -Mathf.Atan2(dirLocal.y, dirLocal.z) * Mathf.Rad2Deg;

        Quaternion rotCabecaDesejada = Quaternion.Euler(pitch, 0f, 0f);
        cabecaX.localRotation = Quaternion.RotateTowards(
            cabecaX.localRotation,
            rotCabecaDesejada,
            velocidadeRotacaoCabeca * Time.deltaTime
        );
    }

    private void Disparar()
    {
        if (projetilPrefab == null || pontosDisparo == null || pontosDisparo.Length == 0)
            return;

        if (alvoAtual == null) return;

        // Antes: um cano nulo travava o rodízio e a torreta parava de atirar para sempre
        Transform ponto = ObterProximoPontoDeDisparo();
        if (ponto == null) return;

        // Direção real do alvo (não depende do eixo do modelo)
        Vector3 paraAlvo = alvoAtual.position - ponto.position;
        Vector3 dir = paraAlvo.sqrMagnitude > 0.0001f ? paraAlvo.normalized : ponto.forward;

        // Instancia o projétil olhando para o alvo
        GameObject bala = Instantiate(projetilPrefab, ponto.position, Quaternion.LookRotation(dir, Vector3.up));

        // Velocidade consistente na direção do alvo
        if (bala.TryGetComponent(out Rigidbody rb))
        {
            rb.useGravity = false;
            rb.linearVelocity = dir * velocidadeProjetil;
        }

        if (tempoDeVidaProjetil > 0f)
            Destroy(bala, tempoDeVidaProjetil);

        // Som
        if (laserSFX != null) audioSource.PlayOneShot(laserSFX);

        // Animação (se existir)
        TocarAnimacaoDeDisparo();
    }

    // Devolve o próximo cano válido do rodízio e já avança o índice
    private Transform ObterProximoPontoDeDisparo()
    {
        int total = pontosDisparo.Length;

        if (indicePonto < 0 || indicePonto >= total)
            indicePonto = 0;

        for (int i = 0; i < total; i++)
        {
            int idx = (indicePonto + i) % total;

            if (pontosDisparo[idx] != null)
            {
                indicePonto = (idx + 1) % total;
                return pontosDisparo[idx];
            }
        }

        return null;
    }

    private void TocarAnimacaoDeDisparo()
    {
        if (anim == null) return;

        // Uma coroutine só: com taxa de disparo alta, várias coroutines desligavam o laser
        // enquanto o tiro seguinte ainda queria ele ligado.
        if (rotinaAnim != null)
            StopCoroutine(rotinaAnim);

        rotinaAnim = StartCoroutine(RotinaAnimDisparo());
    }

    private IEnumerator RotinaAnimDisparo()
    {
        if (anim == null) yield break;

        anim.ActivateFireAnimation();
        yield return new WaitForSeconds(duracaoAnimDisparo);

        if (anim != null) anim.DeactivateFireAnimation();
        rotinaAnim = null;
    }

    private void OnValidate()
    {
        alcance = Mathf.Max(alcance, 0f);
        intervaloBuscaAlvo = Mathf.Max(intervaloBuscaAlvo, 0.05f);
        taxaDisparo = Mathf.Max(taxaDisparo, 0.01f);
        velocidadeProjetil = Mathf.Max(velocidadeProjetil, 0f);
        tempoDeVidaProjetil = Mathf.Max(tempoDeVidaProjetil, 0f);
        velocidadeRotacaoBase = Mathf.Max(velocidadeRotacaoBase, 0f);
        velocidadeRotacaoCabeca = Mathf.Max(velocidadeRotacaoCabeca, 0f);
        duracaoAnimDisparo = Mathf.Max(duracaoAnimDisparo, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, alcance);

        if (alvoAtual != null && pontosDisparo != null && pontosDisparo.Length > 0)
        {
            Transform p = pontosDisparo[Mathf.Clamp(indicePonto, 0, pontosDisparo.Length - 1)];
            if (p != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(p.position, alvoAtual.position);
            }
        }
    }
}