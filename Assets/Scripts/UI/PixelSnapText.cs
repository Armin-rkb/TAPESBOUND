using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Puts a text's letters on whole pixels of its canvas. Centred text of an odd width (or a text box at
/// a half pixel) starts between two pixels; with the font texture read pixel by pixel (PixelFonts) that
/// dropped or doubled columns of the letters ("Click or tap to start" lost bits of its C, i, p and s).
/// The whole text moves by less than half a pixel, its shape stays exactly the same.
/// PixelFonts adds this to every text in the game.
/// </summary>
[RequireComponent(typeof(Text))]
public class PixelSnapText : BaseMeshEffect
{
    /// <summary>
    /// How far to move something at a_position (in canvas pixels from the canvas corner) to land on a whole pixel.
    /// </summary>
    public static float SnapDelta(float a_position)
    {
        return Mathf.Floor(a_position + 0.5f) - a_position;
    }

    public override void ModifyMesh(VertexHelper a_vertices)
    {
        if (!IsActive() || a_vertices.currentVertCount == 0 || graphic == null || graphic.canvas == null)
        {
            return;
        }

        Canvas root = graphic.canvas.rootCanvas;
        // Name tags in the world sit on the world's pixel grid already (and move every frame).
        if (root.renderMode == RenderMode.WorldSpace)
        {
            return;
        }
        Snap(a_vertices, transform, root.transform as RectTransform);
    }

    /// <summary>
    /// Move the vertices of a text (a_text's local space) so the first lands on a whole pixel of a_canvas.
    /// </summary>
    public static void Snap(VertexHelper a_vertices, Transform a_text, RectTransform a_canvas)
    {
        if (a_vertices.currentVertCount == 0 || a_canvas == null)
        {
            return;
        }
        RectTransform rootRect = a_canvas;
        Transform transform = a_text;

        UIVertex vertex = default;
        a_vertices.PopulateUIVertex(ref vertex, 0);
        Vector3 inRoot = rootRect.InverseTransformPoint(transform.TransformPoint(vertex.position));
        float deltaX = SnapDelta(inRoot.x - rootRect.rect.xMin);
        float deltaY = SnapDelta(inRoot.y - rootRect.rect.yMin);
        if (Mathf.Abs(deltaX) < 0.001f && Mathf.Abs(deltaY) < 0.001f)
        {
            return;
        }

        Vector3 localDelta = transform.InverseTransformVector(rootRect.TransformVector(new Vector3(deltaX, deltaY, 0f)));
        for (int i = 0; i < a_vertices.currentVertCount; i++)
        {
            a_vertices.PopulateUIVertex(ref vertex, i);
            vertex.position += localDelta;
            a_vertices.SetUIVertex(vertex, i);
        }
    }
}
