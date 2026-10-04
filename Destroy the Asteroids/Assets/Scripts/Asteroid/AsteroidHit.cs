using UnityEngine;
using TMPro;

public class AsteroidHit : MonoBehaviour
{
    [Header("Configurações de Destruição")]
    [SerializeField] private GameObject asteroidExplosion; // Prefab da explosão
    [SerializeField] private float explosionLifetime = 2f; // Tempo de vida da explosão
    [SerializeField] private float asteroidDestroyDelay = 0f; // Tempo antes de destruir o asteroide

    [Header("Áudio")]
    [SerializeField] private AudioClip explosionSound; // Som da explosão
    [SerializeField] private float audioVolume = 1f;

    [Header("Referências Externas")]
    [SerializeField] private GameObject popupCanvas; // Prefab do popup de pontuação

    [Tooltip("Tempo para destruir o popup. 0 = não destrói (use 0 se o prefab já tem auto-destruição).")]
    [SerializeField] private float popupLifetime = 0f;

    // Referências compartilhadas por todos os asteroides (evita Find em cada instância).
    // Se o objeto for destruído (troca de cena, por exemplo), a checagem "== null" do Unity
    // detecta e a referência é buscada de novo.
    private static PontoController s_gameController;
    private static Transform s_playerTransform;

    // Avisos de configuração aparecem uma vez só, para não lotar o Console
    private static bool s_avisouExplosaoAusente;
    private static bool s_avisouPopupAusente;
    private static bool s_avisouPlayerAusente;

    private bool jaDestruido;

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
        if (asteroidExplosion == null && !s_avisouExplosaoAusente)
        {
            s_avisouExplosaoAusente = true;
            Debug.LogError("O prefab de explosão não foi atribuído ao campo 'Asteroid Explosion'!", this);
        }

        if (popupCanvas == null && !s_avisouPopupAusente)
        {
            s_avisouPopupAusente = true;
            Debug.LogError("O prefab do popup de pontuação não foi atribuído ao campo 'Popup Canvas'!", this);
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

    public void HandleAsteroidDestruction()
    {
        // Evita explodir e pontuar duas vezes (dois tiros no mesmo frame, delay > 0, laser contínuo etc.)
        if (jaDestruido) return;
        jaDestruido = true;

        // Toca o áudio
        PlayExplosionSound();

        // Instancia a explosão
        CreateExplosion();

        int asteroidScore = CalculateScore();
        ShowScorePopup(asteroidScore);

        PontoController gameController = GameController;

        if (gameController != null)
        {
            gameController.UpdatePlayerScore(asteroidScore);
        }
        else
        {
            Debug.LogWarning("GameController não encontrado. Não foi possível atualizar a pontuação!", this);
        }

        Destroy(gameObject, asteroidDestroyDelay);
    }

    private void CreateExplosion()
    {
        if (asteroidExplosion == null) return; // Já avisado no Awake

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
        if (popupCanvas == null) return; // Já avisado no Awake

        Transform playerTransform = PlayerTransform;

        if (playerTransform == null)
        {
            if (!s_avisouPlayerAusente)
            {
                s_avisouPlayerAusente = true;
                Debug.LogWarning("Objeto com a tag 'Player' não encontrado. Não foi possível exibir o popup de pontuação.", this);
            }
            return;
        }

        GameObject asteroidPopup = Instantiate(popupCanvas, transform.position, Quaternion.identity);

        // Procura o texto no primeiro filho (como antes); se não houver, procura em qualquer filho
        TextMeshProUGUI scoreText = asteroidPopup.transform.childCount > 0
            ? asteroidPopup.transform.GetChild(0).GetComponent<TextMeshProUGUI>()
            : null;

        if (scoreText == null)
            scoreText = asteroidPopup.GetComponentInChildren<TextMeshProUGUI>();

        if (scoreText != null)
            scoreText.text = score.ToString();
        else
            Debug.LogWarning("O prefab do popup não possui um TextMeshProUGUI.", popupCanvas);

        float scaleMultiplier = Vector3.Distance(transform.position, Vector3.zero) / 10f;
        asteroidPopup.transform.localScale = transform.localScale * (scaleMultiplier / 2f);

        Vector3 directionToPlayer = playerTransform.position - asteroidPopup.transform.position;
        if (directionToPlayer.sqrMagnitude > 0.0001f)
            asteroidPopup.transform.forward = directionToPlayer.normalized;

        if (popupLifetime > 0f)
            Destroy(asteroidPopup, popupLifetime);
    }
}