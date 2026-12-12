using System.Collections;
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
    public float fallTime = 0.7f;
    public float respawnTime = 3f;

    public State state = State.Patrol;

    NavMeshAgent agent;
    int pointIndex;
    Vector3 lastSeenPos;
    Vector3 spawnPos;
    Quaternion spawnRot;
    float searchTimer;
    bool caught;
    bool falling;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        spawnPos = transform.position;
        spawnRot = transform.rotation;
        GoToNextPoint();
    }

    void Update()
    {
        if (caught || falling) return;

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

    public void FallIntoRiver(Vector3 riverCenter)
    {
        if (caught || falling) return;
        StartCoroutine(FallRoutine(riverCenter));
    }

    IEnumerator FallRoutine(Vector3 riverCenter)
    {
        falling = true;
        agent.enabled = false;

        Vector3 start = transform.position;
        Vector3 end = start + Vector3.down * 3f;
        end.z = Mathf.Clamp(start.z, riverCenter.z - 1.3f, riverCenter.z + 1.3f);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fallTime;
            transform.position = Vector3.Lerp(start, end, t * t);
            yield return null;
        }

        yield return new WaitForSeconds(respawnTime);

        transform.SetPositionAndRotation(spawnPos, spawnRot);
        agent.enabled = true;
        state = State.Patrol;
        pointIndex = 0;
        falling = false;
        GoToNextPoint();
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