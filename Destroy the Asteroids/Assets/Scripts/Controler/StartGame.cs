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
    // FormerlySerializedAs mantém a referência já atribuída no Inspector.
    [FormerlySerializedAs("particleSystem")]
    [SerializeField] private ParticleSystem particulas;

    [Header("Game Controller")]
    [SerializeField] private PontoController pontoController;

    [Header("Objetos Inativos")]
    [SerializeField] private Inativo[] objetosInativos;

    [Header("Mesh Renderer")]
    [SerializeField] private MeshRenderer childMeshRenderer;

    [Header("Cronômetro")]
    [SerializeField] private DemoTimer demoTimer;

    // Vários tiros no mesmo frame não podem iniciar o jogo mais de uma vez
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

        if (asteroidSpawnerScripts != null && asteroidSpawnerScripts.Length > 0)
        {
            foreach (var spawner in asteroidSpawnerScripts)
            {
                if (spawner != null)
                {
                    spawner.enabled = true;
                }
            }
        }

        if (audioPlayer != null)
        {
            audioPlayer.PlayRandomMainGameAudio();
        }

        if (particulas != null)
        {
            particulas.Play();
        }

        if (childMeshRenderer != null)
        {
            childMeshRenderer.enabled = true;
        }

        if (objetosInativos != null && objetosInativos.Length > 0)
        {
            foreach (var objInativo in objetosInativos)
            {
                if (objInativo != null)
                {
                    objInativo.NotificarInicioDoJogo();
                }
            }
        }

        if (demoTimer != null)
        {
            demoTimer.StartTimer();
        }

        gameObject.SetActive(false);
    }
}