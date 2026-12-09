using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.Serialization;
using System.Collections;

public class Disparo : MonoBehaviour
{
    [Header("Configurações do Audio")]
    // Renomeado de "audio" (conflitava com Component.audio); FormerlySerializedAs mantém o valor do Inspector
    [FormerlySerializedAs("audio")]
    [SerializeField] private AudioClip somDisparo;

    [Header("Configurações da Bala")]
    [SerializeField] private GameObject bulletPrefab;

    [Header("Ponto de Spawn da Bala")]
    [SerializeField] private Transform bulletSpawnPoint;

    [Header("Referência Correta do Spawn")]
    [SerializeField] private Transform spawnReferenciaCorreta;

    [Header("Configurações de Disparo")]
    [SerializeField] private float fireRate = 0.2f;

    [Header("Ajustes de Segurança")]
    [SerializeField] private float distanciaExtraDoSpawn = 0.05f;
    [SerializeField] private float tempoIgnorarColisaoInicial = 0.05f;
    [SerializeField] private Collider[] collidersParaIgnorar;

    [Header("Debug")]
    [SerializeField] private bool mostrarDebug = false;

    private AudioSource audioSource;
    private PontoController placar;
    private float nextFireTime = 0f;

    private XRGrabInteractable armaSeguravel;

    private void Awake()
    {
        armaSeguravel = GetComponentInParent<XRGrabInteractable>();
        if (!TryGetComponent(out audioSource))
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        placar = FindFirstObjectByType<PontoController>();
    }

    public void LaserGunFire()
    {
        if (!isActiveAndEnabled || armaSeguravel == null || !armaSeguravel.isSelected) return;

        if (Time.time < nextFireTime)
            return;

        if (bulletPrefab == null || bulletSpawnPoint == null)
            return;

        nextFireTime = Time.time + fireRate;

        PlayLaserSound();
        FireBulletSeguro();
    }

    private void PlayLaserSound()
    {
        if (somDisparo != null)
            audioSource.PlayOneShot(somDisparo);
    }

    private void FireBulletSeguro()
    {
        Transform spawnBase = spawnReferenciaCorreta != null ? spawnReferenciaCorreta : bulletSpawnPoint;

        Vector3 direcaoDisparo = spawnBase.forward.normalized;
        Vector3 spawnPosition = spawnBase.position + direcaoDisparo * distanciaExtraDoSpawn;
        Quaternion spawnRotation = Quaternion.LookRotation(direcaoDisparo, Vector3.up);

        if (mostrarDebug)
        {
            Debug.DrawRay(spawnBase.position, direcaoDisparo * 0.5f, Color.green, 1f);
            Debug.DrawRay(spawnPosition, direcaoDisparo * 0.5f, Color.red, 1f);
            Debug.Log($"[Disparo] Spawn da bala: {spawnPosition} | Direção: {direcaoDisparo}");
        }

        GameObject bullet = Instantiate(bulletPrefab, spawnPosition, spawnRotation);

        if (bullet.TryGetComponent(out AutoDestroy bulletScript))
        {
            bulletScript.DefinirDirecao(direcaoDisparo);
            if (placar != null && placar.RodadaEmAndamento)
                bulletScript.VincularARodada(placar);
        }

        // Collider pode estar no próprio objeto ou em um filho do prefab
        Collider bulletCol = bullet.GetComponent<Collider>();
        if (bulletCol == null)
            bulletCol = bullet.GetComponentInChildren<Collider>();

        if (bulletCol != null && collidersParaIgnorar != null)
        {
            for (int i = 0; i < collidersParaIgnorar.Length; i++)
            {
                Collider col = collidersParaIgnorar[i];
                if (col != null)
                {
                    Physics.IgnoreCollision(bulletCol, col, true);
                }
            }

            if (tempoIgnorarColisaoInicial > 0f)
                StartCoroutine(ReativarColisoesDepois(bulletCol));
        }
    }

    private IEnumerator ReativarColisoesDepois(Collider bulletCol)
    {
        yield return new WaitForSeconds(tempoIgnorarColisaoInicial);

        if (bulletCol == null)
            yield break;

        if (collidersParaIgnorar == null)
            yield break;

        for (int i = 0; i < collidersParaIgnorar.Length; i++)
        {
            Collider col = collidersParaIgnorar[i];
            if (col != null)
            {
                Physics.IgnoreCollision(bulletCol, col, false);
            }
        }
    }
}