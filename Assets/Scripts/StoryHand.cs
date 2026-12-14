using UnityEngine;

// Prensesin sag elini istenen noktaya uzatir (tik tik icin).
public class StoryHand : MonoBehaviour
{
    public Vector3 target;
    public float weight;

    Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    void OnAnimatorIK(int layer)
    {
        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKPosition(AvatarIKGoal.RightHand, target);
    }
}
