/// <summary>
/// Ouvre la couverture du carnet, montré fermé la première fois : ses pages apparaissent.
/// Sans effet si elle est déjà ouverte.
/// </summary>
public class CSE_OpenBookCover : CutsceneElementBase
{
    public override string Summary => "Ouvrir la couverture du carnet";

    public override void Execute()
    {
        ServiceLocator.Get<Book>()?.OpenCover();
        cutsceneHandler.PlayNextElement();
    }
}
