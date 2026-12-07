using UnityEngine;
using System.Collections.Generic;

public class DroneUfo : MonoBehaviour
{
    [Header("Pontos do caminho")]
    public Transform[] pontos;
    public bool autoHerdarPontos = true;
    public string nomeDoCaminhoNaCena = "Drone Caminho";

    [Header("Movimento")]
    [Tooltip("Velocidade usada quando a faixa abaixo está zerada.")]
    public float velocidade = 5f;
    [SerializeField, Min(0f)] private float velocidadeMinima;
    [SerializeField, Min(0f)] private float velocidadeMaxima;
    [SerializeField, Min(0.1f)] private float aceleracao = 160f;
    [SerializeField, Min(1f)] private float curvaGrausPorSegundo = 110f;
    [SerializeField, Min(0f)] private float dispersaoNaRota = 140f;
    [SerializeField, Min(0f)] private float tempoDeVida;
    public float distanciaParaChegar = 0.2f;

    [Header("Rotação")]
    public bool rotacionarParaDirecao = true;
    public float velocidadeRotacao = 8f;

    [Header("Regras de escolha")]
    public bool evitarRepetirMesmoPonto = true;
    public float distanciaMinimaNovoAlvo = 1f;
    public int maxTentativasEscolha = 10;

    private static readonly Dictionary<(int, string), Transform[]> caminhos = new();
    private int indiceAtual = -1;
    private int primeiroPonto = -1;
    private Transform alvo;
    private Transform alvoDeInvestida;

    public void DefinirAlvoDeInvestida(Transform jogador) => alvoDeInvestida = jogador;
    private Vector3 desvioDoAlvo;
    private Vector3 direcaoAtual;
    private float velocidadeDeCruzeiro;
    private float velocidadeDoTrecho;
    private float velocidadeAtual;
    private float fimDaSaida;
    private float trocarAlvoEm;
    private float proximaBusca;

    private float Minima => velocidadeMaxima > 0f ? velocidadeMinima : velocidade;
    private float Maxima => velocidadeMaxima > 0f ? Mathf.Max(velocidadeMaxima, Minima) : velocidade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarEstaticos() => caminhos.Clear();

    public void PrepararSaida(Vector3 direcao, float faixaDeVelocidade, int pontoInicial)
    {
        direcaoAtual = direcao.normalized;
        primeiroPonto = pontoInicial;
        velocidadeDeCruzeiro = Mathf.Lerp(Minima, Maxima, faixaDeVelocidade);
        velocidadeAtual = Mathf.Max(Minima, velocidadeDeCruzeiro * 0.55f);
        velocidadeDoTrecho = velocidadeDeCruzeiro;
        fimDaSaida = Time.time + Random.Range(0.45f, 1.1f);
        if (rotacionarParaDirecao && direcaoAtual.sqrMagnitude > 0f)
            transform.rotation = Quaternion.LookRotation(direcaoAtual);
    }

    private void Start()
    {
        if (tempoDeVida > 0f) Destroy(gameObject, tempoDeVida);
        if (direcaoAtual.sqrMagnitude == 0f)
            PrepararSaida(transform.forward, Random.value, -1);
    }

