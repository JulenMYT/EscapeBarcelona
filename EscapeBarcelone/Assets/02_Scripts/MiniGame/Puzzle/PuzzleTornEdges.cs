using System.Collections.Generic;
using UnityEngine;

/// <summary>Réglages de l'effet « page arrachée » (tailles en fraction du petit côté d'une pièce).</summary>
[System.Serializable]
public class PuzzleTearSettings
{
    [Tooltip("Force de la déchirure. 0 = bords droits.")]
    [Range(0f, 0.15f)] public float strength = 0.08f;

    [Tooltip("Épaisseur maximale du liseré de papier. 0 = pas de liseré.")]
    [Range(0f, 0.08f)] public float borderWidth = 0.035f;

    public Color paperColor = new Color(0.97f, 0.95f, 0.9f);

    [Tooltip("Changer ce nombre donne une autre déchirure.")]
    public int seed = 1;
}

/// <summary>
/// Calcule le contour déchiré des pièces, en pixels de l'image. Chaque ligne de coupe n'est
/// calculée qu'une fois : deux pièces voisines partagent la même, donc elles s'emboîtent.
/// Les bords extérieurs de la page restent droits.
/// </summary>
public class PuzzleTornEdges
{
    private const int Segments = 40;

    private class Edge
    {
        public bool torn;
        public Vector2 start;
        public Vector2 end;
        public Vector2 normal;
        public readonly float[] offsets = new float[Segments + 1];

        // Épaisseur du liseré de chaque côté de la déchirure (sens de la normale, sens inverse).
        public readonly float[] borderAlong = new float[Segments + 1];
        public readonly float[] borderAgainst = new float[Segments + 1];

        public Vector2 Point(int i) => Vector2.Lerp(start, end, (float)i / Segments) + normal * offsets[i];
    }

    private readonly Edge[,] horizontal;
    private readonly Edge[,] vertical;

    private readonly System.Random random;
    private readonly float amplitude;
    private readonly float borderWidth;

    public PuzzleTornEdges(PuzzleGridData grid, Vector2 cellSize, PuzzleTearSettings settings)
    {
        // Tirage à part : la forme reste la même à chaque visite de la salle.
        random = new System.Random(settings.seed);

        float cellMin = Mathf.Min(cellSize.x, cellSize.y);
        amplitude = settings.strength * cellMin;
        borderWidth = settings.borderWidth * cellMin;

        Vector2[,] nodes = CreateNodes(grid, cellSize);

        horizontal = new Edge[grid.columns, grid.rows + 1];
        vertical = new Edge[grid.columns + 1, grid.rows];

        for (int y = 0; y <= grid.rows; y++)
            for (int x = 0; x < grid.columns; x++)
                horizontal[x, y] = CreateEdge(nodes[x, y], nodes[x + 1, y], Vector2.up, y > 0 && y < grid.rows);

        for (int y = 0; y < grid.rows; y++)
            for (int x = 0; x <= grid.columns; x++)
                vertical[x, y] = CreateEdge(nodes[x, y], nodes[x, y + 1], Vector2.right, x > 0 && x < grid.columns);
    }

    /// <summary>
    /// Contour de la pièce, dans le sens inverse des aiguilles d'une montre.
    /// inset : retire le liseré, pour obtenir la partie imprimée.
    /// </summary>
    public List<Vector2> GetOutline(int x, int y, bool inset)
    {
        List<Vector2> outline = new();

        Edge bottom = horizontal[x, y];
        Edge right = vertical[x + 1, y];
        Edge top = horizontal[x, y + 1];
        Edge left = vertical[x, y];

        AddSide(outline, bottom, false, true, left, true, right, false, inset);
        AddSide(outline, right, false, false, bottom, true, top, false, inset);
        AddSide(outline, top, true, false, right, false, left, true, inset);
        AddSide(outline, left, true, true, top, false, bottom, true, inset);

        return outline;
    }

    // inwardAlong : l'intérieur de la pièce est du côté de la normale de l'arête.
    private static void AddSide(List<Vector2> outline, Edge edge, bool reversed, bool inwardAlong,
        Edge previous, bool previousInwardAlong, Edge next, bool nextInwardAlong, bool inset)
    {
        int first = reversed ? Segments : 0;

        // Coin de départ, commun avec le côté précédent. Le coin d'arrivée est ajouté par le suivant.
        Vector2 corner = edge.Point(first);

        if (!inset)
        {
            outline.Add(corner);

            for (int i = 1; i < Segments; i++)
                outline.Add(edge.Point(reversed ? Segments - i : i));

            return;
        }

        // Aux coins, on prend la même épaisseur des deux côtés du coin.
        float previousInset = CornerInset(previous);
        float nextInset = CornerInset(next);

        outline.Add(corner
            + Inward(edge, inwardAlong) * CornerInset(edge)
            + Inward(previous, previousInwardAlong) * previousInset);

        float length = Vector2.Distance(edge.start, edge.end);
        float step = length / Segments;
        float[] border = inwardAlong ? edge.borderAlong : edge.borderAgainst;

        for (int i = 1; i < Segments; i++)
        {
            // Points déjà couverts par le liseré des côtés voisins.
            if (i * step < previousInset + step * 0.5f || length - i * step < nextInset + step * 0.5f)
                continue;

            int index = reversed ? Segments - i : i;
            outline.Add(edge.Point(index) + Inward(edge, inwardAlong) * border[index]);
        }
    }

