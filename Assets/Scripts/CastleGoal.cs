using UnityEngine;

public class CastleGoal : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && GameManager.Instance.AllCollected())
        {
            GameManager.Instance.Win();
        }
    }
}