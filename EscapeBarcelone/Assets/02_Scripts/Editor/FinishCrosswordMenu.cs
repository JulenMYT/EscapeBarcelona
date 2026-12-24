using System.Collections;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Outil de test : finit les mots croisés d'un coup pendant le Play, qu'ils soient ouverts
/// ou non. La suite (dialogue, boussole…) se joue comme après une vraie réussite.
/// Menu Tools > Escape Barcelone > Finir les mots croisés (grisé hors du Play, dans une
/// salle sans mots croisés, pendant une cutscene, ou s'ils sont déjà finis).
/// </summary>
public static class FinishCrosswordMenu
{
    private const string MenuPath = "Tools/Escape Barcelone/Finir les mots croisés";
    private const string LinkId = "Crossword";

    [MenuItem(MenuPath)]
    private static void Finish()
    {
        CrosswordManager crossword = FindCrossword();

        if (crossword == null || !ServiceLocator.TryGet(out Book book))
            return;

        book.StartCoroutine(OpenThenFinish(book, crossword));
    }

    [MenuItem(MenuPath, true)]
    private static bool CanFinish()
    {
        if (!EditorApplication.isPlaying || CutsceneDirector.IsPlaying)
            return false;

        CrosswordManager crossword = FindCrossword();
        return crossword != null && !crossword.IsCompleted;
    }

    private static IEnumerator OpenThenFinish(Book book, CrosswordManager crossword)
    {
        // Même chemin que le joueur : la grille s'ouvre depuis le carnet.
        if (!crossword.isActiveAndEnabled)
        {
            ServiceLocator.Get<Compass>()?.CloseCompass();

            if (!book.OpenLink(LinkId))
                yield break;
        }

        // La grille est créée dans le Start du mini-jeu, à la frame suivante.
        yield return null;
        yield return null;

        crossword.FinishForTest();
    }

    private static CrosswordManager FindCrossword()
    {
        return Object.FindAnyObjectByType<CrosswordManager>(FindObjectsInactive.Include);
    }
}
