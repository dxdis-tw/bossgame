using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>走廊中的三個武器展示台，透過既有流程保存 Prefab 選擇。</summary>
public sealed class CorridorWeaponSelection : MonoBehaviour
{
    const int LongswordSlot = 1;
    const float LongswordStandWidthScale = 1.35f;

    [Tooltip("順序為打刀、長劍、弓；必須是專案內的 Prefab")]
    public GameObject[] weaponPrefabs;
    [Tooltip("展示用圖片，順序與武器相同")]
    public Sprite[] displaySprites;
    [Tooltip("距離武器台多近可選取")]
    public float selectionDistance = 1.8f;
    GameFlowController flow;
    PlayerController player;
    Transform[] slots;
    GameObject preview;
    int nearest = -1;
    readonly string[] names = { "UCHIGATANA", "LONGSWORD", "BOW" };

    void Start()
    {
        flow = FindAnyObjectByType<GameFlowController>();
        if (flow == null || flow.ActiveStage == null) { enabled = false; return; }
        player = flow.ActiveStage.GetComponentInChildren<PlayerController>();
        slots = new Transform[3];
        for (int i = 0; i < slots.Length; i++)
        {
            foreach (var candidate in flow.ActiveStage.GetComponentsInChildren<Transform>(true))
                if (candidate.name == "WeaponSlot" + (i + 1)) { slots[i] = candidate; break; }
            if (slots[i] == null) continue;
            var display = new GameObject("Weapon Display " + names[i]);
            display.transform.SetParent(transform, false);
            display.transform.position = slots[i].position + Vector3.up * .7f;
            var prefab = weaponPrefabs != null && i < weaponPrefabs.Length ? weaponPrefabs[i] : null;
            var visual = prefab != null ? prefab.transform.Find("Visual") : null;
            var source = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
            if (source != null)
            {
                display.transform.localScale = prefab.transform.localScale;
                var artwork = new GameObject("Visual");
                artwork.transform.SetParent(display.transform, false);
                artwork.transform.localRotation = visual.localRotation;
                artwork.transform.localScale = visual.localScale;
                var renderer = artwork.AddComponent<SpriteRenderer>();
                renderer.sprite = source.sprite;
                renderer.sharedMaterial = source.sharedMaterial;
                renderer.color = source.color;
                renderer.flipX = source.flipX;
                renderer.flipY = source.flipY;
                renderer.sortingOrder = 15;
            }
            else
            {
                var renderer = display.AddComponent<SpriteRenderer>();
                renderer.sprite = displaySprites != null && i < displaySprites.Length ? displaySprites[i] : null;
                renderer.sortingOrder = 15;
                if (renderer.sprite != null)
                    display.transform.localScale = Vector3.one * (1.7f / renderer.sprite.bounds.size.y);
            }

            // 長劍放在石牆前時輪廓較細，只在展示台補足橫向寬度。
            if (i == LongswordSlot)
            {
                var scale = display.transform.localScale;
                scale.x *= LongswordStandWidthScale;
                display.transform.localScale = scale;
            }
        }
    }

    void Update()
    {
        nearest = -1;
        if (flow == null || flow.State != GameFlowState.Corridor || player == null || slots == null) return;
        float distance = selectionDistance;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            var delta = player.transform.position - slots[i].position;
            float candidate = Mathf.Abs(delta.x);
            if (Mathf.Abs(delta.y) < 2.5f && candidate < distance) { nearest = i; distance = candidate; }
        }
        if (nearest >= 0 && ((Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame))) Select(nearest);
    }

    void Select(int index)
    {
        if (weaponPrefabs == null || index >= weaponPrefabs.Length || weaponPrefabs[index] == null) return;
        Transform mount = null;
        foreach (var child in player.GetComponentsInChildren<Transform>(true))
            if (child.name == "WeaponMount") { mount = child; break; }
        if (mount == null) { Debug.LogWarning("玩家缺少 WeaponMount，無法預覽武器。", this); return; }
        flow.SelectWeapon(weaponPrefabs[index]);
        if (flow.SelectedWeaponPrefab != weaponPrefabs[index]) return;
        if (preview != null) { preview.SetActive(false); Destroy(preview); }
        preview = Instantiate(weaponPrefabs[index], mount, false);
    }

    void OnGUI()
    {
        if (flow == null || flow.State != GameFlowState.Corridor) return;
        var style = new GUIStyle(GUI.skin.box) { fontSize = Mathf.Max(14, Screen.height / 45), alignment = TextAnchor.MiddleCenter };
        string selected = "NONE";
        if (flow.SelectedWeaponPrefab != null)
        {
            var weapon = flow.SelectedWeaponPrefab.GetComponent<EquippedWeapon>();
            selected = weapon != null ? weapon.displayName : flow.SelectedWeaponPrefab.name;
        }
        string hint = nearest >= 0 ? "[F / △] EQUIP " + names[nearest] : "APPROACH A WEAPON STAND";
        GUI.Box(new Rect(Screen.width * .2f, Screen.height - 100, Screen.width * .6f, 72),
            hint + "\nEQUIPPED: " + selected, style);
    }
}

