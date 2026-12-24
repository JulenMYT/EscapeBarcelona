using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Équivalent de CSE_TutorialInteraction pour le HUD : attend que le joueur ouvre le carnet
/// ou la boussole avec son bouton. Même présentation que les autres tutos : écran assombri,
/// seul le bouton demandé reste clair et cliquable. Il pulse doucement pour attirer l'œil.
/// La ligne du tuto doit avoir « Wait For Interaction » coché. À placer après le
/// CSE_AddStoryFlag qui débloque l'objet : c'est lui qui fait apparaître le bouton.
/// </summary>
public class CSE_TutorialHud : CSE_Tutorial
{
    // Valeurs enregistrées dans les scènes : ne pas les changer.
    private enum HudItem
    {
        Book = 0,
        Compass = 1,
    }

    // L'écran sombre des tutos (noir à 80 %) passe derrière le HUD : on assombrit
    // nous-mêmes l'autre bouton de la même façon.
    private static readonly Color dimmedColor = new(0.2f, 0.2f, 0.2f, 1f);

    [SerializeField] private HudItem item;

    [Tooltip("Taille maximale du bouton pendant la pulsation (1 = pas de pulsation).")]
    [SerializeField] private float pulseScale = 1.2f;
    [Tooltip("Durée d'une pulsation (secondes). Plus grand = plus lent.")]
    [SerializeField] private float pulseDuration = 1.8f;

    public override string Summary => $"{base.Summary}, attend l'ouverture {(item == HudItem.Book ? "du carnet" : "de la boussole")}";

    protected override int MaxWaitingLines => 1;

    private Book book;
    private Compass compass;
    private GameObject button;
    private Vector3 buttonScale;
    private Image otherImage;
    private Color otherColor;

    // Cutscene interrompue (salle déchargée) : le HUD est dans Bootstrap, on le remet en état.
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
        StartCoroutine(AllowButtonNextFrame());
    }

    private IEnumerator AllowButtonNextFrame()
    {
        // Le clic qui a fini le dialogue ne doit pas compter pour le bouton.
        yield return null;

        book = ServiceLocator.Get<Book>();
        compass = ServiceLocator.Get<Compass>();

        bool wantsBook = item == HudItem.Book;

        // Déjà ouvert : rien à attendre, sinon le jeu resterait bloqué.
        if (wantsBook ? book.IsOpen : compass.IsOpen)
        {
            OnOpened();
            yield break;
        }

        if (wantsBook)
            book.OnBookOpened += OnOpened;
        else
            compass.OnCompassOpened += OnOpened;

        button = wantsBook ? book.OpenButton : compass.OpenButton;
        CutsceneDirector.SetUIPassthrough(button, true);

        otherImage = (wantsBook ? compass.OpenButton : book.OpenButton).GetComponent<Image>();
        otherColor = otherImage.color;
        otherImage.color = otherColor * dimmedColor;

        buttonScale = button.transform.localScale;

        // Jusqu'au clic : Cleanup arrête la coroutine et remet la taille d'origine.
        for (float time = 0f; ; time += Time.unscaledDeltaTime)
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

        CutsceneDirector.SetUIPassthrough(button, false);

        // Taille nulle = la pulsation n'avait pas commencé.
        if (button != null && buttonScale != Vector3.zero)
            button.transform.localScale = buttonScale;

        if (otherImage != null)
            otherImage.color = otherColor;

        book = null;
        compass = null;
        button = null;
        buttonScale = Vector3.zero;
        otherImage = null;
    }
}
