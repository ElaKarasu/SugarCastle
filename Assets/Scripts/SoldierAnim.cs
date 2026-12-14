using UnityEngine;

// Askerin ne yaptigina bakip dogru animasyonu oynatir.
public class SoldierAnim : MonoBehaviour
{
    // Adimlar yere uysun diye animasyonlarin kendi hizlari.
    public float walkClipSpeed = 2f;
    public float runClipSpeed = 4f;

    // Firlatma animasyonu: ClipStart saniyesinden baslar, hizlandirilmis oynar.
    const float ThrowSpeed = 1.8f;
    const float ClipStart = 0.4f;
    public const float PickTime = (1f - ClipStart) / ThrowSpeed;
    public const float ReleaseTime = (2.38f - ClipStart) / ThrowSpeed;
    public const float EndTime = (3.2f - ClipStart) / ThrowSpeed;

    public Transform RightHand
    {
        get { return animator.GetBoneTransform(HumanBodyBones.RightHand); }
    }

    Animator animator;
    SoldierAI soldier;
    Vector3 lastPosition;
    float speed;
    string current;
    Renderer body;
    Material normalMaterial;
    bool tinted;

    void Awake()
    {
        animator = GetComponent<Animator>();
        soldier = GetComponentInParent<SoldierAI>();
        body = GetComponentInChildren<Renderer>();
        normalMaterial = body.sharedMaterial;
    }

    void OnEnable()
    {
        lastPosition = soldier.transform.position;
        speed = 0f;
        current = "";
    }

    void Update()
    {
        if (Time.deltaTime <= 0f) return;
        if (tinted != PowerUps.SoldiersSlowed) SetTint(PowerUps.SoldiersSlowed);

        Vector3 moved = soldier.transform.position - lastPosition;
        moved.y = 0f;
        lastPosition = soldier.transform.position;
        speed = Mathf.Lerp(speed, Mathf.Min(moved.magnitude / Time.deltaTime, 8f), Time.deltaTime * 10f);

        if (soldier.IsFalling)
        {
            Play("Fall", 1f);
        }
        else if (soldier.IsThrowing)
        {
            Play("Throw", ThrowSpeed, ClipStart);
        }
        else if (speed < 0.3f)
        {
            Play("Look", 1f);
        }
        else if (soldier.state == SoldierAI.State.Chase)
        {
            Play("Run", speed / runClipSpeed);
        }
        else
        {
            Play("Walk", speed / walkClipSpeed);
        }
    }

    // Yavaslayinca buz mavisi olur.
    void SetTint(bool slowed)
    {
        tinted = slowed;
        body.sharedMaterial = slowed ? PowerUps.SlowSoldierMaterial : normalMaterial;
    }

    void Play(string stateName, float playSpeed, float startTime = 0f)
    {
        animator.speed = Mathf.Clamp(playSpeed, 0.4f, 1.8f);
        if (current == stateName) return;
        current = stateName;
        animator.CrossFadeInFixedTime(stateName, 0.15f, 0, startTime);
    }
}
