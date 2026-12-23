using UnityEngine;

/// <summary>
/// Porte qui s'ouvre quand un mini-jeu est réussi, et qui reste ouverte quand on revient.
/// Peut aussi montrer ou cacher des éléments du décor (ex. les débris une fois le carré réparé).
/// À mettre sur un objet toujours actif de la salle (pas dans le gros plan).
/// </summary>
public class MiniGameDoor : MonoBehaviour
{
    private const string OpenState = "Door_Open";

    [SerializeField] private MiniGame miniGame;
    [SerializeField] private Animator animator;

    [Tooltip("Éléments du décor affichés une fois le mini-jeu réussi. Optionnel.")]
    [SerializeField] private GameObject[] showWhenCompleted;

    [Tooltip("Éléments du décor cachés une fois le mini-jeu réussi. Optionnel.")]
    [SerializeField] private GameObject[] hideWhenCompleted;

    private void OnEnable()
    {
        miniGame.OnGameCompleted += Open;
    }

    private void Start()
    {
        bool completed = miniGame.IsCompleted;
        RefreshDecor(completed);

        if (completed)
            animator.Play(OpenState, 0, 1f);
    }

    private void OnDisable()
    {
        miniGame.OnGameCompleted -= Open;
    }

    private void Open()
    {
        RefreshDecor(true);
        animator.Play(OpenState, 0, 0f);
    }

    private void RefreshDecor(bool completed)
    {
        foreach (GameObject element in showWhenCompleted)
            element.SetActive(completed);

        foreach (GameObject element in hideWhenCompleted)
            element.SetActive(!completed);
    }
}
