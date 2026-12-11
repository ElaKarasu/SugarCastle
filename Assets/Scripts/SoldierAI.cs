using UnityEngine;
using UnityEngine.AI;

public class SoldierAI : MonoBehaviour
{
    public enum State { Patrol, Chase, Search }

    public Transform player;
    public Transform[] patrolPoints;
    public float viewDistance = 8f;
    public float viewAngle = 90f;
    public float catchDistance = 1f;
    public float searchWaitTime = 3f;
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;

    public State state = State.Patrol;

    NavMeshAgent agent;
    int pointIndex;
    Vector3 lastSeenPos;
    float searchTimer;
    bool caught;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        GoToNextPoint();
    }

    void Update()
    {
        if (caught) return;

        bool sees = CanSeePlayer();

        switch (state)
        {
            case State.Patrol:
                agent.speed = patrolSpeed;
                if (sees)
                {
                    state = State.Chase;
                }
                else if (!agent.pathPending && agent.remainingDistance < 0.5f)
                {
                    GoToNextPoint();
                }
                break;

            case State.Chase:
                agent.speed = chaseSpeed;
                if (sees)
                {
                    lastSeenPos = player.position;
                    agent.SetDestination(player.position);
                }
                else
                {
                    state = State.Search;
                    agent.SetDestination(lastSeenPos);
                    searchTimer = 0f;
                }
                break;

            case State.Search:
                agent.speed = patrolSpeed;
                if (sees)
                {
                    state = State.Chase;
                }
                else if (!agent.pathPending && agent.remainingDistance < 0.5f)
                {
                    searchTimer += Time.deltaTime;
                    if (searchTimer >= searchWaitTime)
                    {
                        state = State.Patrol;
                        GoToNextPoint();
                    }
                }
                break;
        }

        if (Vector3.Distance(transform.position, player.position) < catchDistance)
        {
            caught = true;
            agent.isStopped = true;
            GameManager.Instance.Lose();
        }
    }

    bool CanSeePlayer()
    {
        Vector3 dir = player.position - transform.position;

        if (dir.magnitude > viewDistance) return false;
        if (Vector3.Angle(transform.forward, dir) > viewAngle / 2f) return false;

        if (Physics.Raycast(transform.position, dir.normalized, out RaycastHit hit, viewDistance))
        {
            return hit.transform == player;
        }
        return false;
    }

    void GoToNextPoint()
    {
        if (patrolPoints.Length == 0) return;
        agent.SetDestination(patrolPoints[pointIndex].position);
        pointIndex = (pointIndex + 1) % patrolPoints.Length;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, viewDistance);
        Vector3 left = Quaternion.Euler(0, -viewAngle / 2f, 0) * transform.forward;
        Vector3 right = Quaternion.Euler(0, viewAngle / 2f, 0) * transform.forward;
        Gizmos.DrawLine(transform.position, transform.position + left * viewDistance);
        Gizmos.DrawLine(transform.position, transform.position + right * viewDistance);
    }
}