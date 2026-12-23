using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cadre d'interface dans le style de la Room 2 (Art nouveau) : contour en courbes, trait d'encre
/// irrégulier, bois doré, volutes. Tout est dessiné par Unity, sans aucune image.
/// Les points sont en unités du dessin (origine en haut à gauche, y vers le bas). La moitié gauche
/// reste collée au bord gauche et la moitié droite au bord droit : seul le milieu s'étire.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class OrganicFrame : MaskableGraphic
{
    [Serializable]
    public class Vine
    {
        public Vector2[] points;
        [Tooltip("Demi-largeur au début et à la fin.")]
        public Vector2 width = new(1.2f, 4.5f);
    }

    [SerializeField] private Vector2 designSize = new(1720f, 300f);

    [Header("Contour")]
    [SerializeField] private Vector2[] outline;
    [Tooltip("Épaisseur du bois à gauche et à droite.")]
    [SerializeField] private Vector2 frameThickness = new(15f, 20f);
    [SerializeField] private float inkWidth = 3f;
    [SerializeField] private Vine[] vines;

    [Header("Panneau de velours (optionnel)")]
    [Tooltip("Courbe de séparation, de haut en bas : le velours est à sa droite. Vide = pas de velours.")]
    [SerializeField] private Vine divider;
    [SerializeField] private Color velvetTop = new(0.96f, 0.38f, 0.11f);
    [SerializeField] private Color velvetBottom = new(0.66f, 0.12f, 0.04f);

    [Header("Couleurs")]
    [SerializeField] private Color fillTop = new(0.97f, 0.92f, 0.8f);
    [SerializeField] private Color fillBottom = new(0.95f, 0.84f, 0.64f);
    [SerializeField] private Color woodDark = new(0.48f, 0.25f, 0.07f);
    [SerializeField] private Color woodLight = new(0.88f, 0.6f, 0.2f);
    [SerializeField] private Color highlight = new(1f, 0.83f, 0.47f);
    [SerializeField] private Color ink = new(0.09f, 0.07f, 0.05f);

    // Bord adouci des traits : évite l'effet d'escalier.
    private const float Feather = 1f;
    private const float SampleSpacing = 5f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (outline == null || outline.Length < 3)
            return;

        List<Vector2> outer = Sample(outline, true);
        List<Vector2> middle = Inset(outer, p => Thickness(p) * 0.5f);
        List<Vector2> inner = Inset(outer, Thickness);

        // Les remplissages s'arrêtent au milieu du bois, qui est dessiné par-dessus.
        DrawFill(vh, middle);

        if (divider != null && divider.points != null && divider.points.Length > 1)
        {
            DrawVelvet(vh, middle);
            DrawVine(vh, divider);
        }

        DrawStroke(vh, middle, true, (p, t) => Thickness(p) * 0.5f, Wood);
        DrawStroke(vh, Inset(outer, p => Thickness(p) * 0.32f), true, (p, t) => Thickness(p) * 0.09f, _ => highlight);
        DrawStroke(vh, inner, true, (p, t) => inkWidth * 0.6f * InkPressure(p), _ => ink);
        DrawStroke(vh, outer, true, (p, t) => inkWidth * InkPressure(p), _ => ink);

        if (vines == null)
            return;

        foreach (Vine vine in vines)
        {
            if (vine.points != null && vine.points.Length > 1)
                DrawVine(vh, vine);
        }
    }

    // ───────────────────────── Matières ─────────────────────────

    private float Thickness(Vector2 p) =>
        Mathf.Lerp(frameThickness.x, frameThickness.y, Mathf.SmoothStep(0f, 1f, p.x / Mathf.Max(1f, rectTransform.rect.width)));

    // Le trait est plus ou moins appuyé, comme à la plume.
    private static float InkPressure(Vector2 p) => 0.65f + 0.7f * Noise(p, 0.02f, 7f);

    private Color Wood(Vector2 p) => Color.Lerp(woodDark, woodLight, Noise(p, 0.03f, 5f) * 1.5f - 0.15f);

    // Dégradé troublé par du bruit, comme une aquarelle.
    private static Color Wash(Color top, Color bottom, float height, Vector2 p)
    {
        float noise = Noise(p, 0.009f, 11f) * 0.65f + Noise(p, 0.03f, 21f) * 0.35f;
        return Color.Lerp(top, bottom, height * 0.7f + noise * 0.8f - 0.25f);
    }

    private static float Noise(Vector2 p, float frequency, float offset) =>
        Mathf.PerlinNoise(p.x * frequency + offset, p.y * frequency + offset * 1.7f);

    // ───────────────────────── Remplissages ─────────────────────────

    private void DrawFill(VertexHelper vh, List<Vector2> shape)
    {
        const int columns = 110;
        const int rows = 7;

        float minX = float.MaxValue, maxX = float.MinValue;

        foreach (Vector2 p in shape)
        {
            minX = Mathf.Min(minX, p.x);
            maxX = Mathf.Max(maxX, p.x);
        }

        int first = vh.currentVertCount;

        for (int i = 0; i <= columns; i++)
        {
            // Colonnes plus serrées aux deux bouts, là où le contour tourne vite.
            float x = Mathf.Lerp(minX + 0.05f, maxX - 0.05f, 0.5f - 0.5f * Mathf.Cos(Mathf.PI * i / columns));
            Vector2 range = Crossings(shape, x, 0, float.MinValue);

            for (int j = 0; j <= rows; j++)
            {
                float t = j / (float)rows;
                Vector2 p = new(x, Mathf.Lerp(range.x, range.y, t));
                AddVertex(vh, p, Wash(fillTop, fillBottom, t, p));
            }
        }

        AddGridTriangles(vh, first, columns, rows);
    }

    private void DrawVelvet(VertexHelper vh, List<Vector2> shape)
    {
        const int topRows = 14;
        const int cells = 7;

        List<Vector2> edge = Sample(divider.points, false);
        float top = float.MaxValue;
        float bottom = edge[^1].y;

        foreach (Vector2 p in shape)
        {
            if (p.x > edge[0].x)
                top = Mathf.Min(top, p.y);
        }

        int first = vh.currentVertCount;
        int rows = 0;

        void AddRow(float left, float right, float y)
        {
            for (int i = 0; i <= cells; i++)
            {
                Vector2 p = new(Mathf.Lerp(left, right, i / (float)cells), y);
                AddVertex(vh, p, Wash(velvetTop, velvetBottom, Mathf.InverseLerp(top, bottom, y), p));
            }

            rows++;
        }

        // Au-dessus de la courbe de séparation, puis à sa droite.
        for (int i = 0; i < topRows; i++)
        {
            float y = Mathf.Lerp(top + 0.05f, edge[0].y, i / (float)topRows);
            Vector2 range = Crossings(shape, y, 1, edge[0].x);
            AddRow(range.x, range.y, y);
        }

        foreach (Vector2 p in edge)
            AddRow(p.x, Crossings(shape, p.y, 1, edge[0].x).y, p.y);

        AddGridTriangles(vh, first, rows - 1, cells);
    }

    /// <summary>
    /// Première et dernière intersection du contour avec une ligne. axis 0 : ligne verticale en x = value,
    /// axis 1 : ligne horizontale en y = value. Les points avant « minimum » sont ignorés.
    /// </summary>
    private static Vector2 Crossings(List<Vector2> shape, float value, int axis, float minimum)
    {
        int other = 1 - axis;
        float min = float.MaxValue, max = float.MinValue;

        for (int i = 0; i < shape.Count; i++)
        {
            Vector2 a = shape[i];
            Vector2 b = shape[(i + 1) % shape.Count];

            if (a[axis] <= value == b[axis] <= value)
                continue;

            float crossing = Mathf.Lerp(a[other], b[other], (value - a[axis]) / (b[axis] - a[axis]));

            if (crossing < minimum)
                continue;

            min = Mathf.Min(min, crossing);
            max = Mathf.Max(max, crossing);
        }

        return min > max ? new Vector2(minimum, minimum) : new Vector2(min, max);
    }

    // ───────────────────────── Traits ─────────────────────────

    private void DrawVine(VertexHelper vh, Vine vine)
    {
        List<Vector2> path = Sample(vine.points, false);

        // Naît en pointe, gonfle, puis s'affine un peu.
        float Width(float t) => Mathf.Lerp(vine.width.x, vine.width.y, t)
                                * (0.75f + 0.5f * Mathf.Sin(Mathf.Min(1f, t * 1.15f) * Mathf.PI))
                                * Mathf.Clamp01(t * 5f);

        DrawStroke(vh, path, false, (p, t) => Width(t) + inkWidth * 0.75f * InkPressure(p) * Mathf.Clamp01(t * 5f), _ => ink);
        DrawStroke(vh, path, false, (p, t) => Width(t), Wood);

        for (int i = 0; i < path.Count; i++)
            path[i] += new Vector2(-0.8f, -1.2f);

        DrawStroke(vh, path, false, (p, t) => Width(t) * 0.35f, _ => highlight);
    }

    private void DrawStroke(VertexHelper vh, List<Vector2> path, bool closed, Func<Vector2, float, float> halfWidth, Func<Vector2, Color> colorAt)
    {
        int first = vh.currentVertCount;
        int count = closed ? path.Count + 1 : path.Count;

        for (int i = 0; i < count; i++)
        {
            Vector2 p = path[i % path.Count];
            Vector2 normal = Normal(path, i % path.Count, closed);
            float width = halfWidth(p, i / (float)(count - 1));
            float core = Mathf.Max(0f, width - Feather * 0.5f);

            Color solid = colorAt(p);
            Color clear = solid;
            clear.a = 0f;

            AddVertex(vh, p - normal * (width + Feather * 0.5f), clear);
            AddVertex(vh, p - normal * core, solid);
            AddVertex(vh, p + normal * core, solid);
            AddVertex(vh, p + normal * (width + Feather * 0.5f), clear);
        }

        AddGridTriangles(vh, first, count - 1, 3);
    }

    // ───────────────────────── Géométrie ─────────────────────────

    /// <summary>Courbe lisse (Catmull-Rom) qui passe par tous les points.</summary>
    private List<Vector2> Sample(Vector2[] points, bool closed)
    {
        List<Vector2> result = new();
        int count = points.Length;
        int segments = closed ? count : count - 1;

        Vector2 At(int i) => ToRect(points[closed ? (i + count) % count : Mathf.Clamp(i, 0, count - 1)]);

        for (int i = 0; i < segments; i++)
        {
            Vector2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);

            float t1 = Knot(a, b);
            float t2 = t1 + Knot(b, c);
            float t3 = t2 + Knot(c, d);
            int steps = Mathf.Max(4, Mathf.CeilToInt((c - b).magnitude / SampleSpacing));

            for (int j = 0; j < steps; j++)
            {
                float t = Mathf.Lerp(t1, t2, j / (float)steps);
                Vector2 ab = Vector2.LerpUnclamped(a, b, t / t1);
                Vector2 bc = Vector2.LerpUnclamped(b, c, (t - t1) / (t2 - t1));
                Vector2 cd = Vector2.LerpUnclamped(c, d, (t - t2) / (t3 - t2));
                Vector2 abc = Vector2.LerpUnclamped(ab, bc, t / t2);
                Vector2 bcd = Vector2.LerpUnclamped(bc, cd, (t - t1) / (t3 - t1));
                result.Add(Vector2.LerpUnclamped(abc, bcd, (t - t1) / (t2 - t1)));
            }
        }

        if (!closed)
            result.Add(At(count - 1));

        return result;
    }

    private static float Knot(Vector2 a, Vector2 b) => Mathf.Max(0.01f, Mathf.Sqrt((b - a).magnitude));

    private Vector2 ToRect(Vector2 p)
    {
        Rect rect = rectTransform.rect;
        return new Vector2(
            p.x > designSize.x * 0.5f ? p.x + rect.width - designSize.x : p.x,
            p.y * rect.height / designSize.y);
    }

    /// <summary>Contour rentré vers l'intérieur. Les points doivent tourner dans le sens horaire à l'écran.</summary>
    private static List<Vector2> Inset(List<Vector2> path, Func<Vector2, float> distance)
    {
        List<Vector2> result = new(path.Count);

        for (int i = 0; i < path.Count; i++)
            result.Add(path[i] + Normal(path, i, true) * distance(path[i]));

        return result;
    }

    private static Vector2 Normal(List<Vector2> path, int i, bool closed)
    {
        int count = path.Count;
        Vector2 previous = closed ? path[(i - 1 + count) % count] : path[Mathf.Max(0, i - 1)];
        Vector2 next = closed ? path[(i + 1) % count] : path[Mathf.Min(count - 1, i + 1)];
        Vector2 tangent = (next - previous).normalized;
        return new Vector2(-tangent.y, tangent.x);
    }

    private void AddVertex(VertexHelper vh, Vector2 p, Color vertexColor)
    {
        Rect rect = rectTransform.rect;
        vh.AddVert(new Vector3(rect.xMin + p.x, rect.yMax - p.y), vertexColor * color, Vector2.zero);
    }

    // Grille de (columns + 1) × (rows + 1) sommets, ajoutés colonne par colonne.
    private static void AddGridTriangles(VertexHelper vh, int first, int columns, int rows)
    {
        for (int i = 0; i < columns; i++)
        {
            for (int j = 0; j < rows; j++)
            {
                int a = first + i * (rows + 1) + j;
                int b = a + rows + 1;
                vh.AddTriangle(a, b, b + 1);
                vh.AddTriangle(a, b + 1, a + 1);
            }
        }
    }
}
