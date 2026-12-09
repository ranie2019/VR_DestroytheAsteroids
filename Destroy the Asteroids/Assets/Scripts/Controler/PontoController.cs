using UnityEngine;
using TMPro;

public class PontoController : MonoBehaviour
{
    [Header("Referência do placar principal (UI)")]
    [SerializeField] private TextMeshProUGUI placarTexto;

    [Header("Referência do recorde (UI)")]
    [SerializeField] private TextMeshProUGUI recordeTexto;

    [Header("Compatibilidade antiga")]
    [SerializeField] private GameObject[] recordesUI;

    [Header("Configuração")]
    [SerializeField] private bool resetarPontuacaoAoIniciar = true;
    [SerializeField] private string chaveRecordeSalvo = "recordeSalvo";

    private int pontosAtuais = 0;
    private bool rodadaEncerrada;
    private double inicioDaRodada = -1d;
    public int DuracaoFinalMs { get; private set; }
    public int RecordeAntesDaRodada { get; private set; }
    public int VersaoDaRodada { get; private set; }
    public int AsteroidesDerrubados { get; private set; }
    public int DronesDerrubados { get; private set; }

    public void RegistrarDerrubada(bool drone)
    {
        if (rodadaEncerrada || inicioDaRodada < 0d) return;
        if (drone) DronesDerrubados++;
        else AsteroidesDerrubados++;
    }

    public bool RodadaEncerrada => rodadaEncerrada;
    public bool RodadaEmAndamento => !rodadaEncerrada && inicioDaRodada >= 0d;

    public bool TentarEncerrarRodada()
    {
        if (rodadaEncerrada) return false;

        rodadaEncerrada = true;
        double duracaoMs = inicioDaRodada < 0d ? 0d : (Time.timeAsDouble - inicioDaRodada) * 1000d;
        DuracaoFinalMs = (int)System.Math.Clamp(duracaoMs, 0d, int.MaxValue);
        SalvarRecordePendente();
        return true;
    }
    private int maiorPontuacao = 0;

    // Há um recorde novo gravado na memória do PlayerPrefs que ainda não foi enviado ao disco
    private bool recordePendenteDeSalvar = false;

    // Mantido apenas para compatibilidade com scripts antigos
    private int ultimoIndiceSalvo = -1;

    private void Awake()
    {
        // O recorde é carregado no Awake: se algum script somar pontos antes do Start,
        // a comparação já usa o recorde real (antes ele valia 0 e podia sobrescrever o recorde salvo).
        maiorPontuacao = PlayerPrefs.GetInt(chaveRecordeSalvo, 0);
    }

    private void Start()
    {
        if (resetarPontuacaoAoIniciar)
            pontosAtuais = 0;

        AtualizarPlacarUI();
        AtualizarRecordeUI();
    }

    private void OnApplicationPause(bool pausado)
    {
        // No Quest/Android o app pode ser encerrado sem OnApplicationQuit
        if (pausado)
            SalvarRecordePendente();
    }

    private void OnApplicationQuit()
    {
        SalvarRecordePendente();
    }

    private void OnDestroy()
    {
        SalvarRecordePendente();
    }

    /// <summary>
    /// Adiciona pontos à pontuação atual do jogador.
    /// </summary>
    public void AddPontos(int pontos)
    {
        if (!RodadaEmAndamento) return;

        long novaPontuacao = (long)pontosAtuais + pontos;
        pontosAtuais = (int)System.Math.Clamp(novaPontuacao, 0L, int.MaxValue);

        AtualizarPlacarUI();
        AtualizarRecordeSeNecessario();
    }

    /// <summary>
    /// Compatibilidade com chamadas antigas.
    /// </summary>
    public void UpdatePlayerScore(int pontos)
    {
        AddPontos(pontos);
    }

    /// <summary>
    /// Se a pontuação atual passou do recorde, atualiza o recorde.
    /// O valor é gravado no PlayerPrefs na hora (outros scripts já conseguem lê-lo), mas o
    /// PlayerPrefs.Save() (escrita em disco, que pode travar o jogo) só roda em momentos seguros.
    /// </summary>
    private void AtualizarRecordeSeNecessario()
    {
        if (pontosAtuais > maiorPontuacao)
        {
            maiorPontuacao = pontosAtuais;
            PlayerPrefs.SetInt(chaveRecordeSalvo, maiorPontuacao);
            recordePendenteDeSalvar = true;

            AtualizarRecordeUI();
        }
    }

