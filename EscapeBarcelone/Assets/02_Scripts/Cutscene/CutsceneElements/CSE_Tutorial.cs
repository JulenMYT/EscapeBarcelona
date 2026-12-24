using System.Linq;
using UnityEngine;

public class CSE_Tutorial : CutsceneElementBase
{
    [SerializeField] protected Tutorial tutorial;

    public override string Summary => $"Tuto : {(tutorial != null ? tutorial.name : "?")}";

    /// <summary>Nombre de lignes « Wait For Interaction » que cet élément sait débloquer.</summary>
    protected virtual int MaxWaitingLines => 0;

    public override string GetProblem()
    {
        if (tutorial == null)
            return "aucun tuto renseigné.";

        int waitingLines = tutorial.tutorialLines.Count(line => line.waitForInteraction);

        if (waitingLines <= MaxWaitingLines)
            return null;

        return MaxWaitingLines == 0
            ? $"le tuto « {tutorial.name} » attend une action du joueur (Wait For Interaction), mais CSE_Tutorial " +
              "ne fait qu'afficher du texte. Utiliser un CSE_Tutorial… qui attend une action, ou décocher la case."
            : $"le tuto « {tutorial.name} » a {waitingLines} lignes « Wait For Interaction », cet élément n'en gère qu'une.";
    }

    public override void Execute()
    {
        // Callback propre à CE tuto : même s'il doit attendre la fin d'un autre,
        // on ne sera prévenu qu'à sa propre fin.
        cutsceneHandler.tutorialHandler.StartTutorial(tutorial, OnTutorialComplete);
    }

    protected virtual void OnTutorialComplete()
    {
        cutsceneHandler.PlayNextElement();
    }
}
