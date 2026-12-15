using UnityEngine;
using UnityEngine.UI;

/// <summary>練習時的門牌、命中數與傷害。跟走廊 HUD 一起暫停和縮放。</summary>
internal sealed class PracticeRoomHud
{
    static readonly Color Gold = new Color32(224, 191, 130, 255);
    static readonly Color Paper = new Color32(244, 236, 213, 255);
    readonly Camera view;
    readonly RectTransform root;
    readonly Text entrance, requirement, title, stats, hint, damage, gate;
    readonly Image curtain;
    readonly Button fire, charge;
    readonly Text fireLabel, chargeLabel;
    int previousHits = -1;
    float previousDamage;

    public PracticeRoomHud(GameHud hud, Camera view, UnityEngine.Events.UnityAction toggleShooting,
                           UnityEngine.Events.UnityAction fillUltimate)
    {
        this.view = view;
        if (hud == null) return;
        var panel = hud.transform.Find("BossGame Canvas/HUD");
        if (panel == null) return;
        gate = panel.Find("Arena Gate Prompt")?.GetComponent<Text>();
        root = Stretch("Practice", panel);
        var body = hud.bodyFont != null ? hud.bodyFont : hud.displayFont;
        entrance = Label(root, "Training Gate", hud.displayFont, 26, new Color(.74f, .9f, 1f));
        entrance.text = "«  TRAINING ROOM";
        requirement = Label(root, "Weapon Required", body, 18, Paper);
        requirement.text = "EQUIP A WEAPON FIRST";
        title = Label(root, "Room Title", hud.displayFont, 34, Gold);
        title.text = "TRAINING ROOM";
        stats = Label(root, "Hit Summary", body, 24, Paper);
        hint = Label(root, "Practice Controls", body, 21, Paper);
        damage = Label(root, "Hit Damage", hud.displayFont, 38, Gold);
        var buttonFont = hud.titleOptionFont != null ? hud.titleOptionFont : body;
        fire = MakeButton(root, "Practice Fire", new Vector2(-252f, -77f), toggleShooting);
        fireLabel = Label(fire.transform, "Fire Label", buttonFont, 19, Paper);
        fireLabel.rectTransform.sizeDelta = fire.GetComponent<RectTransform>().sizeDelta;
        fire.gameObject.SetActive(false);
        // 一鍵充能放在射擊鍵正下方（右上角的暫停圖章在射擊鍵右邊，不會疊到）。
        charge = MakeButton(root, "Practice Charge", new Vector2(-252f, -139f), fillUltimate);
        chargeLabel = Label(charge.transform, "Charge Label", buttonFont, 19, Paper);
        chargeLabel.rectTransform.sizeDelta = charge.GetComponent<RectTransform>().sizeDelta;
        charge.gameObject.SetActive(false);
        curtain = Stretch("Door Fade", root).gameObject.AddComponent<Image>();
        curtain.raycastTarget = false;
        curtain.enabled = false;
        root.gameObject.SetActive(false);
    }

    public void Refresh(bool inside, bool armed, PracticeTurret turret, float fade)
    {
        if (root == null) return;
        if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        curtain.enabled = fade > 0f;
        if (curtain.enabled) curtain.color = new Color(.03f, .045f, .04f, fade);

        entrance.enabled = !inside;
        requirement.enabled = !inside && !armed;
        title.enabled = stats.enabled = hint.enabled = inside;
        fire.gameObject.SetActive(inside);
        fire.interactable = fade <= 0f;
        charge.gameObject.SetActive(inside);
        damage.enabled = inside && turret.Hits > 0 && turret.HitAge < .75f;
        if (!inside)
        {
            Vector2 door = new Vector2(root.rect.xMin + 172f, 92f);
            entrance.rectTransform.anchoredPosition = door;
            requirement.rectTransform.anchoredPosition = door + Vector2.down * 30f;
            previousHits = -1;
            return;
        }

        // GameHud 每格在 Update 依走廊狀態重畫右門。房內只借用它的箭頭，右門通往武器台。
        if (gate != null) gate.text = "THE ARMORY";
        fireLabel.text = turret.IsShooting ? "STOP FIRE    [ F / △ ]" : "START FIRE    [ F / △ ]";
        fireLabel.color = turret.IsShooting ? Gold : Paper;
        title.rectTransform.anchoredPosition = new Vector2(0f, root.rect.yMax - 80f);
        stats.rectTransform.anchoredPosition = new Vector2(0f, root.rect.yMax - 119f);
        hint.rectTransform.anchoredPosition = new Vector2(0f, root.rect.yMin + 51f);
        var meter = GameEvents.UltimateCharge;
        bool full = meter.Maximum > 0f && meter.Current >= meter.Maximum;
        // 滿了就不能再按，字變金色提醒可以放大招。
        charge.interactable = fade <= 0f && !full;
        chargeLabel.text = full ? "SUPER READY" : "CHARGE SUPER    [ U / L2 ]";
        chargeLabel.color = full ? Gold : Paper;
        hint.text = full
            ? "SUPER READY      [ R / R2 ]   CAST ON THE GROUND"
            : "[ LMB / R1 ]   ATTACK TO CHARGE      [ R / R2 ]   SUPER";

        if (previousHits != turret.Hits || previousDamage != turret.Damage)
        {
            previousHits = turret.Hits;
            previousDamage = turret.Damage;
            stats.text = turret.Hits == 0 ? "HIT THE TURRET"
                : $"{turret.Hits}  {(turret.Hits == 1 ? "HIT" : "HITS")}        {turret.Damage:0.#}  DAMAGE";
            damage.text = turret.LastHit.ToString("0.#");
        }
        if (!damage.enabled) return;
        float t = turret.HitAge / .75f;
        Vector3 world = turret.LabelAnchor + Vector3.up * (.65f * t);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, view.WorldToScreenPoint(world), null, out var point);
        damage.rectTransform.anchoredPosition = point;
        damage.color = new Color(Gold.r, Gold.g, Gold.b, 1f - t * t);
    }

    /// <summary>滑鼠是不是點在房裡的按鈕上（點按鈕時不要順便揮刀、拉弓）。</summary>
    public bool OverButton(Vector2 position) => Over(fire, position) || Over(charge, position);

    static bool Over(Button button, Vector2 position) =>
        button != null && button.isActiveAndEnabled &&
        RectTransformUtility.RectangleContainsScreenPoint((RectTransform)button.transform, position);

    static Button MakeButton(Transform parent, string name, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.sizeDelta = new Vector2(244f, 52f);
        rect.anchoredPosition = position;
        var background = rect.gameObject.AddComponent<Image>();
        var border = rect.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(Gold.r, Gold.g, Gold.b, .8f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.normalColor = new Color32(22, 34, 38, 235);
        colors.highlightedColor = new Color32(50, 69, 68, 255);
        colors.pressedColor = new Color32(13, 22, 25, 255);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color32(22, 34, 38, 150);   // 大招條滿了：底色淡一點
        button.colors = colors;
        button.onClick.AddListener(onClick);
        return button;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static Text Label(Transform parent, string name, Font font, int size, Color color)
    {
        var label = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
        label.transform.SetParent(parent, false);
        label.rectTransform.sizeDelta = new Vector2(740f, 55f);
        label.font = font;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.color = color;
        label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1f, -2f);
        return label;
    }

    public void Dispose()
    {
        if (root != null) Object.Destroy(root.gameObject);
    }
}
