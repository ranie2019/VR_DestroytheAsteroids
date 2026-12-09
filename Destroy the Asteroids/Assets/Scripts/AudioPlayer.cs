using UnityEngine;
using System;
using System.Collections;

public class AudioPlayer : MonoBehaviour
{
    [Header("Audio Source")]
    [Tooltip("Refer�ncia ao AudioSource que tocar� os �udios.")]
    [SerializeField] private AudioSource audioSource;

    [Header("Audio Clips")]
    [Tooltip("�udios de introdu��o que ser�o tocados no in�cio do jogo.")]
    [SerializeField] private AudioClip[] introClips;
    [Tooltip("�udios principais do jogo que ser�o tocados ap�s a introdu��o.")]
    [SerializeField] private AudioClip[] mainGameClips;
    [Tooltip("�udio de Game Over que ser� tocado quando o jogo terminar.")]
    [SerializeField] private AudioClip gameOverClip;

    [Header("Transi��es")]
    [Tooltip("Dura��o do fade in/out em segundos.")]
    [SerializeField] private float fadeDuration = 1f;

    // Eventos para troca de estados do jogo
    public event Action OnGameStart;
    public event Action OnGameOver;

    [Header("Tensão")]
    [SerializeField, Range(1f, 1.3f)] private float pitchMaximoDeImpacto = 1.16f;
    [SerializeField, Range(0f, 1f)] private float volumeBatimento = 0.24f;
    private AudioSource batimento;
    private AudioClip clipeBatimento;
    private Coroutine transicao;
    private float pitchOriginal = 1f;
    private float riscoTerra;
    private float proximoBatimento;
    private bool ultimaVida;
    private bool musicaDeCombate;

    private void Awake()
    {
        if (audioSource == null) return;

        pitchOriginal = audioSource.pitch;
        batimento = gameObject.AddComponent<AudioSource>();
        batimento.playOnAwake = false;
        batimento.spatialBlend = 0f;
        batimento.volume = volumeBatimento;

        const int amostrasPorSegundo = 24000;
        var amostras = new float[9600];
        for (int i = 0; i < amostras.Length; i++)
        {
            float t = (float)i / amostrasPorSegundo;
            amostras[i] = Pulso(t, 63f) * 0.65f + Pulso(t - 0.135f, 51f) * 0.42f;
        }

        clipeBatimento = AudioClip.Create("Batimento de vida crítica", amostras.Length, 1, amostrasPorSegundo, false);
        clipeBatimento.SetData(amostras, 0);
    }

    private static float Pulso(float tempo, float frequencia)
    {
        if (tempo < 0f) return 0f;
        float envelope = Mathf.Min(1f, tempo * 240f) * Mathf.Exp(-tempo * 34f);
        return Mathf.Sin(tempo * frequencia * Mathf.PI * 2f) * envelope;
    }

    public void TocarAvisoDeOnda(AudioClip aviso)
    {
        if (musicaDeCombate && aviso != null && audioSource != null)
            audioSource.PlayOneShot(aviso, 0.38f);
    }

    public void DefinirRiscoTerra(float risco) => riscoTerra = Mathf.Clamp01(risco);

    public void DefinirUltimaVida(bool ativa)
    {
        if (ultimaVida == ativa) return;
        ultimaVida = ativa;
        proximoBatimento = Time.time;
        if (!ativa && batimento != null) batimento.Stop();
    }

    private void Update()
    {
        if (!musicaDeCombate) return;

        float pitchAlvo = pitchOriginal * Mathf.Lerp(1f, pitchMaximoDeImpacto, riscoTerra);
        audioSource.pitch = Mathf.MoveTowards(audioSource.pitch, pitchAlvo, Time.deltaTime * 0.20f);

        if (!ultimaVida || batimento == null || Time.deltaTime <= 0f || Time.time < proximoBatimento) return;

        batimento.PlayOneShot(clipeBatimento);
        proximoBatimento = Time.time + Mathf.Lerp(0.92f, 0.61f, riscoTerra);
    }

