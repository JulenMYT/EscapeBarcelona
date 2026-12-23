using UnityEngine;
using UnityEngine.UI;

/// <summary>Ombre en haut et en bas d'une molette, transparente au centre, pour lui donner du relief.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class WheelShade : MaskableGraphic
{
    [Tooltip("Part de la hauteur laissée claire au centre.")]
    [Range(0f, 1f)]
    [SerializeField] private float clearCenter = 0.3f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        float half = rect.height * 0.5f * clearCenter;
        float middle = rect.center.y;

        Color32 dark = color;
        Color clear = color;
        clear.a = 0f;

        AddRow(vh, rect, rect.yMin, dark);
        AddRow(vh, rect, middle - half, clear);
        AddRow(vh, rect, middle + half, clear);
        AddRow(vh, rect, rect.yMax, dark);

        for (int i = 0; i < 6; i += 2)
        {
            vh.AddTriangle(i, i + 2, i + 3);
            vh.AddTriangle(i, i + 3, i + 1);
        }
    }

    private static void AddRow(VertexHelper vh, Rect rect, float y, Color32 rowColor)
    {
        vh.AddVert(new Vector3(rect.xMin, y), rowColor, Vector2.zero);
        vh.AddVert(new Vector3(rect.xMax, y), rowColor, Vector2.zero);
    }
}
