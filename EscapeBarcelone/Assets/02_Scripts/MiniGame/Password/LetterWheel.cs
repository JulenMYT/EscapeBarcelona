using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Molette de cadenas : la lettre choisie est au centre, on aperçoit la précédente au-dessus
/// et la suivante en dessous. La valeur change tout de suite, l'affichage la rattrape en roulant.
/// </summary>
public class LetterWheel : MonoBehaviour
{
    private const string alphabet = "ABCDEFGHIJKLMNÑOPQRSTUVWXYZ";

    public event Action OnLetterChanged;

    [SerializeField] private TMP_Text text;
    [SerializeField] private TMP_Text textAbove;
    [SerializeField] private TMP_Text textBelow;
    [SerializeField] private Image face;
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject previousButton;

    [Header("Animation")]
    [Tooltip("Écart entre deux lettres sur la molette.")]
    [SerializeField] private float letterSpacing = 0.085f;
    [SerializeField] private float rollSpeed = 16f;
    [SerializeField] private Color solvedColor = new Color(1f, 0.8f, 0.25f);

    /// <summary>Lettres disponibles sur une roue (le mot de passe ne peut utiliser que celles-ci).</summary>
    public static string Alphabet => alphabet;

    public float LetterSpacing => letterSpacing;

    private int index;

    // Retard de l'affichage sur la valeur, en nombre de lettres (0 = à l'arrêt).
    private float rollOffset;

    private bool isInteractable = true;

    public char Letter => alphabet[index];

    private void OnEnable()
    {
        // Gros plan fermé pendant que la molette roulait : elle est arrivée à la réouverture.
        rollOffset = 0f;
        Refresh();
    }

    private void Update()
    {
        if (rollOffset == 0f)
            return;

        rollOffset *= Mathf.Exp(-rollSpeed * Time.unscaledDeltaTime);

        if (Mathf.Abs(rollOffset) < 0.005f)
            rollOffset = 0f;

        Refresh();
    }

    public void NextLetter() => Turn(1);

    public void PreviousLetter() => Turn(-1);

    private void Turn(int direction)
    {
        if (!isInteractable)
            return;

        index = Wrap(index + direction);
        rollOffset += direction;
        Refresh();
        OnLetterChanged?.Invoke();
    }

    public void SetLetter(char value)
    {
        int newIndex = alphabet.IndexOf(char.ToUpperInvariant(value));

        if (newIndex < 0)
            return;

        index = newIndex;
        rollOffset = 0f;
        Refresh();
    }

    public void SetInteractable(bool value)
    {
        isInteractable = value;
        nextButton.SetActive(value);
        previousButton.SetActive(value);
    }

    /// <summary>Affiche la molette comme résolue, sans animation.</summary>
    public void ShowSolved()
    {
        face.color = solvedColor;
    }

    /// <summary>La molette s'illumine avec un petit rebond.</summary>
    public IEnumerator PlaySolved(float duration)
    {
        Color from = face.color;
        Transform window = face.transform.parent;

        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            float t = time / duration;
            face.color = Color.Lerp(from, solvedColor, t);
            window.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }

        window.localScale = Vector3.one;
        ShowSolved();
    }

    private void Refresh()
    {
        // Lettre affichée la plus proche du centre, et décalage restant.
        int lag = Mathf.RoundToInt(rollOffset);
        float shift = rollOffset - lag;
        int center = index - lag;

        Place(text, center, -shift);
        Place(textAbove, center - 1, 1f - shift);
        Place(textBelow, center + 1, -1f - shift);
    }

    private void Place(TMP_Text label, int letterIndex, float position)
    {
        label.text = alphabet[Wrap(letterIndex)].ToString();
        label.rectTransform.anchoredPosition = new Vector2(0f, position * letterSpacing);
    }

    private static int Wrap(int value)
    {
        int count = alphabet.Length;
        return (value % count + count) % count;
    }
}
