using UnityEngine;
using UnityEngine.Serialization;

public class StartGame : MonoBehaviour
{
    [Header("Audio Player")]
    [SerializeField] private AudioPlayer audioPlayer;

    [Header("Spawners a serem ativados")]
    [SerializeField] private AsteroidSpawner[] asteroidSpawnerScripts;

    [Header("Particle System")]
    // Renomeado: "particleSystem" escondia a propriedade antiga Component.particleSystem.
    // FormerlySerializedAs mant�m a refer�ncia j� atribu�da no Inspector.
    [FormerlySerializedAs("particleSystem")]
    [SerializeField] private ParticleSystem particulas;

    [Header("Game Controller")]
    [SerializeField] private PontoController pontoController;
    [SerializeField] private PlayerDano playerDano;

    [Header("Objetos Inativos")]
    [SerializeField] private Inativo[] objetosInativos;

    [Header("Mesh Renderer")]
    [SerializeField] private MeshRenderer childMeshRenderer;

    [Header("Cron�metro")]
    [SerializeField] private DemoTimer demoTimer;

    // V�rios tiros no mesmo frame n�o podem iniciar o jogo mais de uma vez
    private bool iniciando;

    private void OnEnable()
    {
        iniciando = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (iniciando) return;

        if (collision.gameObject.CompareTag("Laser"))
        {
            HandleCollisionWithLaser();
        }
    }

    private void HandleCollisionWithLaser()
    {
        iniciando = true;

        IniciarNovaRodada(pontoController, playerDano, demoTimer, audioPlayer, asteroidSpawnerScripts, objetosInativos);

        if (particulas != null)
        {
            particulas.Play();
        }

        if (childMeshRenderer != null)
        {
            childMeshRenderer.enabled = true;
        }

        gameObject.SetActive(false);
    }

    public static void IniciarNovaRodada(PontoController placar, PlayerDano jogador, DemoTimer demo,
        AudioPlayer musica, AsteroidSpawner[] geradores, Inativo[] objetos)
    {
        if (placar != null) placar.ResetarPontuacao();
        if (jogador != null) jogador.ResetarVida();
        FindFirstObjectByType<PlacarOnlineClient>(FindObjectsInactive.Include)?.PrepararLocalizacaoDaRodada();

        if (geradores != null)
        {
            foreach (AsteroidSpawner gerador in geradores)
            {
                if (gerador == null) continue;
                if (gerador.enabled) gerador.ResetSpawner();
                else gerador.enabled = true;
            }
        }

        if (objetos != null)
        {
            foreach (Inativo objeto in objetos)
            {
                if (objeto == null) continue;
                objeto.NotificarInicioDoJogo();
                objeto.enabled = true;
            }
        }

        if (musica != null) musica.PlayRandomMainGameAudio();
        if (demo != null) demo.StartTimer();
    }
}