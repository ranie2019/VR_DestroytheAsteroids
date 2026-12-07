using UnityEngine;

public class PlacarRecords : MonoBehaviour
{
    [Header("Fonte da Pontuação")]
    [SerializeField] private PontoController pontoController;

    [Header("Persistência dos records")]
    [SerializeField] private SaveRecords saveRecords;
    [SerializeField] private PlacarOnlineClient placarOnline;

    private int pontuacaoFinalPendente = -1;
    private bool aguardandoNome = false;
    private int duracaoFinalMs;
    public event System.Action NomeConfirmado;

    private void Awake()
    {
        // Só preenche se esquecerem de arrastar no Inspector
        if (saveRecords == null)
            saveRecords = FindFirstObjectByType<SaveRecords>(FindObjectsInactive.Include);

        if (pontoController == null)
            pontoController = FindFirstObjectByType<PontoController>(FindObjectsInactive.Include);
    }

    private void Start()
    {
        if (saveRecords == null)
        {
            Debug.LogWarning("PlacarRecords: SaveRecords não foi atribuído e não foi encontrado na cena.");
            return;
        }

        // Mantido: funciona mesmo que o SaveRecords esteja inativo (o Start dele não rodaria)
        saveRecords.CarregarRecordsNoPlacar();
    }

    /// <summary>
    /// Chame essa função quando o jogo acabar.
    /// Ela captura a pontuação final da partida e deixa pronta para salvar.
    /// </summary>
    public void RegistrarPontuacaoFinal()
    {
        if (pontoController == null)
        {
            Debug.LogWarning("PlacarRecords: PontoController não foi atribuído; a pontuação final não foi registrada.");
            return;
        }

        pontuacaoFinalPendente = pontoController.GetPontosFinais();
        duracaoFinalMs = pontoController.DuracaoFinalMs;
        aguardandoNome = true;
        if (placarOnline != null) placarOnline.MostrarFimDaRodada();
    }

    /// <summary>
    /// O teclado deve chamar essa função passando o nome digitado.
    /// Exemplo:
    /// placarRecords.ConfirmarNomeDoJogador("RANIE");
    /// </summary>
    public bool ConfirmarNomeDoJogador(string nomeJogador)
    {
        if (saveRecords == null || !aguardandoNome || pontuacaoFinalPendente < 0
            || string.IsNullOrWhiteSpace(nomeJogador)) return false;

        saveRecords.RegistrarNovoRecord(nomeJogador.Trim(), pontuacaoFinalPendente, duracaoFinalMs);
        if (placarOnline != null) placarOnline.RegistrarResultado(nomeJogador.Trim(), pontuacaoFinalPendente, duracaoFinalMs);
        pontuacaoFinalPendente = -1;
        aguardandoNome = false;
        NomeConfirmado?.Invoke();
        return true;
    }

    /// <summary>
    /// Retorna se existe pontuação aguardando nome.
    /// </summary>
    public bool EditandoLocalizacao => placarOnline != null && placarOnline.EditandoLocalizacao;

    public bool ConfirmarLocalizacao(string texto) => placarOnline != null && placarOnline.ConfirmarLocalizacao(texto);

    public void OcultarPlacarOnline()
    {
        if (placarOnline != null) placarOnline.Ocultar();
    }

    public bool EstaAguardandoNome()
    {
        return aguardandoNome;
    }

    /// <summary>
    /// Retorna a pontuação final pendente.
    /// </summary>
    public int GetPontuacaoFinalPendente()
    {
        return pontuacaoFinalPendente;
    }

    /// <summary>
    /// Recarrega manualmente o placar salvo.
    /// </summary>
    public void RecarregarPlacar()
    {
        if (saveRecords == null)
        {
            return;
        }

        saveRecords.CarregarRecordsNoPlacar();
    }
}