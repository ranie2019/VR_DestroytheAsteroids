using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerDano : MonoBehaviour
{
    [Header("Configura��o de Vida")]
    [SerializeField] private int vidaInicial = 3;
    private int vidaAtual;
    [SerializeField] private TextMeshProUGUI vidaTextMeshPro;

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverUI;

    [Header("Spawners")]
    [SerializeField] private MonoBehaviour[] asteroidSpawnerScripts;

    [Header("Objetos a Desabilitar")]
    [SerializeField] private GameObject[] objetosParaDesabilitar;

    [Header("�udio de Explos�o")]
    [SerializeField] private AudioClip explosionClip;
    [SerializeField] private AudioSource audioSource;

    [Header("Efeito de Dano")]
    [SerializeField] private Canvas danoCanvas;
    [SerializeField] private float duracaoDanoImage = 0.5f;
    [SerializeField] private AudioClip danoClip;

    [Header("Dist�ncia do Canvas de Dano")]
    [SerializeField] private float distanciaDanoCanvas = 2f;

    [Header("Sistema de Placar")]
    [SerializeField] private GameObject record;
    [SerializeField] private GameObject teclado;

    private bool gameOverAtivo = false;
    private Camera mainCamera;
    private PontoController pontoController;
    [SerializeField] private AudioPlayer musicaDaRodada;
    [SerializeField] private GameOver resultadoDaRodada;
    private Color corNormalDaVida;
    private bool vidaCritica;
    [SerializeField, Min(0f)] private float intervaloEntreDanos = 0.85f;
    private float proximoDano;
    private float fimDoFeedback;
    private CanvasGroup danoVisual;

    private void Start()
    {
        vidaAtual = vidaInicial;
        if (vidaTextMeshPro != null) corNormalDaVida = vidaTextMeshPro.color;
        AtualizarUIVida();
        ValidateReferences();

        mainCamera = Camera.main;
        pontoController = FindFirstObjectByType<PontoController>();

        if (danoCanvas != null)
        {
            if (!danoCanvas.TryGetComponent(out danoVisual))
                danoVisual = danoCanvas.gameObject.AddComponent<CanvasGroup>();
            danoVisual.blocksRaycasts = false;
            danoVisual.interactable = false;
            danoCanvas.gameObject.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (vidaTextMeshPro != null && vidaCritica)
        {
            bool rodadaAtiva = pontoController == null || !pontoController.RodadaEncerrada;
            float pulso = rodadaAtiva ? 0.68f + Mathf.Sin(Time.time * 5.4f) * 0.23f : 0f;
            vidaTextMeshPro.color = Color.Lerp(corNormalDaVida, new Color(1f, 0.21f, 0.12f, corNormalDaVida.a), pulso);
        }
        if (danoVisual == null || !danoCanvas.gameObject.activeSelf) return;

        float tempoRestante = fimDoFeedback - Time.time;
        if (tempoRestante <= 0f)
        {
            danoCanvas.gameObject.SetActive(false);
            return;
        }

        danoVisual.alpha = Mathf.Clamp01(tempoRestante / duracaoDanoImage);
        if (mainCamera != null)
        {
            Vector3 playerPosition = transform.position;
            Vector3 cameraForward = mainCamera.transform.forward;

            danoCanvas.transform.position = playerPosition + cameraForward.normalized * distanciaDanoCanvas;

            Vector3 directionToLook = (mainCamera.transform.position - danoCanvas.transform.position).normalized;
            Quaternion rotation = Quaternion.LookRotation(directionToLook);
            Vector3 eulerRotation = rotation.eulerAngles;
            eulerRotation.x = 0f;
            danoCanvas.transform.rotation = Quaternion.Euler(eulerRotation);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Inimigo") && !gameOverAtivo
            && (pontoController == null || !pontoController.RodadaEncerrada))
        {
            if (Time.time < proximoDano) return;

            proximoDano = Time.time + intervaloEntreDanos;
            vidaAtual--;
            AtualizarUIVida();

            Destroy(collision.gameObject);

            ExibirDanoCanvas();
            TocarSomDano();

            if (vidaAtual <= 0)
            {
                HandleGameOver();
            }
        }
    }

    private void AtualizarUIVida()
    {
        vidaCritica = vidaAtual == 1;
        if (musicaDaRodada != null) musicaDaRodada.DefinirUltimaVida(vidaCritica);
        if (vidaTextMeshPro != null)
        {
            vidaTextMeshPro.text = vidaAtual.ToString();
            if (!vidaCritica) vidaTextMeshPro.color = corNormalDaVida;
        }
        else
        {
            Debug.LogWarning("TextMeshProUGUI n�o atribu�do!");
        }
    }

    private void HandleGameOver()
    {
        if (gameOverAtivo) return;

        if (pontoController != null && !pontoController.TentarEncerrarRodada()) return;

        gameOverAtivo = true;
        if (resultadoDaRodada != null) resultadoDaRodada.ExibirResultado("OUT OF LIVES", pontoController);
        if (musicaDaRodada != null) musicaDaRodada.PlayGameOverAudio();
        DemoTimer timer = FindFirstObjectByType<DemoTimer>();
        if (timer != null) timer.StopTimer();

        if (explosionClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(explosionClip);
        }

        if (pontoController != null) pontoController.PlacarOffline();
        FindFirstObjectByType<PlacarRecords>()?.RegistrarPontuacaoFinal();

        ShowGameOverUI();
        FreezeSpawners();
        DestroyAllAsteroids();
        DesabilitarObjetos();

        // ATIVA TECLADO
        if (teclado != null)
        {
            teclado.SetActive(true);
            teclado.transform.position = new Vector3(0f, 2.88f, 3.69f);
        }

        // ATIVA PLACAR
        if (record != null)
        {
            record.SetActive(true);
            record.transform.position = new Vector3(-5.2f, 3.5f, 5.1f);
        }

        Debug.Log("Game Over! O jogador perdeu todas as vidas.");
    }

    private void ShowGameOverUI()
    {
        if (gameOverUI != null)
        {
            gameOverUI.SetActive(true);
            EnableAllChildren(gameOverUI);
        }
        else
        {
            Debug.LogWarning("GameOver UI n�o atribu�do!");
        }
    }

    private void FreezeSpawners()
    {
        foreach (var spawner in asteroidSpawnerScripts)
        {
            if (spawner != null && spawner.enabled)
            {
                spawner.enabled = false;
            }
        }
    }

    private void DestroyAllAsteroids()
    {
        foreach (GameObject asteroid in GameObject.FindGameObjectsWithTag("Asteroid"))
        {
            Destroy(asteroid);
        }
    }

    private void DesabilitarObjetos()
    {
        foreach (GameObject obj in objetosParaDesabilitar)
        {
            if (obj != null)
            {
                obj.SetActive(false);
            }
        }
    }

    private void EnableAllChildren(GameObject parent)
    {
        foreach (Transform child in parent.transform)
        {
            child.gameObject.SetActive(true);
            EnableAllChildren(child.gameObject);
        }
    }

    public void ResetarVida()
    {
        vidaAtual = vidaInicial;
        gameOverAtivo = false;
        proximoDano = 0f;
        if (danoCanvas != null) danoCanvas.gameObject.SetActive(false);
        AtualizarUIVida();
    }

    private void ExibirDanoCanvas()
    {
        if (danoVisual == null || duracaoDanoImage <= 0f) return;

        fimDoFeedback = Time.time + duracaoDanoImage;
        danoVisual.alpha = 1f;
        danoCanvas.gameObject.SetActive(true);
    }

    private void TocarSomDano()
    {
        if (danoClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(danoClip);
        }
    }

    private void ValidateReferences()
    {
        if (asteroidSpawnerScripts.Length == 0)
            Debug.LogWarning("Nenhum spawner de asteroides atribu�do.");

        if (audioSource == null)
            Debug.LogWarning("AudioSource n�o atribu�do.");

        if (gameOverUI == null)
            Debug.LogWarning("GameOver UI n�o atribu�do.");

        if (danoCanvas == null)
            Debug.LogWarning("Canvas de Dano n�o atribu�do.");

        if (danoClip == null)
            Debug.LogWarning("�udio de Dano n�o atribu�do.");
    }
}