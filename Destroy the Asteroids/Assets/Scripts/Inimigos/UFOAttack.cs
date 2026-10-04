using UnityEngine;

public class UFOAttack : MonoBehaviour
{
    [Header("Configurações de Ataque")]
    public GameObject projetilPrefab; // Prefab do projétil
    public Transform pontoDeDisparo; // Ponto onde o projétil será disparado
    public float intervaloDeAtaque = 15f; // Tempo mínimo entre ataques
    public float alcanceDeAtaque = 100f; // Distância máxima para iniciar ataques
    public float velocidadeDoProjetil = 20f; // Velocidade do projétil

    [Tooltip("Segundos até destruir o projétil disparado. 0 = não destrói (o prefab cuida disso, como antes).")]
    public float tempoDeVidaDoProjetil = 0f;

    [Header("Busca do jogador")]
    public string tagDoJogador = "Player";

    [Tooltip("Intervalo (s) entre novas tentativas quando o jogador ainda não existe na cena.")]
    public float intervaloBuscaJogador = 1f;

    private Transform jogador; // Referência ao jogador
    private float cronometroDeAtaque; // Contador para controlar o intervalo entre ataques
    private float proximaBuscaJogador;

    private void Start()
    {
        BuscarJogador();

        if (jogador == null)
        {
            Debug.LogError("Jogador não encontrado! Certifique-se de que há um objeto com a tag '" + tagDoJogador + "' na cena. Vou tentar de novo durante o jogo.");
        }
    }

    private void Update()
    {
        // Se o jogador nasceu depois (ou foi recriado), tenta achar de novo de tempos em tempos
        if (jogador == null)
        {
            if (Time.time >= proximaBuscaJogador)
            {
                proximaBuscaJogador = Time.time + intervaloBuscaJogador;
                BuscarJogador();
            }

            if (jogador == null) return;
        }

        float distanciaQuadrada = (transform.position - jogador.position).sqrMagnitude;

        // Se estiver em alcance, ataca
        if (distanciaQuadrada <= alcanceDeAtaque * alcanceDeAtaque)
        {
            Atacar();
        }
    }

    private void BuscarJogador()
    {
        try
        {
            GameObject playerObj = GameObject.FindWithTag(tagDoJogador);
            if (playerObj != null) jogador = playerObj.transform;
        }
        catch (UnityException)
        {
            // Tag não existe no projeto
            jogador = null;
        }
    }

    private void Atacar()
    {
        // Atualiza o cronômetro de ataque
        cronometroDeAtaque += Time.deltaTime;

        if (cronometroDeAtaque >= intervaloDeAtaque)
        {
            DispararProjetil();
            cronometroDeAtaque = 0f; // Reinicia o cronômetro
        }
    }

    private void DispararProjetil()
    {
        if (projetilPrefab == null)
        {
            Debug.LogError("Prefab do projétil não configurado!");
            return;
        }

        if (pontoDeDisparo == null)
        {
            Debug.LogError("Ponto de disparo não configurado!");
            return;
        }

        if (jogador == null) return;

        // Calcula a direção do jogador (evita vetor zero, que gera aviso no LookRotation)
        Vector3 paraJogador = jogador.position - pontoDeDisparo.position;
        Vector3 direcao = paraJogador.sqrMagnitude > 0.0001f
            ? paraJogador.normalized
            : pontoDeDisparo.forward;

        // Instancia o projétil no ponto de disparo
        GameObject projetil = Instantiate(projetilPrefab, pontoDeDisparo.position, Quaternion.LookRotation(direcao));

        // Configura a velocidade do projétil
        Rigidbody rb = projetil.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = direcao * velocidadeDoProjetil;
        }
        else
        {
            Debug.LogError("O prefab do projétil não possui um componente Rigidbody!");
        }

        if (tempoDeVidaDoProjetil > 0f)
        {
            Destroy(projetil, tempoDeVidaDoProjetil);
        }
    }

    private void OnValidate()
    {
        intervaloDeAtaque = Mathf.Max(intervaloDeAtaque, 0f);
        alcanceDeAtaque = Mathf.Max(alcanceDeAtaque, 0f);
        velocidadeDoProjetil = Mathf.Max(velocidadeDoProjetil, 0f);
        tempoDeVidaDoProjetil = Mathf.Max(tempoDeVidaDoProjetil, 0f);
        intervaloBuscaJogador = Mathf.Max(intervaloBuscaJogador, 0.1f);
    }

    private void OnDrawGizmosSelected()
    {
        // Desenha o alcance de ataque no editor
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, alcanceDeAtaque);
    }
}