using UnityEngine;

// Askerin firlattigi seker topu: elde durur, kavis cizerek ucar, yere degince yapisir.
public class CandyBall : MonoBehaviour
{
    public float flySpeed = 9f;
    public float arcHeight = 1.5f;
    public float hitDistance = 1f;
    public float splatTime = 1f;

    enum State { Held, Flying, Splat }

    State state = State.Held;
    Transform hand;
    Transform player;
    Vector3 start;
    Vector3 target;
    Vector3 ballScale;
    float flyTime;
    float timer;

    void Awake()
    {
        ballScale = transform.localScale;
    }

    public void Hold(Transform newHand)
    {
        hand = newHand;
        transform.position = hand.position;
    }

    public void Throw(Transform newPlayer, Vector3 playerVelocity)
    {
        player = newPlayer;
        start = transform.position;
        flyTime = Mathf.Max(0.3f, Vector3.Distance(start, player.position) / flySpeed);

        // Biraz onune nisan alir: duz kosarsan vurur, yon degistirirsen kacarsin.
        target = player.position + playerVelocity * (flyTime * 0.8f);
        target.y = 0.1f;
        timer = 0f;
        state = State.Flying;
    }

    void LateUpdate()
    {
        if (state == State.Held)
        {
            if (hand != null) transform.position = hand.position;
            return;
        }

        timer += Time.deltaTime;

        if (state == State.Flying)
        {
            float t = Mathf.Clamp01(timer / flyTime);
            transform.position = Vector3.Lerp(start, target, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arcHeight);

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            bool hit = toPlayer.magnitude < hitDistance;
            if (hit) GameManager.Instance.SlowPlayer();
            if (hit || t >= 1f) Splat();
            return;
        }

        // Yerde yapisik kalir, sonra kuculup kaybolur.
        float left = 1f - timer / splatTime;
        if (left <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        float size = 2f * Mathf.Min(1f, left * 3f);
        transform.localScale = Vector3.Scale(ballScale, new Vector3(size, 0.15f, size));
    }

    void Splat()
    {
        state = State.Splat;
        timer = 0f;
        transform.position = new Vector3(transform.position.x, 0.05f, transform.position.z);
    }
}