    private void SalvarRecordePendente()
    {
        if (recordePendenteDeSalvar)
        {
            PlayerPrefs.Save();
            recordePendenteDeSalvar = false;
        }
    }

    /// <summary>
    /// Atualiza o texto da pontuação atual na UI.
    /// </summary>
    private void AtualizarPlacarUI()
    {
        if (placarTexto != null)
            placarTexto.text = pontosAtuais.ToString("N0");
    }

    /// <summary>
    /// Atualiza o texto do recorde na UI.
    /// </summary>
    private void AtualizarRecordeUI()
    {
        if (recordeTexto != null)
            recordeTexto.text = maiorPontuacao.ToString("N0");
    }

    /// <summary>
    /// Retorna a pontuação final da partida.
    /// </summary>
    public int GetPontosFinais()
    {
        return pontosAtuais;
    }

    /// <summary>
    /// Retorna a pontuação atual.
    /// </summary>
    public int GetPontuacaoAtual()
    {
        return pontosAtuais;
    }

    /// <summary>
    /// Retorna o recorde atual salvo.
    /// </summary>
    public int GetMaiorPontuacao()
    {
        return maiorPontuacao;
    }

    /// <summary>
    /// Define manualmente a pontuação atual.
    /// Útil para testes ou integração com outros sistemas.
    /// </summary>
    public void SetPontuacaoAtual(int novaPontuacao)
    {
        pontosAtuais = Mathf.Max(0, novaPontuacao);

        AtualizarPlacarUI();
        AtualizarRecordeSeNecessario();
    }

    /// <summary>
    /// Reseta a pontuação atual da partida.
    /// </summary>
    public void ResetarPontuacao()
    {
        rodadaEncerrada = false;
        inicioDaRodada = Time.timeAsDouble;
        RecordeAntesDaRodada = maiorPontuacao;
        DuracaoFinalMs = 0;
        VersaoDaRodada++;
        AsteroidesDerrubados = 0;
        DronesDerrubados = 0;
        pontosAtuais = 0;
        AtualizarPlacarUI();
    }

    /// <summary>
    /// Reseta o recorde salvo.
    /// Use apenas para teste.
    /// </summary>
    [ContextMenu("Resetar Recorde Salvo")]
    public void ResetarRecorde()
    {
        maiorPontuacao = 0;
        PlayerPrefs.SetInt(chaveRecordeSalvo, 0);
        PlayerPrefs.Save();
        recordePendenteDeSalvar = false;

        AtualizarRecordeUI();
    }

    /// <summary>
    /// Atualiza manualmente os textos da UI.
    /// </summary>
    public void AtualizarTodaUI()
    {
        AtualizarPlacarUI();
        AtualizarRecordeUI();
    }

    /// <summary>
    /// Chamado no Game Over (compatibilidade com scripts antigos).
    /// No sistema novo ele não controla mais o ranking, mas aproveita o momento
    /// para gravar em disco um recorde novo que ainda esteja pendente.
    /// </summary>
    public void PlacarOffline()
    {
        ultimoIndiceSalvo = -1;
        SalvarRecordePendente();
    }

    /// <summary>
    /// Mantido só para compatibilidade com scripts antigos.
    /// </summary>
    public void SetNomePlayer(string nome)
    {

    }

    /// <summary>
    /// Mantido só para compatibilidade com scripts antigos.
    /// Não deve mais ser usado como lógica principal.
    /// </summary>
    public int GetUltimoIndiceSalvo()
    {
        return ultimoIndiceSalvo;
    }

    /// <summary>
    /// Mantido só para compatibilidade com scripts antigos.
    /// </summary>
    public GameObject GetRecordObject(int indice)
    {
        if (recordesUI != null && indice >= 0 && indice < recordesUI.Length)
            return recordesUI[indice];

        return null;
    }

    /// <summary>
    /// Debug simples.
    /// </summary>
    public void MostrarPontuacaoNaTela()
    {

    }

    /// <summary>
    /// Debug simples.
    /// </summary>
    public void MostrarRecordeNaTela()
    {

    }

    /// <summary>
    /// Mantido por compatibilidade com algum sistema que registre colisão do Enter.
    /// </summary>
    public void RegistrarColisaoEnter(string tagObjeto)
    {

    }
}