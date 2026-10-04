using System.Collections.Generic;
using UnityEngine;

public class UFOMovimento : MonoBehaviour
{
    [Header("Movimento")]
    [Tooltip("Velocidade de movimento em linha reta até o destino")]
    public float velocidadeMovimentoReto = 3f;

    [Tooltip("Distância para considerar que chegou ao destino")]
    public float distanciaParaChegar = 0.1f;

    [Header("Órbita (quando em alcance de ataque)")]
    public float raioOrbita = 5f;
    public float velocidadeOrbita = 0.5f;

    [Header("Atração do buraco negro")]
    [Tooltip("Mesmo valor fixo que antes era hardcoded (50). Ele é multiplicado por Time.deltaTime, como no original.")]
    public float forcaAtracao = 50f;

    [Header("Tags")]
    public string tagJogador = "Player";
    public string tagBuracoNegro = "Gravidade";
    public string tagPontos = "Posicao";

    [Header("Busca tardia de referências")]
    [Tooltip("Intervalo (s) entre novas tentativas de achar jogador, buraco negro ou pontos que ainda não existem na cena.")]
    public float intervaloBusca = 0.5f;

    private Transform jogador;
    private Transform buracoNegro;
    private bool buracoNegroFoiEncontrado;
    private bool emAlcanceDeAtaque;
    private bool sendoAtraido;

    private Vector3 destino;
    private Transform[] pontosFixos;
    private Rigidbody rb;

    private float proximaBuscaJogador;
    private float proximaBuscaBuracoNegro;
    private float proximaBuscaPontos;

