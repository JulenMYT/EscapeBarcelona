using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspecteur du CutsceneHandler : ce qui lance la cutscene, la liste numérotée de ce qu'elle
/// fait, les erreurs de réglage en rouge, et un bouton pour la jouer pendant le Play.
/// </summary>
[CustomEditor(typeof(CutsceneHandler))]
public class CutsceneHandlerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        CutsceneHandler handler = (CutsceneHandler)target;

        DrawTriggers(handler);
        EditorGUILayout.Space();
        DrawElements(handler);
        EditorGUILayout.Space();
        DrawPlayButton(handler);
    }

    private static void DrawTriggers(CutsceneHandler handler)
    {
        EditorGUILayout.LabelField("Lancée par", EditorStyles.boldLabel);

        List<MonoBehaviour> triggers = CutsceneChecker.FindTriggersOf(handler);

        if (handler.GetComponent<CutsceneInitiator>() == null)
            EditorGUILayout.HelpBox("Ajouter un CutsceneInitiator sur cet objet.", MessageType.Error);
        else if (triggers.Count == 0)
            EditorGUILayout.HelpBox("Aucun déclencheur ne lance cette cutscene.", MessageType.Warning);

        foreach (MonoBehaviour trigger in triggers)
        {
            DrawRow($"{trigger.GetType().Name}  ({trigger.name})", trigger);

            foreach (string field in CutsceneChecker.GetEmptyFields(trigger))
                EditorGUILayout.HelpBox($"Champ « {field} » vide.", MessageType.Error);
        }
    }

    private static void DrawElements(CutsceneHandler handler)
    {
        EditorGUILayout.LabelField("Déroulement", EditorStyles.boldLabel);

        CutsceneElementBase[] elements = handler.GetElements();

        if (elements.Length == 0)
            EditorGUILayout.HelpBox("Aucun élément : ajouter des composants CSE_… sur cet objet.", MessageType.Warning);

        for (int i = 0; i < elements.Length; i++)
        {
            DrawRow($"{i + 1}. {elements[i].Summary}", elements[i]);

            string problem = CutsceneChecker.GetProblem(elements[i], i == elements.Length - 1);

            if (problem != null)
                EditorGUILayout.HelpBox(problem, MessageType.Error);
        }
    }

    // Un clic montre l'objet dans la hiérarchie.
    private static void DrawRow(string text, Component component)
    {
        if (GUILayout.Button(text, EditorStyles.wordWrappedLabel))
            EditorGUIUtility.PingObject(component);
    }

    private static void DrawPlayButton(CutsceneHandler handler)
    {
        bool canPlay = Application.isPlaying && handler.isActiveAndEnabled && !CutsceneDirector.IsPlaying;

        using (new EditorGUI.DisabledScope(!canPlay))
        {
            if (GUILayout.Button("Jouer la cutscene"))
                handler.Play();
        }

        if (!Application.isPlaying)
            EditorGUILayout.HelpBox("Lance le Play pour pouvoir la jouer d'ici.", MessageType.Info);
    }

    // En Play, le bouton se réactive dès que la cutscene en cours est finie.
    public override bool RequiresConstantRepaint() => Application.isPlaying;
}
