using UnityEngine;
using UnityEngine.UI;

/// <summary>以四個頂點繪製漸層遮罩，不另外產生材質或貼圖。</summary>
// 這個 Unity 版本的 Graphic 不會自動加 CanvasRenderer；少了它網格不會被畫出來（大招條、漸層看不到）。
[RequireComponent(typeof(CanvasRenderer))]
public sealed class HudGradient : MaskableGraphic
{
    public Color startColor;
    public Color endColor;
    public bool horizontal;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        mesh.AddVert(new Vector3(r.xMin, r.yMin), horizontal ? startColor : endColor, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMin, r.yMax), startColor, Vector2.up);
        mesh.AddVert(new Vector3(r.xMax, r.yMax), horizontal ? endColor : startColor, Vector2.one);
        mesh.AddVert(new Vector3(r.xMax, r.yMin), endColor, Vector2.right);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(2, 3, 0);
    }
}
