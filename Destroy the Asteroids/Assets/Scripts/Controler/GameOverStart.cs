using UnityEngine;

public class GameOverStart : MonoBehaviour
{
    [Header("Player Dano")]
    [Tooltip("Referência ao script PlayerDano.")]
    [SerializeField] private PlayerDano playerDano;

    [Header("Audio Player")]
    [Tooltip("Referência ao script AudioPlayer.")]
    [SerializeField] private AudioPlayer audioPlayer;

    [Header("Spawners a serem ativados")]
    [Tooltip("Referências aos scripts de Spawner que serão ativados.")]
    [SerializeField] private AsteroidSpawner[] asteroidSpawnerScripts;

    [Header("Sistema Particulas")]
    [Tooltip("Referência ao ParticleSystem que será ativado. Se vazio, usa o ParticleSystem deste objeto (se houver).")]
    [SerializeField] private ParticleSystem Particulas;

    [Header("Game Controller")]
    [Tooltip("Referência ao script GameController.")]
    [SerializeField] private PontoController gameController;

    [Header("Objetos Inativos")]
    [Tooltip("Referências aos objetos inativos que devem começar a contagem.")]
    [SerializeField] private Inativo[] objetosInativos;

    [Header("Mesh Renderer")]
    [Tooltip("Referência ao MeshRenderer do objeto filho.")]
    [SerializeField] private MeshRenderer childMeshRenderer;

    [Header("Armas")]
    [Tooltip("Referências aos objetos de armas que devem ser ativados.")]
    [SerializeField] private GameObject[] armas;

    [Header("Placar")]
    [Tooltip("Objeto do placar que deve ser escondido ao iniciar novo jogo.")]
    [SerializeField] private GameObject placarRecords;

    // Vários tiros no mesmo frame não podem reiniciar o jogo mais de uma vez
    [SerializeField] private DemoTimer demoTimer;
    [SerializeField] private PlacarRecords placarDaRodada;
    [SerializeField] private GameObject tecladoDaRodada;
    [SerializeField] private TMPro.TMP_Text tituloResultado;

    [SerializeField] private TMPro.TMP_Text textoRevanche;

    private bool reiniciando;

    private void OnEnable()
    {
        // O objeto se desativa ao reiniciar; quando voltar a ser ativado (próximo Game Over) o gatilho é liberado
        reiniciando = false;
        if (placarDaRodada != null) placarDaRodada.NomeConfirmado += AtualizarTextoRevanche;
        AtualizarTextoRevanche();
    }

    private void Start()
    {
        ValidateReferences();
    }

    private void OnDisable()
    {
        if (placarDaRodada != null) placarDaRodada.NomeConfirmado -= AtualizarTextoRevanche;
    }

    private void AtualizarTextoRevanche()
    {
        if (textoRevanche == null) return;
        if (placarDaRodada != null && placarDaRodada.EstaAguardandoNome())
        {
            textoRevanche.text = "Enter your name to retry";
            return;
        }

#if DESTROY_ASTEROIDS_DEMO && UNITY_STANDALONE_WIN
        textoRevanche.text = "Shoot to retry\nFull game on Steam";
#else
        textoRevanche.text = "Shoot to try again";
#endif
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (reiniciando || (placarDaRodada != null && placarDaRodada.EstaAguardandoNome())) return;

        if (collision.gameObject.CompareTag("Laser"))
        {
            HandleCollisionWithLaser();
        }
    }

    private void HandleCollisionWithLaser()
    {
        reiniciando = true;
        if (placarDaRodada != null) placarDaRodada.OcultarPlacarOnline();

        if (tecladoDaRodada != null) tecladoDaRodada.SetActive(false);
        if (tituloResultado != null) tituloResultado.text = "GAME OVER";

        // Ativa sistema de partículas (o campo "Particulas" nunca era usado; antes só tocava o do próprio objeto)
        if (Particulas != null)
        {
            Particulas.Play();
        }
        else if (TryGetComponent(out ParticleSystem particulasProprias))
        {
            particulasProprias.Play();
        }

        // Habilita MeshRenderer do objeto filho
        if (childMeshRenderer != null)
        {
            childMeshRenderer.enabled = true;
        }

        // Ativa armas
        AtivarArmas();

        StartGame.IniciarNovaRodada(gameController, playerDano, demoTimer, audioPlayer, asteroidSpawnerScripts, objetosInativos);

        // Esconde o placar ao iniciar novo jogo
        if (placarRecords != null)
        {
            placarRecords.SetActive(false);
        }
        else
        {
            Debug.LogWarning("Placar Records não foi atribuído no Inspector.", this);
        }

        // Desativa este objeto após reiniciar o jogo
        gameObject.SetActive(false);
    }

    private void AtivarArmas()
    {
        if (armas == null) return;

        foreach (var arma in armas)
        {
            if (arma != null)
            {
                arma.SetActive(true);
                AtivarMeshRenderersDosFilhos(arma);
                AtivarCollidersDosFilhos(arma);

                if (arma.TryGetComponent<Inativo>(out Inativo inativoScript))
                {
                    inativoScript.enabled = true;
                }
            }
        }
    }

    private void AtivarMeshRenderersDosFilhos(GameObject arma)
    {
        MeshRenderer[] meshRenderers = arma.GetComponentsInChildren<MeshRenderer>(true);

        foreach (var meshRenderer in meshRenderers)
        {
            meshRenderer.enabled = true;
        }
    }

    /// <summary>
    /// O GameOver desativa os BoxColliders de toda a hierarquia da arma, mas só os MeshRenderers
    /// eram religados aqui. Os colliders dos filhos ficavam desligados para sempre.
    /// O collider do próprio objeto raiz é ignorado de propósito: quem o religa é o script Inativo.
    /// </summary>
    private void AtivarCollidersDosFilhos(GameObject arma)
    {
        BoxCollider[] colliders = arma.GetComponentsInChildren<BoxCollider>(true);

        foreach (var col in colliders)
        {
            if (col.gameObject != arma)
                col.enabled = true;
        }
    }

    private void ValidateReferences()
    {
        if (playerDano == null)
            Debug.LogWarning("PlayerDano não está atribuído!", this);

        if (gameController == null)
            Debug.LogWarning("GameController não está atribuído!", this);

        if (audioPlayer == null)
            Debug.LogWarning("AudioPlayer não está atribuído!", this);

        if (asteroidSpawnerScripts == null || asteroidSpawnerScripts.Length == 0)
            Debug.LogWarning("Nenhum AsteroidSpawner foi atribuído!", this);

        if (objetosInativos == null || objetosInativos.Length == 0)
            Debug.LogWarning("Nenhum objeto inativo foi atribuído!", this);

        if (armas == null || armas.Length == 0)
            Debug.LogWarning("Nenhuma arma foi atribuída!", this);

        if (placarRecords == null)
            Debug.LogWarning("Placar Records não está atribuído!", this);
    }
}