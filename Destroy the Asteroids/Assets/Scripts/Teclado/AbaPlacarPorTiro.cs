using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class AbaPlacarPorTiro : MonoBehaviour
{
    private Button botao;

    private void Awake()
    {
        botao = GetComponent<Button>();
    }

    private void OnCollisionEnter(Collision colisao)
    {
        VerificarProjetil(colisao.collider);
    }

    private void OnTriggerEnter(Collider outro)
    {
        VerificarProjetil(outro);
    }

    private void VerificarProjetil(Collider outro)
    {
        if (outro.CompareTag("Laser") ||
            (outro.attachedRigidbody != null && outro.attachedRigidbody.CompareTag("Laser")))
            Acionar();
    }

    public void Acionar()
    {
        if (isActiveAndEnabled && botao.isActiveAndEnabled && botao.IsInteractable())
            botao.onClick.Invoke();
    }
}

