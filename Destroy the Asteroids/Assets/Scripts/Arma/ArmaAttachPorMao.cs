using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ArmaAttachPorMao : XRGrabInteractable
{
    [Header("Pontos de Attach por Mão")]
    [SerializeField] private Transform pontoMaoDireita;
    [SerializeField] private Transform pontoMaoEsquerda;

    protected override void Awake()
    {
        base.Awake();

        // Garante que o XRI não crie um attach dinâmico automático
        useDynamicAttach = false;
    }

    public override Transform GetAttachTransform(IXRInteractor interactor)
    {
        if (interactor != null)
        {
            bool? esquerda = IdentificarMao(interactor);

            if (esquerda == true && pontoMaoEsquerda != null)
                return pontoMaoEsquerda;

            if (esquerda == false && pontoMaoDireita != null)
                return pontoMaoDireita;
        }

        // Caso não identifique, usa comportamento padrão
        return base.GetAttachTransform(interactor);
    }

    /// <summary>
    /// true = esquerda, false = direita, null = não identificado.
    /// Primeiro usa o handedness do interactor; se não estiver configurado,
    /// usa o nome (do próprio objeto e de até 2 pais), como no script original.
    /// </summary>
    private static bool? IdentificarMao(IXRInteractor interactor)
    {
        switch (interactor.handedness)
        {
            case InteractorHandedness.Left: return true;
            case InteractorHandedness.Right: return false;
        }

        Transform t = (interactor as Component)?.transform;

        for (int i = 0; t != null && i < 3; i++, t = t.parent)
        {
            string nome = t.name;

            if (Contem(nome, "left") || Contem(nome, "esquerda"))
                return true;

            if (Contem(nome, "right") || Contem(nome, "direita"))
                return false;
        }

        return null;
    }

    private static bool Contem(string texto, string trecho)
    {
        return texto.IndexOf(trecho, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}