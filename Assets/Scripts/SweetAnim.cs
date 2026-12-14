using UnityEngine;

// Sekerin tatli hareketleri: ziplama, paytaklama, ezilip uzama, sasirma, sevinme.
// Sadece gorunen modeli (Visual) oynatir, yurumeyi Sweet.cs yapar.
public class SweetAnim : MonoBehaviour
{
    public Transform visual;
    public Transform leftArm;
    public Transform rightArm;
    public Transform leftLeg;
    public Transform rightLeg;

    [Range(0f, 1f)] public float hopHeight = 0.3f;
    [Range(0f, 0.5f)] public float squash = 0.18f;
    [Range(0f, 30f)] public float waddleAngle = 9f;

    // Final balosunda true olur: kollar havada dans eder.
    public bool Dancing { get; set; }

    const float StartleTime = 0.35f;
    const float CelebrateTime = 0.6f;
    // Kollar icin aci: 0 yana acik, eksi asagi, arti yukari.
    const float ArmsDown = -55f;
    const float ArmsUp = 50f;

    Sweet sweet;
    Vector3 baseScale;
    Vector3 basePosition;
    Vector3 lastPosition;
    float speed;
    float phase;
    float startleLeft;
    float celebrateLeft;
    float armAngle = ArmsDown;
    float glow;
    Renderer body;
    MaterialPropertyBlock block;

    void Awake()
    {
        sweet = GetComponent<Sweet>();
        body = visual.GetComponentInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        baseScale = visual.localScale;
        basePosition = visual.localPosition;
        lastPosition = transform.position;
        // Hepsi ayni anda ziplamasin.
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    public void Startle()
    {
        startleLeft = StartleTime;
    }

    public void Celebrate()
    {
        startleLeft = 0f;
        celebrateLeft = CelebrateTime;
        // Toplaninca isil isil parlar.
        glow = 1f;
        GameAudio.Play("Sparkle");
        Sparkles.Burst(transform.position + Vector3.up * 0.8f, new Color(1f, 0.85f, 0.35f));
    }

    void UpdateGlow()
    {
        if (glow <= 0f) return;
        glow = Mathf.Max(0f, glow - Time.deltaTime / 0.9f);
        block.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.35f) * (glow * 1.2f));
        body.SetPropertyBlock(glow > 0f ? block : null);
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;

        UpdateGlow();

        float moved = Vector3.Distance(transform.position, lastPosition) / Time.deltaTime;
        lastPosition = transform.position;
        // Isinlanmalarda (tur basi) hiz sicramasin.
        speed = Mathf.Lerp(speed, Mathf.Min(moved, 6f), Time.deltaTime * 10f);

        float height = 0f;
        float stretch = 0f;
        float roll = 0f;
        float spin = 0f;
        float armTarget = ArmsDown;
        float armWave = 0f;
        float legSwing = 0f;

        if (Dancing)
        {
            // Saga sola sallanip ziplar, arada kendi etrafinda doner.
            phase += Time.deltaTime * 6.5f;
            float hop = Mathf.Abs(Mathf.Sin(phase));
            height = hop * hopHeight * 1.6f;
            stretch = Mathf.Lerp(-squash, squash, hop);
            roll = Mathf.Sin(phase) * 14f;
            armTarget = ArmsUp;
            armWave = Mathf.Sin(phase * 2f) * 28f;
            legSwing = Mathf.Cos(phase) * 30f;
            spin = Mathf.SmoothStep(0f, 360f, Mathf.Repeat(phase, 24f) / 4f);
        }
        else if (celebrateLeft > 0f)
        {
            // Yakalaninca: ziplayip kendi etrafinda doner.
            celebrateLeft -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(celebrateLeft / CelebrateTime);
            height = Mathf.Sin(t * Mathf.PI) * hopHeight * 2.5f;
            stretch = Mathf.Sin(t * Mathf.PI) * squash;
            spin = Mathf.SmoothStep(0f, 360f, t);
            armTarget = ArmsUp;
        }
        else if (startleLeft > 0f)
        {
            // Prensesi fark edince: "hop!" diye yerinde sicrar.
            startleLeft -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(startleLeft / StartleTime);
            height = Mathf.Sin(t * Mathf.PI) * hopHeight * 1.8f;
            stretch = Mathf.Sin(t * Mathf.PI) * squash * 1.5f;
            armTarget = ArmsUp;
        }
        else if (speed > 0.2f)
        {
            // Yururken ziplar, hizlandikca daha sik ziplar.
            phase += Time.deltaTime * (5f + speed * 2f);
            float hop = Mathf.Abs(Mathf.Sin(phase));
            height = hop * hopHeight;
            // Yere degince ezilir, havadayken uzar.
            stretch = Mathf.Lerp(-squash, squash * 0.6f, hop);
            roll = Mathf.Cos(phase) * waddleAngle;
            legSwing = Mathf.Cos(phase) * 35f;
            armWave = Mathf.Sin(phase * 2f) * 12f;

            // Kacarken kollarini havada cirpar.
            if (sweet.IsFleeing)
            {
                armTarget = ArmsUp * 0.6f;
                armWave *= 2.5f;
            }
        }
        else
        {
            // Dururken nefes alir.
            phase += Time.deltaTime * 2.5f;
            stretch = Mathf.Sin(phase) * squash * 0.25f;
            armWave = Mathf.Sin(phase) * 5f;
        }

        // Boyu uzarken eni daralir, jole gibi gorunur.
        float side = 1f - stretch * 0.6f;
        visual.localScale = Vector3.Scale(baseScale, new Vector3(side, 1f + stretch, side));
        visual.localPosition = basePosition + Vector3.up * (height / transform.lossyScale.y);
        visual.localRotation = Quaternion.Euler(0f, spin, roll);

        armAngle = Mathf.Lerp(armAngle, armTarget, Time.deltaTime * 14f);
        rightArm.localRotation = Quaternion.Euler(0f, 0f, armAngle + armWave);
        leftArm.localRotation = Quaternion.Euler(0f, 0f, -armAngle - armWave);
        rightLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
        leftLeg.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
    }
}
