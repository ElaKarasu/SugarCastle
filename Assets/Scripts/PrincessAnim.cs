using UnityEngine;
using UnityEngine.AI;

public class PrincessAnim : MonoBehaviour
{
    Animator animator;
    NavMeshAgent agent;
    Vector3 lastPosition;

    void Start()
    {
        animator = GetComponent<Animator>();
        agent = GetComponentInParent<NavMeshAgent>();
    }

    void Update()
    {
        // Kaleye girerken agent kapali, hizi hareketten hesaplanir.
        Vector3 position = agent.transform.position;
        float moved = Time.deltaTime > 0f ? Vector3.Distance(position, lastPosition) / Time.deltaTime : 0f;
        lastPosition = position;
        animator.SetFloat("Speed", agent.enabled ? agent.velocity.magnitude : moved);
    }
}