    private void Update()
    {
        float agora = Time.time;
        Vector3 posicao = transform.position;

        if (agora >= fimDaSaida && alvoDeInvestida != null)
        {
            Vector3 rumo = alvoDeInvestida.position - posicao;
            if (rumo.sqrMagnitude > 0.0001f)
                direcaoAtual = Vector3.RotateTowards(direcaoAtual, rumo.normalized,
                    curvaGrausPorSegundo * Mathf.Deg2Rad * Time.deltaTime, 0f);
        }
        else if (agora >= fimDaSaida)
        {
            if (alvo == null && agora >= proximaBusca)
            {
                proximaBusca = agora + 1f;
                PrepararPontosSePrecisar();
                EscolherNovoAlvo();
            }

            if (alvo != null)
            {
                Vector3 rumo = alvo.position + desvioDoAlvo - posicao;
                float chegada = Mathf.Max(distanciaParaChegar, velocidadeAtual * 0.32f);
                if (rumo.sqrMagnitude <= chegada * chegada || agora >= trocarAlvoEm)
                {
                    EscolherNovoAlvo();
                    if (alvo != null) rumo = alvo.position + desvioDoAlvo - posicao;
                }

                if (alvo != null && rumo.sqrMagnitude > 0.0001f)
                    direcaoAtual = Vector3.RotateTowards(direcaoAtual, rumo.normalized,
                        curvaGrausPorSegundo * Mathf.Deg2Rad * Time.deltaTime, 0f);
            }
            else if (TemPontosValidos(pontos))
            {
                // Mantém a posição quando só há um ponto e ele já foi alcançado.
                return;
            }
        }

        velocidadeAtual = Mathf.MoveTowards(velocidadeAtual, velocidadeDoTrecho, aceleracao * Time.deltaTime);
        transform.position = posicao + direcaoAtual * (velocidadeAtual * Time.deltaTime);

        if (rotacionarParaDirecao && direcaoAtual.sqrMagnitude > 0.0001f)
        {
            Quaternion rotacao = Quaternion.LookRotation(direcaoAtual);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacao,
                1f - Mathf.Exp(-velocidadeRotacao * Time.deltaTime));
        }
    }

    private void PrepararPontosSePrecisar()
    {
        if (TemPontosValidos(pontos) || !autoHerdarPontos) return;

        var chave = (gameObject.scene.handle, nomeDoCaminhoNaCena);
        if (caminhos.TryGetValue(chave, out Transform[] caminho) && TemPontosValidos(caminho))
        {
            pontos = caminho;
            return;
        }

        GameObject raiz = string.IsNullOrEmpty(nomeDoCaminhoNaCena) ? null : GameObject.Find(nomeDoCaminhoNaCena);
        if (raiz != null && raiz.scene == gameObject.scene && raiz.transform.childCount > 0)
        {
            caminho = new Transform[raiz.transform.childCount];
            for (int i = 0; i < caminho.Length; i++) caminho[i] = raiz.transform.GetChild(i);
            pontos = caminhos[chave] = caminho;
            return;
        }

        foreach (DroneUfo outro in FindObjectsByType<DroneUfo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (outro == this || outro.gameObject.scene != gameObject.scene
                || outro.nomeDoCaminhoNaCena != nomeDoCaminhoNaCena || !TemPontosValidos(outro.pontos)) continue;

            pontos = caminhos[chave] = outro.pontos;
            return;
        }
    }

    private static bool TemPontosValidos(Transform[] caminho)
    {
        if (caminho == null) return false;
        foreach (Transform ponto in caminho)
            if (ponto != null) return true;
        return false;
    }

    private void EscolherNovoAlvo()
    {
        alvo = null;
        if (pontos == null || pontos.Length == 0) return;

        if (primeiroPonto >= 0)
        {
            int indice = primeiroPonto % pontos.Length;
            primeiroPonto = -1;
            if (pontos[indice] != null)
            {
                DefinirAlvo(indice);
                return;
            }
        }

        int inicio = Random.Range(0, pontos.Length);
        int melhorIndice = -1;
        float melhorDistancia = 0f;
        float distanciaMinima = Mathf.Max(distanciaMinimaNovoAlvo, distanciaParaChegar);
        for (int i = 0; i < pontos.Length; i++)
        {
            int indice = (inicio + i) % pontos.Length;
            if (pontos[indice] == null || (evitarRepetirMesmoPonto && indice == indiceAtual)) continue;

            float distancia = (pontos[indice].position - transform.position).sqrMagnitude;
            if (distancia >= distanciaMinima * distanciaMinima && i < maxTentativasEscolha)
            {
                DefinirAlvo(indice);
                return;
            }

            if (distancia > melhorDistancia)
            {
                melhorIndice = indice;
                melhorDistancia = distancia;
            }
        }

        if (melhorIndice >= 0 && melhorDistancia > distanciaParaChegar * distanciaParaChegar)
            DefinirAlvo(melhorIndice);
    }

    private void DefinirAlvo(int indice)
    {
        indiceAtual = indice;
        alvo = pontos[indice];
        desvioDoAlvo = Random.insideUnitSphere * dispersaoNaRota;
        velocidadeDoTrecho = Mathf.Clamp(velocidadeDeCruzeiro * Random.Range(0.83f, 1.17f), Minima, Maxima);

        float distancia = Vector3.Distance(transform.position, alvo.position + desvioDoAlvo);
        trocarAlvoEm = Time.time + 2f + distancia / Mathf.Max(1f, velocidadeDoTrecho) * 1.6f;
    }

    public void SetPontos(Transform[] novosPontos)
    {
        pontos = novosPontos;
        indiceAtual = -1;
        alvo = null;
        proximaBusca = 0f;
    }

    private void OnValidate()
    {
        velocidade = Mathf.Max(0f, velocidade);
        velocidadeMinima = Mathf.Max(0f, velocidadeMinima);
        if (velocidadeMaxima > 0f) velocidadeMaxima = Mathf.Max(velocidadeMinima, velocidadeMaxima);
        distanciaParaChegar = Mathf.Max(0.01f, distanciaParaChegar);
        velocidadeRotacao = Mathf.Max(0f, velocidadeRotacao);
        distanciaMinimaNovoAlvo = Mathf.Max(0f, distanciaMinimaNovoAlvo);
        maxTentativasEscolha = Mathf.Max(1, maxTentativasEscolha);
    }
}
