using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public class SaveRecords : MonoBehaviour
{
    [System.Serializable]
    public class RecordData
    {
        public string nome;
        public int pontuacao;
        public int duracaoMs;

        public RecordData(string nome, int pontuacao, int duracaoMs)
        {
            this.nome = nome;
            this.pontuacao = pontuacao;
            this.duracaoMs = duracaoMs;
        }
    }

    [Header("Objetos do placar na ordem do Top 1 ao Top 10")]
    [SerializeField] private List<GameObject> recordObjects;

    [Header("Configuração")]
    [SerializeField] private int maxRecords = 10;
    [SerializeField] private string nomePadrao = "Name";

    private const string PrefixoNome = "record_nome_";
    private const string PrefixoScore = "record_score_";
    private const string PrefixoDuracao = "record_duracao_ms_";

    // Mesmo resultado do pt-BR ("1.234"), mas sem depender dos dados de cultura da plataforma
    // (new CultureInfo("pt-BR") pode lançar exceção em builds com globalização invariante).
    private static readonly NumberFormatInfo formatoPontuacao = new NumberFormatInfo
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ",",
        NumberGroupSizes = new[] { 3 },
        NumberDecimalDigits = 0
    };

    private void Start()
    {
        CarregarRecordsNoPlacar();
    }

    /// <summary>
    /// Adiciona um novo record, ordena por pontuação e mantém apenas o Top 10.
    /// </summary>
    public void RegistrarNovoRecord(string nomeJogador, int novaPontuacao, int duracaoMs)
    {
        if (string.IsNullOrWhiteSpace(nomeJogador))
            nomeJogador = nomePadrao;

        if (novaPontuacao < 0)
        {
            return;
        }

        List<RecordData> records = CarregarRecordsDaMemoria();

        records.Add(new RecordData(nomeJogador.Trim(), novaPontuacao, Mathf.Max(0, duracaoMs)));

        // OrderByDescending é estável: em empate de pontos e duração, a ordem antiga é preservada
        records = records
            .OrderByDescending(r => r.pontuacao)
            .ThenByDescending(r => r.duracaoMs)
            .Take(maxRecords)
            .ToList();

        SalvarListaNaMemoria(records);
        AplicarListaNaUI(records);
    }

    /// <summary>
    /// Carrega os records salvos no PlayerPrefs e aplica no placar.
    /// </summary>
    public void CarregarRecordsNoPlacar()
    {
        if (recordObjects == null || recordObjects.Count == 0)
        {
            return;
        }

        List<RecordData> records = CarregarRecordsDaMemoria();
        AplicarListaNaUI(records);
    }

    /// <summary>
    /// Salva o estado atual visível do placar no PlayerPrefs.
    /// Mantido apenas para compatibilidade com fluxos antigos.
    /// </summary>
    public void SalvarEstadoAtualDoPlacar()
    {
        if (recordObjects == null || recordObjects.Count == 0)
        {
            return;
        }

        List<RecordData> records = new List<RecordData>();
        List<RecordData> anteriores = CarregarRecordsDaMemoria();

        for (int i = 0; i < recordObjects.Count && i < maxRecords; i++)
        {
            GameObject slot = recordObjects[i];
            if (slot == null)
                continue;

            Transform nomeChild = slot.transform.Find("Nome");
            Transform recordChild = slot.transform.Find("Record");

            string nome = nomePadrao;
            int pontuacao = 0;
            bool temPontuacao = false;

            if (nomeChild != null && nomeChild.TryGetComponent(out TextMeshProUGUI nomeTMP))
            {
                nome = nomeTMP.text.Trim();
                if (string.IsNullOrWhiteSpace(nome))
                    nome = nomePadrao;
            }

            if (recordChild != null && recordChild.TryGetComponent(out TextMeshProUGUI scoreTMP))
            {
                string textoScore = scoreTMP.text
                    .Replace(".", "")
                    .Replace(",", "")
                    .Trim();

                temPontuacao = int.TryParse(textoScore, out pontuacao);
                if (!temPontuacao)
                    pontuacao = 0;
            }

            // Slot vazio (sem pontuação escrita) não vira record.
            // Antes ele era salvo como "Name / 0", porque o nome nunca ficava vazio.
            if (!temPontuacao)
                continue;

            int indiceAnterior = anteriores.FindIndex(r => r.nome == nome && r.pontuacao == pontuacao);
            int duracaoMs = indiceAnterior >= 0 ? anteriores[indiceAnterior].duracaoMs : -1;
            if (indiceAnterior >= 0) anteriores.RemoveAt(indiceAnterior);
            records.Add(new RecordData(nome, pontuacao, duracaoMs));
        }

        records = records
            .OrderByDescending(r => r.pontuacao)
            .ThenByDescending(r => r.duracaoMs)
            .Take(maxRecords)
            .ToList();

        SalvarListaNaMemoria(records);
        AplicarListaNaUI(records);
    }

    /// <summary>
    /// Apaga todos os records salvos e limpa a UI.
    /// </summary>
    [ContextMenu("Apagar Todos os Records")]
    public void ApagarTodosOsRecords()
    {
        for (int i = 0; i < maxRecords; i++)
        {
            PlayerPrefs.DeleteKey(PrefixoNome + i);
            PlayerPrefs.DeleteKey(PrefixoScore + i);
            PlayerPrefs.DeleteKey(PrefixoDuracao + i);
        }

        PlayerPrefs.Save();
        AplicarListaNaUI(new List<RecordData>());
    }

    /// <summary>
    /// Lê os records salvos da memória.
    /// </summary>
    private List<RecordData> CarregarRecordsDaMemoria()
    {
        List<RecordData> records = new List<RecordData>();

        for (int i = 0; i < maxRecords; i++)
        {
            string nome = PlayerPrefs.GetString(PrefixoNome + i, nomePadrao);
            int pontuacao = PlayerPrefs.GetInt(PrefixoScore + i, -1);

            if (pontuacao >= 0)
            {
                if (string.IsNullOrWhiteSpace(nome))
                    nome = nomePadrao;

                int duracaoMs = PlayerPrefs.GetInt(PrefixoDuracao + i, -1);
                records.Add(new RecordData(nome, pontuacao, duracaoMs));
            }
        }

        return records
            .OrderByDescending(r => r.pontuacao)
            .ThenByDescending(r => r.duracaoMs)
            .Take(maxRecords)
            .ToList();
    }

    /// <summary>
    /// Salva a lista no PlayerPrefs, limpando os dados antigos antes.
    /// </summary>
    private void SalvarListaNaMemoria(List<RecordData> records)
    {
        for (int i = 0; i < maxRecords; i++)
        {
            PlayerPrefs.DeleteKey(PrefixoNome + i);
            PlayerPrefs.DeleteKey(PrefixoScore + i);
            PlayerPrefs.DeleteKey(PrefixoDuracao + i);
        }

        for (int i = 0; i < records.Count && i < maxRecords; i++)
        {
            string nome = string.IsNullOrWhiteSpace(records[i].nome) ? nomePadrao : records[i].nome.Trim();
            int pontuacao = Mathf.Max(0, records[i].pontuacao);

            PlayerPrefs.SetString(PrefixoNome + i, nome);
            PlayerPrefs.SetInt(PrefixoScore + i, pontuacao);
            PlayerPrefs.SetInt(PrefixoDuracao + i, records[i].duracaoMs);
        }

        PlayerPrefs.Save();
    }

    /// <summary>
    /// Aplica a lista nos slots visuais do placar.
    /// A ordem da lista recordObjects define Top 1, Top 2, Top 3...
    /// </summary>
    private void AplicarListaNaUI(List<RecordData> records)
    {
        // Antes: NullReferenceException aqui se recordObjects não estivesse preenchido
        // (o record já tinha sido salvo, mas o erro aparecia logo depois).
        if (recordObjects == null)
            return;

        for (int i = 0; i < recordObjects.Count && i < maxRecords; i++)
        {
            GameObject slot = recordObjects[i];
            if (slot == null)
                continue;

            Transform nomeChild = slot.transform.Find("Nome");
            Transform recordChild = slot.transform.Find("Record");

            if (i < records.Count)
            {
                if (nomeChild != null && nomeChild.TryGetComponent(out TextMeshProUGUI nomeTMP))
                    nomeTMP.text = records[i].nome;

                if (recordChild != null && recordChild.TryGetComponent(out TextMeshProUGUI scoreTMP))
                    scoreTMP.text = records[i].pontuacao.ToString("N0", formatoPontuacao);
            }
            else
            {
                if (nomeChild != null && nomeChild.TryGetComponent(out TextMeshProUGUI nomeTMP))
                    nomeTMP.text = nomePadrao;

                if (recordChild != null && recordChild.TryGetComponent(out TextMeshProUGUI scoreTMP))
                    scoreTMP.text = "";
            }
        }
    }

    private void OnValidate()
    {
        maxRecords = Mathf.Max(maxRecords, 1);
    }
}