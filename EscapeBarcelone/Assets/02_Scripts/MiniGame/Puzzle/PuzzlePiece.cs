using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Pièce de puzzle. Le glisser-déposer passe par l'EventSystem : l'UI bloque les clics, et
/// la pièce attrapée est celle affichée devant (même ordre d'affichage : la plus proche
/// de la caméra, réglée par PuzzleConnectionManager.BringToFront).
/// </summary>
public class PuzzlePiece : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private BoxCollider2D boxCollider;

    public Vector2Int GridPosition { get; private set; }

    /// <summary>
    /// Taille de la pièce à l'écran. Calculée à chaque fois : le puzzle est généré pendant
    /// le zoom d'ouverture du gros plan, une taille mesurée à ce moment-là serait trop petite.
    /// </summary>
    public Vector2 Size => Vector2.Scale(cellSize, transform.lossyScale);

    // Taille de la case, sans les bords déchirés qui dépassent.
    private Vector2 cellSize;

    // Juste derrière la pièce, mais devant le groupe suivant (voir DepthStep dans PuzzleConnectionManager).
    private const float PaperDepth = 0.004f;

    private Bounds shuffleArea;

    private PuzzleConnectionManager connectionManager;

    public PuzzlePieceGroup Group { get; set; }

    private Vector3 dragOffset;
    private bool isDragging;

    public void Initialize(Sprite pieceSprite, Vector2 cellSize, Vector2Int gridPosition, PuzzleConnectionManager connectionManager, int sortingOrder, Bounds shuffleArea)
    {
        spriteRenderer.sprite = pieceSprite;
        this.cellSize = cellSize;
        spriteRenderer.sortingOrder = sortingOrder;
        GridPosition = gridPosition;
        this.connectionManager = connectionManager;
        this.shuffleArea = shuffleArea;

        SetupCollider();
    }

    /// <summary>Ajoute le papier blanc visible le long des déchirures.</summary>
    public void AddPaper(Sprite paperSprite, Color color)
    {
        GameObject paper = new GameObject("Paper");
        paper.transform.SetParent(transform, false);
        paper.transform.localPosition = new Vector3(0f, 0f, PaperDepth);

        SpriteRenderer paperRenderer = paper.AddComponent<SpriteRenderer>();
        paperRenderer.sprite = paperSprite;
        paperRenderer.color = color;
        paperRenderer.sharedMaterial = spriteRenderer.sharedMaterial;
        paperRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        paperRenderer.sortingOrder = spriteRenderer.sortingOrder;
    }

    private void SetupCollider()
    {
        // Taille locale : le collider suit ensuite l'échelle de l'objet.
        boxCollider.size = cellSize;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || CutsceneDirector.IsPlaying)
            return;

        isDragging = true;

        // Le groupe attrapé passe devant tous les autres (affichage ET clic) et y reste.
        connectionManager.BringToFront(Group);

        dragOffset = Group.transform.position - ToWorld(eventData);
    }

    // Le glissement commence tout de suite, sans le petit seuil de l'EventSystem.
    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || CutsceneDirector.IsPlaying)
            return;

        Vector3 position = ToWorld(eventData) + dragOffset;

        Group.Move(Group.ClampToArea(position, shuffleArea));
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        isDragging = false;
        connectionManager.CheckConnection(Group);
    }

    private static Vector3 ToWorld(PointerEventData eventData)
    {
        Camera cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : Camera.main;
        Vector3 position = cam.ScreenToWorldPoint(eventData.position);

        position.z = 0;
        return position;
    }
}
