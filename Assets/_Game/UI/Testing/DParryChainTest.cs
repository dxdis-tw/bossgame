using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// D 的試玩工具（12-01）：自動測「連續彈刀」。
/// 在玩家旁邊（往沒有牆、武器台擋住的那一邊）射 3 發可彈的黃色子彈（間隔 0.2 秒、速度 12，跟 Boss 的連射一樣），
/// 用虛擬滑鼠照幾種節奏按右鍵，Console 列出每種節奏彈掉幾發；最後確認亂按（沒子彈）還是會揮空硬直。
/// 從選單 BossGame → D 試玩 → 自動測連續彈刀 執行（會先到走廊，走廊沒有 Boss 干擾、也沒拿武器）。
/// 時間都用遊戲時間算，所以彈刀成功的頓幀不會讓節奏跑掉。
/// </summary>
public sealed class DParryChainTest : MonoBehaviour
{
    const string Tag = "[連續彈刀測試] ";
    const float BulletSpeed = 12f;
    const float BulletGap = 0.2f;
    const float MaxSpawnDistance = 4f;
    const float BulletHeight = .3f;   // 比玩家中心高一點，避開地上的武器台

    struct Case
    {
        public string name;
        public float[] presses;   // 相對第 1 發「打到玩家」的時間（秒），負的 = 子彈到之前
        public int expected;
    }

    static readonly Case[] Cases =
    {
        new Case { name = "每發子彈前按一下（第 2 下按在第 1 次窗口還沒結束時）", presses = new[] { -.06f, .12f, .32f }, expected = 3 },
        new Case { name = "子彈到之前先連按兩下，之後再按一下", presses = new[] { -.12f, -.04f, .30f }, expected = 3 },
        new Case { name = "一直狂按（每 0.1 秒一下）", presses = new[] { -.15f, -.05f, .05f, .15f, .25f, .35f, .45f }, expected = 3 },
        new Case { name = "只按一下（後兩發本來就彈不到）", presses = new[] { -.06f }, expected = 1 },
    };

    int parries, hits;
    float arrival;                   // 這一輪第 1 發預計打到玩家的時間（Time.time）
    readonly List<string> timeline = new List<string>();
    Mouse mouse;

    public static void Run()
    {
        if (FindAnyObjectByType<DParryChainTest>() != null) { Debug.LogWarning(Tag + "已經在測了"); return; }
        new GameObject("D Parry Chain Test").AddComponent<DParryChainTest>();
    }

    IEnumerator Start()
    {
        bool oldRunInBackground = Application.runInBackground;
        Application.runInBackground = true;
        GameEvents.PlayerParried += CountParry;
        GameEvents.PlayerHealthChanged += CountHit;
        mouse = InputSystem.AddDevice<Mouse>("DParryChainTestMouse");
        try
        {
            Debug.Log(Tag + "1.5 秒後開始（先點一下 Game 畫面讓它收到按鍵）");
            yield return new WaitForSecondsRealtime(1.5f);

            var player = GameObject.FindGameObjectWithTag("Player");
            var parry = player != null ? player.GetComponent<PlayerParry>() : null;
            var health = player != null ? player.GetComponent<PlayerHealth>() : null;
            var controller = player != null ? player.GetComponent<PlayerController>() : null;
            if (parry == null || health == null || controller == null) { Debug.LogWarning(Tag + "找不到玩家"); yield break; }
            if (!parry.AllowParry) { Debug.LogWarning(Tag + "現在不能彈刀（拿著弓？）"); yield break; }

            // 找沒有東西擋住的方向（子彈碰到不是 Trigger 的碰撞框就會消失）
            float right = FreeDistance(player, Vector2.right), left = FreeDistance(player, Vector2.left);
            side = right >= left ? Vector2.right : Vector2.left;
            spawnDistance = Mathf.Min(MaxSpawnDistance, Mathf.Max(right, left) - .4f);
            if (spawnDistance < 1.2f) { Debug.LogWarning(Tag + "玩家旁邊太擠，往走廊中間走一點再測"); yield break; }
            float travel = ArrivalTime(player);
            Debug.Log(Tag + $"彈刀窗口 {parry.parryWindow} 秒、揮空硬直 {parry.whiffStunDuration} 秒、" +
                      $"連續彈刀 {(parry.chainAfterSuccess ? "開" : "關")}、提早按容許 {parry.chainBuffer} 秒；" +
                      $"子彈從{(side.x > 0 ? "右" : "左")}邊 {spawnDistance:0.0} 的地方飛過來，約 {travel:0.00} 秒打到");

            int passed = 0;
            foreach (var test in Cases)
            {
                yield return WaitUntilReady(parry, health);
                parries = hits = 0;
                timeline.Clear();
                lastHealth = health.CurrentHealth;
                yield return Shoot(player, test.presses, travel);
                yield return new WaitForSeconds(.4f);
                bool ok = parries == test.expected;
                if (ok) passed++;
                Debug.Log(Tag + $"{(ok ? "✓" : "✗")} {test.name}：彈掉 {parries}/3（應該 {test.expected}），被打到 {hits} 次" +
                          "\n    時間（0 = 第 1 發該打到的時候）：" + string.Join("、", timeline));
            }

            // 亂按（沒有子彈）還是要揮空硬直，不然狂按就無敵了
            yield return WaitUntilReady(parry, health);
            yield return Press();
            yield return new WaitForSeconds(parry.parryWindow + parry.whiffStunDuration * .5f);
            bool stunned = !controller.CanMove;
            yield return new WaitForSeconds(parry.whiffStunDuration);
            bool recovered = controller.CanMove;
            bool whiffOk = stunned && recovered;
            if (whiffOk) passed++;
            Debug.Log(Tag + $"{(whiffOk ? "✓" : "✗")} 沒子彈亂按一下：揮空硬直 {(stunned ? "有" : "沒有")}、之後恢復 {(recovered ? "有" : "沒有")}");

            Debug.Log(Tag + $"結果：{passed}/{Cases.Length + 1} 項通過");
        }
        finally
        {
            GameEvents.PlayerParried -= CountParry;
            GameEvents.PlayerHealthChanged -= CountHit;
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            Application.runInBackground = oldRunInBackground;
            Destroy(gameObject);
        }
    }

