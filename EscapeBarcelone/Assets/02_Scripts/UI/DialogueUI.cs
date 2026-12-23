using System.Collections;
using TMPro;
using UnityEngine;

public class DialogueUI : Panel
{
    [SerializeField] private TMP_Text speakerName;
    [SerializeField] private TMP_Text dialogueText;

    [Tooltip("Optionnel : affiché seulement quand la réplique est entièrement écrite (ex. ContinuarBox).")]
    [SerializeField] private GameObject continueIndicator;

    [SerializeField] private Typewriter typewriter = new();

    [Header("Présentation")]
    [Tooltip("La boîte et la plaque du nom : ce qui glisse à l'ouverture.")]
    [SerializeField] private RectTransform box;
    [Tooltip("Plaque du nom : sa largeur suit le nom, et elle disparaît si la réplique n'en a pas.")]
    [SerializeField] private RectTransform namePlate;
    [SerializeField] private float namePlatePadding = 80f;
    [SerializeField] private float openDuration = 0.2f;
    [Tooltip("Distance parcourue par la boîte à l'ouverture (unités du canvas).")]
    [SerializeField] private float openOffset = 40f;
    [Tooltip("Amplitude du balancement de « Continuar » (unités du canvas).")]
    [SerializeField] private float continueSway = 5f;

    private RectTransform continueTransform;
    private Vector2 continueRestPosition;
    private Coroutine openRoutine;

    public bool IsTyping => typewriter.IsTyping;

    private void Awake()
    {
        typewriter.Completed += OnLineCompleted;

        if (continueIndicator != null)
        {
            continueTransform = (RectTransform)continueIndicator.transform;
            continueRestPosition = continueTransform.anchoredPosition;
        }
    }

    private void Update()
    {
        if (continueTransform != null && continueIndicator.activeSelf)
            continueTransform.anchoredPosition = continueRestPosition + Vector2.up * (Mathf.Sin(Time.unscaledTime * 4f) * continueSway);
    }

    public void DisplayLine(string speakerName, string lineText)
    {
        this.speakerName.text = speakerName;

        namePlate.gameObject.SetActive(!string.IsNullOrEmpty(speakerName));
        namePlate.sizeDelta = new Vector2(this.speakerName.GetPreferredValues(speakerName).x + namePlatePadding, namePlate.sizeDelta.y);

        SetContinueIndicator(false);
        typewriter.Play(this, dialogueText, lineText);
    }

    public void CompleteLine()
    {
        typewriter.Complete();
    }

    public override void Show()
    {
        StopOpening();
        openRoutine = StartCoroutine(OpenRoutine());
    }

    public override void Hide()
    {
        StopOpening();
        typewriter.Stop();
        SetContinueIndicator(false);
        base.Hide();
    }

    // La boîte monte un peu en apparaissant. Le texte et les clics n'attendent pas la fin.
    private IEnumerator OpenRoutine()
    {
        for (float time = 0f; time < openDuration; time += Time.unscaledDeltaTime)
        {
            float progress = 1f - Mathf.Pow(1f - time / openDuration, 3f);
            canvasGroup.alpha = progress;
            box.anchoredPosition = Vector2.down * (openOffset * (1f - progress));
            yield return null;
        }

        canvasGroup.alpha = 1f;
        box.anchoredPosition = Vector2.zero;
        openRoutine = null;
    }

    private void StopOpening()
    {
        if (openRoutine != null)
            StopCoroutine(openRoutine);

        openRoutine = null;
        box.anchoredPosition = Vector2.zero;
    }

    private void OnLineCompleted()
    {
        SetContinueIndicator(true);
    }

    private void SetContinueIndicator(bool visible)
    {
        if (continueIndicator != null)
            continueIndicator.SetActive(visible);
    }
}
