
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class BossAnimationTest : MonoBehaviour
{
    private Animator animator;

    private readonly string[] animations =
    {
        "Idle",
        "Shoot",
        "Slash",
        "Stagger",
        "Death"
    };

    private IEnumerator Start()
    {
        animator = GetComponent<Animator>();

        while (true)
        {
            foreach (string state in animations)
            {
                animator.Play(state, 0, 0f);

                Debug.Log("正在播放：" + state);

                yield return new WaitForSeconds(2f);
            }
        }
    }
}

