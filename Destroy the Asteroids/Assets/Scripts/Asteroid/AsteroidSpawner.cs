using System.Collections.Generic;
using UnityEngine;

public class AsteroidSpawner : MonoBehaviour
{
    [Header("�rea de gera��o")]
    [Tooltip("Tamanho da �rea onde os asteroides podem nascer.")]
    [SerializeField] private Vector3 tamanhoArea = new Vector3(10, 5, 10);

    [Header("Frequ�ncia de spawn (segundos)")]
    [Tooltip("Intervalo entre spawns durante a fase ATIVA (quanto menor, mais asteroides).")]
    [SerializeField] private float intervaloSpawn = 0.6f;

    [Tooltip("Intervalo m�nimo permitido (pra n�o ficar zero/negativo).")]
    [SerializeField] private float intervaloSpawnMinimo = 0.1f;

    [Header("Tempos do ciclo (segundos)")]
    [Tooltip("Tempo que fica spawnando (fase ATIVA).")]
    [SerializeField] private float tempoAtivo = 10f;

    [Tooltip("Tempo que fica sem spawnar (fase PAUSA).")]
    [SerializeField] private float tempoPausa = 5f;

    [Tooltip("Tempo m�nimo permitido de pausa.")]
    [SerializeField] private float tempoPausaMinimo = 0.5f;

    [Header("Dificuldade por tempo")]
    [Tooltip("A cada intervalo de dificuldade, diminui o intervalo de spawn neste valor.")]
    [SerializeField] private float reduzirIntervaloSpawn = 0.1f;

    [Tooltip("A cada intervalo de dificuldade, diminui o tempo de pausa neste valor.")]
    [SerializeField] private float reduzirTempoPausa = 0.5f;

    [Tooltip("De quanto em quanto tempo (segundos) aplica a dificuldade.")]
    [SerializeField] private float intervaloDificuldadeSegundos = 30f;

    [Header("Modelos de Asteroides")]
    [SerializeField] private GameObject[] modelosAsteroides;

    [Header("Organiza��o (opcional)")]
    [Tooltip("Se preencher, os asteroides v�o nascer como filhos desse objeto (facilita limpar/resetar).")]
    [SerializeField] private Transform paiDosAsteroides;

    [Header("Limpeza (opcional)")]
    [Tooltip("Se ligado, ResetSpawner tamb�m remove asteroides gerados quando N�O h� 'Pai Dos Asteroides'.")]
    [SerializeField] private bool limparAsteroidesNoReset = true;

    [Tooltip("Remove cada asteroide ap�s X segundos (evita ac�mulo de asteroides que passaram do jogador). 0 = desligado.")]
    [SerializeField] private float tempoDeVidaAsteroide = 0f;

    [SerializeField, Min(0f)] private float atrasoInicial;
    [SerializeField, Min(0)] private int maximoAsteroidesAtivos;

    private enum Estado { Aguardando, Ativo, Pausa }
    private Estado estado = Estado.Ativo;

    private float timerEstado = 0f;
    private float timerSpawn = 0f;

    private float timerDificuldade = 0f;
    [SerializeField, Min(0f)] private float ganhoDeVelocidadePorEtapa;
    [SerializeField, Min(1f)] private float velocidadeMaximaPorEtapa = 1f;
    private float multiplicadorDeVelocidade = 1f;
    [SerializeField] private Collider alvoDaAbertura;
    [SerializeField, Min(1f)] private float distanciaDaAbertura = 4400f;
    private bool aberturaLiberada;

    private float intervaloSpawnOriginal;
    private float tempoAtivoOriginal;
    private float tempoPausaOriginal;

    // Asteroides gerados quando n�o h� objeto pai (para poder limpar no reset)
    private readonly List<GameObject> asteroidesGerados = new List<GameObject>();

    private void Awake()
    {
        intervaloSpawnOriginal = intervaloSpawn;
        tempoAtivoOriginal = tempoAtivo;
        tempoPausaOriginal = tempoPausa;
    }

    private void OnEnable()
    {
        ResetSpawner();
    }

    private void Update()
    {
        if (estado == Estado.Aguardando)
        {
            timerEstado += Time.deltaTime;
            if (timerEstado < atrasoInicial) return;

            estado = Estado.Ativo;
            timerEstado = 0f;
        }

        // ===== 1) Dificuldade por tempo =====
        timerDificuldade += Time.deltaTime;
        if (timerDificuldade >= intervaloDificuldadeSegundos)
        {
            AplicarDificuldade();
            timerDificuldade = 0f;
        }

        // ===== 2) L�gica de ciclo (ATIVO / PAUSA) =====
        timerEstado += Time.deltaTime;

        if (estado == Estado.Ativo)
        {
            // Spawn cont�nuo enquanto estiver ATIVO
            timerSpawn += Time.deltaTime;
            if (timerSpawn >= intervaloSpawn)
            {
                SpawnAsteroid();

                // Mant�m o tempo excedente (sem acumular atraso), limitado a 1 intervalo
                // para n�o "disparar em rajada" depois de um travamento.
                timerSpawn = Mathf.Min(timerSpawn - intervaloSpawn, intervaloSpawn);
            }

            // Terminou o tempo ATIVO? vai pra PAUSA
            if (timerEstado >= tempoAtivo)
            {
                estado = Estado.Pausa;
                timerEstado = 0f;
                timerSpawn = 0f;
            }
        }
        else // PAUSA
        {
            // PAUSA = n�o spawnar nada

            // Terminou a PAUSA? volta a ATIVO
            if (timerEstado >= tempoPausa)
            {
                estado = Estado.Ativo;
                timerEstado = 0f;
                timerSpawn = 0f;
            }
        }
    }

