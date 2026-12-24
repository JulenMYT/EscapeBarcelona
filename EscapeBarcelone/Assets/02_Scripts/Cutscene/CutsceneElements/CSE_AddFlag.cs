using UnityEngine;

public class CSE_AddStoryFlag : CutsceneElementBase
{
    [SerializeField] private StoryFlag flag;

    public override string Summary => $"Ajouter le flag {flag}";

    public override string GetProblem() => flag == StoryFlag.None ? "aucun flag choisi." : null;

    public override void Execute()
    {
        ServiceLocator.Get<WorldState>().AddFlag(flag);

        cutsceneHandler.PlayNextElement();
    }
}
