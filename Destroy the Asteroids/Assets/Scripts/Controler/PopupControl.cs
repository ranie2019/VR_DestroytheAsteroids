using UnityEngine;
using TMPro;

// IMPORTANTE: o nome do arquivo precisa ser igual ao nome da classe (PopupController.cs).
// No upload o arquivo se chamava PopupControl.cs; com esse nome o Unity não consegue
// anexar o script a nenhum objeto.
public class PopupController : MonoBehaviour
{
    [Header("Configuração de Animação")]
    [Tooltip("Velocidade de movimento para cima do popup.")]
    [SerializeField] private float floatSpeed = 2.0f;

    [Tooltip("Tempo de vida do popup.")]
    [SerializeField] private float lifetime = 1.5f;

    [Tooltip("Se ligado, sobe no eixo Y do mundo. Desligado (padrão) sobe no eixo 'para cima' do próprio popup, como antes.")]
    [SerializeField] private bool moverNoEixoDoMundo = false;

    private TextMeshProUGUI scoreText;

    private void Awake()
    {
        // Busca automática do componente TextMeshProUGUI
        scoreText = GetComponentInChildren<TextMeshProUGUI>();
    }

    private void Start()
    {
        // Destrói o popup após o tempo de vida
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        // Move o popup para cima ao longo do tempo
        Space espaco = moverNoEixoDoMundo ? Space.World : Space.Self;
        transform.Translate(Vector3.up * floatSpeed * Time.deltaTime, espaco);
    }

    /// <summary>
    /// Define o texto do popup para exibir a pontuação.
    /// </summary>
    /// <param name="text">Texto a ser exibido.</param>
    public void SetScoreText(string text)
    {
        // Se for chamado antes do Awake (logo após Instantiate), busca o componente agora
        if (scoreText == null)
            scoreText = GetComponentInChildren<TextMeshProUGUI>(true);

        if (scoreText != null)
        {
            scoreText.text = text;
        }
    }

    private void OnValidate()
    {
        lifetime = Mathf.Max(lifetime, 0.05f);
    }
}