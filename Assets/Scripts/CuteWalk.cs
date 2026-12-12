using UnityEngine;
using UnityEngine.AI;

public class CuteWalk : MonoBehaviour
{
    public float hopHeight = 0.15f;
    public float hopSpeed = 9f;
    public float tiltAngle = 6f;
    public float squash = 0.08f;

    NavMeshAgent agent;
    Vector3 startPos;
    float walkTime;
    float weight;

    void Start()
    {
        agent = GetComponentInParent<NavMeshAgent>();
        startPos = transform.localPosition;
    }

    void Update()
    {
        bool walking = agent.velocity.magnitude > 0.1f;
        weight = Mathf.MoveTowards(weight, walking ? 1f : 0f, 5f * Time.deltaTime);
        walkTime += hopSpeed * Time.deltaTime;

        float hop = Mathf.Abs(Mathf.Sin(walkTime)) * weight;
        float tilt = Mathf.Sin(walkTime) * tiltAngle * weight;
        float breathe = Mathf.Sin(Time.time * 2f) * 0.015f;
        float stretch = (hop - 0.5f * weight) * squash + breathe;

        transform.localPosition = startPos + Vector3.up * hop * hopHeight;
        transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        transform.localScale = new Vector3(1f - stretch, 1f + stretch, 1f - stretch);
    }
}