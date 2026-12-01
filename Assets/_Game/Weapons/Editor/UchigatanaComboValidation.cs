using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>用實際玩家與打刀 Prefab 驗證普攻、大招素材、命中及外觀還原。</summary>
public static class UchigatanaComboValidation
{
    const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [MenuItem("BossGame/B Weapons/驗證打刀連擊與大招")]
    public static void Run()
    {
        GameObject player = null;
        GameObject target = null;
        UchigatanaComboAttack combo = null;
        try
        {
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/Player.prefab");
            var weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Weapons/Prefabs/Uchigatana.prefab");
            Require(playerPrefab != null && weaponPrefab != null, "玩家或打刀 Prefab 不存在");
            player = UnityEngine.Object.Instantiate(playerPrefab);
            player.transform.position = new Vector3(10000f, 10000f, 0f);
            var mount = player.transform.Find("WeaponMount");
            Require(mount != null, "玩家缺少 WeaponMount");
            var weapon = UnityEngine.Object.Instantiate(weaponPrefab, mount);
            var equipped = weapon.GetComponent<EquippedWeapon>();
            Require(equipped != null, "打刀缺少 EquippedWeapon");
            if (!Application.isPlaying) Invoke(equipped, "Awake");
            combo = weapon.GetComponent<UchigatanaComboAttack>();
            Require(combo != null, "實際裝備流程未建立打刀連擊元件");
            if (!Application.isPlaying) Invoke(combo, "OnEnable");
            Invoke(combo, "Start");
            var frames = (Sprite[][])Field(combo, "frames").GetValue(combo);
            for (int a = 0; a < 5; a++)
            {
                Require(frames[a] != null && frames[a].Length == 8, "連擊缺少影格");
                foreach (var sprite in frames[a])
                    Require(sprite != null && sprite.rect.size == new Vector2(512, 512), "影格尺寸錯誤");
            }

            target = new GameObject("Combo Validation Target");
            target.transform.position = player.transform.position + new Vector3(.65f, .05f, 0f);
            var receiver = target.AddComponent<UchigatanaComboValidationTarget>();
            target.AddComponent<BoxCollider2D>().size = new Vector2(.3f, .3f);
            target.AddComponent<BoxCollider2D>().size = new Vector2(.2f, .2f);
            Physics2D.SyncTransforms();

            var visual = player.GetComponent<PlayerAnimator>().visual;
            bool originalHidden = visual.forceRenderingOff;
            Invoke(combo, "BeginAttack");
            Require(combo.IsAttacking && visual.forceRenderingOff, "開始攻擊未隱藏角色原圖");
            Field(combo, "frame").SetValue(combo, 3);
            Invoke(combo, "EnterFrame");
            Invoke(combo, "DealDamage");
            Require(receiver.hits == 1, "同一段對多碰撞框目標重複命中");
            Require(Mathf.Approximately(receiver.totalDamage, combo.tuning.damage), "第一段傷害錯誤");
            Invoke(combo, "StopAttack");
            Require(!combo.IsAttacking && visual.forceRenderingOff == originalHidden, "停止攻擊未還原外觀");
            Require(player.GetComponent<PlayerController>().CanMove, "停止攻擊未釋放移動");

            for (int a = 0; a < 5; a++)
            {
                Invoke(combo, "BeginAttack");
                Field(combo, "stage").SetValue(combo, a);
                Field(combo, "frame").SetValue(combo, 3);
                Invoke(combo, "EnterFrame");
                Require(receiver.hits == a + 2, "各段無法獨立命中");
                combo.enabled = false;
                if (!Application.isPlaying) Invoke(combo, "OnDisable");
                Require(!combo.IsAttacking && visual.forceRenderingOff == originalHidden, "停用元件後仍殘留外觀鎖");
                combo.enabled = true;
                if (!Application.isPlaying) Invoke(combo, "OnEnable");
            }
            ValidateUltimate(combo, receiver, visual, originalHidden);
            Debug.Log("UCHIGATANA_COMBO_VALIDATION_OK：普攻五段、四連斬、刀光縮放與朝向、蓄力消耗及外觀還原通過。");
        }
        finally
        {
            if (!Application.isPlaying && combo != null)
            {
                Invoke(combo, "OnDisable");
                Invoke(combo, "OnDestroy");
            }
            if (target != null) UnityEngine.Object.DestroyImmediate(target);
            if (player != null) UnityEngine.Object.DestroyImmediate(player);
        }
    }

