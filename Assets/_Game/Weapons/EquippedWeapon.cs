using UnityEngine;

/// <summary>武器外觀與面向；攻擊功能可在同一個 Prefab 上擴充。</summary>
public sealed class EquippedWeapon : MonoBehaviour
{
    [Tooltip("顯示於選武器提示的名稱")]
    public string displayName;
    PlayerController player;
    Vector3 originalPosition, originalScale;

    void Awake()
    {
        player = GetComponentInParent<PlayerController>();
        originalPosition = transform.localPosition;
        originalScale = transform.localScale;
    }

    void LateUpdate()
    {
        if (player == null) return;
        int facing = player.FacingDirection;
        // WeaponMount 位於玩家右側；只移動自己的外觀，不修改玩家 Prefab。
        float correction = facing < 0 ? -2f * transform.parent.localPosition.x : 0f;
        transform.localPosition = new Vector3(originalPosition.x * facing + correction,
            originalPosition.y, originalPosition.z);
        transform.localScale = new Vector3(originalScale.x * facing, originalScale.y, originalScale.z);
    }
}
