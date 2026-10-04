using UnityEngine;

public class AnimacaoArma : MonoBehaviour
{
    [Header("Configurações de Animação")]
    [Tooltip("Referências aos Animators dos objetos.")]
    [SerializeField] private Animator[] animators;

    [Header("Controle de Parâmetro")]
    [Tooltip("Nome do parâmetro bool que controla a animação de Fire.")]
    [SerializeField] private string parametroFire = "Fire";

    private int parametroFireHash;

    private void Awake()
    {
        parametroFireHash = Animator.StringToHash(parametroFire);

        // Se a lista estiver vazia, tenta usar o Animator do próprio objeto
        if (animators == null || animators.Length == 0)
        {
            Animator local = GetComponent<Animator>();
            animators = local != null ? new[] { local } : new Animator[0];
            return;
        }

        // Garante que todos os Animators estejam configurados
        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] == null)
            {
                animators[i] = GetComponent<Animator>();
                if (animators[i] == null)
                {
                    Debug.LogError($"Animator não encontrado no objeto para índice {i}. Certifique-se de que há um Animator anexado.", this);
                }
            }
        }
    }

    public void AtivarAnimacao()
    {
        DefinirEstado(true);
    }

    public void DesativarAnimacao()
    {
        DefinirEstado(false);
    }

    public void AlternarAnimacao()
    {
        if (animators == null) return;

        foreach (Animator animator in animators)
        {
            if (animator != null)
            {
                bool estadoAtual = animator.GetBool(parametroFireHash);
                animator.SetBool(parametroFireHash, !estadoAtual);
            }
        }
    }

    private void DefinirEstado(bool valor)
    {
        if (animators == null) return;

        foreach (Animator animator in animators)
        {
            if (animator != null)
            {
                animator.SetBool(parametroFireHash, valor);
            }
        }
    }
}