    private void AplicarDificuldade()
    {
        // Diminui o intervalo de spawn
        intervaloSpawn = Mathf.Max(intervaloSpawn - reduzirIntervaloSpawn, intervaloSpawnMinimo);

        // Diminui o tempo de pausa
        tempoPausa = Mathf.Max(tempoPausa - reduzirTempoPausa, tempoPausaMinimo);
        multiplicadorDeVelocidade = Mathf.Min(multiplicadorDeVelocidade + ganhoDeVelocidadePorEtapa, velocidadeMaximaPorEtapa);
    }

    private void SpawnAsteroid()
    {
        if (modelosAsteroides == null || modelosAsteroides.Length == 0) return;

        GameObject prefab = modelosAsteroides[Random.Range(0, modelosAsteroides.Length)];
        if (prefab == null) return;

        if (maximoAsteroidesAtivos > 0 || (paiDosAsteroides == null && limparAsteroidesNoReset))
            asteroidesGerados.RemoveAll(a => a == null);

        if (maximoAsteroidesAtivos > 0 && asteroidesGerados.Count >= maximoAsteroidesAtivos) return;

        Vector3 pos = GetRandomSpawnPosition();
        bool abertura = !aberturaLiberada && alvoDaAbertura != null && prefab.TryGetComponent<AsteroidMovement>(out _);
        Vector3 rumoDaAbertura = Vector3.zero;
        if (abertura)
        {
            Vector3 centro = alvoDaAbertura.bounds.center;
            rumoDaAbertura = (centro - transform.position).normalized;
            if (rumoDaAbertura.sqrMagnitude > 0f) pos = centro - rumoDaAbertura * distanciaDaAbertura;
            else abertura = false;
        }

        GameObject asteroide = Instantiate(prefab, pos, Quaternion.identity, paiDosAsteroides);
        if ((abertura || multiplicadorDeVelocidade > 1f) && asteroide.TryGetComponent(out AsteroidMovement movimento))
        {
            movimento.AjustarDificuldade(multiplicadorDeVelocidade);
            if (abertura)
            {
                movimento.movementDirection = rumoDaAbertura;
                aberturaLiberada = true;
            }
        }
        if (maximoAsteroidesAtivos > 0 || (paiDosAsteroides == null && limparAsteroidesNoReset))
            asteroidesGerados.Add(asteroide);

        if (tempoDeVidaAsteroide > 0f)
            Destroy(asteroide, tempoDeVidaAsteroide);
    }

    private Vector3 GetRandomSpawnPosition()
    {
        Vector3 offsetLocal = new Vector3(
            Random.Range(-tamanhoArea.x / 2f, tamanhoArea.x / 2f),
            Random.Range(-tamanhoArea.y / 2f, tamanhoArea.y / 2f),
            Random.Range(-tamanhoArea.z / 2f, tamanhoArea.z / 2f)
        );

        // Respeita a rota��o do spawner (com rota��o zero, � id�ntico ao comportamento anterior)
        return transform.position + transform.rotation * offsetLocal;
    }

    public void ResetSpawner()
    {
        estado = atrasoInicial > 0f ? Estado.Aguardando : Estado.Ativo;
        timerEstado = 0f;
        timerSpawn = 0f;
        timerDificuldade = 0f;
        multiplicadorDeVelocidade = 1f;
        aberturaLiberada = false;

        intervaloSpawn = intervaloSpawnOriginal;
        tempoAtivo = tempoAtivoOriginal;
        tempoPausa = tempoPausaOriginal;

        // Limpa asteroides se estiver usando paiDosAsteroides
        if (paiDosAsteroides != null)
        {
            for (int i = paiDosAsteroides.childCount - 1; i >= 0; i--)
                Destroy(paiDosAsteroides.GetChild(i).gameObject);
        }

        // Limpa os asteroides gerados sem objeto pai
        for (int i = asteroidesGerados.Count - 1; i >= 0; i--)
        {
            if (paiDosAsteroides == null && limparAsteroidesNoReset && asteroidesGerados[i] != null)
                Destroy(asteroidesGerados[i]);
        }
        asteroidesGerados.Clear();
    }

    private void OnValidate()
    {
        tamanhoArea = Vector3.Max(tamanhoArea, Vector3.zero);

        intervaloSpawnMinimo = Mathf.Max(intervaloSpawnMinimo, 0.01f);
        intervaloSpawn = Mathf.Max(intervaloSpawn, intervaloSpawnMinimo);

        tempoAtivo = Mathf.Max(tempoAtivo, 0.1f);
        tempoPausaMinimo = Mathf.Max(tempoPausaMinimo, 0f);
        tempoPausa = Mathf.Max(tempoPausa, tempoPausaMinimo);

        reduzirIntervaloSpawn = Mathf.Max(reduzirIntervaloSpawn, 0f);
        reduzirTempoPausa = Mathf.Max(reduzirTempoPausa, 0f);
        intervaloDificuldadeSegundos = Mathf.Max(intervaloDificuldadeSegundos, 0.1f);
        tempoDeVidaAsteroide = Mathf.Max(tempoDeVidaAsteroide, 0f);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0, 1, 0, 0.25f);

        // Desenha a �rea j� com a rota��o do spawner
        Matrix4x4 anterior = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawCube(Vector3.zero, tamanhoArea);
        Gizmos.matrix = anterior;
    }
}