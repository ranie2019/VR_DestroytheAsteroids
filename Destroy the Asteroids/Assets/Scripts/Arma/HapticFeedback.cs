using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Vibra o controle ao ativar (gatilho) o objeto agarrado.
/// Versão para XRI 3.x: usa HapticImpulsePlayer (XRBaseController é obsoleto).
/// </summary>
public class HapticFeedback : MonoBehaviour
{
    [SerializeField] private XRGrabInteractable grabInteractable;

    [Header("Vibração")]
    [SerializeField, Range(0f, 1f)] private float amplitude = 1f;
    [SerializeField] private float duracao = 0.2f;

    private void Awake()
    {
        if (grabInteractable == null)
            grabInteractable = GetComponent<XRGrabInteractable>();
    }

    private void OnEnable()
    {
        if (grabInteractable != null)
            grabInteractable.activated.AddListener(SendHapticFeedback);
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
            grabInteractable.activated.RemoveListener(SendHapticFeedback);
    }

    private void SendHapticFeedback(ActivateEventArgs args)
    {
        // O HapticImpulsePlayer normalmente fica no controle (pai do interactor) ou no próprio interactor
        if (args.interactorObject is not Component interactor)
            return;

        HapticImpulsePlayer player = interactor.GetComponentInParent<HapticImpulsePlayer>();

        if (player != null)
            player.SendHapticImpulse(amplitude, duracao);
    }
}