using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class AsteroidHit : MonoBehaviour
{
    [Header("Configura��es de Destrui��o")]
    [SerializeField] private GameObject asteroidExplosion; // Prefab da explos�o
    [SerializeField] private float explosionLifetime = 2f; // Tempo de vida da explos�o
    [SerializeField] private float asteroidDestroyDelay = 0f; // Tempo antes de destruir o asteroide

    [Header("�udio")]
    [SerializeField] private AudioClip explosionSound; // Som da explos�o
    [SerializeField] private float audioVolume = 1f;

    [Header("Refer�ncias Externas")]
    [SerializeField] private GameObject popupCanvas; // Prefab do popup de pontua��o

    [Tooltip("Tempo para destruir o popup. 0 = n�o destr�i (use 0 se o prefab j� tem auto-destrui��o).")]
    [SerializeField] private float popupLifetime = 0f;

    // Refer�ncias compartilhadas por todos os asteroides (evita Find em cada inst�ncia).
    // Se o objeto for destru�do (troca de cena, por exemplo), a checagem "== null" do Unity
    // detecta e a refer�ncia � buscada de novo.
    private static PontoController s_gameController;
    private static Transform s_playerTransform;

    // Avisos de configura��o aparecem uma vez s�, para n�o lotar o Console
    private static bool s_avisouExplosaoAusente;
    private static bool s_avisouPopupAusente;
    private static bool s_avisouPlayerAusente;

    private static readonly HashSet<AsteroidHit> asteroidesAtivos = new HashSet<AsteroidHit>();
    private bool jaDestruido;
    private Rigidbody corpo;
    private BuracoNegro buracoQueCapturou;
    private Vector3 velocidadeAntesDaCaptura;
    private Vector3 rotacaoAntesDaCaptura;
    private bool colisoesAntesDaCaptura;
    private RigidbodyInterpolation interpolacaoAntesDaCaptura;
    private CollisionDetectionMode deteccaoAntesDaCaptura;
    public bool EstaDestruido => jaDestruido;
    public bool EstaCapturado => buracoQueCapturou != null;

    private void OnEnable() => asteroidesAtivos.Add(this);
    private void OnDisable()
    {
        asteroidesAtivos.Remove(this);
        if (buracoQueCapturou != null) LiberarDoBuracoNegro(buracoQueCapturou);
    }

    public static AsteroidHit EncontrarParaCaptura(Vector3 centro, float alcanceAoQuadrado)
    {
        AsteroidHit maisProximo = null;
        foreach (AsteroidHit alvo in asteroidesAtivos)
        {
            if (alvo == null || alvo.jaDestruido || alvo.buracoQueCapturou != null
                || alvo.corpo == null || alvo.corpo.isKinematic || !alvo.CompareTag("Asteroid")) continue;

            float distancia = (alvo.corpo.position - centro).sqrMagnitude;
            if (distancia > alcanceAoQuadrado) continue;

            alcanceAoQuadrado = distancia;
            maisProximo = alvo;
        }
        return maisProximo;
    }

    public void CapturarPeloBuracoNegro(BuracoNegro buraco)
    {
        buracoQueCapturou = buraco;
        velocidadeAntesDaCaptura = corpo.linearVelocity;
        rotacaoAntesDaCaptura = corpo.angularVelocity;
        colisoesAntesDaCaptura = corpo.detectCollisions;
        interpolacaoAntesDaCaptura = corpo.interpolation;
        deteccaoAntesDaCaptura = corpo.collisionDetectionMode;

        corpo.detectCollisions = false;
        corpo.collisionDetectionMode = CollisionDetectionMode.Discrete;
        corpo.interpolation = RigidbodyInterpolation.None;
        corpo.isKinematic = true;
    }

    public void LiberarDoBuracoNegro(BuracoNegro buraco)
    {
        if (buracoQueCapturou != buraco) return;

        buracoQueCapturou = null;
        corpo.position = transform.position;
        corpo.isKinematic = false;
        corpo.collisionDetectionMode = deteccaoAntesDaCaptura;
        corpo.interpolation = interpolacaoAntesDaCaptura;
        corpo.linearVelocity = velocidadeAntesDaCaptura;
        corpo.angularVelocity = rotacaoAntesDaCaptura;
        corpo.detectCollisions = colisoesAntesDaCaptura;
    }

    public bool ConsumirPeloBuracoNegro(BuracoNegro buraco)
    {
        if (buracoQueCapturou != buraco || jaDestruido) return false;

        jaDestruido = true;
        RegistrarDerrubada();
        buracoQueCapturou = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }

    public static Transform EncontrarAlvo(string tagAlvo, Vector3 origem)
    {
        Transform melhor = null;
        float menorDistancia = float.PositiveInfinity;
        if (tagAlvo == "Asteroid")
        {
            foreach (AsteroidHit alvo in asteroidesAtivos)
            {
                if (alvo != null && !alvo.jaDestruido && alvo.buracoQueCapturou == null && alvo.CompareTag(tagAlvo))
                    ConsiderarAlvo(alvo.transform);
            }

            if (melhor != null) return melhor;
        }

        foreach (GameObject alvo in GameObject.FindGameObjectsWithTag(tagAlvo))
        {
            if (!alvo.TryGetComponent(out AsteroidHit impacto) || (!impacto.jaDestruido && impacto.buracoQueCapturou == null))
                ConsiderarAlvo(alvo.transform);
        }
        return melhor;

        void ConsiderarAlvo(Transform candidato)
        {
            float distancia = (candidato.position - origem).sqrMagnitude;
            if (distancia >= menorDistancia) return;
            menorDistancia = distancia;
            melhor = candidato;
        }
    }

    public static AsteroidHit EncontrarImpactoIminente(Collider superficie, float segundos, out float tempoAteImpacto)
    {
        AsteroidHit ameaca = null;
        float menorTempo = segundos;
        foreach (AsteroidHit alvo in asteroidesAtivos)
        {
            if (alvo == null || alvo.jaDestruido || alvo.buracoQueCapturou != null
                || alvo.corpo == null || !alvo.CompareTag("Asteroid")) continue;

            Vector3 velocidade = alvo.corpo.linearVelocity;
            float rapidez = velocidade.magnitude;
            if (rapidez <= 0.01f) continue;

            Ray rota = new Ray(alvo.corpo.position, velocidade / rapidez);
            if (!superficie.Raycast(rota, out RaycastHit impacto, rapidez * menorTempo)) continue;

            menorTempo = impacto.distance / rapidez;
            ameaca = alvo;
        }
        tempoAteImpacto = ameaca != null ? menorTempo : float.PositiveInfinity;
        return ameaca;
    }

    public static bool DestruirAlvo(GameObject alvo, int? pontos = null)
    {
        AsteroidHit impacto = alvo.GetComponentInParent<AsteroidHit>();
        if (impacto != null) return impacto.Destruir(pontos);

        Destroy(alvo);
        return true;
    }

    private static PontoController GameController
    {
        get
        {
            if (s_gameController == null)
                s_gameController = FindAnyObjectByType<PontoController>();

            return s_gameController;
        }
    }

    private static Transform PlayerTransform
    {
        get
        {
            if (s_playerTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                    s_playerTransform = player.transform;
            }

            return s_playerTransform;
        }
    }

    private void Awake()
    {
        TryGetComponent(out corpo);
        if (asteroidExplosion == null && !s_avisouExplosaoAusente)
        {
            s_avisouExplosaoAusente = true;
            Debug.LogError("O prefab de explos�o n�o foi atribu�do ao campo 'Asteroid Explosion'!", this);
        }

        if (popupCanvas == null && !s_avisouPopupAusente)
        {
            s_avisouPopupAusente = true;
            Debug.LogError("O prefab do popup de pontua��o n�o foi atribu�do ao campo 'Popup Canvas'!", this);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Laser"))
        {
            HandleAsteroidDestruction();
            Destroy(collision.gameObject);
        }
    }

    public void HandleAsteroidDestruction() => Destruir(null);

    private bool Destruir(int? pontos)
    {
        // Evita explodir e pontuar duas vezes (dois tiros no mesmo frame, delay > 0, laser cont�nuo etc.)
        if (jaDestruido || buracoQueCapturou != null) return false;
        jaDestruido = true;
        RegistrarDerrubada();

        // Toca o �udio
        PlayExplosionSound();

        // Instancia a explos�o
        CreateExplosion();

        int asteroidScore = pontos ?? CalculateScore();
        ShowScorePopup(asteroidScore);

        PontoController gameController = GameController;

        if (gameController != null)
        {
            gameController.UpdatePlayerScore(asteroidScore);
        }
        else
        {
            Debug.LogWarning("GameController n�o encontrado. N�o foi poss�vel atualizar a pontua��o!", this);
        }

        Destroy(gameObject, asteroidDestroyDelay);
        return true;
    }

    private void RegistrarDerrubada()
    {
        PontoController placar = GameController;
        if (placar == null) return;
        if (TryGetComponent<DroneUfo>(out _)) placar.RegistrarDerrubada(drone: true);
        else if (TryGetComponent<AsteroidMovement>(out _)) placar.RegistrarDerrubada(drone: false);
    }

    private void CreateExplosion()
    {
        if (asteroidExplosion == null) return; // J� avisado no Awake

        GameObject explosion = Instantiate(asteroidExplosion, transform.position, transform.rotation);
        Destroy(explosion, explosionLifetime);
    }

    private void PlayExplosionSound()
    {
        if (explosionSound != null)
        {
            AudioSource.PlayClipAtPoint(explosionSound, transform.position, audioVolume);
        }
    }

    private int CalculateScore()
    {
        float distanceFromCenter = Vector3.Distance(transform.position, Vector3.zero);
        return Mathf.Max(1, (int)distanceFromCenter);
    }

    private void ShowScorePopup(int score)
    {
        if (popupCanvas == null) return; // J� avisado no Awake

        Transform playerTransform = PlayerTransform;

        if (playerTransform == null)
        {
            if (!s_avisouPlayerAusente)
            {
                s_avisouPlayerAusente = true;
                Debug.LogWarning("Objeto com a tag 'Player' n�o encontrado. N�o foi poss�vel exibir o popup de pontua��o.", this);
            }
            return;
        }

        ExibirPontuacao(popupCanvas, transform.position, playerTransform, score, popupLifetime);
    }

    public static void ExibirPontuacao(GameObject prefab, Vector3 posicao, int score)
    {
        Transform jogador = PlayerTransform;
        if (prefab != null && jogador != null) ExibirPontuacao(prefab, posicao, jogador, score, 0f);
    }

    private static void ExibirPontuacao(GameObject prefab, Vector3 posicao, Transform playerTransform, int score, float popupLifetime)
    {
        GameObject asteroidPopup = Instantiate(prefab, posicao, Quaternion.identity);

        // Procura o texto no primeiro filho (como antes); se n�o houver, procura em qualquer filho
        TextMeshProUGUI scoreText = asteroidPopup.transform.childCount > 0
            ? asteroidPopup.transform.GetChild(0).GetComponent<TextMeshProUGUI>()
            : null;

        if (scoreText == null)
            scoreText = asteroidPopup.GetComponentInChildren<TextMeshProUGUI>();

        if (scoreText != null)
            scoreText.text = $"+{score:N0}";
        else
            Debug.LogWarning("O prefab do popup n�o possui um TextMeshProUGUI.", prefab);

        float distancia = Vector3.Distance(posicao, playerTransform.position);
        float tamanho = Mathf.Max(0.075f, distancia * 0.09f);
        asteroidPopup.transform.localScale = Vector3.one * tamanho;

        Vector3 directionToPlayer = playerTransform.position - asteroidPopup.transform.position;
        if (directionToPlayer.sqrMagnitude > 0.0001f)
            asteroidPopup.transform.forward = directionToPlayer.normalized;

        if (popupLifetime > 0f)
            Destroy(asteroidPopup, popupLifetime);
    }
}