using UnityEngine;
using TMPro;
using System.Collections;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class Teclado : MonoBehaviour
{
    [Header("Configurações do Botão")]
    public GameObject alvoDisplay;
    public bool botaoApagar = false;
    public bool botaoEspaco = false;
    public bool botaoEnter = false;

    [Header("Referência ao teclado completo")]
    public GameObject tecladoRaiz;

    [Header("Sistema do placar")]
    public PlacarRecords placarRecords;

    [Header("Configuração")]
    public int limiteMaximo = 10;

    [Tooltip("Tempo mínimo (s) entre dois toques no mesmo botão. Evita letra dobrada quando o objeto que bate tem mais de um colisor. 0 = desligado.")]
    public float intervaloEntreToques = 0.1f;

    // Escalas do botão quando pressionado (mesmos valores de antes)
    private static readonly Vector3 EscalaPressionadaEspaco = new Vector3(2f, 0.4f, 0.1f);
    private static readonly Vector3 EscalaPressionadaEnter = new Vector3(0.6183478f, 0.4f, 0.1f);
    private static readonly Vector3 EscalaPressionadaApagar = new Vector3(0.5950938f, 0.4f, 0.1f);
    private static readonly Vector3 EscalaPressionadaLetra = new Vector3(0.8f, 0.8f, 0.1f);

    private const float ZPressionado = -0.2f;
    private const float DuracaoAnimacao = 0.5f;
    private const float DelayFinalizar = 0.7f;

    private Vector3 escalaOriginal;
    private Vector3 posicaoOriginal;
    private bool processandoEnter = false;
    private Coroutine animacaoAtual;
    private float ultimoToque = float.NegativeInfinity;

    // Awake (e não Start): garante que os valores originais existam antes de qualquer OnDisable
    private void Awake()
    {
        escalaOriginal = transform.localScale;
        posicaoOriginal = transform.localPosition;
    }

    private void OnDisable()
    {
        // Se o teclado for desativado no meio da animação ou do Enter, a coroutine morre:
        // sem isso o botão reaparecia "apertado" e o Enter ficava travado para sempre.
        animacaoAtual = null;
        processandoEnter = false;
        RestaurarVisual();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Time.unscaledTime - ultimoToque < intervaloEntreToques)
            return;

        ultimoToque = Time.unscaledTime;

        IniciarAnimacao();

        if (alvoDisplay == null)
            return;

        if (botaoApagar)
        {
            ApagarUltimaLetra();
        }
        else if (botaoEspaco)
        {
            AdicionarEspaco();
        }
        else if (botaoEnter)
        {
            if (processandoEnter)
                return;

            processandoEnter = true;
            ConfirmarNome();
        }
        else
        {
            AdicionarLetra();
        }
    }

    private void IniciarAnimacao()
    {
        // Toques seguidos reiniciam a animação em vez de uma coroutine restaurar o botão antes da hora
        if (animacaoAtual != null)
            StopCoroutine(animacaoAtual);

        animacaoAtual = StartCoroutine(AnimarBotao());
    }

    private IEnumerator AnimarBotao()
    {
        Vector3 novaEscala;

        if (botaoEspaco)
            novaEscala = EscalaPressionadaEspaco;
        else if (botaoEnter)
            novaEscala = EscalaPressionadaEnter;
        else if (botaoApagar)
            novaEscala = EscalaPressionadaApagar;
        else
            novaEscala = EscalaPressionadaLetra;

        transform.localScale = novaEscala;
        transform.localPosition = new Vector3(posicaoOriginal.x, posicaoOriginal.y, ZPressionado);

        yield return new WaitForSecondsRealtime(DuracaoAnimacao);

        RestaurarVisual();
        animacaoAtual = null;
    }

    private void RestaurarVisual()
    {
        transform.localScale = escalaOriginal;
        transform.localPosition = posicaoOriginal;
    }

    private TextMeshProUGUI ObterTextoAlvo()
    {
        return alvoDisplay != null ? alvoDisplay.GetComponentInChildren<TextMeshProUGUI>() : null;
    }

    private void AdicionarLetra()
    {
        TextMeshProUGUI letraTMP = GetComponentInChildren<TextMeshProUGUI>();
        TextMeshProUGUI textoAlvo = ObterTextoAlvo();

        if (letraTMP != null && textoAlvo != null && textoAlvo.text.Length < limiteMaximo)
        {
            textoAlvo.text += letraTMP.text;
        }
    }

    private void ApagarUltimaLetra()
    {
        TextMeshProUGUI textoAlvo = ObterTextoAlvo();

        if (textoAlvo != null && textoAlvo.text.Length > 0)
        {
            textoAlvo.text = textoAlvo.text.Substring(0, textoAlvo.text.Length - 1);
        }
    }

    private void AdicionarEspaco()
    {
        TextMeshProUGUI textoAlvo = ObterTextoAlvo();

        if (textoAlvo == null || textoAlvo.text.Length >= limiteMaximo)
            return;

        string atual = textoAlvo.text;

        // Sem espaço no começo (o Trim já o descartaria) e sem espaços duplicados
        if (atual.Length == 0 || atual[atual.Length - 1] == ' ')
            return;

        textoAlvo.text += " ";
    }

    public void ConfirmarNome()
    {
        TextMeshProUGUI textoAlvo = ObterTextoAlvo();
        if (textoAlvo == null)
        {
            processandoEnter = false;
            return;
        }

        string nomeLimpo = textoAlvo.text.Trim();
        if (string.IsNullOrEmpty(nomeLimpo))
        {
            processandoEnter = false;
            return;
        }

        if (placarRecords == null)
        {
            Debug.LogError("⚠️ Teclado: PlacarRecords não foi atribuído.");
            processandoEnter = false;
            return;
        }

        if (placarRecords.EditandoLocalizacao)
        {
            if (placarRecords.ConfirmarLocalizacao(nomeLimpo)) ResetarTextoDigitado();
            processandoEnter = false;
            return;
        }

        // Ligação com o sistema de placar
        if (!placarRecords.ConfirmarNomeDoJogador(nomeLimpo))
        {
            processandoEnter = false;
            return;
        }

        ResetarTextoDigitado();

        if (botaoEnter && tecladoRaiz != null)
        {
            StartCoroutine(FinalizarTecladoComDelay());
        }
        else
        {
            processandoEnter = false;
        }
    }

    private IEnumerator FinalizarTecladoComDelay()
    {
        yield return new WaitForSecondsRealtime(DelayFinalizar);

        if (tecladoRaiz != null)
        {
            tecladoRaiz.SetActive(false);
        }

        processandoEnter = false;
    }

    private void ResetarTextoDigitado()
    {
        TextMeshProUGUI textoAlvo = ObterTextoAlvo();
        if (textoAlvo != null)
        {
            textoAlvo.text = "";
        }
    }

    public void DefinirTextoAlvo(TextMeshProUGUI novoTextoAlvo)
    {
        if (novoTextoAlvo != null)
        {
            alvoDisplay = novoTextoAlvo.gameObject;
        }
    }

    private void OnValidate()
    {
        limiteMaximo = Mathf.Max(limiteMaximo, 1);
        intervaloEntreToques = Mathf.Max(intervaloEntreToques, 0f);
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(Teclado))]
    public class TecladoEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // Antes: DrawDefaultInspector desenhava tecladoRaiz e placarRecords sempre
            // e, para o Enter, eles apareciam uma segunda vez (campos duplicados).
            DrawPropertiesExcluding(serializedObject, "tecladoRaiz", "placarRecords");

            SerializedProperty botaoEnter = serializedObject.FindProperty("botaoEnter");

            if (botaoEnter != null && botaoEnter.boolValue)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Configurações Exclusivas do ENTER", EditorStyles.boldLabel);

                SerializedProperty tecladoRaiz = serializedObject.FindProperty("tecladoRaiz");
                EditorGUILayout.PropertyField(tecladoRaiz, new GUIContent("Objeto do Teclado"));

                SerializedProperty placarRecords = serializedObject.FindProperty("placarRecords");
                EditorGUILayout.PropertyField(placarRecords, new GUIContent("Placar Records"));
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}