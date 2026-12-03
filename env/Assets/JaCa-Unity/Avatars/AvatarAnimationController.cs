using UnityEngine;
using UnityEngine.AI;

public class AvatarAnimationController : MonoBehaviour
{
    private Animator animator;
    [Range(0f, 3f)]
    public float walkingSpeed = 1.0f;
    private NavMeshAgent nav;

    void Awake()
    {
        animator = GetComponent<Animator>();
        nav = GetComponentInParent<NavMeshAgent>();

        SetSpeed();
    }

    public void SetAnimationState(string state)
    {
        switch (state)
        {
            case "walk":
                animator.SetFloat("walkSpeed", walkingSpeed);
                animator.SetBool("walk", true);
                animator.SetBool("run", walkingSpeed >= 3f);
                break;
            case "stop":
                animator.SetFloat("walkSpeed", 0f);
                animator.SetBool("walk", false);
                animator.SetBool("run", false);
                break;
            case "say":
                animator.SetBool("say", true);
                break;
            case "turn":
                animator.SetBool("turn", true);
                break;
        }
    }

    public void EndSay()  => animator.SetBool("say", false);
    public void EndTurn() => animator.SetBool("turn", false);
    public void SetSpeed()
    {
        if (nav != null)
        {
            nav.speed = walkingSpeed + 1.0f;
        }
    }


}
