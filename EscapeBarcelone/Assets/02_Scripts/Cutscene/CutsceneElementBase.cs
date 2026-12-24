using System.Collections;
using UnityEngine;

public class CutsceneElementBase : MonoBehaviour
{
    public float duration;
    public CutsceneHandler cutsceneHandler { get; private set; }

    /// <summary>
    /// Ce que fait l'élément, en une ligne : affiché dans la liste de l'inspecteur du
    /// CutsceneHandler (ex. « Dialogue : Room04Intro »).
    /// </summary>
    public virtual string Summary => GetType().Name;

    /// <summary>
    /// Ce qui est mal réglé et bloquerait la cutscene (champ vide…), ou null si tout va bien.
    /// En jeu, un élément à problème est signalé en erreur puis passé.
    /// </summary>
    public virtual string GetProblem() => null;

    // Awake (et non Start) : le handler est connu même si la cutscene démarre très tôt.
    // GetComponentInParent : l'élément peut être sur le handler ou sur un de ses enfants.
    private void Awake()
    {
        cutsceneHandler = GetComponentInParent<CutsceneHandler>();
    }

    public virtual void Execute()
    {

    }

    /// <summary>Pour un élément qui découvre en jeu qu'il bloquerait : erreur, puis élément suivant.</summary>
    protected void Skip(string problem)
    {
        CutsceneHandler.LogProblem(this, problem);
        cutsceneHandler.PlayNextElement();
    }

    protected IEnumerator WaitAndAdvance()
    {
        yield return new WaitForSeconds(duration);
        cutsceneHandler.PlayNextElement();
    }
}
