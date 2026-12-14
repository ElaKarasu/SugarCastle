using UnityEngine;
using UnityEngine.AI;

// Prensesi WASD ve yon tuslariyla yurutur. NavMesh'in disina cikamaz.
public class PlayerMove : MonoBehaviour
{
    public float turnSpeed = 14f;

    NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
    }

    void Update()
    {
        // Geri sayimda ve kart ekrandayken yurumez.
        if (Time.timeScale == 0f) return;

        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        Move(Vector3.ClampMagnitude(input, 1f));
    }

    public void Move(Vector3 direction)
    {
        agent.velocity = direction * agent.speed;
        if (direction.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
    }
}