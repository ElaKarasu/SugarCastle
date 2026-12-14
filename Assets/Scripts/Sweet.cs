using UnityEngine;
using UnityEngine.AI;

// Seker dost: gezinir, prenses yaklasinca sasirip kacar, yakalaninca trene katilir.
public class Sweet : MonoBehaviour
{
    public float wanderSpeed = 1.5f;
    public float fleeDistance = 5f;
    public float collectDistance = 1.1f;
    public float followSpacing = 1f;

    const float GroundOffset = 0.5f;
    const float StartlePause = 0.3f;

    NavMeshAgent agent;
    Collider col;
    SweetAnim anim;
    Transform player;
    Transform leader;
    Vector3 spawnPos;
    float fleeSpeed;
    float nextMoveTime;
    bool following;
    bool fleeing;

    public bool IsFleeing
    {
        get { return fleeing; }
    }

    void Awake()
    {
        spawnPos = transform.position;
        col = GetComponent<Collider>();
        anim = GetComponent<SweetAnim>();
        player = GameObject.FindWithTag("Player").transform;

        agent = gameObject.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f;
        agent.height = 1f;
        agent.baseOffset = GroundOffset / transform.localScale.y;
        agent.acceleration = 12f;
        agent.angularSpeed = 720f;
        agent.avoidancePriority = 99;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
    }

    // Tur basinda cagrilir. newFleeSpeed 0 ise seker kacmaz, sadece gezinir.
    public void ResetSweet(float newFleeSpeed)
    {
        fleeSpeed = newFleeSpeed;
        PlaceFree(spawnPos);
    }

    // Trenden duser ve oldugu yerde tekrar serbest kalir.
    public void DropFromTrain()
    {
        Vector3 pos = transform.position;
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            pos = hit.position + Vector3.up * GroundOffset;
        PlaceFree(pos);
    }

    public void JoinTrain(Transform newLeader)
    {
        following = true;
        fleeing = false;
        leader = newLeader;
        agent.enabled = false;
        col.enabled = false;
        if (anim != null) anim.Celebrate();
    }

    void PlaceFree(Vector3 pos)
    {
        following = false;
        fleeing = false;
        agent.enabled = false;
        transform.position = pos;
        agent.enabled = true;
        col.enabled = true;
        nextMoveTime = 0f;
    }

    void Update()
    {
        if (following) return;

        // Kopru kalkarken NavMesh disinda kaldiysa en yakin yere geri koy.
        if (!agent.isOnNavMesh)
        {
            DropFromTrain();
            return;
        }

        float distance = FlatDistance(transform.position, player.position);

        if (distance < collectDistance)
        {
            GameManager.Instance.CollectSweet(this);
            return;
        }

        // Kacmaya baslayinca biraz daha uzaklasana kadar durmaz.
        bool wasFleeing = fleeing;
        fleeing = fleeSpeed > 0f && distance < fleeDistance + (wasFleeing ? 1.5f : 0f);
        agent.speed = fleeing ? fleeSpeed : wanderSpeed;

        if (fleeing && !wasFleeing)
        {
            // Once yerinde hoplar, sonra kacar.
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            nextMoveTime = Time.time + StartlePause;
            if (anim != null) anim.Startle();
        }

        if (Time.time < nextMoveTime) return;

        if (fleeing)
        {
            agent.SetDestination(FindEscapePoint());
            nextMoveTime = Time.time + 0.3f;
        }
        else
        {
            Vector2 random = Random.insideUnitCircle * 5f;
            MoveNear(transform.position + new Vector3(random.x, 0f, random.y));
            nextMoveTime = Time.time + Random.Range(1.5f, 3f);
        }
    }

    void LateUpdate()
    {
        if (!following) return;

        Vector3 toLeader = leader.position - transform.position;
        toLeader.y = 0f;

        Vector3 pos = transform.position;
        if (toLeader.magnitude > followSpacing)
        {
            pos += toLeader.normalized * (toLeader.magnitude - followSpacing);
            transform.rotation = Quaternion.LookRotation(toLeader);
        }

        pos.y = GroundOffset;
        transform.position = pos;
    }

    // Cevredeki 8 yonden prensese en uzak olani secer.
    Vector3 FindEscapePoint()
    {
        Vector3 best = transform.position;
        float bestDistance = 0f;

        for (int i = 0; i < 8; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            if (!NavMesh.SamplePosition(transform.position + dir * 4f, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                continue;

            float d = FlatDistance(hit.position, player.position);
            if (d > bestDistance)
            {
                bestDistance = d;
                best = hit.position;
            }
        }
        return best;
    }

    void MoveNear(Vector3 target)
    {
        if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = b.y;
        return Vector3.Distance(a, b);
    }
}
