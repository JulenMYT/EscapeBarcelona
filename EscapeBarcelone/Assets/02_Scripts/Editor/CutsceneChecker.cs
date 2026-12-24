using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Escape Barcelone > Vérifier les cutscenes : parcourt toutes les scènes du build et
/// liste les cutscenes mal réglées (champ vide, déclencheur sans cible, cutscene jamais lancée…).
/// Ne modifie rien. Les mêmes vérifications s'affichent dans l'inspecteur du CutsceneHandler.
/// </summary>
public static class CutsceneChecker
{
    private const string MenuPath = "Tools/Escape Barcelone/Vérifier les cutscenes";

    [MenuItem(MenuPath)]
    private static void Check()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        List<string> problems = CheckBuildScenes(out int count);

        if (problems.Count == 0)
        {
            EditorUtility.DisplayDialog("Cutscenes", $"Tout est bon : {count} cutscenes vérifiées.", "OK");
            return;
        }

        string report = string.Join("\n", problems.Select(p => "• " + p));

        Debug.LogWarning("Cutscenes à corriger :\n" + report);
        EditorUtility.DisplayDialog("Cutscenes", report, "OK");
    }

    // Change de scène : grisé pendant le Play.
    [MenuItem(MenuPath, true)]
    private static bool CanCheck() => !EditorApplication.isPlayingOrWillChangePlaymode;

    private static List<string> CheckBuildScenes(out int count)
    {
        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        List<string> problems = new();
        count = 0;

        foreach (string path in EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path))
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            foreach (CutsceneHandler handler in FindIn<CutsceneHandler>(scene))
            {
                count++;
                problems.AddRange(GetProblems(handler).Select(p => $"{scene.name} / {handler.name} : {p}"));
            }

            foreach (MonoBehaviour trigger in FindTriggers(scene))
            {
                foreach (string field in GetEmptyFields(trigger))
                    problems.Add($"{scene.name} / {trigger.name} : {trigger.GetType().Name}, champ « {field} » vide.");
            }
        }

        if (previousSetup != null && previousSetup.Length > 0)
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);

        return problems;
    }

    /// <summary>Tout ce qui ne va pas dans cette cutscene (sauf les champs vides de ses déclencheurs).</summary>
    public static List<string> GetProblems(CutsceneHandler handler)
    {
        List<string> problems = new();
        CutsceneElementBase[] elements = handler.GetElements();

        if (handler.GetComponent<CutsceneInitiator>() == null)
            problems.Add("pas de CutsceneInitiator, elle ne peut pas être lancée.");
        else if (FindTriggersOf(handler).Count == 0)
            problems.Add("aucun déclencheur ne la lance.");

        if (elements.Length == 0)
            problems.Add("aucun élément (CSE_…) à jouer.");

        for (int i = 0; i < elements.Length; i++)
        {
            string problem = GetProblem(elements[i], i == elements.Length - 1);

            if (problem != null)
                problems.Add($"élément {i + 1} ({elements[i].GetType().Name}) : {problem}");
        }

        return problems;
    }

    /// <summary>Le problème de l'élément, y compris ce qu'on ne peut vérifier que dans l'éditeur.</summary>
    public static string GetProblem(CutsceneElementBase element, bool isLast)
    {
        string problem = element.GetProblem();

        if (problem != null || element is not CSE_ChangeScene changeScene)
            return problem;

        bool inBuild = EditorBuildSettings.scenes.Any(s =>
            s.enabled && System.IO.Path.GetFileNameWithoutExtension(s.path) == changeScene.SceneName);

        if (!inBuild)
            return $"la salle « {changeScene.SceneName} » n'est pas dans la liste des scènes du build.";

        return isLast ? null : "doit être le dernier élément, la salle est déchargée juste après.";
    }

    /// <summary>Les composants de la scène dont le champ « cutscene » désigne cette cutscene.</summary>
    public static List<MonoBehaviour> FindTriggersOf(CutsceneHandler handler)
    {
        return FindTriggers(handler.gameObject.scene).Where(trigger =>
            new SerializedObject(trigger).FindProperty("cutscene").objectReferenceValue is CutsceneInitiator initiator &&
            initiator.gameObject == handler.gameObject).ToList();
    }

    // Reconnus à leur champ « cutscene » : un nouveau déclencheur est vérifié sans rien ajouter ici.
    private static IEnumerable<MonoBehaviour> FindTriggers(Scene scene)
    {
        return FindIn<MonoBehaviour>(scene).Where(component =>
        {
            // Script manquant : Unity renvoie un composant null.
            if (component == null)
                return false;

            SerializedProperty property = new SerializedObject(component).FindProperty("cutscene");
            return property != null && property.type == $"PPtr<${nameof(CutsceneInitiator)}>";
        });
    }

    /// <summary>Les références vides d'un déclencheur : elles sont toutes obligatoires.</summary>
    public static List<string> GetEmptyFields(MonoBehaviour trigger)
    {
        List<string> fields = new();
        SerializedProperty property = new SerializedObject(trigger).GetIterator();

        for (bool enter = true; property.NextVisible(enter); enter = false)
        {
            if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null)
                fields.Add(property.displayName);
        }

        return fields;
    }

    private static IEnumerable<T> FindIn<T>(Scene scene)
    {
        return scene.IsValid() && scene.isLoaded
            ? scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
            : Enumerable.Empty<T>();
    }
}
