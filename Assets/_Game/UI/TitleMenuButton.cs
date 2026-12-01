using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class TitleMenuButton : Button
{
    public RawImage selectionMark;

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
