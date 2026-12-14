using UnityEngine;

public class CastleGoal : MonoBehaviour
{
    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player")) GameManager.Instance.ReachCastle();
    }
}
