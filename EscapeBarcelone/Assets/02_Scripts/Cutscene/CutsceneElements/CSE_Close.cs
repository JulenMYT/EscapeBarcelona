public class CSE_Close : CutsceneElementBase
{
    public bool closeAll = true;

    public override string Summary => closeAll ? "Fermer tous les gros plans" : "Fermer le gros plan du dessus";

    public override void Execute()
    {
        if (closeAll)
            ServiceLocator.Get<InspectionHandler>().CloseAll();
        else
            ServiceLocator.Get<InspectionHandler>().Close();

        cutsceneHandler.PlayNextElement();
    }
}
