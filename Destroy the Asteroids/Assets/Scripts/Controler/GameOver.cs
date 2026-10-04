using UnityEngine;
using System.Collections.Generic;

public class GameOver : MonoBehaviour
{
    [Header("Spawners a serem congelados")]
    [SerializeField] private List<AsteroidSpawner> asteroidSpawnerScripts;

    [Header("Tag de Verificação")]
    [SerializeField] private string asteroidTag = "Asteroid";

    [Header("Objeto Game Over")]
    [SerializeField] private GameObject gameOverUI;

    [Header("Audio Player")]
    [SerializeField] private AudioPlayer audioPlayer;

    [Header("Particle Systems Prefabs")]
    [SerializeField] private List<ParticleSystem> particleSystemPrefabs;

    [Header("Objeto a ser alterado")]
    [SerializeField] private GameObject objectToDisableMeshRenderer;

    [Header("Armas a serem desativadas")]
    [SerializeField] private List<GameObject> weaponObjects;

    [Header("Referências aos Scripts Inativo")]
    [SerializeField] private List<Inativo> inativoScripts;

    [Header("Record")]
    [SerializeField] private GameObject record; // Referência ao Record, que será ativado

    [Header("Teclado")]
    [SerializeField] private GameObject teclado; // Referência ao Teclado, que será ativado

    [Header("Posições no Game Over")]
    [SerializeField] private Vector3 posicaoTeclado = new Vector3(0f, 2.88f, 3.69f);
    [SerializeField] private Vector3 posicaoRecord = new Vector3(-5.2f, 3.5f, 5.1f);

    [Header("Referências opcionais (se vazias, são buscadas na cena)")]
    [SerializeField] private PontoController pontoController;
    [SerializeField] private PlacarRecords placarRecords;

    // Vários asteroides podem colidir no mesmo frame; o Game Over só pode rodar uma vez
    private int ultimoFrameGameOver = -1;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(asteroidTag))
        {
            HandleGameOver(collision);
        }
    }

    private void HandleGameOver(Collision collision)
    {
        if (ultimoFrameGameOver == Time.frameCount)
            return;

        ultimoFrameGameOver = Time.frameCount;

        FreezeInativoScripts();
        FreezeSpawners();
        ShowGameOverUI();
        DestroyAllAsteroids();
        ActivateParticleSystems();
        DisableObjectMeshRenderer();
        DisableWeapons();
        Destroy(collision.gameObject);
        PlayGameOverAudio();
        AtivarTeclado();
        AtivarRecord();
        RegistrarPlacar();
    }

    private void RegistrarPlacar()
    {
        PontoController ponto = pontoController != null
            ? pontoController
            : FindFirstObjectByType<PontoController>();

        if (ponto != null)
            ponto.PlacarOffline();

        PlacarRecords placar = placarRecords != null
            ? placarRecords
            : FindFirstObjectByType<PlacarRecords>();

        if (placar != null)
            placar.RegistrarPontuacaoFinal();
    }

    private void FreezeInativoScripts()
    {
        if (inativoScripts == null) return;

        foreach (var inativo in inativoScripts)
        {
            // Checagem explícita: "?." ignora a verificação de objeto destruído do Unity
            if (inativo != null)
                inativo.CongelarTempoDeInatividade();
        }
    }

    private void FreezeSpawners()
    {
        if (asteroidSpawnerScripts == null) return;

        foreach (var spawner in asteroidSpawnerScripts)
        {
            if (spawner != null)
                spawner.enabled = false;
        }
    }

    private void ShowGameOverUI()
    {
        if (gameOverUI != null)
        {
            gameOverUI.SetActive(true);
            EnableAllChildren(gameOverUI);
        }
        else
        {
            Debug.LogWarning("GameOver UI não está atribuído.", this);
        }
    }

    private void DestroyAllAsteroids()
    {
        foreach (GameObject asteroid in GameObject.FindGameObjectsWithTag(asteroidTag))
        {
            Destroy(asteroid);
        }
    }

    private void ActivateParticleSystems()
    {
        if (objectToDisableMeshRenderer == null || particleSystemPrefabs == null) return;

        Vector3 position = objectToDisableMeshRenderer.transform.position;
        Quaternion rotation = objectToDisableMeshRenderer.transform.rotation;

        foreach (var prefab in particleSystemPrefabs)
        {
            if (prefab != null)
            {
                ParticleSystem particleClone = Instantiate(prefab, position, rotation);
                particleClone.Play();

                // Duração + vida das partículas, para não cortar as últimas partículas emitidas
                ParticleSystem.MainModule main = particleClone.main;
                float tempoTotal = main.duration + main.startLifetime.constantMax;
                Destroy(particleClone.gameObject, tempoTotal);
            }
        }
    }

    private void DisableObjectMeshRenderer()
    {
        if (objectToDisableMeshRenderer != null)
        {
            MeshRenderer childMeshRenderer = objectToDisableMeshRenderer.GetComponentInChildren<MeshRenderer>();
            if (childMeshRenderer != null)
            {
                childMeshRenderer.enabled = false;
            }
        }
    }

    private void DisableWeapons()
    {
        if (weaponObjects == null) return;

        foreach (var weapon in weaponObjects)
        {
            if (weapon != null)
            {
                DisableComponentsInChildren<MeshRenderer>(weapon);
                DisableComponentsInChildren<BoxCollider>(weapon);

                foreach (Transform child in weapon.transform)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }
    }

    private void DisableComponentsInChildren<T>(GameObject obj) where T : Component
    {
        T[] components = obj.GetComponentsInChildren<T>();
        foreach (var component in components)
        {
            if (component is Renderer renderer)
                renderer.enabled = false;
            else if (component is Collider collider)
                collider.enabled = false;
        }
    }

    private void PlayGameOverAudio()
    {
        if (audioPlayer != null)
        {
            audioPlayer.StopMainGameAudio();
            audioPlayer.PlayGameOverAudio();
        }
    }

    private void EnableAllChildren(GameObject parent)
    {
        foreach (Transform child in parent.transform)
        {
            child.gameObject.SetActive(true);
            EnableAllChildren(child.gameObject);
        }
    }

    private void AtivarTeclado()
    {
        if (teclado != null)
        {
            teclado.SetActive(true);
            teclado.transform.position = posicaoTeclado;
            Debug.Log("Teclado ativado e reposicionado no Game Over");
        }
        else
        {
            Debug.LogWarning("Teclado não está atribuído.", this);
        }
    }

    private void AtivarRecord()
    {
        if (record != null)
        {
            record.SetActive(true);
            record.transform.position = posicaoRecord;
        }
        else
        {
            Debug.LogWarning("Record não está atribuído.", this);
        }
    }
}