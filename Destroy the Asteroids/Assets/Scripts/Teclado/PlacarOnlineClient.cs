using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlacarOnline))]
public class PlacarOnlineClient : MonoBehaviour
{
    [SerializeField] private string enderecoHttps;
    [SerializeField] private string enderecoLocalizacaoHttps;
    private Task<Localizacao> localizacaoPendente;
    [SerializeField] private bool usarUnityCloud;
    private string codigoPais = string.Empty;
    private string codigoRegiao = string.Empty;
    private enum Etapa { Nome, Pais, Regiao }
    private Etapa etapa;
    public bool EditandoLocalizacao => etapa != Etapa.Nome;

    private const string ChaveFila = "ranking_online_envios_v1";
    private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };

    [Serializable]
    private sealed class Partida
    {
        public string id;
        public string nome;
        public int pontos;
        public int duracaoMs;
        public string codigoPais;
        public string regiao;
    }

    [Serializable]
    private sealed class Localizacao
    {
        public string codigoPais;
        public string regiao;
    }

    [Serializable]
    private sealed class Fila
    {
        public List<Partida> partidas = new();
    }

    [Serializable]
    private sealed class Consulta
    {
        public PlacarOnline.Linha[] melhores;
        public bool temJogador;
        public PlacarOnline.Linha jogador;
        public string status;
    }

    private PlacarOnline painel;
    private Fila fila;
    private Partida partidaAtual;
    private bool enviando;
    private int versaoDaConsulta;

    private const string EndpointUgs = "asteroids-ranking-v1";
    private static Task sessaoUgs;

#if UNITY_EDITOR
    private const string AmbienteUgs = "ranking-test";
    private bool UgsHabilitado => true;
#else
    private const string AmbienteUgs = "production";
    private bool UgsHabilitado => usarUnityCloud;
