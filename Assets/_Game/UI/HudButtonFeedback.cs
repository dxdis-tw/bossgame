using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>滑鼠與鍵盤／手把共用的焦點框；動畫使用不受暫停影響的時間。</summary>
public sealed class HudButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public CanvasGroup focus;
    Button button;
    bool hovered, selected;

    void Awake() => button = GetComponent<Button>();
    void Update()
    {
        float target = button.interactable && (hovered || selected) ? 1f : 0f;
        focus.alpha = Mathf.MoveTowards(focus.alpha, target, Time.unscaledDeltaTime * 8f);
    }
    void OnDisable() { hovered = selected = false; if (focus != null) focus.alpha = 0f; }
    public void OnPointerEnter(PointerEventData data) => hovered = true;
    public void OnPointerExit(PointerEventData data) => hovered = false;
    public void OnSelect(BaseEventData data) => selected = true;
    public void OnDeselect(BaseEventData data) => selected = false;
}
