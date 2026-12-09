using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class PlacarOnline : MonoBehaviour, IScrollHandler
{
    public enum Abrangencia { Global, Nacional, Regional }

    [Serializable]
    public struct Linha
    {
        public long posicao;
        public string nome;
        public int pontos;
        public string codigoPais;
        public string regiao;
    }

    public const int Limite = 100;
    private const int LinhasVisiveis = 10;
    private static readonly NumberFormatInfo FormatoPosicao = new NumberFormatInfo { NumberGroupSeparator = "." };

    [SerializeField] private Button global;
    [SerializeField] private Button nacional;
    [SerializeField] private Button regional;
    [SerializeField] private RectTransform painelGlobal;
    [SerializeField] private RectTransform painelNacional;
    [SerializeField] private RectTransform painelRegional;

    private sealed class Painel
    {
        public RectTransform raiz;
        public readonly TMP_Text[] posicoes = new TMP_Text[LinhasVisiveis];
        public readonly TMP_Text[] nomes = new TMP_Text[LinhasVisiveis];
        public readonly TMP_Text[] pontos = new TMP_Text[LinhasVisiveis];
        public Image[] bandeiras;
        public TMP_Text[] siglas;
        public readonly List<Linha> resultados = new(Limite);
        public Linha? jogador;
        public string status = "Online ranking unavailable";
        public int inicio;
    }

    private readonly Painel[] paineis = new Painel[3];
    private Slider barra;
    private Button[] abas;
    private TMP_Text[] rotulosAbas;
    private string regiaoLocal;
    private Image[] indicadoresAbas;
    private static readonly Color CianoAba = new(0.35f, 0.9f, 1f);
    private static readonly Color FundoAbaAtiva = new(0.055f, 0.23f, 0.29f);
    private static readonly Color FundoAbaInativa = new(0.085f, 0.10f, 0.13f);
    private TMP_Text rodape;
    private TMP_Text statusPainel;
    private TMP_Text posicaoRodapeGlobal;
    private Button botaoLocalizacao;
    private TMP_Text textoLocalizacao;
    private Image bandeiraRodape;
    private ZipArchive pacoteBandeiras;
    private bool tentouCarregarBandeiras;
    private readonly Dictionary<string, Sprite> bandeirasCarregadas = new();

    public Abrangencia AbaAtual { get; private set; }
    public event Action<Abrangencia> AbaSelecionada;
    public event Action LocalizacaoSolicitada;

    private void Awake()
    {
        if (!TryGetComponent<TrackedDeviceGraphicRaycaster>(out _))
            gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

        paineis[0] = MontarPainel(painelGlobal, incluirBandeiras: true);
        paineis[1] = MontarPainel(painelNacional);
        paineis[2] = MontarPainel(painelRegional);

        TMP_Text modelo = paineis[0].nomes[0];
        rodape = CriarTexto("Posição do jogador", modelo, new Vector2(0f, 0f), new Vector2(1f, 0f), -0.085f, -0.012f);
        rodape.color = new Color(0.32f, 0.9f, 1f);
        posicaoRodapeGlobal = CriarTexto("Posição global", modelo, new Vector2(0f, 0f), new Vector2(0.18f, 0f), -0.085f, -0.012f);
        posicaoRodapeGlobal.color = rodape.color;
        posicaoRodapeGlobal.enableAutoSizing = true;
        posicaoRodapeGlobal.fontSizeMin = 0.016f;
        posicaoRodapeGlobal.fontSizeMax = 0.055f;
        bandeiraRodape = CriarBandeira(transform, new Vector2(0.23f, 0f), new Vector2(0f, -0.048f));
        statusPainel = CriarTexto("Estado do ranking", modelo, new Vector2(0f, 0f), new Vector2(1f, 1f), 0f, 0f);
        barra = CriarBarra();
        Image fundoLocalizacao = CriarImagem("Configurar região", transform, new Color(0.12f, 0.22f, 0.32f));
        RectTransform area = fundoLocalizacao.rectTransform;
        area.anchorMin = new Vector2(0.02f, 0f);
        area.anchorMax = new Vector2(0.98f, 0f);
        area.offsetMin = new Vector2(0f, -0.175f);
        area.offsetMax = new Vector2(0f, -0.095f);
        botaoLocalizacao = fundoLocalizacao.gameObject.AddComponent<Button>();
        botaoLocalizacao.targetGraphic = fundoLocalizacao;
        textoLocalizacao = CriarTexto("Instrução de região", modelo, Vector2.zero, Vector2.one, 0f, 0f, area);
        textoLocalizacao.enableAutoSizing = true;
        textoLocalizacao.fontSizeMin = 0.024f;
        textoLocalizacao.fontSizeMax = 0.046f;
        botaoLocalizacao.onClick.AddListener(() => LocalizacaoSolicitada?.Invoke());
        botaoLocalizacao.gameObject.SetActive(false);

        ConfigurarAbas();
        global.onClick.AddListener(MostrarGlobal);
        nacional.onClick.AddListener(MostrarNacional);
        regional.onClick.AddListener(MostrarRegional);
    }

    private void OnEnable()
    {
        paineis[0].inicio = 0;
        Selecionar(Abrangencia.Global, notificar: false);
    }

    private void ConfigurarAbas()
    {
        abas = new[] { global, nacional, regional };
        rotulosAbas = new TMP_Text[abas.Length];
        indicadoresAbas = new Image[abas.Length];
        for (int i = 0; i < abas.Length; i++)
        {
            Button botao = abas[i];
            TMP_Text rotulo = botao.GetComponentInChildren<TMP_Text>(true);
            rotulo.raycastTarget = false;
            rotulosAbas[i] = rotulo;
            if (!botao.TryGetComponent(out BoxCollider _))
            {
                Rect area = ((RectTransform)botao.transform).rect;
                BoxCollider alvo = botao.gameObject.AddComponent<BoxCollider>();
                alvo.center = new Vector3(area.center.x, area.center.y, 0f);
                alvo.size = new Vector3(area.width, area.height, 1f);
            }
            botao.gameObject.AddComponent<AbaPlacarPorTiro>();

            var cores = botao.colors;
            cores.normalColor = new Color(0.88f, 0.88f, 0.88f);
            cores.highlightedColor = Color.white;
            cores.selectedColor = Color.white;
            cores.pressedColor = new Color(0.70f, 0.76f, 0.78f);
            cores.colorMultiplier = 1f;
            botao.colors = cores;

            Image indicador = CriarImagem("Indicador da aba", botao.transform, CianoAba);
            indicador.raycastTarget = false;
            RectTransform faixa = indicador.rectTransform;
            faixa.anchorMin = new Vector2(0.045f, 0.03f);
            faixa.anchorMax = new Vector2(0.955f, 0.13f);
            faixa.offsetMin = Vector2.zero;
            faixa.offsetMax = Vector2.zero;
            indicadoresAbas[i] = indicador;
        }
    }

    private Painel MontarPainel(RectTransform raiz, bool incluirBandeiras = false)
    {
        var painel = new Painel
        {
            raiz = raiz,
            bandeiras = incluirBandeiras ? new Image[LinhasVisiveis] : null,
            siglas = incluirBandeiras ? null : new TMP_Text[LinhasVisiveis]
        };
        Transform posicoes = raiz.Find("Posicao");
        Transform registros = raiz.Find("Record");

        for (int i = 0; i < LinhasVisiveis; i++)
        {
            Transform registro = registros.GetChild(i);
            painel.posicoes[i] = posicoes.GetChild(i).GetComponentInChildren<TMP_Text>(true);
            painel.nomes[i] = registro.Find("Nome").GetComponent<TMP_Text>();
            painel.pontos[i] = registro.Find("Record").GetComponent<TMP_Text>();
            painel.nomes[i].richText = false;
            painel.nomes[i].overflowMode = TextOverflowModes.Ellipsis;
            if (incluirBandeiras)
            {
                painel.bandeiras[i] = registro.Find("Bandeira").GetComponent<Image>();
            }
            else
            {
                painel.siglas[i] = CriarSigla(registro, painel.nomes[i], paineis[0].bandeiras[i].rectTransform);
            }
        }
        return painel;
    }

    private TMP_Text CriarSigla(Transform registro, TMP_Text modelo, RectTransform espacoGlobal)
    {
        Transform espaco = registro.Find("Sigla") ?? registro.Find("Bandeira");
        if (espaco != null && espaco.TryGetComponent(out TMP_Text existente))
        {
            existente.richText = false;
            existente.raycastTarget = false;
            return existente;
        }

        TMP_Text texto = CriarTexto("Sigla", modelo, Vector2.zero, Vector2.one, 0f, 0f,
            espaco != null ? espaco : registro);
        RectTransform rect = texto.rectTransform;
        if (espaco != null)
        {
            if (espaco.TryGetComponent(out Image imagem)) imagem.enabled = false;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
        {
            rect.anchorMin = espacoGlobal.anchorMin;
            rect.anchorMax = espacoGlobal.anchorMax;
            rect.pivot = espacoGlobal.pivot;
            rect.sizeDelta = espacoGlobal.sizeDelta;
            rect.anchoredPosition3D = espacoGlobal.anchoredPosition3D;
            rect.localRotation = espacoGlobal.localRotation;
            rect.localScale = espacoGlobal.localScale;
        }
        texto.fontSizeMax = modelo.fontSize;
        texto.fontSizeMin = modelo.fontSize * 0.25f;
        texto.enableAutoSizing = true;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.color = modelo.color;
        return texto;
    }

    public void ExibirControleLocalizacao(string instrucao)
    {
        botaoLocalizacao.gameObject.SetActive(!string.IsNullOrEmpty(instrucao));
        textoLocalizacao.text = instrucao;
    }

    public void ExibirRegiaoLocal(string regiao)
    {
        regiaoLocal = regiao;
    }

    public void MostrarGlobal() => Selecionar(Abrangencia.Global);
    public void MostrarNacional() => Selecionar(Abrangencia.Nacional);
    public void MostrarRegional() => Selecionar(Abrangencia.Regional);

    private void Selecionar(Abrangencia abrangencia, bool notificar = true)
    {
        AbaAtual = abrangencia;
        // Desliga as outras abas antes de mostrar a escolhida.
        for (int i = 0; i < paineis.Length; i++)
        {
            bool ativa = i == (int)abrangencia;
            if (!ativa) paineis[i].raiz.gameObject.SetActive(false);
            abas[i].image.color = ativa ? FundoAbaAtiva : FundoAbaInativa;
            rotulosAbas[i].color = ativa ? CianoAba : new Color(0.81f, 0.86f, 0.90f);
            indicadoresAbas[i].gameObject.SetActive(ativa);
        }
        paineis[(int)abrangencia].raiz.gameObject.SetActive(true);

        Atualizar();
        if (notificar) AbaSelecionada?.Invoke(abrangencia);
    }

    // A consulta ao servidor devolve as posições absolutas e a posição da partida
    // pesquisada separadamente, inclusive quando estiver fora do Top 100.
    public void Exibir(Abrangencia abrangencia, IReadOnlyList<Linha> melhores, Linha? jogador)
    {
        Painel painel = paineis[(int)abrangencia];
        painel.resultados.Clear();
        for (int i = 0; i < melhores.Count && i < Limite; i++)
        {
            if (melhores[i].posicao is >= 1 and <= Limite)
                painel.resultados.Add(melhores[i]);
        }
        painel.resultados.Sort((a, b) => a.posicao.CompareTo(b.posicao));
        painel.jogador = jogador;
        painel.status = painel.resultados.Count == 0 ? "No scores yet" : string.Empty;
        painel.inicio = 0;
        if (AbaAtual == abrangencia) Atualizar();
    }

    public void ExibirStatus(Abrangencia abrangencia, string mensagem)
    {
        Painel painel = paineis[(int)abrangencia];
        painel.resultados.Clear();
        painel.jogador = null;
        painel.inicio = 0;
        painel.status = mensagem;
        if (AbaAtual == abrangencia) Atualizar();
    }

    public void OnScroll(PointerEventData evento)
    {
        if (barra.gameObject.activeSelf)
            barra.value -= Mathf.Sign(evento.scrollDelta.y) * 3f;
    }

    private void Atualizar()
    {
        Painel painel = paineis[(int)AbaAtual];
        barra.maxValue = Mathf.Max(0, painel.resultados.Count - LinhasVisiveis);
        barra.SetValueWithoutNotify(painel.inicio);
        barra.gameObject.SetActive(barra.maxValue > 0f);
        statusPainel.text = painel.status;
        statusPainel.gameObject.SetActive(!string.IsNullOrEmpty(painel.status));

        Linha? jogador = painel.jogador;
        bool mostrarJogador = jogador.HasValue && jogador.Value.posicao > LinhasVisiveis;
        rodape.gameObject.SetActive(mostrarJogador);
        bool mostrarBandeira = mostrarJogador && AbaAtual == Abrangencia.Global;
        posicaoRodapeGlobal.gameObject.SetActive(mostrarBandeira);
        bandeiraRodape.gameObject.SetActive(mostrarBandeira);
        rodape.rectTransform.offsetMin = new Vector2(mostrarBandeira ? ((RectTransform)transform).rect.width * 0.28f : 0.025f, -0.085f);
        if (mostrarJogador)
        {
            Linha linha = jogador.Value;
            rodape.text = mostrarBandeira ? $"{linha.nome}   {linha.pontos:N0}" : $"#{linha.posicao.ToString("N0", FormatoPosicao)}   {NomeNaAba(linha)}   {linha.pontos:N0}";
            if (mostrarBandeira)
            {
                posicaoRodapeGlobal.text = $"#{linha.posicao.ToString("N0", FormatoPosicao)}";
                ExibirBandeira(bandeiraRodape, linha.codigoPais);
            }
        }
        AtualizarLinhas(painel.inicio);
    }

    private void AtualizarLinhas(int inicio)
    {
        Painel painel = paineis[(int)AbaAtual];
        painel.inicio = inicio;
        for (int i = 0; i < LinhasVisiveis; i++)
        {
            int indice = inicio + i;
            bool preenchida = indice < painel.resultados.Count;
            painel.posicoes[i].transform.parent.gameObject.SetActive(preenchida);
            painel.nomes[i].transform.parent.gameObject.SetActive(preenchida);
            if (!preenchida) continue;

            Linha linha = painel.resultados[indice];
            painel.posicoes[i].text = linha.posicao.ToString();
            painel.nomes[i].text = linha.nome;
            if (painel.siglas != null)
                painel.siglas[i].text = AbaAtual == Abrangencia.Regional ? regiaoLocal : linha.regiao;
            painel.pontos[i].text = linha.pontos.ToString("N0");
            if (painel.bandeiras != null) ExibirBandeira(painel.bandeiras[i], linha.codigoPais);
        }
    }

    private string NomeNaAba(Linha linha)
    {
        return AbaAtual == Abrangencia.Nacional && !string.IsNullOrEmpty(linha.regiao)
            ? $"{linha.regiao} · {linha.nome}"
            : linha.nome;
    }

    private Image CriarBandeira(Transform pai, Vector2 ancora, Vector2 posicao)
    {
        Image imagem = CriarImagem("Bandeira do país", pai, Color.white);
        imagem.raycastTarget = false;
        imagem.preserveAspect = true;
        RectTransform rect = imagem.rectTransform;
        rect.anchorMin = ancora;
        rect.anchorMax = ancora;
        rect.anchoredPosition = posicao;
        rect.sizeDelta = new Vector2(0.066f, 0.043f);
        return imagem;
    }

    private void ExibirBandeira(Image imagem, string codigoPais)
    {
        imagem.sprite = ObterBandeira(codigoPais);
        imagem.color = imagem.sprite != null ? Color.white : new Color(0.35f, 0.39f, 0.45f);
    }

    private Sprite ObterBandeira(string codigoPais)
    {
        if (string.IsNullOrWhiteSpace(codigoPais)) return null;
        string codigo = codigoPais.Trim().ToLowerInvariant();
        if (codigo.Length != 2 || codigo[0] < 'a' || codigo[0] > 'z' || codigo[1] < 'a' || codigo[1] > 'z') return null;
        if (bandeirasCarregadas.TryGetValue(codigo, out Sprite sprite)) return sprite;

        if (!tentouCarregarBandeiras)
        {
            tentouCarregarBandeiras = true;
            TextAsset pacote = Resources.Load<TextAsset>("BandeirasPaises");
            if (pacote != null) pacoteBandeiras = new ZipArchive(new MemoryStream(pacote.bytes, writable: false));
        }

        ZipArchiveEntry arquivo = pacoteBandeiras?.GetEntry(codigo + ".png");
        if (arquivo != null)
        {
            using Stream dados = arquivo.Open();
            using var png = new MemoryStream((int)arquivo.Length);
            dados.CopyTo(png);
            var textura = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (textura.LoadImage(png.ToArray(), markNonReadable: true))
                sprite = Sprite.Create(textura, new Rect(0, 0, textura.width, textura.height), new Vector2(0.5f, 0.5f));
            else
                Destroy(textura);
        }
        bandeirasCarregadas.Add(codigo, sprite);
        return sprite;
    }

    private void OnDestroy()
    {
        pacoteBandeiras?.Dispose();
        foreach (Sprite sprite in bandeirasCarregadas.Values)
        {
            if (sprite == null) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }

    private TMP_Text CriarTexto(string nome, TMP_Text modelo, Vector2 min, Vector2 max, float inferior, float superior, Transform pai = null)
    {
        var objeto = new GameObject(nome, typeof(RectTransform));
        objeto.layer = gameObject.layer;
        objeto.transform.SetParent(pai != null ? pai : transform, false);
        RectTransform rect = (RectTransform)objeto.transform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = new Vector2(0.025f, inferior);
        rect.offsetMax = new Vector2(-0.025f, superior);

        var texto = objeto.AddComponent<TextMeshProUGUI>();
        if (modelo != null) texto.font = modelo.font;
        texto.fontSize = 0.055f;
        texto.alignment = TextAlignmentOptions.Center;
        texto.overflowMode = TextOverflowModes.Ellipsis;
        texto.richText = false;
        texto.raycastTarget = false;
        return texto;
    }

    private Slider CriarBarra()
    {
        Image trilho = CriarImagem("Barra do ranking", transform, new Color(0.10f, 0.14f, 0.19f));
        RectTransform rect = trilho.rectTransform;
        rect.anchorMin = new Vector2(1f, 0.08f);
        rect.anchorMax = new Vector2(1f, 0.91f);
        rect.offsetMin = new Vector2(0.018f, 0f);
        rect.offsetMax = new Vector2(0.080f, 0f);

        Image cursor = CriarImagem("Cursor", rect, new Color(0.32f, 0.9f, 1f));
        cursor.rectTransform.sizeDelta = new Vector2(0.06f, 0.065f);
        Slider slider = trilho.gameObject.AddComponent<Slider>();
        slider.targetGraphic = cursor;
        slider.handleRect = cursor.rectTransform;
        slider.direction = Slider.Direction.TopToBottom;
        slider.wholeNumbers = true;
        slider.onValueChanged.AddListener(valor => AtualizarLinhas(Mathf.RoundToInt(valor)));
        return slider;
    }

    private Image CriarImagem(string nome, Transform pai, Color cor)
    {
        var objeto = new GameObject(nome, typeof(RectTransform));
        objeto.layer = gameObject.layer;
        objeto.transform.SetParent(pai, false);
        Image imagem = objeto.AddComponent<Image>();
        imagem.color = cor;
        return imagem;
    }
}
