using System.Collections.Generic;
using UnityEngine;

public class PuzzlePieceGenerator
{
    private readonly PuzzlePiece piecePrefab;
    private readonly Transform piecesParent;
    private readonly PuzzleConnectionManager connectionManager;
    private readonly PuzzleTearSettings tearSettings;

    public List<PuzzlePieceGroup> groups { get; private set; } = new();

    // Sprites créés à l'exécution : Unity ne les libère pas tout seul.
    private readonly List<Sprite> createdSprites = new();

    public PuzzlePieceGenerator(PuzzlePiece piecePrefab, Transform piecesParent, PuzzleConnectionManager connectionManager, PuzzleTearSettings tearSettings)
    {
        this.piecePrefab = piecePrefab;
        this.piecesParent = piecesParent;
        this.connectionManager = connectionManager;
        this.tearSettings = tearSettings;
    }

    public void Generate(Sprite sprite, PuzzleGridData grid, int sortingOrder, Bounds shuffleArea)
    {
        Vector2 cellSize = new Vector2(sprite.rect.width / grid.columns, sprite.rect.height / grid.rows);
        PuzzleTornEdges edges = new PuzzleTornEdges(grid, cellSize, tearSettings);

        for (int y = 0; y < grid.rows; y++)
        {
            for (int x = 0; x < grid.columns; x++)
            {
                CreatePiece(sprite, edges, cellSize, x, y, sortingOrder, shuffleArea);
            }
        }

        connectionManager.SetGroupCount(groups.Count);
    }

    private void CreatePiece(Sprite page, PuzzleTornEdges edges, Vector2 cellSize, int x, int y, int sortingOrder, Bounds shuffleArea)
    {
        Vector2 center = new Vector2((x + 0.5f) * cellSize.x, (y + 0.5f) * cellSize.y);

        Sprite pieceSprite = CreatePrintedSprite(page, edges.GetOutline(x, y, true), center);

        // Le papier blanc a la forme complète : il dépasse autour de la partie imprimée.
        Sprite paperSprite = tearSettings.borderWidth > 0f
            ? CreatePaperSprite(edges.GetOutline(x, y, false), center, page.pixelsPerUnit)
            : null;

        PuzzlePiece piece = Object.Instantiate(piecePrefab, piecesParent);
        piece.Initialize(pieceSprite, cellSize / page.pixelsPerUnit, new Vector2Int(x, y), connectionManager, sortingOrder, shuffleArea);

        if (paperSprite != null)
            piece.AddPaper(paperSprite, tearSettings.paperColor);

        CreateGroup(piece);

        connectionManager.Register(piece);
    }

    private Sprite CreatePrintedSprite(Sprite page, List<Vector2> outline, Vector2 center)
    {
        Rect area = GetArea(outline);
        area.xMax = Mathf.Min(area.xMax, page.rect.width);
        area.yMax = Mathf.Min(area.yMax, page.rect.height);

        Rect textureRect = new Rect(page.rect.position + area.position, area.size);
        return CreateSprite(page.texture, textureRect, outline, area.position, 1f, center, page.pixelsPerUnit);
    }

    private Sprite CreatePaperSprite(List<Vector2> outline, Vector2 center, float pixelsPerUnit)
    {
        // Petite texture blanche étirée sur toute la pièce.
        Texture2D white = Texture2D.whiteTexture;
        Rect area = GetArea(outline);
        float scale = white.width / Mathf.Max(area.width, area.height);

        Rect textureRect = new Rect(0f, 0f, white.width, white.height);
        return CreateSprite(white, textureRect, outline, area.position, scale, center, pixelsPerUnit * scale);
    }

    // Le pivot est le centre de la case, pas celui du sprite : la grille reste régulière.
    private Sprite CreateSprite(Texture2D texture, Rect textureRect, List<Vector2> outline, Vector2 origin, float scale, Vector2 center, float pixelsPerUnit)
    {
        Vector2 pivot = (center - origin) * scale / textureRect.size;

        Sprite sprite = Sprite.Create(texture, textureRect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        createdSprites.Add(sprite);

        Vector2[] vertices = new Vector2[outline.Count];

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector2 vertex = (outline[i] - origin) * scale;
            vertices[i] = new Vector2(Mathf.Clamp(vertex.x, 0f, textureRect.width), Mathf.Clamp(vertex.y, 0f, textureRect.height));
        }

        sprite.OverrideGeometry(vertices, PuzzleTornEdges.Triangulate(outline));
        return sprite;
    }

    // Rectangle en pixels entiers qui contient le contour.
    private static Rect GetArea(List<Vector2> outline)
    {
        Vector2 min = outline[0];
        Vector2 max = outline[0];

        foreach (Vector2 point in outline)
        {
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        return Rect.MinMaxRect(
            Mathf.Max(0f, Mathf.Floor(min.x)), Mathf.Max(0f, Mathf.Floor(min.y)),
            Mathf.Ceil(max.x), Mathf.Ceil(max.y));
    }

    private void CreateGroup(PuzzlePiece piece)
    {
        GameObject groupObject = new GameObject("Puzzle Group");
        // false : échelle locale à 1, même si le puzzle est généré pendant le zoom d'ouverture.
        groupObject.transform.SetParent(piecesParent, false);

        PuzzlePieceGroup group = groupObject.AddComponent<PuzzlePieceGroup>();
        group.AddPiece(piece);
        groups.Add(group);

        piece.transform.localPosition = Vector3.zero;
    }

    /// <summary>Libère les sprites des pièces (à appeler quand le puzzle est détruit ou terminé).</summary>
    public void DestroySprites()
    {
        foreach (Sprite pieceSprite in createdSprites)
        {
            if (pieceSprite != null)
                Object.Destroy(pieceSprite);
        }

        createdSprites.Clear();
    }
}
