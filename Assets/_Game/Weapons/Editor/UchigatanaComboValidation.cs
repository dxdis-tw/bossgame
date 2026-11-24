using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>用實際玩家與打刀 Prefab 驗證素材、單段去重及外觀還原。</summary>
public static class UchigatanaComboValidation
{
    const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [MenuItem("BossGame/B Weapons/驗證打刀五段連擊")]
    public static void Run()
    {
        GameObject player = null;
        GameObject target = null;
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
            var combo = weapon.GetComponent<UchigatanaComboAttack>();
            if (combo == null) combo = weapon.AddComponent<UchigatanaComboAttack>();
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
                Require(!combo.IsAttacking && visual.forceRenderingOff == originalHidden, "停用元件後仍殘留外觀鎖");
                combo.enabled = true;
            }
            Debug.Log("UCHIGATANA_COMBO_VALIDATION_OK：40 格素材、五段傷害、多碰撞框去重、停用與移動還原通過。");
        }
        finally
        {
            if (target != null) UnityEngine.Object.DestroyImmediate(target);
            if (player != null) UnityEngine.Object.DestroyImmediate(player);
        }
    }

    static FieldInfo Field(object value, string name) => value.GetType().GetField(name, PrivateInstance);
    static void Invoke(object value, string name) => value.GetType().GetMethod(name, PrivateInstance).Invoke(value, null);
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
