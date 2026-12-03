using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Drives the Animator of the avatar model with booleans (walk, run, say, turn) and sets the NavMeshAgent
/// speed from walkingSpeed. It goes on the model, under the avatar with the NavMeshAgent.
/// </summary>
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

    // walk (run when walkingSpeed is 3), stop, say or turn. say and turn stay on until EndSay and EndTurn.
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
    // NavMeshAgent speed: walkingSpeed + 1.
    public void SetSpeed()
    {
        if (nav != null)
        {
            nav.speed = walkingSpeed + 1.0f;
        }
    }


}