    private static Vector2 Inward(Edge edge, bool inwardAlong) => inwardAlong ? edge.normal : -edge.normal;

    private static float CornerInset(Edge edge) => edge.borderAlong[0];

    private Vector2[,] CreateNodes(PuzzleGridData grid, Vector2 cellSize)
    {
        Vector2[,] nodes = new Vector2[grid.columns + 1, grid.rows + 1];

        for (int y = 0; y <= grid.rows; y++)
        {
            for (int x = 0; x <= grid.columns; x++)
            {
                // Un croisement au bord de la page ne glisse que le long de ce bord.
                float moveX = x > 0 && x < grid.columns ? RandomSigned() * amplitude * 0.6f : 0f;
                float moveY = y > 0 && y < grid.rows ? RandomSigned() * amplitude * 0.6f : 0f;

                nodes[x, y] = new Vector2(x * cellSize.x + moveX, y * cellSize.y + moveY);
            }
        }

        return nodes;
    }

    private Edge CreateEdge(Vector2 start, Vector2 end, Vector2 normal, bool torn)
    {
        Edge edge = new Edge { start = start, end = end, normal = normal, torn = torn };

        if (!torn)
            return edge;

        float waveSeed = RandomSeed();
        float toothSeed = RandomSeed();
        float alongSeed = RandomSeed();
        float againstSeed = RandomSeed();

        for (int i = 0; i <= Segments; i++)
        {
            float t = (float)i / Segments;

            // Nul aux extrémités, pour que les déchirures se rejoignent au croisement.
            float envelope = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) * 6f);

            float tear = Noise(waveSeed, t * 3f) * 0.8f      // grandes ondulations
                       + Noise(toothSeed, t * 15f) * 0.3f    // petites dents
                       + RandomSigned() * 0.06f;             // fibres du papier

            edge.offsets[i] = tear * amplitude * envelope;
            edge.borderAlong[i] = BorderAt(alongSeed, t, envelope);
            edge.borderAgainst[i] = BorderAt(againstSeed, t, envelope);
        }

        return edge;
    }

    private float BorderAt(float seed, float t, float envelope)
    {
        float variation = (Noise(seed, t * 7f) + 1f) * 0.5f + RandomSigned() * 0.12f;
        return borderWidth * Mathf.Lerp(0.4f, Mathf.Clamp(variation, 0.12f, 1f), envelope);
    }

    private static float Noise(float seed, float position)
    {
        return Mathf.Clamp(Mathf.PerlinNoise(seed + position, seed) * 2f - 1f, -1f, 1f);
    }

    private float RandomSeed() => (float)random.NextDouble() * 500f;

    private float RandomSigned() => (float)random.NextDouble() * 2f - 1f;

    /// <summary>Découpe un contour simple (sens inverse des aiguilles d'une montre) en triangles.</summary>
    public static ushort[] Triangulate(List<Vector2> points)
    {
        List<int> remaining = new();
        List<ushort> triangles = new();

        for (int i = 0; i < points.Count; i++)
            remaining.Add(i);

        int index = 0;
        int failures = 0;

        while (remaining.Count > 3 && failures < remaining.Count)
        {
            int count = remaining.Count;
            index %= count;

            int a = remaining[(index + count - 1) % count];
            int b = remaining[index];
            int c = remaining[(index + 1) % count];

            if (IsEar(points, remaining, a, b, c))
            {
                AddTriangle(triangles, a, b, c);
                remaining.RemoveAt(index);
                failures = 0;
            }
            else
            {
                failures++;
            }

            index++;
        }

        if (remaining.Count == 3)
            AddTriangle(triangles, remaining[0], remaining[1], remaining[2]);
        else
            Debug.LogWarning("Puzzle : contour déchiré impossible à découper, baisser la force de la déchirure.");

        return triangles.ToArray();
    }

    private static void AddTriangle(List<ushort> triangles, int a, int b, int c)
    {
        triangles.Add((ushort)a);
        triangles.Add((ushort)b);
        triangles.Add((ushort)c);
    }

    private static bool IsEar(List<Vector2> points, List<int> remaining, int a, int b, int c)
    {
        Vector2 pa = points[a];
        Vector2 pb = points[b];
        Vector2 pc = points[c];

        float area = Cross(pa, pb, pc);

        if (area < 0f)
            return false;

        // Points alignés (bords droits de la page) : triangle plat, sans effet à l'écran.
        if (area < 0.0001f)
            return true;

        foreach (int i in remaining)
        {
            if (i == a || i == b || i == c)
                continue;

            Vector2 p = points[i];

            if (Cross(pa, pb, p) >= 0f && Cross(pb, pc, p) >= 0f && Cross(pc, pa, p) >= 0f)
                return false;
        }

        return true;
    }

    private static float Cross(Vector2 a, Vector2 b, Vector2 c)
    {
        return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}