    float lastHealth;

    void CountParry()
    {
        parries++;
        timeline.Add($"彈到 {Time.time - arrival:+0.00;-0.00}");
    }

    void CountHit(float current, float max)
    {
        if (current < lastHealth) { hits++; timeline.Add($"被打 {Time.time - arrival:+0.00;-0.00}"); }
        lastHealth = current;
    }

    Vector2 side = Vector2.right;   // 子彈從哪一邊飛過來
    float spawnDistance = MaxSpawnDistance;

    // 子彈從玩家旁邊 spawnDistance 的地方飛過來，算碰到玩家碰撞框要多久
    float ArrivalTime(GameObject player)
    {
        var box = player.GetComponent<Collider2D>();
        float playerEdge = box != null ? box.bounds.extents.x : .4f;
        const float bulletRadius = .12f;   // BossBullet 的圓形碰撞半徑
        return Mathf.Max(.05f, (spawnDistance - playerEdge - bulletRadius) / BulletSpeed);
    }

    // 從玩家往 dir 方向，到第一個會擋子彈的東西（不是 Trigger、不是玩家自己）有多遠
    static float FreeDistance(GameObject player, Vector2 dir)
    {
        Vector2 from = (Vector2)player.transform.position + Vector2.up * BulletHeight;
        float best = MaxSpawnDistance + .4f;
        foreach (var hit in Physics2D.RaycastAll(from, dir, best))
        {
            if (hit.collider.isTrigger || hit.collider.transform.IsChildOf(player.transform)) continue;
            best = Mathf.Min(best, hit.distance);
        }
        return best;
    }

    // 等上一輪的硬直、受傷無敵、子彈都結束
    static IEnumerator WaitUntilReady(PlayerParry parry, PlayerHealth health)
    {
        yield return new WaitForSeconds(.3f);
        float limit = Time.time + 3f;
        while (parry.IsParrying && Time.time < limit) yield return null;
        yield return new WaitForSeconds(.8f);
        if (health.CurrentHealth < health.maxHealth) health.Heal(health.maxHealth - health.CurrentHealth);
    }

    IEnumerator Shoot(GameObject player, float[] presses, float travel)
    {
        // 時間表：子彈 0、0.2、0.4 秒發射；按鍵在「第 1 發打到」前後
        var events = new List<(float time, bool isPress)>();
        for (int i = 0; i < 3; i++) events.Add((i * BulletGap, false));
        foreach (float p in presses) events.Add((travel + p, true));
        float first = 0f;
        foreach (var e in events) first = Mathf.Min(first, e.time);
        events.Sort((a, b) => a.time.CompareTo(b.time));

        Vector2 origin = (Vector2)player.transform.position + Vector2.up * BulletHeight + side * spawnDistance;
        float start = Time.time - first;   // 有按鍵比第 1 發還早時，整個往後挪
        arrival = start + travel;
        var bullets = new List<BossBullet>();
        var lastX = new List<float>();
        bool pressed = false;
        int next = 0;
        float end = start + 3 * BulletGap + travel + .3f;
        while (next < events.Count || pressed || Time.time < end)
        {
            if (pressed) { InputSystem.QueueStateEvent(mouse, new MouseState()); pressed = false; }
            float now = Time.time - start;
            while (next < events.Count && events[next].time <= now)
            {
                if (events[next].isPress)
                {
                    if (!pressed) { InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); pressed = true; }
                    timeline.Add($"按 {Time.time - arrival:+0.00;-0.00}");
                }
                else
                {
                    bullets.Add(BossBullet.Spawn(origin, -side * BulletSpeed, 15f, true, null, null));
                    lastX.Add(origin.x);
                }
                next++;
            }
            // 記錄子彈在哪裡消失（被擋住的話會在玩家前面就不見）
            for (int i = 0; i < bullets.Count; i++)
            {
                if (bullets[i] != null) { lastX[i] = bullets[i].transform.position.x; continue; }
                if (float.IsNaN(lastX[i])) continue;
                timeline.Add($"第 {i + 1} 發消失 {Time.time - arrival:+0.00;-0.00}（離玩家 {Mathf.Abs(lastX[i] - player.transform.position.x):0.0}）");
                lastX[i] = float.NaN;
            }
            yield return null;
        }
    }

    IEnumerator Press()
    {
        InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState());
        yield return null;
    }
}
