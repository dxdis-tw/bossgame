using System.Collections;
using UnityEngine;

// Visual-only animation show: disable BossController while previewing.
[RequireComponent(typeof(Animator))]
public class BossAnimationShowcase : MonoBehaviour
{
    [SerializeField] private bool repeat = true;
    [SerializeField] private float idleSeconds = 2f;
    [SerializeField] private float attackSeconds = 1f;
    [SerializeField] private float staggerSeconds = 0.8f;
    [SerializeField] private float deathSeconds = 1.5f;
    [SerializeField] private float pauseSeconds = 0.2f;
    private Animator animator;

    private void Awake() { animator = GetComponent<Animator>(); }
    private IEnumerator Start()
    {
        if (animator.runtimeAnimatorController == null)
        {
            Debug.LogError("Boss animation showcase has no Animator Controller.");
            yield break;
        }
        do
        {
            yield return Show("Idle", idleSeconds);
            yield return Show("Shoot", attackSeconds);
            yield return Show("Slash", attackSeconds);
            yield return Show("Stagger", staggerSeconds);
            yield return Show("Death", deathSeconds);
        } while (repeat);
    }
    private IEnumerator Show(string name, float seconds)
    {
        int hash = Animator.StringToHash(name);
        if (animator.HasState(0, hash))
        {
            animator.Play(hash, 0, 0f);
            yield return new WaitForSeconds(Mathf.Max(0.05f, seconds));
        }
        else Debug.LogWarning("Boss state not found: " + name);
        yield return new WaitForSeconds(Mathf.Max(0f, pauseSeconds));
    }
}
