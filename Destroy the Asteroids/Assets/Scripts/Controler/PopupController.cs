using UnityEngine;
using TMPro;

public class PopupController : MonoBehaviour
{
    [Header("Configura��o de Anima��o")]
    [Tooltip("Velocidade de movimento para cima do popup.")]
    [SerializeField] private float floatSpeed = 2.0f;

    [Tooltip("Tempo de vida do popup.")]
    [SerializeField] private float lifetime = 1.5f;

    [Tooltip("Se ligado, sobe no eixo Y do mundo. Desligado (padr�o) sobe no eixo 'para cima' do pr�prio popup, como antes.")]
    [SerializeField] private bool moverNoEixoDoMundo = false;

    private TextMeshProUGUI scoreText;
    private Transform cameraTransform;
    private float tempoExibido;
    private float opacidadeOriginal;
    private bool alertaPersistente;

    private void Awake()
    {
        // Busca autom�tica do componente TextMeshProUGUI
        scoreText = GetComponentInChildren<TextMeshProUGUI>();
        if (scoreText != null) opacidadeOriginal = scoreText.alpha;
        if (Camera.main != null) cameraTransform = Camera.main.transform;
    }

    private void Start()
    {
        // Destr�i o popup ap�s o tempo de vida
        if (!alertaPersistente) Destroy(gameObject, lifetime);
    }

    private void LateUpdate()
    {
        // Move o popup para cima ao longo do tempo
        Space espaco = moverNoEixoDoMundo ? Space.World : Space.Self;
        if (!alertaPersistente)
            transform.Translate(Vector3.up * (floatSpeed * transform.localScale.y * Time.deltaTime), espaco);

        if (cameraTransform != null)
        {
            Vector3 direcao = cameraTransform.position - transform.position;
            if (direcao.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(direcao, Vector3.up);
        }

        if (alertaPersistente) return;

        tempoExibido += Time.deltaTime;
        if (scoreText != null)
        {
            float opacidade = Mathf.Clamp01((lifetime - tempoExibido) / (lifetime * 0.4f));
            scoreText.alpha = opacidadeOriginal * opacidade;
        }
    }

    /// <summary>
    /// Define o texto do popup para exibir a pontua��o.
    /// </summary>
    /// <param name="text">Texto a ser exibido.</param>
    public void SetScoreText(string text)
    {
        // Se for chamado antes do Awake (logo ap�s Instantiate), busca o componente agora
        if (scoreText == null)
            scoreText = GetComponentInChildren<TextMeshProUGUI>(true);

        if (scoreText != null)
        {
            scoreText.text = text;
        }
    }

    public void ConfigurarAlertaDeImpacto()
    {
        ConfigurarAlerta("IMPACT", new Color(1f, 0.63f, 0.25f));
    }

    public void ConfigurarAlerta(string mensagem, Color cor)
    {
        alertaPersistente = true;
        SetScoreText(mensagem);
        if (scoreText == null) return;
        scoreText.color = cor;
        if (mensagem.Length > 8)
        {
            scoreText.textWrappingMode = TextWrappingModes.NoWrap;
            scoreText.fontSizeMax = scoreText.fontSize;
            scoreText.fontSizeMin = scoreText.fontSize * 0.42f;
            scoreText.enableAutoSizing = true;
        }
    }

    private void OnValidate()
    {
        lifetime = Mathf.Max(lifetime, 0.05f);
    }
}