using UnityEngine;

public class CSE_TutorialInspectionClose : CSE_Tutorial
{
    [Tooltip("Gros plan dont on attend la fermeture. Vide = n'importe quelle fermeture.")]
    [SerializeField] private GameObject expectedView;

    public override string Summary => $"{base.Summary}, attend la fermeture {(expectedView != null ? "de " + expectedView.name : "du gros plan")}";

    protected override int MaxWaitingLines => 1;

    // Cutscene interrompue (salle déchargée) : on ne laisse pas d'abonnement vers un objet détruit.
    private void OnDestroy()
    {
        InspectionHandler inspectionHandler = ServiceLocator.Get<InspectionHandler>();

        if (inspectionHandler != null)
            inspectionHandler.OnInspectionClosed -= OnInspectionClosed;
    }

    public override void Execute()
    {
        InspectionHandler inspectionHandler = ServiceLocator.Get<InspectionHandler>();

        if (!inspectionHandler.IsInspecting)
        {
            Skip("aucun gros plan n'est ouvert, le joueur n'aurait rien à fermer.");
            return;
        }

        if (!inspectionHandler.CanPlayerClose)
        {
            Skip("le joueur n'a pas le droit de fermer. Ajouter un CSE_InspectionCloseButton (Can Close coché) juste avant.");
            return;
        }

        inspectionHandler.OnInspectionClosed += OnInspectionClosed;

        base.Execute();
    }

    protected override void OnTutorialComplete()
    {
        ServiceLocator.Get<InspectionHandler>()
            .OnInspectionClosed -= OnInspectionClosed;

        base.OnTutorialComplete();
    }

    private void OnInspectionClosed(GameObject closedView)
    {
        if (expectedView != null && closedView != expectedView)
            return;

        ServiceLocator.Get<InspectionHandler>()
            .OnInspectionClosed -= OnInspectionClosed;

        cutsceneHandler.tutorialHandler.CompleteInteraction();
    }
}
