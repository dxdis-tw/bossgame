using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class TitleMenuButton : Button
{
    public RawImage selectionMark;

    /// <summary>左右鍵（12-04 A 加，標題畫面「難度」那一列用）：+1 = 右、-1 = 左。其他列是 null，照原本的上下導覽</summary>
    public System.Action<int> onHorizontal;

    public override void OnMove(AxisEventData eventData)
    {
        if (onHorizontal != null && (eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right))
        {
            onHorizontal(eventData.moveDir == MoveDirection.Right ? 1 : -1);
            eventData.Use();
            return;
        }
        base.OnMove(eventData);
    }

    public override void OnPointerEnter(PointerEventData data)
    {
        base.OnPointerEnter(data);
        if (IsInteractable()) Select();
    }

    public override void OnSelect(BaseEventData data)
    {
        base.OnSelect(data);
        if (selectionMark != null) selectionMark.enabled = true;
    }

    public override void OnDeselect(BaseEventData data)
    {
        base.OnDeselect(data);
        if (selectionMark != null) selectionMark.enabled = false;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (selectionMark != null) selectionMark.enabled = false;
    }
}