    static void ValidateUltimate(UchigatanaComboAttack combo, UchigatanaComboValidationTarget target,
        SpriteRenderer visual, bool originalHidden)
    {
        Require(combo.tuning.ultimateEffectScale.x > combo.tuning.effectScale.x &&
            combo.tuning.ultimateEffectScale.y > combo.tuning.effectScale.y, "打刀 Prefab 的大招刀光倍率應大於普攻");
        var poses = ((Sprite[][])Field(combo, "frames").GetValue(combo))[5];
        var effects = ((Sprite[][])Field(combo, "effects").GetValue(combo))[5];
        Require(poses != null && poses.Length == 36 && effects != null && effects.Length == 32, "大招缺少影格");
        foreach (var sprite in poses)
            Require(sprite != null && sprite.rect.size == new Vector2(512, 512), "大招角色格尺寸錯誤");
        foreach (var sprite in effects)
            Require(sprite != null && sprite.rect.size == new Vector2(512, 512), "大招刀光格尺寸錯誤");
        Require(poses[0].rect.position == new Vector2(0f, 1536f) &&
            effects[8].rect.position == new Vector2(0f, 1024f), "大招圖集切格順序錯誤");

        var charge = Field(combo, "ultimateCharge");
        charge.SetValue(combo, 0f);
        Require(!(bool)Invoke(combo, "TryBeginUltimate") && !combo.IsAttacking, "未蓄滿仍能施放大招");
        charge.SetValue(combo, combo.tuning.ultimateChargeRequired);
        Require((bool)Invoke(combo, "TryBeginUltimate") && combo.IsAttacking &&
            Mathf.Approximately((float)charge.GetValue(combo), 0f) &&
            Mathf.Approximately(GameEvents.UltimateCharge.Current, 0f), "大招未開始或未正確消耗蓄力");
        int hitsBefore = target.hits;
        float damageBefore = target.totalDamage;
        int expectedHits = 0;
        float expectedMultiplier = 0f;
        int[] hitFrames = { 5, 11, 17, 24 };
        float[] hitMultipliers = { 1.5f, 1.5f, 2f, 2.5f };
        float tick = (1f / 40f) / Mathf.Max(.1f, combo.tuning.playbackSpeed);
        var effect = (SpriteRenderer)Field(combo, "effect").GetValue(combo);
        var pose = ((SpriteRenderer)Field(combo, "pose").GetValue(combo)).transform;
        Invoke(combo, "LateUpdate");
        Require(effect.transform.localScale == Vector3.Scale(pose.localScale,
            new Vector3(combo.tuning.ultimateEffectScale.x, combo.tuning.ultimateEffectScale.y, 1f)) &&
            Mathf.Approximately(effect.transform.localPosition.x - pose.localPosition.x,
                combo.tuning.ultimateEffectForwardOffset) && effect.transform.position.x > pose.position.x,
            "大招刀光縮放或向右偏移錯誤");
        Vector3 playerScale = pose.parent.localScale;
        pose.parent.localScale = new Vector3(-playerScale.x, playerScale.y, playerScale.z);
        bool effectMirrored = effect.transform.position.x < pose.position.x;
        pose.parent.localScale = playerScale;
        Require(effectMirrored, "大招刀光向左時未翻轉偏移");

        combo.tuning.advanceScale = 0f;
        for (int frame = 1; frame < 36; frame++)
        {
            Invoke(combo, "AdvancePlayback", tick);
            Require(combo.IsAttacking && effect.enabled == (frame < 32), "大招提早結束或刀光顯示時點錯誤");
            if (expectedHits < hitFrames.Length && frame == hitFrames[expectedHits])
            {
                expectedMultiplier += hitMultipliers[expectedHits];
                expectedHits++;
            }
            Invoke(combo, "FixedUpdate");
            Require(target.hits == hitsBefore + expectedHits, "大招命中時點錯誤或同一斬重複命中");
            Require(Mathf.Approximately(target.totalDamage - damageBefore, combo.tuning.damage * expectedMultiplier),
                "大招傷害分配錯誤");
        }
        Require(expectedHits == 4 && Mathf.Approximately((float)charge.GetValue(combo), 0f), "大招命中次數或蓄力錯誤");
        Invoke(combo, "AdvancePlayback", tick);
        Require(!combo.IsAttacking && visual.forceRenderingOff == originalHidden && !effect.enabled &&
            visual.GetComponentInParent<PlayerController>().CanMove, "大招收招未還原角色、刀光或移動");
        Invoke(combo, "BeginAttack");
        Invoke(combo, "LateUpdate");
        Require(effect.transform.localPosition == pose.localPosition, "普攻沿用大招刀光偏移");
        Invoke(combo, "StopAttack");
    }

    static FieldInfo Field(object value, string name) => value.GetType().GetField(name, PrivateInstance);
    static object Invoke(object value, string name, params object[] args) =>
        value.GetType().GetMethod(name, PrivateInstance).Invoke(value, args);
    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

public sealed class UchigatanaComboValidationTarget : MonoBehaviour, IDamageable
{
    public int hits;
    public float totalDamage;
    public void TakeDamage(DamageInfo info)
    {
        hits++;
        totalDamage += info.amount;
    }
}
