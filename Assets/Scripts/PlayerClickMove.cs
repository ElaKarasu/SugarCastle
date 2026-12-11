using UnityEngine;
using UnityEngine.AI;

public class PlayerClickMove : MonoBehaviour
{
    NavMeshAgent agent;
    Camera cam;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        cam = Camera.main;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                agent.SetDestination(hit.point);
            }
        }
    }
}