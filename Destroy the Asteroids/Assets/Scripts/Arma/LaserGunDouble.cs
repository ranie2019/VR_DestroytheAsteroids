using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class LaserGunDouble : MonoBehaviour
{
    private static readonly int FireHash = Animator.StringToHash("Fire");

    [Header("Configurações do Laser")]
    [Tooltip("Animator responsável pela animação de disparo.")]
    [SerializeField] private Animator laserAnimator;

    [Header("Som do Disparo")]
    [Tooltip("Som reproduzido ao disparar o laser.")]
    [SerializeField] private AudioClip laserSFX;

    [Header("Origens do Raycast")]
    [Tooltip("Transform de onde o primeiro raycast será emitido.")]
    [SerializeField] private Transform raycastOrigin1;

    [Tooltip("Transform de onde o segundo raycast será emitido.")]
    [SerializeField] private Transform raycastOrigin2;

    [Header("Configurações da Bala")]
    [Tooltip("Prefab da bala que será instanciada ao disparar.")]
    [SerializeField] private GameObject bulletPrefab;

    [Tooltip("Velocidade da bala disparada.")]
    [SerializeField] private float bulletSpeed = 20f;

    [Header("Pontos de Spawn das Balas")]
    [Tooltip("Primeiro ponto de spawn da bala.")]
    [SerializeField] private Transform bulletSpawnPoint1;

    [Tooltip("Segundo ponto de spawn da bala.")]
    [SerializeField] private Transform bulletSpawnPoint2;

    private AudioSource laserAudioSource;

    private XRGrabInteractable armaSeguravel;

    private void Awake()
    {
        armaSeguravel = GetComponentInParent<XRGrabInteractable>();
        // Tenta obter o AudioSource automaticamente ou adiciona um novo
        if (!TryGetComponent(out laserAudioSource))
        {
            laserAudioSource = gameObject.AddComponent<AudioSource>();
        }

        laserAudioSource.playOnAwake = false;
    }

    public void LaserGunFire()
    {
        if (!isActiveAndEnabled || armaSeguravel == null || !armaSeguravel.isSelected) return;

        // Ativa a animação de disparo, se atribuída
        if (laserAnimator != null)
        {
            laserAnimator.SetTrigger(FireHash);
        }

        // Reproduz o som de disparo (PlayOneShot permite tiros rápidos sobrepostos)
        if (laserAudioSource != null && laserSFX != null)
        {
            laserAudioSource.PlayOneShot(laserSFX);
        }

        // Instancia e dispara as balas a partir dos dois pontos de spawn
        FireBullets();
    }

    private void FireBullets()
    {
        if (bulletPrefab == null) return;

        if (bulletSpawnPoint1 != null)
        {
            SpawnBullet(bulletSpawnPoint1);
        }

        if (bulletSpawnPoint2 != null)
        {
            SpawnBullet(bulletSpawnPoint2);
        }
    }

    private void SpawnBullet(Transform spawnPoint)
    {
        GameObject bullet = Instantiate(bulletPrefab, spawnPoint.position, spawnPoint.rotation);

        // Garante a mesma direção para balas baseadas em AutoDestroy
        if (bullet.TryGetComponent(out AutoDestroy autoDestroy))
        {
            autoDestroy.DefinirDirecao(spawnPoint.forward);
        }

        // Velocidade inicial (balas com script próprio de movimento podem sobrescrever)
        if (bullet.TryGetComponent(out Rigidbody bulletRigidbody) && !bulletRigidbody.isKinematic)
        {
            bulletRigidbody.linearVelocity = spawnPoint.forward * bulletSpeed;
        }
    }
}