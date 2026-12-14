using UnityEngine;

// Seker kolun gorunusu: kol yatar, prenses yaklasinca "E" balonu cikar.
public class LeverVisual : MonoBehaviour
{
    public BridgeLever lever;
    public Transform handle;
    public Transform bubble;
    public Transform key;
    public SpriteRenderer glow;
    public float handleAngle = 32f;

    const float BubbleHeight = 2.5f;

    float angle;
    float show;

    void Start()
    {
        angle = handleAngle;
        bubble.localScale = Vector3.zero;
    }

    void LateUpdate()
    {
        Quaternion view = Camera.main.transform.rotation;
        float time = Time.time;

        // Kopru inikken kol saga, kalkikken sola yatar.
        angle = Mathf.Lerp(angle, lever.IsUp ? -handleAngle : handleAngle, Time.deltaTime * 8f);
        handle.localRotation = Quaternion.Euler(0f, 0f, -angle);

        // Topuzun arkasindaki isik uzaktan da dikkat ceker.
        glow.transform.rotation = view;
        glow.transform.localScale = Vector3.one * (0.75f + 0.15f * Mathf.Sin(time * 4f));

        show = Mathf.MoveTowards(show, lever.CanUse ? 1f : 0f, Time.deltaTime / 0.25f);
        bubble.gameObject.SetActive(show > 0f);
        bubble.rotation = view;
        bubble.position = transform.position + Vector3.up * (BubbleHeight + 0.1f * Mathf.Sin(time * 3f));
        bubble.localScale = Vector3.one * (0.75f * (show < 1f && lever.CanUse ? UiKit.EaseOutBack(show) : show));

        // E tusu basiliyormus gibi kuculup buyur.
        float press = Mathf.Max(0f, Mathf.Sin(time * 6f));
        key.localScale = Vector3.one * (1.35f - 0.2f * press);
    }
}
