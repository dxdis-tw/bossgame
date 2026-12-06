#if PHASE_TWO_ROTATION_TEST
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

internal sealed class MoonwaveResponseProbe : MonoBehaviour
{
    enum Response { None, Parry, Sword, Bow }
    string output;
    bool failed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-check-moonwave");
        if (index >= 0 && index + 1 < args.Length)
            new GameObject("Moonwave response checks").AddComponent<MoonwaveResponseProbe>().output = args[index + 1];
    }

    void Check(bool ok, string note)
    {
        failed |= !ok;
        File.AppendAllText(output, (ok ? "PASS " : "FAIL ") + note + "\n");
    }

    IEnumerator Start()
    {
        File.WriteAllText(output, "");
        Time.captureFramerate = 48;
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var mouse = InputSystem.AddDevice<Mouse>("MoonwaveMouse");
        var keyboard = InputSystem.AddDevice<Keyboard>("MoonwaveKeyboard");
        yield return null;
        var flow = FindAnyObjectByType<GameFlowController>();
        // Face the wave in both directions with room to stage a normal attack at its front.
        var spawn = flow.battleTemplate.GetComponentsInChildren<Transform>(true).First(t => t.name == "BossSpawn");
        spawn.localPosition = new Vector3(0, spawn.localPosition.y, spawn.localPosition.z);
        foreach (Response response in Enum.GetValues(typeof(Response)))
        {
            flow.StartRun();
            yield return null;
            string weapon = response == Response.Bow ? "Bow" : "Uchigatana";
            var selection = flow.ActiveStage.GetComponentInChildren<CorridorWeaponSelection>();
            flow.SelectWeapon(selection.weaponPrefabs.First(w => w && w.name.Contains(weapon)));
            if (!flow.TryEnterArenaThroughGate()) { Check(false, "arena gate"); break; }
            float deadline = Time.unscaledTime + 8;
            while (!flow.ActiveBoss && Time.unscaledTime < deadline) yield return null;
            if (!flow.ActiveBoss) { Check(false, "boss spawn"); break; }
            yield return null;
            var boss = flow.ActiveBoss.GetComponent<BossController>();
            var hp = flow.ActiveStage.GetComponentInChildren<PlayerHealth>();
            var pc = hp.GetComponent<PlayerController>();
            int sign = response == Response.Sword ? 1 : -1;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(sign > 0 ? Key.A : Key.D));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            var rb = hp.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(GameObject.Find("Oath blade").transform.position.x + sign * 6.25f, rb.position.y);
            hp.transform.position = rb.position;
            Physics2D.SyncTransforms();
            float before = hp.CurrentHealth;
            boss.TakeDamage(new DamageInfo(GameEvents.BossHealth.Maximum * .5f, hp.gameObject));
            DuelMoonwaveContact front = null;
            var actor = boss.transform.Find("Duel poses/Duelist").GetComponent<SpriteRenderer>();
            var blade = GameObject.Find("Oath blade").transform;
            bool? previousFacing = null;
            Vector3 drawGrip = Vector3.zero, drawRoot = Vector3.zero;
            bool sawDraw = false, sawSalute = false, steadyFacing = true, matchedGrip = false;
            int flips = 0;
            bool seen = false, sent = false, release = false, broken = false, parried = false, paused = false;
            int presses = 0;
            float lastGap = 0;
            deadline = Time.unscaledTime + 26;
            var endOfFrame = new WaitForEndOfFrame();
            while (Time.unscaledTime < deadline)
            {
                yield return endOfFrame;
                if (actor.enabled && actor.sprite)
                {
                    string strip = actor.sprite.texture.name;
                    if (strip == "SwordDrawMotion" || strip == "MoonSaluteMotion")
                    {
                        bool mirrored = actor.flipX;
                        if (previousFacing.HasValue && previousFacing.Value != mirrored) flips++;
                        if (strip == "SwordDrawMotion")
                        {
                            sawDraw = true;
                            drawRoot = boss.transform.position;
                            drawGrip = blade.position - drawRoot;
                        }
                        else
                        {
                            steadyFacing &= mirrored == (sign < 0) && boss.DuelBladeAtHand;
                            if (!sawSalute && sawDraw)
                            {
                                if (previousFacing != mirrored) drawGrip.x *= -1;
                                matchedGrip = Vector3.Distance(drawRoot, boss.transform.position) < .015f &&
                                    Vector3.Distance(blade.position - drawRoot, drawGrip) < .02f &&
                                    Mathf.Abs(Vector3.Dot(blade.forward, Vector3.forward)) > .999f;
                            }
                            sawSalute = true;
                        }
                        previousFacing = mirrored;
                    }
                }
                if (!front) front = FindAnyObjectByType<DuelMoonwaveContact>();
                if (!front) { if (seen) break; continue; }
                var box = front.GetComponent<BoxCollider2D>();
                broken |= front.Broken;
                parried |= front.Parried;
                if (release)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    release = false;
                }
                if (!box.enabled) continue;
                seen = true;
                float gap = sign * (rb.position.x - box.bounds.center.x);
                float velocity = Mathf.Max(0, (lastGap - gap) * 48f);
                lastGap = gap;
                if (response == Response.None && !paused)
                {
                    flow.TogglePause(); yield return null;
                    var fixedPoint = box.bounds.center;
                    for (int i = 0; i < 5; i++) yield return null;
                    Check(box.bounds.center == fixedPoint && hp.CurrentHealth == before, "pause freezes live rim");
                    flow.TogglePause(); paused = true;
                }
                float trigger = response == Response.Parry ? 1.35f :
                    response == Response.Sword ? 1.20f + velocity * .145f : 5.4f;
                if (!sent && response != Response.None && gap < trigger)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(
                        response == Response.Parry ? MouseButton.Right : MouseButton.Left));
                    sent = release = true;
                    presses++;
                }
            }
            float damage = before - hp.CurrentHealth;
            int expectedFlips = sign < 0 ? 1 : 0;
            Check(sawDraw && sawSalute && steadyFacing && matchedGrip && flips == expectedFlips,
                response + " direct facing changes " + flips + "/" + expectedFlips + ", matched grip " + matchedGrip);
            Check(seen && pc.FacingDirection == -sign, response + " encountered rim facing " + pc.FacingDirection);
            bool correct = response == Response.None ? !broken && Mathf.Approximately(damage, 24) :
                presses == 1 && broken && parried == (response == Response.Parry) && Mathf.Approximately(damage, 0);
            Check(correct, response + " damage " + damage + ", broken " + broken + ", parried " + parried);
            flow.ReturnToTitle(); yield return null; yield return null;
            Check(!FindAnyObjectByType<DuelMoonwaveContact>(), "return to title clears contact");
        }
        InputSystem.RemoveDevice(mouse);
        InputSystem.RemoveDevice(keyboard);
        File.AppendAllText(output, failed ? "FAILED" : "ALL PASS");
        Application.Quit(failed ? 1 : 0);
    }
}
#endif