#endif

    private bool UsarUgs => UgsHabilitado && string.IsNullOrWhiteSpace(enderecoHttps) &&
                            !string.IsNullOrWhiteSpace(Application.cloudProjectId);

    private static async Task InicializarSessaoUgs()
    {
        var opcoes = new InitializationOptions().SetEnvironmentName(AmbienteUgs);
#if UNITY_EDITOR
        opcoes.SetProfile("ranking-test");
#endif
        await UnityServices.InitializeAsync(opcoes);
        if (!AuthenticationService.Instance.IsSignedIn || AuthenticationService.Instance.IsExpired)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    private static async Task<T> ChamarUgs<T>(Dictionary<string, object> argumentos)
    {
        if (sessaoUgs == null || sessaoUgs.IsFaulted || sessaoUgs.IsCanceled ||
            (sessaoUgs.IsCompleted && !AuthenticationService.Instance.IsAuthorized))
            sessaoUgs = InicializarSessaoUgs();

        await sessaoUgs;
        return await CloudCodeService.Instance.CallEndpointAsync<T>(EndpointUgs, argumentos);
    }

    private string Endereco
    {
        get
        {
            if (Uri.TryCreate(enderecoHttps, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps)
                return uri.AbsoluteUri.TrimEnd('/');
#if UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(enderecoHttps)) return "http://127.0.0.1:8787";
#endif
            return null;
        }
    }

    private void Awake()
    {
        painel = GetComponent<PlacarOnline>();
        string json = PlayerPrefs.GetString(ChaveFila);
        try
        {
            fila = string.IsNullOrEmpty(json) ? new Fila() : JsonUtility.FromJson<Fila>(json) ?? new Fila();
        }
        catch (ArgumentException)
        {
            fila = new Fila();
        }
        fila.partidas ??= new List<Partida>();
        fila.partidas.RemoveAll(partida => partida == null);
    }

    private void OnEnable()
    {
        painel.AbaSelecionada += AtualizarAba;
        painel.LocalizacaoSolicitada += AlternarLocalizacao;
    }

    private void OnDisable()
    {
        painel.AbaSelecionada -= AtualizarAba;
        painel.LocalizacaoSolicitada -= AlternarLocalizacao;
        versaoDaConsulta++;
    }

    public void PrepararLocalizacaoDaRodada()
    {
        localizacaoPendente = (UsarUgs || Endereco != null) && Uri.TryCreate(enderecoLocalizacaoHttps, UriKind.Absolute, out Uri uri) &&
            uri.Scheme == Uri.UriSchemeHttps ? ConsultarLocalizacao(uri) : null;
    }

    private static async Task<Localizacao> ConsultarLocalizacao(Uri uri)
    {
        using var prazo = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(2));
        try
        {
            using HttpResponseMessage resposta = await http.GetAsync(uri, prazo.Token);
            if (!resposta.IsSuccessStatusCode) return null;
            string json = await resposta.Content.ReadAsStringAsync();
            return JsonUtility.FromJson<Localizacao>(json);
        }
        catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException or ArgumentException)
        {
            return null;
        }
    }

    public void MostrarFimDaRodada()
    {
        partidaAtual = null;
        etapa = Etapa.Nome;
        Localizacao detectada = localizacaoPendente?.Status == TaskStatus.RanToCompletion
            ? localizacaoPendente.Result : null;
        codigoPais = Normalizar(detectada?.codigoPais, "^[A-Z]{2}$");
        codigoRegiao = codigoPais.Length == 0 ? string.Empty : Normalizar(detectada?.regiao, "^[A-Z0-9]{1,8}$");
        gameObject.SetActive(true);
        painel.ExibirRegiaoLocal(codigoRegiao);
        string local = codigoRegiao.Length == 0 ? codigoPais : $"{codigoPais}-{codigoRegiao}";
        painel.ExibirControleLocalizacao(local.Length == 0
            ? "Set country / region (optional)"
            : $"Detected location: {local} • Change region");
        painel.MostrarGlobal();
        _ = EnviarPendentes();
    }

    public void Ocultar() => gameObject.SetActive(false);

    private void AlternarLocalizacao()
    {
        if (etapa == Etapa.Nome)
        {
            etapa = Etapa.Pais;
            painel.ExibirControleLocalizacao("Enter country code (e.g. BR) • Click here to cancel");
            return;
        }
        if (etapa == Etapa.Regiao) codigoRegiao = string.Empty;
        FinalizarSelecaoLocalizacao();
    }

    public bool ConfirmarLocalizacao(string texto)
    {
        if (etapa == Etapa.Pais)
        {
            string pais = Normalizar(texto, "^[A-Z]{2}$");
            if (pais.Length == 0)
            {
                painel.ExibirControleLocalizacao("Use a two-letter country code (e.g. BR)");
                return false;
            }

            codigoPais = pais;
            codigoRegiao = string.Empty;
            etapa = Etapa.Regiao;
            painel.ExibirControleLocalizacao("Enter region code (e.g. CE) • Click here to skip");
            return true;
        }
        if (etapa != Etapa.Regiao) return false;

        string regiao = Normalizar(texto, "^[A-Z0-9]{1,8}$");
        if (regiao.Length == 0)
        {
            painel.ExibirControleLocalizacao("Use the region code (e.g. CE) • Click here to skip");
            return false;
        }

        codigoRegiao = regiao;
        FinalizarSelecaoLocalizacao();
        return true;
    }

    private void FinalizarSelecaoLocalizacao()
    {
        etapa = Etapa.Nome;
        string local = codigoPais.Length == 0 ? string.Empty : $" ({codigoPais}{(codigoRegiao.Length == 0 ? "" : "-" + codigoRegiao)})";
        painel.ExibirControleLocalizacao("Enter your name on the keyboard • Change region" + local);
        painel.ExibirRegiaoLocal(codigoRegiao);
        AtualizarAba(painel.AbaAtual);
    }

    public void RegistrarResultado(string nome, int pontos, int duracaoMs)
    {
        painel.ExibirControleLocalizacao(null);
        partidaAtual = new Partida
        {
            id = Guid.NewGuid().ToString("N"),
            nome = nome,
            pontos = pontos,
            duracaoMs = duracaoMs,
            codigoPais = Normalizar(codigoPais, "^[A-Z]{2}$"),
            regiao = Normalizar(regiao: codigoRegiao, padrao: "^[A-Z0-9]{1,8}$")
        };
        if (partidaAtual.codigoPais.Length == 0) partidaAtual.regiao = string.Empty;
        fila.partidas.Add(partidaAtual);
        SalvarFila();
        _ = EnviarPendentes();
    }

    private static string Normalizar(string regiao, string padrao)
    {
        string codigo = (regiao ?? string.Empty).Trim().ToUpperInvariant();
        return Regex.IsMatch(codigo, padrao) ? codigo : string.Empty;
    }

    private void SalvarFila()
    {
        PlayerPrefs.SetString(ChaveFila, JsonUtility.ToJson(fila));
        PlayerPrefs.Save();
    }

    private async Task EnviarPendentes()
    {
        string endereco = Endereco;
        bool usarUgs = UsarUgs;
        if (enviando || (!usarUgs && endereco == null) || fila.partidas.Count == 0) return;

        enviando = true;
        bool publicou = false;
        try
        {
            int indice = 0;
            while (indice < fila.partidas.Count)
            {
                Partida partida = fila.partidas[indice];
                if (usarUgs)
                {
                    var argumentos = new Dictionary<string, object>
                    {
                        { "operacao", "registrar" },
                        { "payload", JsonUtility.ToJson(partida) }
                    };
                    int statusUgs = await ChamarUgs<int>(argumentos);
                    if (statusUgs == 424)
                    {
                        // O Global já aceitou a partida. Repetir o recorte pendente no próximo envio.
                        publicou = true;
                        indice++;
                        continue;
                    }
                    if (statusUgs != 200 && statusUgs != 400 && statusUgs != 409) break;
                    fila.partidas.RemoveAt(indice);
                    SalvarFila();
                    publicou |= statusUgs == 200;
                    continue;
                }

                using var corpo = new StringContent(JsonUtility.ToJson(partida), Encoding.UTF8, "application/json");
                using HttpResponseMessage resposta = await http.PostAsync(endereco + "/partidas", corpo);
                if (!resposta.IsSuccessStatusCode)
                {
                    int status = (int)resposta.StatusCode;
                    if (status != 400 && status != 409) break;

                    // Pontuação já está no placar offline. Um envio rejeitado não trava toda a fila.
                    fila.partidas.RemoveAt(indice);
                    SalvarFila();
                    continue;
                }

                fila.partidas.RemoveAt(indice);
                SalvarFila();
                publicou = true;
            }
        }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }
        catch (RequestFailedException) { }
        catch (ServicesInitializationException) { }
        finally
        {
            enviando = false;
            if (this != null && isActiveAndEnabled && publicou) AtualizarAba(painel.AbaAtual);
        }
    }

    private void AtualizarAba(PlacarOnline.Abrangencia aba) => _ = Consultar(aba);

    private async Task Consultar(PlacarOnline.Abrangencia aba)
    {
        int versao = ++versaoDaConsulta;
        string endereco = Endereco;
        bool usarUgs = UsarUgs;
        if (!usarUgs && endereco == null)
        {
            painel.ExibirStatus(aba, "Online server not configured");
            return;
        }

        painel.ExibirStatus(aba, "Loading ranking...");
        string escopo = aba.ToString().ToLowerInvariant();
        string id = partidaAtual?.id ?? string.Empty;
        string pais = Normalizar(codigoPais, "^[A-Z]{2}$");
        string regiao = Normalizar(codigoRegiao, "^[A-Z0-9]{1,8}$");
        try
        {
            Consulta resultado;
            if (usarUgs)
            {
                var argumentos = new Dictionary<string, object>
                {
                    { "operacao", "consultar" },
                    { "aba", escopo },
                    { "pais", pais },
                    { "regiao", regiao }
                };
                resultado = await ChamarUgs<Consulta>(argumentos);
            }
            else
            {
                string json = await http.GetStringAsync($"{endereco}/ranking?aba={escopo}&id={id}&pais={pais}&regiao={regiao}");
                resultado = JsonUtility.FromJson<Consulta>(json);
            }
            if (!ConsultaAtual(versao)) return;


            if (resultado == null || resultado.melhores == null) throw new FormatException();
            if (!string.IsNullOrEmpty(resultado.status)) painel.ExibirStatus(aba, resultado.status);
            else painel.Exibir(aba, resultado.melhores, resultado.temJogador ? resultado.jogador : null);
        }
        catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException or FormatException or ArgumentException or RequestFailedException or ServicesInitializationException)
        {
            if (ConsultaAtual(versao)) painel.ExibirStatus(aba, "Online ranking unavailable");
        }
    }

    private bool ConsultaAtual(int versao) => this != null && isActiveAndEnabled && versao == versaoDaConsulta;
}
