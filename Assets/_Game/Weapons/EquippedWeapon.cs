using UnityEngine;

/// <summary>裝備在 WeaponMount 下的武器懸浮外觀。</summary>
public sealed class EquippedWeapon : MonoBehaviour
{
    [Tooltip("顯示於選武器提示的名稱")]
    public string displayName;

    [SerializeField, Min(0)] float distanceBehind = .85f;
    [SerializeField, Min(0)] float hoverHeight = .15f;
    [SerializeField, Min(.01f)] float followTime = .12f;
    [SerializeField, Min(0)] float bobAmplitude = .08f;
    [SerializeField, Min(0)] float bobFrequency = 1.2f;

    [SerializeField] bool useUchigatanaParryVisual;

    PlayerController player;
    Transform mount;
    Vector3 originalPosition, originalScale;
    Vector3 followPosition, followVelocity, previousPlayerPosition;
    float hoverTime;
    bool initialized;

    void Awake()
    {
        player = GetComponentInParent<PlayerController>();
        mount = transform.parent;
        originalPosition = transform.localPosition;
        originalScale = transform.localScale;
        if (useUchigatanaParryVisual && player != null) gameObject.AddComponent<UchigatanaParryVisual>();
    }

    void LateUpdate()
    {
        if (player == null || mount == null) return;

        int facing = player.FacingDirection;
        Vector3 playerPosition = player.transform.position;
        Vector3 target = mount.TransformPoint(originalPosition);
        target.x = playerPosition.x - facing * distanceBehind;
        target.y += hoverHeight;

        if (!initialized || (playerPosition - previousPlayerPosition).sqrMagnitude > 9f)
        {
            followPosition = target;
            followVelocity = Vector3.zero;
            initialized = true;
        }
        else if (Time.deltaTime > 0f)
        {
            followPosition = Vector3.SmoothDamp(followPosition, target, ref followVelocity, followTime);
            // 限制拖尾距離，衝刺時也不讓武器落後太遠。
            followPosition = target + Vector3.ClampMagnitude(followPosition - target, 1.8f);
        }

        previousPlayerPosition = playerPosition;
        hoverTime += Time.deltaTime;
        float bob = Mathf.Sin(hoverTime * bobFrequency * 2f * Mathf.PI) * bobAmplitude;
        transform.position = followPosition + Vector3.up * bob;
        transform.localScale = new Vector3(originalScale.x * facing, originalScale.y, originalScale.z);
    }
}
