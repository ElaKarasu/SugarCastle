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

    [Header("Candy ball")]
    public CandyBall candyBall;
    public float throwMinDistance = 4f;
    public float throwCooldown = 6f;

    public State state = State.Patrol;

    NavMeshAgent agent;
    int pointIndex;
    Vector3 lastSeenPos;
    Vector3 spawnPos;
    Quaternion spawnRot;
    float searchTimer;
    float speedMultiplier = 1f;
    bool falling;
    bool throwing;
    float nextThrowTime;
    CandyBall heldBall;
    float throwAimUntil;

    public bool IsFalling
    {
        get { return falling; }
    }

    public bool IsThrowing
    {
        get { return throwing; }
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        spawnPos = transform.position;
        spawnRot = transform.rotation;
    }

    // Tur basinda ve prenses yakalaninca GameManager cagirir.
    public void ResetSoldier(float newSpeedMultiplier)
    {
        StopThrow();
        speedMultiplier = newSpeedMultiplier;
        Respawn();
    }

    void Respawn()
    {
        agent.enabled = false;
        transform.SetPositionAndRotation(spawnPos, spawnRot);
        agent.enabled = true;
        falling = false;
        state = State.Patrol;
        searchTimer = 0f;
        pointIndex = 0;
        GoToNextPoint();
    }

    void Update()
    {
        if (falling) return;

        agent.isStopped = GameManager.Instance.Entering;
        if (agent.isStopped)
        {
            agent.velocity = Vector3.zero;
            return;
        }

        if (throwing)
        {
            // Topu birakana kadar prensese donuk durur.
            if (heldBall != null || Time.time < throwAimUntil) FacePlayer();
            CheckCatch();
            return;
        }

        bool sees = CanSeePlayer();

        switch (state)
        {
            case State.Patrol:
                agent.speed = patrolSpeed * speedMultiplier * PowerUps.SoldierSpeed;
                if (sees)
                {
                    state = State.Chase;
                    lastSeenPos = player.position;
                }
                else if (!agent.pathPending && agent.remainingDistance < 0.5f)
                {
                    GoToNextPoint();
                }
                break;

            case State.Chase:
                agent.speed = chaseSpeed * speedMultiplier * PowerUps.SoldierSpeed;
                if (sees)
                {
                    lastSeenPos = player.position;
                    agent.SetDestination(player.position);
                    if (CanThrow()) StartCoroutine(ThrowRoutine());
                }
                else
                {
                    state = State.Search;
                    agent.SetDestination(lastSeenPos);
                    searchTimer = 0f;
                }
                break;

            case State.Search:
                agent.speed = patrolSpeed * speedMultiplier * PowerUps.SoldierSpeed;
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
                        // Kovaladi ama kaybetti: prenses kacmayi basardi.
                        Cards.Add(CardId.CatchMe);
                        GoToNextPoint();
                    }
                }
                break;
        }

        CheckCatch();
    }

    void CheckCatch()
    {
        if (Vector3.Distance(transform.position, player.position) < catchDistance)
        {
            GameManager.Instance.Caught();
        }
    }

    bool CanThrow()
    {
        return candyBall != null && !PowerUps.SoldiersSlowed && GameManager.Instance.ThrowingAllowed && Time.time >= nextThrowTime
            && Vector3.Distance(transform.position, player.position) > throwMinDistance;
    }

    // Durur, yerden seker topu alir ve prensese firlatir.
    IEnumerator ThrowRoutine()
    {
        throwing = true;
        throwAimUntil = Time.time + SoldierAnim.PickTime;
        nextThrowTime = Time.time + throwCooldown;
        agent.ResetPath();
        agent.velocity = Vector3.zero;

        yield return new WaitForSeconds(SoldierAnim.PickTime);
        heldBall = Instantiate(candyBall);
        heldBall.Hold(GetComponentInChildren<SoldierAnim>().RightHand);

        yield return new WaitForSeconds(SoldierAnim.ReleaseTime - SoldierAnim.PickTime);
        heldBall.Throw(player, player.GetComponent<NavMeshAgent>().velocity);
        heldBall = null;

        yield return new WaitForSeconds(SoldierAnim.EndTime - SoldierAnim.ReleaseTime);
        throwing = false;
        lastSeenPos = player.position;
    }

    // Duserse veya tur yenilenirse elindeki top da kaybolur.
    void StopThrow()
    {
        StopAllCoroutines();
        throwing = false;
        if (heldBall != null) Destroy(heldBall.gameObject);
        heldBall = null;
    }

    void FacePlayer()
    {
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir == Vector3.zero) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 360f * Time.deltaTime);
    }

    public void FallIntoRiver(Vector3 riverCenter)
    {
        if (falling) return;
        Cards.Add(CardId.Splash);
        StopThrow();
        StartCoroutine(FallRoutine(riverCenter));
    }

    IEnumerator FallRoutine(Vector3 riverCenter)
    {
        falling = true;
        agent.enabled = false;

        Vector3 start = transform.position;
        Vector3 end = start + Vector3.down * 5f;
        end.z = Mathf.Clamp(start.z, riverCenter.z - 1.3f, riverCenter.z + 1.3f);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fallTime;
            transform.position = Vector3.Lerp(start, end, t * t);
            yield return null;
        }

        yield return new WaitForSeconds(respawnTime);

        Respawn();
    }

    bool CanSeePlayer()
    {
        if (GameManager.Instance.PlayerSafe) return false;

        Vector3 dir = player.position - transform.position;

        if (dir.magnitude > viewDistance) return false;
        if (Vector3.Angle(transform.forward, dir) > viewAngle / 2f) return false;

        if (Physics.Raycast(transform.position, dir.normalized, out RaycastHit hit, viewDistance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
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