using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.UI;

public class ContinuousLaser : MonoBehaviour
{
    [Header("Configura��es do Laser")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private float maxLaserDistance = 100f;
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private PontoController gameController;
    [SerializeField] private Image energyBar;

    [Tooltip("Se ligado, HandleAsteroidDestruction � chamado uma �nica vez enquanto o laser continuar apontando para o mesmo asteroide (evita pontuar v�rias vezes por frame). Desligue se a ideia for causar dano cont�nuo.")]
    [SerializeField] private bool chamarDestruicaoUmaVezPorAlvo = true;

    [Header("Configura��es de Energia")]
    [SerializeField] private float maxEnergy = 100f;
    [SerializeField] private float depletionRate = 10f;
    [SerializeField] private float rechargeDelay = 5f;
    [SerializeField] private float rechargeDuration = 10f;

    [Header("Configura��es de �udio")]
    [SerializeField] private AudioClip laserSound;

    private AudioSource audioSource;
    private bool isLaserActive;
    private bool isRecharging;
    private float currentEnergy;
    private float rechargeTimer;
    private Collider ultimoAlvoAtingido;

    private const int laserStart = 0;
    private const int laserEnd = 1;

    private XRGrabInteractable armaSeguravel;

    private void Awake()
    {
        armaSeguravel = GetComponentInParent<XRGrabInteractable>();
        maxEnergy = Mathf.Max(maxEnergy, 0.01f);
        rechargeDuration = Mathf.Max(rechargeDuration, 0.01f);

        currentEnergy = maxEnergy;

        if (lineRenderer != null)
        {
            if (lineRenderer.positionCount < 2)
                lineRenderer.positionCount = 2;

            lineRenderer.enabled = false;
        }

        if (!TryGetComponent(out audioSource))
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.loop = true;

        if (gameController == null)
            gameController = FindFirstObjectByType<PontoController>();

        UpdateEnergyBar();
    }

    private void Update()
    {
        if (isLaserActive && (armaSeguravel == null || !armaSeguravel.isSelected))
            DeactivateLaser();

        if (isLaserActive)
        {
            if (!isRecharging)
            {
                ShootLaser();
                DrainEnergy();
            }
        }
        else
        {
            if (currentEnergy < maxEnergy)
            {
                rechargeTimer += Time.deltaTime;

                if (rechargeTimer >= rechargeDelay)
                {
                    isRecharging = true;
                    rechargeTimer = 0f;
                }
            }
        }

        if (isRecharging)
            RechargeEnergy();
    }

    private void OnDisable()
    {
        DeactivateLaser();
    }

    public void ActivateLaser()
    {
        if (!isActiveAndEnabled || armaSeguravel == null || !armaSeguravel.isSelected) return;

        if (currentEnergy <= 0f) return;

        isLaserActive = true;
        isRecharging = false;
        rechargeTimer = 0f;

        if (lineRenderer != null)
            lineRenderer.enabled = true;

        if (laserSound != null && !audioSource.isPlaying)
        {
            audioSource.clip = laserSound;
            audioSource.Play();
        }
    }

    public void DeactivateLaser()
    {
        if (!isLaserActive) return;

        isLaserActive = false;
        ultimoAlvoAtingido = null;

        if (lineRenderer != null)
            lineRenderer.enabled = false;

        if (audioSource != null && audioSource.isPlaying)
            audioSource.Stop();
    }

    private void ShootLaser()
    {
        if (firePoint == null || lineRenderer == null) return;

        Vector3 origem = firePoint.position;
        Vector3 direcao = firePoint.forward;

        lineRenderer.SetPosition(laserStart, origem);

        if (Physics.Raycast(origem, direcao, out RaycastHit hit, maxLaserDistance))
        {
            lineRenderer.SetPosition(laserEnd, hit.point);

            if (hit.collider.TryGetComponent(out AbaPlacarPorTiro aba))
            {
                if (ultimoAlvoAtingido != hit.collider)
                    aba.Acionar();
                ultimoAlvoAtingido = hit.collider;
            }
            else if (hit.collider.CompareTag("Asteroid"))
            {
                if (!chamarDestruicaoUmaVezPorAlvo || hit.collider != ultimoAlvoAtingido)
                {
                    ultimoAlvoAtingido = hit.collider;

                    if (hit.collider.TryGetComponent(out AsteroidHit asteroidHit))
                        asteroidHit.HandleAsteroidDestruction();
                }
            }
            else
            {
                ultimoAlvoAtingido = null;
            }
        }
        else
        {
            lineRenderer.SetPosition(laserEnd, origem + direcao * maxLaserDistance);
            ultimoAlvoAtingido = null;
        }
    }

    private void DrainEnergy()
    {
        currentEnergy -= depletionRate * Time.deltaTime;
        if (currentEnergy <= 0f)
        {
            currentEnergy = 0f;

            // Comportamento original mantido: ao zerar, a recarga come�a imediatamente
            isRecharging = true;
            rechargeTimer = 0f;
            DeactivateLaser();
        }
        UpdateEnergyBar();
    }

    private void RechargeEnergy()
    {
        currentEnergy += (maxEnergy / rechargeDuration) * Time.deltaTime;

        if (currentEnergy >= maxEnergy)
        {
            currentEnergy = maxEnergy;
            isRecharging = false;
            rechargeTimer = 0f;
        }

        UpdateEnergyBar();
    }

    private void UpdateEnergyBar()
    {
        if (energyBar != null)
            energyBar.fillAmount = currentEnergy / maxEnergy;
    }
}