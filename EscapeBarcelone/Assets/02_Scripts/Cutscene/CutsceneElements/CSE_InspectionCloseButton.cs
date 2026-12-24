using UnityEngine;

public class CSE_InspectionCloseButton : CutsceneElementBase
{
    [SerializeField] private bool canClose;

    public override string Summary => canClose
        ? "Autoriser le joueur à fermer le gros plan"
        : "Interdire au joueur de fermer le gros plan";

    public override void Execute()
    {
        ServiceLocator.Get<InspectionHandler>()
            .SetCanClose(canClose);

        cutsceneHandler.PlayNextElement();
    }
}
