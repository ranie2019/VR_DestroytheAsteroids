using UnityEngine;

public class PlacarRecords : MonoBehaviour
{
    [Header("Fonte da Pontuação")]
    [SerializeField] private PontoController pontoController;

    [Header("Persistência dos records")]
    [SerializeField] private SaveRecords saveRecords;

    private int pontuacaoFinalPendente = -1;
    private bool aguardandoNome = false;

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
        aguardandoNome = true;
    }

    /// <summary>
    /// O teclado deve chamar essa função passando o nome digitado.
    /// Exemplo:
    /// placarRecords.ConfirmarNomeDoJogador("RANIE");
    /// </summary>
    public void ConfirmarNomeDoJogador(string nomeJogador)
    {
        if (saveRecords == null)
        {
            Debug.LogWarning("PlacarRecords: SaveRecords não foi atribuído; o record não foi salvo.");
            return;
        }

        if (!aguardandoNome || pontuacaoFinalPendente < 0)
        {
            Debug.LogWarning("PlacarRecords: não há pontuação pendente. Chame RegistrarPontuacaoFinal() quando o jogo acabar, antes de confirmar o nome.");
            return;
        }

        // Nome vazio é tratado pelo SaveRecords (usa o nomePadrao dele)
        string nomeLimpo = string.IsNullOrWhiteSpace(nomeJogador) ? "" : nomeJogador.Trim();

        saveRecords.RegistrarNovoRecord(nomeLimpo, pontuacaoFinalPendente);

        pontuacaoFinalPendente = -1;
        aguardandoNome = false;
    }

    /// <summary>
    /// Cancela a pontuação pendente atual.
    /// </summary>
    public void CancelarPontuacaoPendente()
    {
        pontuacaoFinalPendente = -1;
        aguardandoNome = false;
    }

    /// <summary>
    /// Retorna se existe pontuação aguardando nome.
    /// </summary>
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