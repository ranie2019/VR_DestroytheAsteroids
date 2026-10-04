using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A classe precisa ter o mesmo nome do arquivo (antes se chamava "c")
public class ObjectThrower : MonoBehaviour
{
    [Header("Configurações de Lançamento")]
    public float throwForce = 10f;  // Força aplicada ao lançar o objeto

    private XRGrabInteractable grabInteractable;
    private Rigidbody objectRigidbody;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        objectRigidbody = GetComponent<Rigidbody>();

        // Verifica se o Rigidbody está marcado como kinematic
        if (objectRigidbody != null && objectRigidbody.isKinematic)
        {
            objectRigidbody.isKinematic = false;
        }
    }

    // Todos os listeners são registrados/removidos juntos, para funcionar após desativar e reativar
    private void OnEnable()
    {
        if (grabInteractable == null) return;

        grabInteractable.selectEntered.AddListener(OnGrab);
        grabInteractable.selectExited.AddListener(OnThrow);
    }

    private void OnDisable()
    {
        if (grabInteractable == null) return;

        grabInteractable.selectEntered.RemoveListener(OnGrab);
        grabInteractable.selectExited.RemoveListener(OnThrow);
    }

    private void OnThrow(SelectExitEventArgs args)
    {
        if (!args.isCanceled) // Garante que o lançamento não foi cancelado
        {
            // Obtém a direção de lançamento do interactor
            Vector3 throwDirection = args.interactorObject.transform.forward;

            LaunchObject(throwDirection);
        }
    }

    private void LaunchObject(Vector3 direction)
    {
        if (objectRigidbody == null) return;

        objectRigidbody.isKinematic = false; // Garante que o Rigidbody esteja ativo

        // Aplica uma força ao Rigidbody para lançar o objeto
        objectRigidbody.AddForce(direction * throwForce, ForceMode.Impulse);
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        // Lógica opcional ao agarrar o objeto
    }
}