using System.Collections;
using UnityEngine;

/// <summary>
/// Tuto qui attend que le joueur ouvre le carnet ou la boussole avec son bouton du HUD.
/// La ligne du tuto doit avoir « Wait For Interaction » coché. Le bouton pulse et devient
/// le seul élément cliquable. À placer après le CSE_AddStoryFlag qui débloque l'objet :
/// c'est lui qui fait apparaître le bouton.
/// </summary>
public class CSE_TutorialHud : CSE_Tutorial
{
    // Valeurs enregistrées dans les scènes : ne pas les changer.
    private enum HudItem
    {
        Book = 0,
        Compass = 1,
    }

    [SerializeField] private HudItem item;

    [Header("Bouton mis en avant")]
    [Tooltip("Taille maximale du bouton pendant la pulsation (1 = pas de pulsation).")]
    [SerializeField] private float pulseScale = 1.2f;
    [Tooltip("Durée d'une pulsation (secondes).")]
    [SerializeField] private float pulseDuration = 0.9f;

    private Book book;
    private Compass compass;
    private GameObject button;
    private Vector3 buttonScale;

    // Cutscene interrompue (salle déchargée) : le bouton est dans Bootstrap, on le remet en état.
    private void OnDestroy()
    {
        Cleanup();
    }

    public override void Execute()
    {
        cutsceneHandler.tutorialHandler.OnInteractionRequired += OnInteractionRequired;

        base.Execute();
    }

    protected override void OnTutorialComplete()
    {
        Cleanup();
        base.OnTutorialComplete();
    }

    private void OnInteractionRequired()
    {
        StartCoroutine(WaitForOpening());
    }

    private IEnumerator WaitForOpening()
    {
        // Le clic qui a fini le dialogue ne doit pas compter pour le bouton.
        yield return null;

        if (item == HudItem.Book)
        {
            book = ServiceLocator.Get<Book>();
            button = book.OpenButton;
            book.OnBookOpened += OnOpened;
        }
        else
        {
            compass = ServiceLocator.Get<Compass>();
            button = compass.OpenButton;
            compass.OnCompassOpened += OnOpened;
        }

        // Déjà ouvert : rien à attendre, sinon le jeu resterait bloqué.
        if ((book != null && book.IsOpen) || (compass != null && compass.IsOpen))
        {
            OnOpened();
            yield break;
        }

        buttonScale = button.transform.localScale;
        CutsceneDirector.SetUIPassthrough(button, true);

        for (float time = 0f; button != null; time += Time.unscaledDeltaTime)
        {
            float wave = (1f - Mathf.Cos(time / pulseDuration * Mathf.PI * 2f)) * 0.5f;
            button.transform.localScale = buttonScale * Mathf.Lerp(1f, pulseScale, wave);
            yield return null;
        }
    }

    private void OnOpened()
    {
        TutorialHandler tutorialHandler = cutsceneHandler.tutorialHandler;

        Cleanup();
        tutorialHandler.CompleteInteraction();
    }

    private void Cleanup()
    {
        StopAllCoroutines();

        if (ServiceLocator.TryGet(out TutorialHandler tutorialHandler))
            tutorialHandler.OnInteractionRequired -= OnInteractionRequired;

        if (book != null)
            book.OnBookOpened -= OnOpened;

        if (compass != null)
            compass.OnCompassOpened -= OnOpened;

        if (button != null)
        {
            CutsceneDirector.SetUIPassthrough(button, false);

            // Taille nulle = la pulsation n'avait pas commencé.
            if (buttonScale != Vector3.zero)
                button.transform.localScale = buttonScale;
        }

        book = null;
        compass = null;
        button = null;
        buttonScale = Vector3.zero;
    }
}