    private readonly HashSet<string> tagsAvisadas = new HashSet<string>();

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("Rigidbody é necessário para a atração do buraco negro. Adicione um Rigidbody ao objeto.");
        }
        else
        {
            rb.useGravity = false; // Desativa a gravidade do UFO
        }

        // Sem pontos, o UFO fica parado onde está (antes ele ia para a origem do mundo)
        destino = transform.position;

        jogador = BuscarPorTag(tagJogador);
        buracoNegro = BuscarPorTag(tagBuracoNegro);
        buracoNegroFoiEncontrado = buracoNegro != null;

        pontosFixos = BuscarTodosPorTag(tagPontos);
        if (pontosFixos.Length == 0)
        {
            Debug.LogError("Nenhum ponto fixo com a tag '" + tagPontos + "' foi encontrado. Vou tentar de novo durante o jogo.");
        }

        EscolherPontoAleatorio();
    }

    private void FixedUpdate()
    {
        if (sendoAtraido)
        {
            // Prioriza a atração do buraco negro
            AtraidoPeloBuracoNegro();
        }
        else if (emAlcanceDeAtaque && ObterJogador() != null)
        {
            // Movimentação orbital se em alcance de ataque
            OrbitarJogador();
        }
        else
        {
            MovimentacaoNormal();
        }
    }

    private void MovimentacaoNormal()
    {
        float limite = distanciaParaChegar * distanciaParaChegar;

        if ((destino - transform.position).sqrMagnitude > limite)
        {
            transform.position = Vector3.MoveTowards(transform.position, destino, velocidadeMovimentoReto * Time.deltaTime);
        }
        else
        {
            EscolherPontoAleatorio();
        }
    }

    private void AtraidoPeloBuracoNegro()
    {
        if (rb == null) return;

        // O buraco negro nasce depois (quando o jogador atira), então procura de novo de tempos em tempos
        if (buracoNegro == null)
        {
            if (Time.time < proximaBuscaBuracoNegro) return;
            proximaBuscaBuracoNegro = Time.time + intervaloBusca;

            buracoNegro = BuscarPorTag(tagBuracoNegro);

            if (buracoNegro == null)
            {
                // Se ele existia e sumiu (foi destruído), o OnTriggerExit nunca vai avisar:
                // solta o UFO para ele não ficar preso no estado de atração para sempre.
                if (buracoNegroFoiEncontrado)
                {
                    buracoNegroFoiEncontrado = false;
                    SetSendoAtraido(false);
                }
                return;
            }
        }

        buracoNegroFoiEncontrado = true;

        Vector3 direcaoAtracao = (buracoNegro.position - transform.position).normalized;
        rb.AddForce(direcaoAtracao * forcaAtracao * Time.deltaTime, ForceMode.Acceleration);
    }

    private void OrbitarJogador()
    {
        float angle = Time.time * velocidadeOrbita;
        Vector3 direcaoOrbitacao = new Vector3(
            Mathf.Cos(angle) * raioOrbita,
            0f, // Altura removida
            Mathf.Sin(angle) * raioOrbita
        );

        transform.position = jogador.position + direcaoOrbitacao;
    }

    private Transform ObterJogador()
    {
        if (jogador == null && Time.time >= proximaBuscaJogador)
        {
            proximaBuscaJogador = Time.time + intervaloBusca;
            jogador = BuscarPorTag(tagJogador);
        }

        return jogador;
    }

    // Sorteia um ponto diferente do destino atual SEM loop aberto (antes: do...while podia travar o Unity)
    private void EscolherPontoAleatorio()
    {
        if (!TemPontosFixosValidos())
        {
            if (Time.time < proximaBuscaPontos) return;
            proximaBuscaPontos = Time.time + intervaloBusca;

            pontosFixos = BuscarTodosPorTag(tagPontos);
            if (!TemPontosFixosValidos()) return;
        }

        // Passo 1: conta quantos pontos são candidatos (existem e estão em posição diferente do destino atual)
        int candidatos = 0;
        for (int i = 0; i < pontosFixos.Length; i++)
        {
            if (EhCandidato(pontosFixos[i])) candidatos++;
        }

        // Só existe 1 ponto (ou todos na mesma posição): mantém o destino atual em vez de travar
        if (candidatos == 0) return;

        // Passo 2: pega o N-ésimo candidato sorteado
        int sorteio = Random.Range(0, candidatos);
        for (int i = 0; i < pontosFixos.Length; i++)
        {
            if (!EhCandidato(pontosFixos[i])) continue;

            if (sorteio == 0)
            {
                destino = pontosFixos[i].position;
                return;
            }

            sorteio--;
        }
    }

    private bool EhCandidato(Transform ponto)
    {
        return ponto != null && (ponto.position - destino).sqrMagnitude > 0.0001f;
    }

    private bool TemPontosFixosValidos()
    {
        if (pontosFixos == null) return false;

        for (int i = 0; i < pontosFixos.Length; i++)
        {
            if (pontosFixos[i] != null) return true;
        }

        return false;
    }

    public void AtualizarEstadoMovimento(bool estadoEmAlcanceDeAtaque)
    {
        emAlcanceDeAtaque = estadoEmAlcanceDeAtaque;
    }

    public void SetSendoAtraido(bool estado)
    {
        sendoAtraido = estado;

        if (rb == null) return;

        if (estado)
        {
            // Garante que o UFO seja controlado pela física durante a atração
            rb.isKinematic = false;

            // Tenta achar o buraco negro na hora (ele pode ter nascido depois do Start)
            if (buracoNegro == null)
            {
                buracoNegro = BuscarPorTag(tagBuracoNegro);
                if (buracoNegro != null) buracoNegroFoiEncontrado = true;
            }
        }
        else
        {
            // Retorna ao estado normal após a atração
            rb.isKinematic = true;
        }
    }

    // ===== Helpers de busca por tag (FindGameObjectWithTag lança exceção se a tag não existe no projeto) =====
    private Transform BuscarPorTag(string tag)
    {
        try
        {
            GameObject go = GameObject.FindGameObjectWithTag(tag);
            return go != null ? go.transform : null;
        }
        catch (UnityException)
        {
            AvisarTagInexistente(tag);
            return null;
        }
    }

    private Transform[] BuscarTodosPorTag(string tag)
    {
        try
        {
            GameObject[] objs = GameObject.FindGameObjectsWithTag(tag);
            Transform[] arr = new Transform[objs.Length];

            for (int i = 0; i < objs.Length; i++)
                arr[i] = objs[i].transform;

            return arr;
        }
        catch (UnityException)
        {
            AvisarTagInexistente(tag);
            return new Transform[0];
        }
    }

    private void AvisarTagInexistente(string tag)
    {
        if (tagsAvisadas.Add(tag))
            Debug.LogWarning("A tag '" + tag + "' não está definida no projeto (Edit > Project Settings > Tags and Layers).");
    }

    private void OnValidate()
    {
        velocidadeMovimentoReto = Mathf.Max(velocidadeMovimentoReto, 0f);
        distanciaParaChegar = Mathf.Max(distanciaParaChegar, 0.01f);
        raioOrbita = Mathf.Max(raioOrbita, 0f);
        forcaAtracao = Mathf.Max(forcaAtracao, 0f);
        intervaloBusca = Mathf.Max(intervaloBusca, 0.1f);
    }
}