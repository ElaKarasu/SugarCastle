using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float distance = 18f;
    public float angle = 60f;
    public float smooth = 5f;

    // Kamerayi hemen prensesin ustune getirir.
    public void Snap()
    {
        transform.rotation = Quaternion.Euler(angle, 0f, 0f);
        transform.position = target.position - transform.forward * distance;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Quaternion rot = Quaternion.Euler(angle, 0f, 0f);
        Vector3 wanted = target.position - rot * Vector3.forward * distance;

        transform.position = Vector3.Lerp(transform.position, wanted, smooth * Time.deltaTime);
        transform.rotation = rot;
    }
}