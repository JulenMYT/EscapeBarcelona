using UnityEngine;

public class Arrow : Interaction
{
    private static readonly int HoverId = Animator.StringToHash("Hover");

    [SerializeField] private string sceneName;

    [Tooltip("Animation de la flèche (balancement, survol). Optionnel.")]
    [SerializeField] private Animator animator;

    protected override void Interact()
    {
        ServiceLocator.Get<RoomTransitionManager>().EnterRoom(sceneName);
    }

    protected override void OnHoverChanged(bool hovered)
    {
        // Un Animator désactivé (changement de salle) n'accepte pas de paramètre.
        if (animator != null && animator.isActiveAndEnabled)
            animator.SetBool(HoverId, hovered);
    }
}
