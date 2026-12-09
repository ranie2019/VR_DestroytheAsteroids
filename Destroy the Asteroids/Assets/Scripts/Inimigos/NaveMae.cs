using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NaveMae : MonoBehaviour
{
    [Header("Movimento (Loop nos pontos)")]
    public Transform[] pontos;              // 1,2,3,4...
    public float velocidade = 3f;
    public float velocidadeRotacao = 8f;
    public float distanciaParaTrocar = 0.3f;

    [Header("Suaviza��o da curva")]
    [Tooltip("Dist�ncia antes do ponto em que a nave come�a a preparar a curva.")]
    public float distanciaAntecipacaoCurva = 4f;

    [Tooltip("Velocidade com que a dire��o real do movimento gira para a nova dire��o.")]
    public float velocidadeCurva = 90f;

    [Header("Corre��o de eixo (se a nave anda de lado)")]
    public Vector3 modeloForwardLocal = new Vector3(0, 0, 1);
    public Vector3 modeloUpLocal = new Vector3(0, 1, 0);

    [Header("Visual (opcional)")]
    public Transform visual;

    [Header("Barbatanas / P�s (onda de peixe)")]
    public Transform[] pasEsquerda; // 3
    public Transform[] pasDireita;  // 3

    [Range(0f, 50f)] public float anguloMax = 50f;
    public float frequencia = 2f;
    [Range(0f, 3f)] public float atrasoEntrePas = 0.25f;

    public Vector3 eixoLocalRotacao = Vector3.right;
    public bool inverterDireita = true;

    [Header("Objetos que giram no eixo Z (OUTROS, N�O S�O AS P�S)")]
    public Transform objetoRotacaoZ1;
    public Transform objetoRotacaoZ2;

    [Tooltip("Velocidade de rota��o (graus por segundo) no eixo Z.")]
    public float velocidadeRotacaoZ = 200f;

    [Header("Spawn ao chegar no Ponto 1")]
    [Tooltip("Prefab do objeto que vai ser spawnado quando chegar no ponto 1.")]
    public GameObject prefabParaSpawnar;

    [Tooltip("Quantidade de drones na primeira passagem pelo ponto 1.")]
    [Min(0)] public int quantidadeSpawn = 8;
    [SerializeField, Min(0)] private int aumentoDeDronesPorOnda = 3;
    [SerializeField, Min(1)] private int maximoDronesAtivos = 36;
    private int ondasLiberadas;
    private bool liberandoDrones;
    private bool liberacaoSuspensa;
    [SerializeField] private PopupController avisoDeDrones;
    [SerializeField] private AudioClip somDeAviso;
    [SerializeField] private GameObject projetilDosDrones;
    [SerializeField, Min(0f)] private float segundosDeAviso = 3f;
    private PopupController alertaDaOnda;
    private PontoController placarDaRodada;
    private AudioPlayer audioDaRodada;
    private Transform cameraJogador;
    private bool avisouNestaPassagem;
    private readonly List<GameObject> dronesGerados = new List<GameObject>();

    [Tooltip("Ponto exato onde os drones v�o nascer. Se vazio, usa o offset da nave.")]
    public Transform pontoDeSpawnDosDrones;

    [Tooltip("Offset (posi��o) a partir da nave para spawnar (usado s� se n�o houver ponto de spawn).")]
    public Vector3 offsetSpawn = new Vector3(0f, 0.5f, 0f);

    [Tooltip("Raio aleat�rio ao redor do ponto de spawn (0 = sempre no mesmo lugar).")]
    public float raioAleatorio = 0f;

    [Tooltip("Se preencher, os objetos spawnados viram filhos desse Transform.")]
    public Transform paiDosSpawns;

    private bool jaSpawnouNoPonto1NestaChegada = false;
    private int indice = 0;

    private Quaternion[] rotInicialEsq;
    private Quaternion[] rotInicialDir;

    // Dire��o real usada no movimento
    private Vector3 direcaoMovimentoAtual;
    [SerializeField, Min(0f)] private float segundosAproximacaoInicial = 7.5f;
    private float aproximacaoRestante;
    private bool aberturaPosicionada;

    void Awake()
    {
        placarDaRodada = FindFirstObjectByType<PontoController>();
        audioDaRodada = FindFirstObjectByType<AudioPlayer>();
        if (Camera.main != null) cameraJogador = Camera.main.transform;

        if (visual == null) visual = transform;

        rotInicialEsq = SalvarRotInicial(pasEsquerda);
        rotInicialDir = SalvarRotInicial(pasDireita);

        if (pontos != null && pontos.Length > 0)
            indice = Mathf.Clamp(indice, 0, pontos.Length - 1);

        // Inicializa a dire��o de movimento
        if (pontos != null && pontos.Length > 0 && pontos[indice] != null)
        {
            Vector3 dirInicial = (pontos[indice].position - transform.position);
            if (dirInicial.sqrMagnitude > 0.0001f)
                direcaoMovimentoAtual = dirInicial.normalized;
            else
                direcaoMovimentoAtual = transform.forward;
        }
        else
        {
            direcaoMovimentoAtual = transform.forward;
        }
    }

    void Update()
    {
        if (RodadaEncerrada || pontos == null || pontos.Length == 0)
            return;

        // Garante �ndice v�lido e pula pontos que foram destru�dos/esvaziados (antes a nave travava neles)
        if (!GarantirPontoValido())
            return;

        if (aproximacaoRestante > 0f && indice == 0)
        {
            AproximarDoPrimeiroPonto();
            AtualizarVisual();
            return;
        }

        // ===== MOVIMENTO =====
        Vector3 pos = transform.position;
        Vector3 alvoAtual = pontos[indice].position;
        Vector3 vetorParaAlvo = alvoAtual - pos;
        float dist = vetorParaAlvo.magnitude;
        AtualizarAvisoDaOnda(dist);

        // �ndice do pr�ximo ponto (para antecipar a curva)
        int proximoIndice = (indice + 1) % pontos.Length;
        Vector3 direcaoDesejada;

        if (dist > 0.0001f)
        {
            direcaoDesejada = vetorParaAlvo.normalized;
        }
        else
        {
            direcaoDesejada = direcaoMovimentoAtual.sqrMagnitude > 0.0001f ? direcaoMovimentoAtual : transform.forward;
        }

        // ===== ANTECIPA��O DA CURVA =====
        // Quando estiver perto do ponto atual, mistura a dire��o do ponto atual com a do pr�ximo trecho
        if (pontos.Length > 1 && dist <= distanciaAntecipacaoCurva && pontos[proximoIndice] != null)
        {
            Vector3 trechoSeguinte = pontos[proximoIndice].position - alvoAtual;

            // Se dois pontos est�o na mesma posi��o o trecho � zero: n�o d� para misturar (evita NaN no Slerp)
            if (trechoSeguinte.sqrMagnitude > 0.0001f)
            {
                Vector3 dirTrechoAtual = vetorParaAlvo.sqrMagnitude > 0.0001f ? vetorParaAlvo.normalized : direcaoDesejada;
                Vector3 dirProximoTrecho = trechoSeguinte.normalized;

                // blend = 0 longe da curva / blend = 1 perto do ponto
                float blend = 1f - Mathf.InverseLerp(distanciaParaTrocar, distanciaAntecipacaoCurva, dist);
                blend = Mathf.Clamp01(blend);

                direcaoDesejada = Vector3.Slerp(dirTrechoAtual, dirProximoTrecho, blend).normalized;
            }
        }

        // ===== SUAVIZA��O REAL DA DIRE��O DE MOVIMENTO =====
        if (direcaoMovimentoAtual.sqrMagnitude < 0.0001f)
            direcaoMovimentoAtual = direcaoDesejada;

        direcaoMovimentoAtual = Vector3.RotateTowards(
            direcaoMovimentoAtual,
            direcaoDesejada,
            velocidadeCurva * Mathf.Deg2Rad * Time.deltaTime,
            0f
        ).normalized;

        // anda usando a dire��o suavizada
        transform.position += direcaoMovimentoAtual * (velocidade * Time.deltaTime);

        // ===== TROCA DE PONTO =====
        // troca quando chega perto OU quando j� passou da regi�o do ponto
        Vector3 novoVetorParaAlvo = alvoAtual - transform.position;
        float novaDist = novoVetorParaAlvo.magnitude;

        bool chegouNoPonto = novaDist <= distanciaParaTrocar;

        // detecta se passou pelo ponto enquanto j� estava muito perto dele
        bool passouDoPonto = false;
        if (dist <= distanciaAntecipacaoCurva)
        {
            float dot = Vector3.Dot(novoVetorParaAlvo.normalized, direcaoMovimentoAtual);
            passouDoPonto = dot < -0.15f;
        }

        if (chegouNoPonto || passouDoPonto)
        {
            if (indice == 0 && !jaSpawnouNoPonto1NestaChegada)
            {
                OcultarAvisoDaOnda();
                SpawnarNoPonto1();
                jaSpawnouNoPonto1NestaChegada = true;
            }

            indice = (indice + 1) % pontos.Length;

            if (indice != 0)
            {
                jaSpawnouNoPonto1NestaChegada = false;
                avisouNestaPassagem = false;
            }
        }

        AtualizarVisual();
    }

    private void AtualizarVisual()
    {
        // ===== ROTA��O VISUAL =====
        // Usa a dire��o real do movimento, n�o a dire��o crua do alvo
        if (direcaoMovimentoAtual.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(direcaoMovimentoAtual, Vector3.up);

            // Evita LookRotation com vetor zero se os campos do Inspector forem zerados
            Vector3 fwdModelo = modeloForwardLocal.sqrMagnitude > 0.0001f ? modeloForwardLocal.normalized : Vector3.forward;
            Vector3 upModelo = modeloUpLocal.sqrMagnitude > 0.0001f ? modeloUpLocal.normalized : Vector3.up;

            Quaternion correcaoModelo = Quaternion.Inverse(Quaternion.LookRotation(fwdModelo, upModelo));

            Quaternion rotFinal = look * correcaoModelo;
            float fator = Mathf.Clamp01(velocidadeRotacao * Time.deltaTime);
            visual.rotation = Quaternion.Slerp(visual.rotation, rotFinal, fator);
        }

        // ===== BARBATANAS (l�gica original) =====
        float t = Time.time * frequencia;
        AnimarLado(pasEsquerda, rotInicialEsq, t, invert: false);
        AnimarLado(pasDireita, rotInicialDir, t, invert: inverterDireita);

        // ===== ROTA��O EIXO Z (APENAS NOS 2 OBJETOS) =====
        GirarNoEixoZ(objetoRotacaoZ1);
        GirarNoEixoZ(objetoRotacaoZ2);
    }

    // Retorna false se n�o existe nenhum ponto utiliz�vel
    private bool GarantirPontoValido()
    {
        if (indice < 0 || indice >= pontos.Length)
            indice = 0;

        if (pontos[indice] != null)
            return true;

        for (int i = 1; i < pontos.Length; i++)
        {
            int candidato = (indice + i) % pontos.Length;
            if (pontos[candidato] != null)
            {
                indice = candidato;
                return true;
            }
        }

        return false;
    }

    private bool RodadaEncerrada => placarDaRodada != null && !placarDaRodada.RodadaEmAndamento;

    private void AtualizarAvisoDaOnda(float distancia)
    {
        if (indice != 0 || liberacaoSuspensa || RodadaEncerrada || prefabParaSpawnar == null
            || velocidade <= 0f || distancia > velocidade * segundosDeAviso)
        {
            OcultarAvisoDaOnda();
            return;
        }

        if (!avisouNestaPassagem)
        {
            avisouNestaPassagem = true;
            dronesGerados.RemoveAll(drone => drone == null);
            if (dronesGerados.Count >= maximoDronesAtivos || quantidadeSpawn <= 0) return;
            if (audioDaRodada != null) audioDaRodada.TocarAvisoDeOnda(somDeAviso);
            if (avisoDeDrones != null)
            {
                if (alertaDaOnda == null) alertaDaOnda = Instantiate(avisoDeDrones);
                alertaDaOnda.ConfigurarAlerta("DRONES INCOMING", new Color(1f, 0.78f, 0.28f));
                alertaDaOnda.gameObject.SetActive(true);
            }
        }

        if (alertaDaOnda == null || !alertaDaOnda.gameObject.activeSelf) return;
        if (cameraJogador == null && Camera.main != null) cameraJogador = Camera.main.transform;
        if (cameraJogador == null) return;
        float distanciaDoJogador = Vector3.Distance(cameraJogador.position, transform.position);
        alertaDaOnda.transform.position = transform.position + Vector3.up * (distanciaDoJogador * 0.032f);
        alertaDaOnda.transform.localScale = Vector3.one * Mathf.Max(0.1f, distanciaDoJogador * 0.10f);
    }

    private void OcultarAvisoDaOnda()
    {
        if (alertaDaOnda != null) alertaDaOnda.gameObject.SetActive(false);
    }

    private void SpawnarNoPonto1()
    {
        if (prefabParaSpawnar == null || liberandoDrones || liberacaoSuspensa || RodadaEncerrada || quantidadeSpawn <= 0) return;

        dronesGerados.RemoveAll(drone => drone == null);
        int vagas = Mathf.Max(0, maximoDronesAtivos - dronesGerados.Count);
        if (vagas == 0) return;

        long quantidadeDaOnda = quantidadeSpawn + (long)ondasLiberadas * aumentoDeDronesPorOnda;
        int qtd = (int)System.Math.Min(quantidadeDaOnda, vagas);
        int ondaAtual = ondasLiberadas + 1;
        if (quantidadeDaOnda < maximoDronesAtivos) ondasLiberadas++;

        liberandoDrones = true;
        StartCoroutine(LiberarOnda(qtd, ondaAtual));
    }

    private IEnumerator LiberarOnda(int qtd, int ondaAtual)
    {
        bool liberaDrones = prefabParaSpawnar.TryGetComponent(out DroneUfo _);
        float anguloInicial = liberaDrones ? Random.value * Mathf.PI * 2f : 0f;
        int primeiroPonto = liberaDrones ? Random.Range(0, 1024) : 0;
        int primeiraFaixa = liberaDrones ? Random.Range(0, Mathf.Max(1, qtd)) : 0;
        for (int i = 0; i < qtd; i++)
        {
            if (ondaAtual > 1 && qtd >= 6 && i == (qtd + 1) / 2)
                yield return new WaitForSeconds(1.1f);
            else if (i > 0 && i % 2 == 0)
                yield return null;

            if (RodadaEncerrada)
            {
                liberandoDrones = false;
                yield break;
            }

            Vector3 origem = pontoDeSpawnDosDrones != null ? pontoDeSpawnDosDrones.position : transform.TransformPoint(offsetSpawn);
            Vector3 pos = origem;
            if (liberaDrones)
            {
                float angulo = anguloInicial + (i + Random.Range(-0.18f, 0.18f)) * Mathf.PI * 2f / qtd;
                Vector3 radial = new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo));
                Vector3 direcao = radial + Vector3.up * Random.Range(-0.22f, 0.38f);
                pos += radial * (raioAleatorio * Random.Range(0.8f, 1f));
                GameObject instancia = Instantiate(prefabParaSpawnar, pos, Quaternion.identity, paiDosSpawns);
                int faixa = (primeiraFaixa + i) % qtd;
                float velocidadeNormalizada = (faixa + Random.Range(0.1f, 0.9f)) / qtd;
                DroneUfo droneUfo = instancia.GetComponent<DroneUfo>();
                droneUfo.PrepararSaida(direcao, velocidadeNormalizada, primeiroPonto + i);
#if !DESTROY_ASTEROIDS_DEMO
                bool atacante = ondaAtual >= 2 && i == qtd - 1;
                atacante |= ondaAtual >= 3 && qtd >= 6 && i == qtd / 2;
                if (atacante && projetilDosDrones != null && avisoDeDrones != null && cameraJogador != null)
                {
                    DroneAtaque ataque = instancia.AddComponent<DroneAtaque>();
                    ataque.Configurar(droneUfo, cameraJogador, cameraJogador, placarDaRodada, projetilDosDrones, avisoDeDrones);
                }
#endif
                dronesGerados.Add(instancia);
                continue;
            }

            if (raioAleatorio > 0f)
            {
                Vector2 r = Random.insideUnitCircle * raioAleatorio;
                pos += new Vector3(r.x, 0f, r.y);
            }

            GameObject drone = Instantiate(prefabParaSpawnar, pos, Quaternion.identity, paiDosSpawns);
            dronesGerados.Add(drone);
        }
        liberandoDrones = false;
    }

    private void AproximarDoPrimeiroPonto()
    {
        Vector3 alvo = pontos[0].position;
        float passo = Mathf.Min(Time.deltaTime, aproximacaoRestante);
        transform.position = Vector3.Lerp(transform.position, alvo, passo / aproximacaoRestante);
        aproximacaoRestante -= passo;
        AtualizarAvisoDaOnda(Vector3.Distance(transform.position, alvo));

        if (aproximacaoRestante > 0f) return;
        OcultarAvisoDaOnda();
        SpawnarNoPonto1();
        indice = pontos.Length > 1 ? 1 : 0;
        jaSpawnouNoPonto1NestaChegada = indice == 0;
        avisouNestaPassagem = false;
    }

    public void ResetarOndasDeDrones()
    {
        PararLiberacaoDeDrones();
        liberacaoSuspensa = false;
        ondasLiberadas = 0;
        avisouNestaPassagem = false;
        jaSpawnouNoPonto1NestaChegada = false;
        aproximacaoRestante = 0f;
        if (!aberturaPosicionada || pontos == null || pontos.Length < 2 || pontos[0] == null) return;

        indice = 0;
        Vector3 trecho = pontos[0].position - transform.position;
        if (trecho.sqrMagnitude <= 0.0001f) return;

        direcaoMovimentoAtual = trecho.normalized;
        aproximacaoRestante = segundosAproximacaoInicial;
    }

    public bool PrepararPosicaoDeEspera()
    {
        if (segundosAproximacaoInicial <= 0f || velocidade <= 0f ||
            pontos == null || pontos.Length < 2 || pontos[0] == null) return false;

        Transform pontoAnterior = pontos[pontos.Length - 1];
        Vector3 chegada = pontos[0].position;
        Vector3 origem = pontoAnterior != null ? pontoAnterior.position : transform.position;
        Vector3 trecho = chegada - origem;
        if (trecho.sqrMagnitude <= 0.0001f) return false;

        Vector3 direcao = trecho.normalized;
        float distancia = Mathf.Min(trecho.magnitude, velocidade * segundosAproximacaoInicial);
        transform.position = chegada - direcao * distancia;
        aberturaPosicionada = true;
        return true;
    }

    public void PararLiberacaoDeDrones()
    {
        if (liberandoDrones) StopAllCoroutines();
        liberandoDrones = false;
        liberacaoSuspensa = true;
        aproximacaoRestante = 0f;
        OcultarAvisoDaOnda();
    }

    private void OnDisable()
    {
        OcultarAvisoDaOnda();
        if (liberandoDrones) StopAllCoroutines();
        liberandoDrones = false;
    }

    private void OnDestroy()
    {
        if (alertaDaOnda != null) Destroy(alertaDaOnda.gameObject);
    }

    private void GirarNoEixoZ(Transform obj)
    {
        if (obj == null) return;
        obj.Rotate(0f, 0f, velocidadeRotacaoZ * Time.deltaTime, Space.Self);
    }

    private void AnimarLado(Transform[] pas, Quaternion[] rotIni, float t, bool invert)
    {
        if (pas == null || rotIni == null) return;

        // Se o array foi redimensionado depois do Awake, n�o estoura o �ndice
        int total = Mathf.Min(pas.Length, rotIni.Length);

        // Normaliza o eixo uma vez s� (antes era recalculado a cada p�)
        Vector3 eixo = eixoLocalRotacao.sqrMagnitude > 0.0001f ? eixoLocalRotacao.normalized : Vector3.right;

        for (int i = 0; i < total; i++)
        {
            var p = pas[i];
            if (!p) continue;

            float fase = i * atrasoEntrePas;
            float s = Mathf.Sin(t - fase);

            float ang = s * anguloMax;
            if (invert) ang = -ang;

            Quaternion rotAlvo = rotIni[i] * Quaternion.AngleAxis(ang, eixo);
            p.localRotation = rotAlvo;
        }
    }

    private Quaternion[] SalvarRotInicial(Transform[] pas)
    {
        if (pas == null) return null;

        var arr = new Quaternion[pas.Length];
        for (int i = 0; i < pas.Length; i++)
            arr[i] = pas[i] ? pas[i].localRotation : Quaternion.identity;

        return arr;
    }

    private void OnValidate()
    {
        velocidade = Mathf.Max(velocidade, 0f);
        velocidadeRotacao = Mathf.Max(velocidadeRotacao, 0f);
        distanciaParaTrocar = Mathf.Max(distanciaParaTrocar, 0.01f);
        distanciaAntecipacaoCurva = Mathf.Max(distanciaAntecipacaoCurva, distanciaParaTrocar);
        velocidadeCurva = Mathf.Max(velocidadeCurva, 0f);
        quantidadeSpawn = Mathf.Max(quantidadeSpawn, 0);
        raioAleatorio = Mathf.Max(raioAleatorio, 0f);
    }
}