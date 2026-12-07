using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class BuracoNegro : MonoBehaviour
{
    [SerializeField] private AudioClip collisionSound;
    [SerializeField] private GameObject popupPontuacao;
    [SerializeField, Min(0.1f)] private float tempoDeVida = 10f;
    [SerializeField, Min(1f)] private float velocidadeDeViagem = 400f;
    [SerializeField, Min(1f)] private float escalaMaxima = 800f;
    [SerializeField, Min(1f)] private float raioDeAtracao = 2200f;
    [SerializeField, Min(1f)] private float velocidadeDeAtracao = 1550f;
    [SerializeField, Min(1f)] private float raioDeAbsorcao = 75f;
    [SerializeField, Range(1, 8)] private int capturasSimultaneas = 8;
    [SerializeField, Range(1, 12)] private int maximoCapturas = 12;

    private const int PontosPorAsteroide = 50;
    private const int MaximoAbsorcoesPorQuadro = 2;
    private const float IntervaloDeBusca = 0.1f;

    private static readonly ProfilerMarker CapturaMarker = new ProfilerMarker("BuracoNegro.Captura");
    private static readonly ProfilerMarker AtracaoMarker = new ProfilerMarker("BuracoNegro.Atracao");
    private static BuracoNegro ativo;
    public static bool PodeDisparar => ativo == null;

    private readonly List<AsteroidHit> capturados = new List<AsteroidHit>(8);
    private PontoController placar;
    private AudioSource audioSource;
    private Vector3 direcao;
    private float tempoEmVoo;
    private UniversalAdditionalCameraData cameraUrp;
    private CameraOverrideOption texturaAnterior;
    private float proximaBusca;
    private float intensidadeDoImpacto;
    private int totalAbsorvido;

    private void Awake()
    {
        if (!PodeDisparar)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        ativo = this;
        direcao = transform.forward;
        transform.localScale = Vector3.one * 0.1f;
        Camera cameraPrincipal = Camera.main;
        if (cameraPrincipal != null && cameraPrincipal.TryGetComponent(out cameraUrp))
        {
            texturaAnterior = cameraUrp.requiresColorOption;
            cameraUrp.requiresColorOption = CameraOverrideOption.On;
        }
        placar = FindFirstObjectByType<PontoController>();
        if (TryGetComponent(out audioSource))
        {
            audioSource.spatialBlend = 0.2f;
            audioSource.dopplerLevel = 0f;
            audioSource.volume = 0.6f;
        }
    }

    private void Update()
    {
        if (placar != null && placar.RodadaEncerrada)
        {
            Encerrar(false);
            return;
        }

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;
        tempoEmVoo += deltaTime;
        if (tempoEmVoo >= tempoDeVida)
        {
            Encerrar(true);
            return;
        }

        transform.position += direcao * (velocidadeDeViagem * deltaTime);
        float progresso = tempoEmVoo / tempoDeVida;
        float progressoCrescimento = Mathf.Clamp01(progresso / 0.90f);
        float crescimento = Mathf.Lerp(0.1f, escalaMaxima, progressoCrescimento * progressoCrescimento);
        float fechamento = 1f - Mathf.SmoothStep(0f, 1f, (progresso - 0.90f) / 0.10f);
        intensidadeDoImpacto = Mathf.MoveTowards(intensidadeDoImpacto, 0f, deltaTime * 3f);
        transform.localScale = Vector3.one * (crescimento * fechamento * (1f + intensidadeDoImpacto * 0.08f));

        using (AtracaoMarker.Auto()) MoverAsteroides(deltaTime);
        if (progresso >= 0.10f && progresso < 0.80f && Time.time >= proximaBusca && capturados.Count < capturasSimultaneas
            && totalAbsorvido + capturados.Count < maximoCapturas)
        {
            proximaBusca = Time.time + IntervaloDeBusca;
            using (CapturaMarker.Auto()) CapturarAsteroide(Mathf.Lerp(400f, raioDeAtracao, progresso));
        }
    }

    private void CapturarAsteroide(float alcance)
    {
        AsteroidHit alvo = AsteroidHit.EncontrarParaCaptura(transform.position, alcance * alcance);
        if (alvo == null) return;

        alvo.CapturarPeloBuracoNegro(this);
        capturados.Add(alvo);
    }

    private void MoverAsteroides(float deltaTime)
    {
        int absorvidos = 0;
        float raioAoQuadrado = raioDeAbsorcao * raioDeAbsorcao;
        Vector3 centro = transform.position;
        for (int i = capturados.Count - 1; i >= 0; i--)
        {
            AsteroidHit alvo = capturados[i];
            if (alvo == null || !alvo.isActiveAndEnabled || alvo.EstaDestruido)
            {
                capturados.RemoveAt(i);
                continue;
            }

            Vector3 proximaPosicao = Vector3.MoveTowards(alvo.transform.position, centro, velocidadeDeAtracao * deltaTime);
            if ((proximaPosicao - centro).sqrMagnitude <= raioAoQuadrado)
            {
                if (absorvidos >= MaximoAbsorcoesPorQuadro) continue;

                capturados.RemoveAt(i);
                if (alvo.ConsumirPeloBuracoNegro(this)) absorvidos++;
                continue;
            }

            alvo.transform.position = proximaPosicao;
        }

        if (absorvidos == 0) return;

        totalAbsorvido += absorvidos;
        if (placar != null) placar.UpdatePlayerScore(absorvidos * PontosPorAsteroide);
        intensidadeDoImpacto = 1f;
        if (audioSource != null && collisionSound != null && !audioSource.isPlaying)
            audioSource.PlayOneShot(collisionSound);
    }

    private void Encerrar(bool exibirPontuacao)
    {
        if (exibirPontuacao && totalAbsorvido > 0)
            AsteroidHit.ExibirPontuacao(popupPontuacao, transform.position, totalAbsorvido * PontosPorAsteroide);

        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnDisable()
    {
        if (ativo == this) ativo = null;
        if (cameraUrp != null) cameraUrp.requiresColorOption = texturaAnterior;
        foreach (AsteroidHit alvo in capturados)
        {
            if (alvo != null) alvo.LiberarDoBuracoNegro(this);
        }
        capturados.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.35f, 1f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * (velocidadeDeViagem * tempoDeVida));
        Gizmos.DrawWireSphere(transform.position, raioDeAtracao);
    }
}
