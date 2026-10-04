using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using System.Collections;

public class ReturnGun : MonoBehaviour
{
    [Header("Configurações de Posição Original")]
    [Tooltip("Tempo de transição para retornar à posição original.")]
    [SerializeField] private float returnDuration = 0.5f;

    // Posição e rotação originais da arma, salvas no Awake
    // (antes era SerializeField, mas o valor do Inspector era sempre sobrescrito)
    private Pose originPose;

    private XRGrabInteractable grabInteractable;
    private Rigidbody rb;
    private Coroutine retornoCoroutine;
    private readonly WaitForFixedUpdate esperaFixedUpdate = new WaitForFixedUpdate();

    private void Awake()
    {
        InitializeGrabInteractable();
        rb = GetComponent<Rigidbody>();
        SaveOriginalPose();
    }

    private void OnEnable()
    {
        RegisterEventListeners();
    }

    private void OnDisable()
    {
        UnregisterEventListeners();
        PararRetorno();
    }

    /// <summary>
    /// Inicializa o XRGrabInteractable.
    /// </summary>
    private void InitializeGrabInteractable()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
    }

    /// <summary>
    /// Salva a posição e rotação originais da arma.
    /// </summary>
    private void SaveOriginalPose()
    {
        originPose.position = transform.position;
        originPose.rotation = transform.rotation;
    }

    /// <summary>
    /// Registra os listeners para os eventos necessários.
    /// </summary>
    private void RegisterEventListeners()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectExited.AddListener(OnGunReleased);
            grabInteractable.selectEntered.AddListener(OnGunGrabbed);
        }
    }

    /// <summary>
    /// Remove os listeners dos eventos.
    /// </summary>
    private void UnregisterEventListeners()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectExited.RemoveListener(OnGunReleased);
            grabInteractable.selectEntered.RemoveListener(OnGunGrabbed);
        }
    }

    /// <summary>
    /// Chamado quando a arma é pega pelo jogador.
    /// </summary>
    private void OnGunGrabbed(SelectEnterEventArgs arg0)
    {
        // Se pegar a arma durante o retorno, cancela a transição para não brigar com a mão
        PararRetorno();

        if (rb != null)
        {
            rb.isKinematic = false; // Ativar física ao pegar
        }
    }

    /// <summary>
    /// Chamado quando a arma é solta pelo jogador.
    /// </summary>
    private void OnGunReleased(SelectExitEventArgs arg0)
    {
        // Se ainda estiver sendo segurada por outra mão/interactor, não retorna
        if (grabInteractable != null && grabInteractable.isSelected)
            return;

        PararRetorno();
        retornoCoroutine = StartCoroutine(SmoothResetToOriginalPose());
    }

    private void PararRetorno()
    {
        if (retornoCoroutine != null)
        {
            StopCoroutine(retornoCoroutine);
            retornoCoroutine = null;
        }
    }

    /// <summary>
    /// Retorna a arma suavemente à posição e rotação originais.
    /// </summary>
    private IEnumerator SmoothResetToOriginalPose()
    {
        float duration = Mathf.Max(returnDuration, 0.01f);
        float elapsedTime = 0f;

        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;

        if (rb != null)
        {
            // Zera a velocidade antes de virar kinematic (evita warning e deslize residual)
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.isKinematic = true; // Evitar interferências físicas durante a transição
        }

        while (elapsedTime < duration)
        {
            // Com Rigidbody, o movimento acontece no passo de física (sem jitter)
            elapsedTime += rb != null ? Time.fixedDeltaTime : Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);

            Vector3 newPosition = Vector3.Lerp(startPosition, originPose.position, t);
            Quaternion newRotation = Quaternion.Slerp(startRotation, originPose.rotation, t);

            if (rb != null)
            {
                rb.MovePosition(newPosition);
                rb.MoveRotation(newRotation);
                yield return esperaFixedUpdate;
            }
            else
            {
                transform.SetPositionAndRotation(newPosition, newRotation);
                yield return null;
            }
        }

        // Certificar que o objeto termina na pose correta
        if (rb != null)
        {
            rb.MovePosition(originPose.position);
            rb.MoveRotation(originPose.rotation);
        }
        else
        {
            transform.SetPositionAndRotation(originPose.position, originPose.rotation);
        }

        retornoCoroutine = null;
    }
}