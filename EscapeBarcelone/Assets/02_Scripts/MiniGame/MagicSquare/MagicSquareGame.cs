using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Le carré de nombres tombé de la façade : le joueur remet les pierres dans les cases.
/// Les schémas du carnet de Mathis donnent les groupes de cases dont la somme fait 33.
/// Seuls les nombres comptent : les deux « 14 » et les deux « 10 » sont interchangeables.
/// </summary>
public class MagicSquareGame : MiniGame
{
    [SerializeField] private MagicSquareData data;

    [Tooltip("Les 16 cases, dans le même ordre que la solution.")]
    [SerializeField] private Transform[] slots;

    [Tooltip("Toutes les pierres, y compris celles encore au mur.")]
    [SerializeField] private MagicStone[] stones;

    [Tooltip("Distance maximale (locale) entre une pierre lâchée et une case.")]
    [SerializeField] private float snapDistance = 0.8f;

    [Tooltip("Indice donné la première fois que le carré est plein mais faux. Optionnel.")]
    [SerializeField] private Dialogue wrongDialogue;

    [Header("Retour visuel")]
    [SerializeField] private Color wrongColor = new(0.85f, 0.25f, 0.15f);
    [SerializeField] private Color solvedColor = new(1f, 0.83f, 0.45f);
    [SerializeField] private float feedbackDuration = 0.6f;

    private MagicStone[] placed;
    private bool isSolved;
    private bool isHolding;
    private bool hintGiven;
    private Coroutine wrongRoutine;

    private void Awake()
    {
        placed = new MagicStone[slots.Length];

        foreach (MagicStone stone in stones)
        {
            if (stone.IsFixed)
                placed[NearestSlot(stone.transform.localPosition)] = stone;
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        wrongRoutine = null;

        if (!isSolved)
            TintAll(Color.white, 0f);

        // Salle déchargée pendant une animation : on ne laisse pas le jeu bloqué.
        Release();
    }

    public bool CanPlay(GameObject stone)
    {
        InteractionManager manager = ServiceLocator.Get<InteractionManager>();

        return !isSolved && !CutsceneDirector.IsPlaying && manager != null && manager.CanInteract(stone);
    }

    public void TakeStone(MagicStone stone)
    {
        int slot = System.Array.IndexOf(placed, stone);

        if (slot >= 0)
            placed[slot] = null;
    }

    /// <summary>Pierre lâchée : dans la case la plus proche si possible, sinon retour au sol.</summary>
    public void ReleaseStone(MagicStone stone, Vector3 localPosition, bool canPlace)
    {
        int slot = canPlace ? NearestSlot(localPosition) : -1;

        if (slot < 0 || (placed[slot] != null && placed[slot].IsFixed))
        {
            stone.MoveHome();
            return;
        }

        // Case déjà prise : l'ancienne pierre retourne au sol.
        if (placed[slot] != null)
            placed[slot].MoveHome();

        placed[slot] = stone;
        stone.MoveToSlot(slots[slot].localPosition);
        CheckCompletion();
    }

    private int NearestSlot(Vector3 localPosition)
    {
        int nearest = -1;
        float best = snapDistance;

        for (int i = 0; i < slots.Length; i++)
        {
            float distance = Vector2.Distance(slots[i].localPosition, localPosition);

            if (distance < best)
            {
                best = distance;
                nearest = i;
            }
        }

        return nearest;
    }

    private void CheckCompletion()
    {
        bool correct = true;

        for (int i = 0; i < placed.Length; i++)
        {
            // Carré pas encore complet : on ne dit rien au joueur.
            if (placed[i] == null)
                return;

            correct &= placed[i].Number == data.Solution[i];
        }

        if (correct)
        {
            isSolved = true;
            StartCoroutine(SolvedRoutine());
        }
        else
        {
            if (wrongRoutine != null)
                StopCoroutine(wrongRoutine);

            wrongRoutine = StartCoroutine(WrongRoutine());
        }
    }

    private IEnumerator WrongRoutine()
    {
        bool giveHint = wrongDialogue != null && !hintGiven;

        // Le joueur attend la réplique : il ne peut pas reprendre une pierre avant.
        if (giveHint)
            Hold();

        for (float time = 0f; time < feedbackDuration; time += Time.unscaledDeltaTime)
        {
            TintAll(wrongColor, Mathf.Sin(time / feedbackDuration * Mathf.PI));
            yield return null;
        }

        TintAll(wrongColor, 0f);
        wrongRoutine = null;

        if (!giveHint)
            yield break;

        hintGiven = true;
        ServiceLocator.Get<DialogueHandler>().StartDialogue(wrongDialogue, Release);
    }

    private IEnumerator SolvedRoutine()
    {
        // Plus aucune entrée jusqu'à la cutscene.
        Hold();

        for (float time = 0f; time < feedbackDuration; time += Time.unscaledDeltaTime)
        {
            TintAll(solvedColor, time / feedbackDuration);
            yield return null;
        }

        TintAll(solvedColor, 1f);
        yield return new WaitForSecondsRealtime(0.4f);

        TriggerGameCompleted();
        Release();
    }

    private void Hold()
    {
        isHolding = true;
        CutsceneDirector.Instance.Hold(this);
    }

    private void Release()
    {
        if (!isHolding)
            return;

        isHolding = false;
        CutsceneDirector.Instance?.Release(this);
    }

    /// <summary>Retour dans la salle après la réussite : le carré est déjà refait.</summary>
    protected override void SolveMiniGame()
    {
        isSolved = true;

        List<MagicStone> remaining = new(stones);

        // Les pierres au mur d'abord : elles gardent leur case.
        foreach (MagicStone stone in placed)
            remaining.Remove(stone);

        for (int i = 0; i < slots.Length; i++)
        {
            if (placed[i] != null)
                continue;

            MagicStone stone = remaining.Find(s => s.Number == data.Solution[i]);

            if (stone == null)
                continue;

            remaining.Remove(stone);
            placed[i] = stone;
            stone.MoveToSlot(slots[i].localPosition);
        }

        TintAll(solvedColor, 1f);
    }

    private void TintAll(Color color, float amount)
    {
        foreach (MagicStone stone in stones)
            stone.Tint(color, amount);
    }
}
