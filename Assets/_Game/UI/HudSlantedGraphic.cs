using UnityEngine;
using UnityEngine.UI;

/// <summary>以 UI 網格繪製斜切邊緣，不需要額外圖片或材質。</summary>
// 這個 Unity 版本的 Graphic 不會自動加 CanvasRenderer；少了它網格不會被畫出來（大招條、漸層看不到）。
[RequireComponent(typeof(CanvasRenderer))]
public sealed class HudSlantedGraphic : MaskableGraphic
{
    public float slant = 4f;
    public bool sheen;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f) return;
        float cut = Mathf.Clamp(slant, 0f, rect.width * .45f);
        Color top = sheen ? Color.Lerp(color, Color.white, .16f) : color;
        Color bottom = sheen ? new Color(color.r * .74f, color.g * .74f, color.b * .74f, color.a) : color;
        mesh.AddVert(new Vector3(rect.xMin, rect.yMin), bottom, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMin + cut, rect.yMax), top, Vector2.up);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMax), top, Vector2.one);
        mesh.AddVert(new Vector3(rect.xMax - cut, rect.yMin), bottom, Vector2.right);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(2, 3, 0);
    }
}
