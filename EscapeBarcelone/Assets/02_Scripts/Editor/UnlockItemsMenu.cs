using UnityEditor;

/// <summary>
/// Outil de test : donne le carnet et la boussole pendant le Play, sans passer par la Room 4.
/// Menu Tools > Escape Barcelone > Débloquer carnet et boussole (grisé hors du Play).
/// </summary>
public static class UnlockItemsMenu
{
    private const string MenuPath = "Tools/Escape Barcelone/Débloquer carnet et boussole";

    [MenuItem(MenuPath)]
    private static void Unlock()
    {
        if (!ServiceLocator.TryGet(out WorldState worldState))
            return;

        worldState.AddFlag(StoryFlag.HasBook);
        worldState.AddFlag(StoryFlag.HasCompass);
    }

    [MenuItem(MenuPath, true)]
    private static bool CanUnlock() => EditorApplication.isPlaying;
}