    private void EncerrarTensao()
    {
        musicaDeCombate = false;
        DefinirUltimaVida(false);
        riscoTerra = 0f;
        if (audioSource != null) audioSource.pitch = pitchOriginal;
    }

    private void OnDisable()
    {
        if (transicao != null) StopCoroutine(transicao);
        transicao = null;
        EncerrarTensao();
    }

    private void OnDestroy()
    {
        if (clipeBatimento != null) Destroy(clipeBatimento);
    }

    private void TocarComTransicao(AudioClip clip, bool combate)
    {
        if (transicao != null) StopCoroutine(transicao);
        musicaDeCombate = false;
        audioSource.pitch = pitchOriginal;
        transicao = StartCoroutine(PlayWithFade(clip, combate));
    }

    private void Start()
    {
        PlayRandomIntroAudio();
    }

    private void PlayRandomIntroAudio()
    {
        if (audioSource != null && introClips.Length > 0)
        {
            AudioClip randomClip = introClips[UnityEngine.Random.Range(0, introClips.Length)];
            TocarComTransicao(randomClip, false); // Sem loop para �udios de introdu��o
        }
    }

    public void PlayRandomMainGameAudio()
    {
        if (audioSource != null && mainGameClips.Length > 0)
        {
            AudioClip randomClip = mainGameClips[UnityEngine.Random.Range(0, mainGameClips.Length)];
            TocarComTransicao(randomClip, true); // Com loop para �udios principais
        }
    }

    public void PlayGameOverAudio()
    {
        EncerrarTensao();
        if (audioSource != null && gameOverClip != null)
        {
            TocarComTransicao(gameOverClip, false); // Sem loop para �udio de Game Over
        }
    }

    public void StopMainGameAudio()
    {
        EncerrarTensao();
        if (audioSource != null && audioSource.isPlaying && audioSource.clip != null &&
            Array.Exists(mainGameClips, clip => clip == audioSource.clip))
        {
            if (transicao != null) StopCoroutine(transicao);
            transicao = StartCoroutine(FadeOutCoroutine(fadeDuration));
        }
    }

    private IEnumerator PlayWithFade(AudioClip clip, bool loop)
    {
        // Faz o fade out do �udio atual
        if (audioSource.isPlaying)
        {
            yield return FadeOutCoroutine(fadeDuration);
        }

        // Troca o clipe e toca com fade in
        audioSource.clip = clip;
        audioSource.loop = loop;
        musicaDeCombate = loop;
        audioSource.Play();
        yield return FadeInCoroutine(fadeDuration);
        transicao = null;
    }

    [SerializeField, Range(0f, 1f)] private float volumeDaMusica = 0.45f;

    private IEnumerator FadeInCoroutine(float duration)
    {
        float targetVolume = volumeDaMusica;
        audioSource.volume = 0f;
        float tempo = 0f;
        float duracao = Mathf.Max(0.01f, duration);

        while (tempo < duracao && targetVolume > 0f)
        {
            tempo += Time.unscaledDeltaTime;
            audioSource.volume = targetVolume * Mathf.Clamp01(tempo / duracao);
            yield return null;
        }

        audioSource.volume = targetVolume;
    }

    private IEnumerator FadeOutCoroutine(float duration)
    {
        float startVolume = audioSource.volume;

        while (audioSource.volume > 0)
        {
            audioSource.volume -= startVolume * Time.unscaledDeltaTime / Mathf.Max(0.01f, duration);
            yield return null;
        }

        audioSource.Stop();
        audioSource.volume = startVolume; // Restaura o volume para o pr�ximo �udio
    }

    // M�todos para acionar eventos
    public void StartGame()
    {
        OnGameStart?.Invoke();
        PlayRandomMainGameAudio();
    }

    public void GameOver()
    {
        OnGameOver?.Invoke();
        PlayGameOverAudio(); // Toca o �udio de Game Over
    }
}