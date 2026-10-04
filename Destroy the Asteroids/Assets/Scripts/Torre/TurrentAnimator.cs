using UnityEngine;

// O nome "Turrent" foi mantido de propósito: renomear a classe quebraria as referências nas cenas/prefabs.
public class TurrentAnimator : MonoBehaviour
{
    [Header("Animators")]
    [Tooltip("Referências aos Animators que controlam as animações da torre.")]
    [SerializeField] private Animator turretAnimator1;
    [SerializeField] private Animator turretAnimator2;

    // Hash calculado uma vez (evita converter a string "Laser" a cada tiro)
    private static readonly int LaserHash = Animator.StringToHash("Laser");

    // Método público para ativar a animação de disparo
    public void ActivateFireAnimation()
    {
        DefinirLaser(true);
    }

    // Método público para desativar a animação de disparo
    public void DeactivateFireAnimation()
    {
        DefinirLaser(false);
    }

    private void DefinirLaser(bool ativo)
    {
        if (turretAnimator1 != null)
            turretAnimator1.SetBool(LaserHash, ativo);

        if (turretAnimator2 != null)
            turretAnimator2.SetBool(LaserHash, ativo);
    }
}