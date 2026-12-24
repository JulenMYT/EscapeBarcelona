using UnityEngine;

public class CSE_ChangeScene : CutsceneElementBase
{
    [SerializeField] private string sceneName;

    public string SceneName => sceneName;

    public override string Summary => $"Aller dans la salle {(string.IsNullOrEmpty(sceneName) ? "?" : sceneName)}";

    public override string GetProblem() => string.IsNullOrEmpty(sceneName) ? "aucune salle renseignée." : null;

    public override void Execute()
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Skip($"la salle « {sceneName} » n'existe pas ou n'est pas dans la liste des scènes du build.");
            return;
        }

        ServiceLocator.Get<RoomTransitionManager>().EnterRoom(sceneName);

        cutsceneHandler.PlayNextElement();
    }
}
