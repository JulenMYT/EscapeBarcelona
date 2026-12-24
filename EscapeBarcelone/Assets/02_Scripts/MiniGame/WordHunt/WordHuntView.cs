using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class WordHuntView : MonoBehaviour
{
    public event Action<Vector2Int, Vector2Int, Vector2Int> SelectionEnded;

    /// <summary>Le joueur commence une nouvelle sélection : le mot précédent est oublié.</summary>
    public event Action SelectionStarted;

    /// <summary>Le joueur appuie sur le bouton du haut de la boussole.</summary>
    public event Action TravelPressed;

    [SerializeField] private GridLayoutGroup grid;
    [SerializeField] private WordHuntCell cellPrefab;
    [SerializeField] private RectTransform selectionVisual;

    [SerializeField] private InputActionReference pointerAction;

    [Header("Boussole")]
    [Tooltip("La boussole vue de face, montrée à la première ouverture. Un clic la retourne.")]
    [SerializeField] private Button front;
    [Tooltip("Le dos de la boussole, avec la grille.")]
    [SerializeField] private GameObject back;
    [Tooltip("Bouton du haut : s'allume quand un lieu est trouvé, et lance le voyage.")]
    [SerializeField] private Button travelButton;

    [Header("Présentation")]
    [Tooltip("Tout le panneau, sans le bouton fermer.")]
    [SerializeField] private RectTransform panel;
    [Tooltip("Mot en cours de sélection.")]
    [SerializeField] private TMP_Text selectedWordText;
    [SerializeField] private Color letterColor = new(0.23f, 0.13f, 0.03f);
    [SerializeField] private Color selectedLetterColor = Color.white;
    [SerializeField] private Color selectionColor = new(0.75f, 0.5f, 0.15f);
    [SerializeField] private Color foundColor = new(0.25f, 0.55f, 0.3f);
    [SerializeField] private Color wrongColor = new(0.72f, 0.22f, 0.16f);

    private bool isSelecting;

    private Vector2Int firstPosition;
    private Vector2Int currentPosition;
    private Vector2Int direction;

    private Vector2Int gridSize;
    private Dictionary<Vector2Int, WordHuntCell> cells = new();

    // Cases sous la barre, dans l'ordre du mot.
    private readonly List<WordHuntCell> selectedCells = new();

    private Image selectionImage;
    private Coroutine animationRoutine;

    private RectTransform travelButtonRect;
    private Vector2 travelButtonPosition;

    private void Awake()
    {
        selectionImage = selectionVisual.GetComponent<Image>();

        front.onClick.AddListener(Flip);
        travelButton.onClick.AddListener(() => TravelPressed?.Invoke());
        travelButtonRect = (RectTransform)travelButton.transform;
        travelButtonPosition = travelButtonRect.anchoredPosition;

        // Ensuite, la boussole se rouvre directement du côté de la grille.
        ShowFront(true);
        HideSelection();
    }

    private void OnEnable()
    {
        pointerAction.action.canceled += HandlePointerUp;

        // À la première ouverture, la grille n'existe pas encore : c'est CreateGrid qui s'en charge.
        if (cells.Count > 0)
            PlayAnimation(OpenRoutine());
    }

    private void OnDisable()
    {
        pointerAction.action.canceled -= HandlePointerUp;

        // Boussole fermée pendant une sélection : on ne la reprend pas à la réouverture.
        isSelecting = false;
        HideSelection();
        StopAnimation();
    }

    public void CreateGrid(WordHuntData data)
    {
        int width = data.Rows[0].Length;
        int height = data.Rows.Count;
        gridSize = new Vector2Int(width, height);

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = width;

        RectTransform rectTransform = grid.GetComponent<RectTransform>();

        float cellWidth = rectTransform.rect.width / width;
        float cellHeight = rectTransform.rect.height / height;

        float cellSize = Mathf.Min(cellWidth, cellHeight);

        grid.cellSize = new Vector2(cellSize, cellSize);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2Int position = new(x, y);

                WordHuntCell cell = Instantiate(cellPrefab, grid.transform);
                cell.Setup(position, data.Rows[y][x]);

                cells.Add(position, cell);

                cell.PointerDown += HandlePointerDown;
                cell.PointerEnter += HandlePointerEnter;
            }
        }

        HideSelection();
        PlayAnimation(OpenRoutine());
    }

    private void HandlePointerDown(Vector2Int position)
    {
        StopAnimation();
        SetTravelReady(false);
        SelectionStarted?.Invoke();

        firstPosition = position;
        currentPosition = position;
        direction = Vector2Int.zero;
        isSelecting = true;
        ShowSelection(position);
    }

    private void HandlePointerEnter(Vector2Int position)
    {
        if (!isSelecting)
            return;

        currentPosition = position;

        // Revenu sur la première lettre : la sélection se réduit à elle.
        direction = currentPosition == firstPosition
            ? Vector2Int.zero
            : CalculateDirection(currentPosition - firstPosition);

        ShowSelection(GetFinalPosition());
    }

    private void ShowSelection(Vector2Int finalPosition)
    {
        ClearSelectedCells();

        string word = string.Empty;

        for (Vector2Int position = firstPosition; ; position += direction)
        {
            WordHuntCell cell = cells[position];
            cell.LetterColor = selectedLetterColor;
            selectedCells.Add(cell);
            word += cell.Letter;

            if (position == finalPosition || direction == Vector2Int.zero)
                break;
        }

        selectedWordText.text = word;
        selectionImage.color = selectionColor;
        UpdateSelectionVisual(firstPosition, finalPosition);
        selectionVisual.gameObject.SetActive(true);
    }

    private void ClearSelectedCells()
    {
        foreach (WordHuntCell cell in selectedCells)
        {
            cell.LetterColor = letterColor;
            cell.LetterScale = 1f;
        }

        selectedCells.Clear();
    }

    private Vector2Int CalculateDirection(Vector2Int absoluteDirection)
    {
        Vector2 normalizedDirection = ((Vector2)absoluteDirection).normalized;

        Vector2Int bestDirection = Vector2Int.zero;
        float bestDot = float.MinValue;

        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                if (x == 0 && y == 0)
                    continue;

                Vector2Int testDirection = new(x, y);
                float testDot = Vector2.Dot(normalizedDirection, ((Vector2)testDirection).normalized);

                if (testDot > bestDot)
                {
                    bestDirection = testDirection;
                    bestDot = testDot;
                }
            }
        }

        return bestDirection;
    }

    private void UpdateSelectionVisual(Vector2Int start, Vector2Int end)
    {
        Vector2 startPosition = cells[start].Position;
        Vector2 endPosition = cells[end].Position;

        Vector2 difference = endPosition - startPosition;

        selectionVisual.position = (startPosition + endPosition) * 0.5f;
        // Les positions sont en pixels de l'écran, la taille de la barre en unités du canvas.
        float length = difference.magnitude / grid.transform.lossyScale.x;
        selectionVisual.sizeDelta = new Vector2(length + grid.cellSize.x, grid.cellSize.y);

        selectionVisual.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(difference.y, difference.x) * Mathf.Rad2Deg);
    }

    /// <summary>Masque la barre de sélection (sélection invalide, ou après un départ).</summary>
    public void HideSelection()
    {
        SetTravelReady(false);
        selectionVisual.gameObject.SetActive(false);
        selectedWordText.text = string.Empty;
        ClearSelectedCells();
    }

    // ───────────────────────── Animations ─────────────────────────

    /// <summary>Mauvais mot : la barre rougit, le panneau tremble, puis tout s'efface.</summary>
    public void PlayWrong()
    {
        // Un simple clic sur une lettre n'est pas une erreur.
        if (selectedCells.Count < 2)
            HideSelection();
        else
            PlayAnimation(WrongRoutine());
    }

    /// <summary>Lieu trouvé : la barre verdit, les lettres sautent une à une et le bouton du haut s'allume.
    /// Le mot s'affiche à l'endroit, même s'il a été tracé à l'envers.</summary>
    public void PlayFound(string word)
    {
        PlayAnimation(FoundRoutine(word));
        SetTravelReady(true);
    }

    private IEnumerator FoundRoutine(string word)
    {
        StopAnimation();
        selectedWordText.text = word;
        selectionImage.color = foundColor;

        const float step = 0.04f;
        const float jump = 0.3f;
        float duration = (selectedCells.Count - 1) * step + jump;

        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < selectedCells.Count; i++)
                selectedCells[i].LetterScale = 1f + 0.45f * Mathf.Sin(Mathf.Clamp01((time - i * step) / jump) * Mathf.PI);

            yield return null;
        }

        foreach (WordHuntCell cell in selectedCells)
            cell.LetterScale = 1f;
    }

    private IEnumerator WrongRoutine()
    {
        selectionImage.color = wrongColor;

        const float duration = 0.4f;

        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            float strength = 14f * (1f - time / duration);
            panel.anchoredPosition = new Vector2(Mathf.Sin(time * 60f) * strength, 0f);
            yield return null;
        }

        panel.anchoredPosition = Vector2.zero;
        HideSelection();
        animationRoutine = null;
    }

    // Demi-tour sur elle-même : la face s'amincit, puis le dos apparaît avec ses lettres.
    private void Flip() => PlayAnimation(FlipRoutine());

    private IEnumerator FlipRoutine()
    {
        const float halfDuration = 0.18f;

        for (float time = 0f; time < halfDuration; time += Time.unscaledDeltaTime)
        {
            panel.localScale = new Vector3(1f - time / halfDuration, 1f, 1f);
            yield return null;
        }

        ShowFront(false);

        foreach (WordHuntCell cell in cells.Values)
            cell.LetterScale = 0f;

        for (float time = 0f; time < halfDuration; time += Time.unscaledDeltaTime)
        {
            panel.localScale = new Vector3(time / halfDuration, 1f, 1f);
            yield return null;
        }

        // Déroulé ici même : arrêter le demi-tour arrête aussi l'apparition des lettres.
        IEnumerator letters = OpenRoutine(1f);

        while (letters.MoveNext())
            yield return letters.Current;
    }

    private void ShowFront(bool isFront)
    {
        front.gameObject.SetActive(isFront);
        back.SetActive(!isFront);
    }

    private void SetTravelReady(bool isReady)
    {
        travelButton.interactable = isReady;
        travelButtonRect.anchoredPosition = travelButtonPosition;
    }

    /// <summary>Le bouton du haut s'enfonce et le reste jusqu'à la fin de la sélection.</summary>
    public void PressTravelButton()
    {
        travelButton.interactable = false;
        travelButtonRect.anchoredPosition = travelButtonPosition + Vector2.down * 16f;
    }

    /// <summary>Le panneau grandit, puis les lettres apparaissent en diagonale.</summary>
    private IEnumerator OpenRoutine(float startScale = 0.92f)
    {
        const float letterDuration = 0.18f;
        const float letterDelay = 0.012f;
        float duration = (gridSize.x + gridSize.y) * letterDelay + letterDuration;

        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            panel.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, EaseOut(time / 0.15f));

            foreach (KeyValuePair<Vector2Int, WordHuntCell> pair in cells)
                pair.Value.LetterScale = EaseOut((time - (pair.Key.x + pair.Key.y) * letterDelay) / letterDuration);

            yield return null;
        }

        ResetPose();
        animationRoutine = null;
    }

    private void PlayAnimation(IEnumerator routine)
    {
        StopAnimation();
        animationRoutine = StartCoroutine(routine);
    }

    // Animation coupée (nouvelle sélection, fermeture) : tout revient à sa place.
    private void StopAnimation()
    {
        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        animationRoutine = null;
        ResetPose();
    }

    private void ResetPose()
    {
        panel.localScale = Vector3.one;
        panel.anchoredPosition = Vector2.zero;

        foreach (WordHuntCell cell in cells.Values)
            cell.LetterScale = 1f;
    }

    private static float EaseOut(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);

    private void HandlePointerUp(InputAction.CallbackContext context)
    {
        if (!isSelecting)
            return;

        EndSelection();
        isSelecting = false;
    }

    private void EndSelection()
    {
        Vector2Int finalPosition = GetFinalPosition();

        SelectionEnded?.Invoke(firstPosition, finalPosition, direction);
    }

    private Vector2Int GetFinalPosition()
    {
        Vector2Int finalPosition = firstPosition;

        // Sans direction (simple clic sans glisser), la boucle ci-dessous ne se terminerait jamais.
        if (direction == Vector2Int.zero)
            return finalPosition;

        float closestDistance = float.MaxValue;

        Vector2Int position = firstPosition;

        while (position.x >= 0 && position.x < gridSize.x && position.y >= 0 && position.y < gridSize.y)
        {
            float distance = Vector2.Distance(position, currentPosition);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                finalPosition = position;
            }

            position += direction;
        }

        return finalPosition;
    }
}
