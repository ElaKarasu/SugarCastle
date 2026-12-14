using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyunun basindaki hikaye: prenses kaleden cikar, cama vurur ve yardim ister.
// Tiklayinca ya da Space ile gecilir, Esc hepsini atlar.
public class StoryIntro : MonoBehaviour
{
    public RuntimeAnimatorController princessAnimator;
    public RuntimeAnimatorController soldierAnimator;
    public Sprite box;
    public Sprite nameTag;
    public Sprite button;
    public Sprite ring;
    public Sprite star;

    const int RingCount = 3;
    const float WalkTime = 4.2f;

    static readonly Color Pink = new Color(1f, 0.8f, 0.9f);
    static readonly Vector3 DoorSpot = new Vector3(0f, 0f, 14f);
    static readonly Vector3 TalkSpot = new Vector3(0f, 0f, 7.6f);
    static readonly Vector3 SoldierFar = new Vector3(8.5f, 0f, 9.4f);
    static readonly Vector3 SoldierSpot = new Vector3(2.3f, 0f, 8.6f);

    // Kamera yerleri: nerede durur, nereye bakar.
    static readonly Vector3 WideCamera = new Vector3(0f, 4.4f, 2f);
    static readonly Vector3 WideLook = new Vector3(0f, 2.6f, 14f);
    static readonly Vector3 NearCamera = new Vector3(0f, 2.8f, 4.4f);
    static readonly Vector3 NearLook = new Vector3(0f, 2.3f, 7.6f);
    static readonly Vector3 SoldierCamera = new Vector3(1.5f, 2.8f, 4.9f);
    static readonly Vector3 SoldierLook = new Vector3(2f, 2.1f, 8.6f);

    // Ayni oyuncu tekrar oynarken hikaye bastan oynamaz.
    static string lastPlayer;

    readonly List<Renderer> hidden = new List<Renderer>();
    readonly Image[] rings = new Image[RingCount];
    GameObject screen;
    Image veil;
    RectTransform dialog;
    Image tagImage;
    TMP_Text speaker;
    TMP_Text text;
    RectTransform yes;
    TMP_Text question;

    Animator princess;
    Animator soldier;
    StoryHand hand;
    Transform cam;
    Vector3 cameraGoal;
    Vector3 lookGoal;
    Vector3 look;
    float cameraSpeed;
    float shake;
    bool playing;
    bool skipped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetMemory()
    {
        lastPlayer = null;
    }

    void Awake()
    {
        UiKit.SetupCanvas(gameObject, 45);
        screen = UiKit.CreateScreen(transform);
        Transform root = screen.transform;

        for (int i = 0; i < RingCount; i++) rings[i] = UiKit.CreateImage(root, ring, Vector2.zero, Vector2.one * 420f);

        dialog = UiKit.CreateImage(root, box, new Vector2(0f, 185f), new Vector2(1400f, 299f)).rectTransform;
        UiKit.SetAnchor(dialog, 0.5f, 0f);
        tagImage = UiKit.CreateImage(dialog, nameTag, new Vector2(-420f, 142f), new Vector2(460f, 100f));
        speaker = UiKit.CreateText(tagImage.transform, "", 36f, new Vector2(0f, 2f), new Vector2(440f, 70f));
        speaker.color = Color.white;
        text = UiKit.CreateText(dialog, "", 50f, new Vector2(0f, 2f), new Vector2(1240f, 190f));
        TMP_Text next = UiKit.CreateText(dialog, "Click to continue", 26f, new Vector2(510f, -98f), new Vector2(300f, 40f));
        next.color = new Color(0.9f, 0.5f, 0.7f);

        question = UiKit.CreateText(root, "Will you help the princess?", 64f, new Vector2(0f, 320f), new Vector2(1400f, 100f));
        UiKit.SetAnchor(question.rectTransform, 0.5f, 0f);
        UiKit.AddOutline(question, Color.white);
        yes = UiKit.CreateImage(root, button, new Vector2(0f, 180f), new Vector2(620f, 170f)).rectTransform;
        UiKit.SetAnchor(yes, 0.5f, 0f);
        TMP_Text yesText = UiKit.CreateText(yes, "Yes, I'll help!", 60f, new Vector2(0f, 8f), new Vector2(600f, 120f));
        UiKit.AddOutline(yesText, Color.white);

        TMP_Text skip = UiKit.CreateText(root, "Esc - Skip", 32f, new Vector2(-130f, -50f), new Vector2(240f, 50f));
        UiKit.SetAnchor(skip.rectTransform, 1f, 1f);
        UiKit.AddOutline(skip, Color.white);

        veil = UiKit.CreateImage(root, null, Vector2.zero, Vector2.zero);
        UiKit.Stretch(veil.rectTransform);
    }

    public IEnumerator Play(string playerName)
    {
        if (playerName == lastPlayer) yield break;
        lastPlayer = playerName;

        HideUi();
        screen.SetActive(true);
        yield return Fade(0f, 1f);
        PrepareStage();
        StartCoroutine(Fade(1f, 0f));

        yield return WalkToUs();
        yield return Knock();
        yield return Say("Voice_P1", "Knock, knock! Hello? Is anybody there?", "Wave");
        yield return Say("Voice_P2", "Oh, thank goodness, you're here! My candy friends are lost!", "Talk");
        yield return Say("Voice_P3", "The ball is tonight... but without them, it means nothing.", "Sad");
        yield return SoldierComes();
        yield return Say("Voice_S1", "Ha! You planned a party without us? Then no candy for you!", "Angry", true);
        MoveCamera(NearCamera, NearLook, 2.5f);
        princess.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        yield return Say("Voice_P4", "Oh no, the gingerbread soldiers! Will you help me find my friends?", "Talk");
        yield return Ask();
        yield return Celebrate();

        HideUi();
        yield return Fade(0f, 1f);
        GameAudio.StopVoice();
        ClearStage();
        // Pembe perde geri sayim baslarken acilir.
        StartCoroutine(EndRoutine());
    }

    IEnumerator EndRoutine()
    {
        yield return null;
        yield return Fade(1f, 0f);
        screen.SetActive(false);
    }

    void HideUi()
    {
        dialog.gameObject.SetActive(false);
        yes.gameObject.SetActive(false);
        question.gameObject.SetActive(false);
        foreach (Image image in rings) image.enabled = false;
    }

    // Gercek karakterler gizlenir, sahnede kopyalari oynar. Boylece oyun hic bozulmaz.
    void PrepareStage()
    {
        skipped = false;
        PrincessAnim princessSource = FindAnyObjectByType<PrincessAnim>();
        SoldierAnim soldierSource = FindAnyObjectByType<SoldierAnim>();
        princess = CreateActor(princessSource.gameObject, princessAnimator, DoorSpot);
        soldier = CreateActor(soldierSource.gameObject, soldierAnimator, SoldierFar);
        soldier.gameObject.SetActive(false);
        hand = princess.gameObject.AddComponent<StoryHand>();

        Hide(princessSource.GetComponentInParent<PlayerMove>());
        foreach (SoldierAI item in FindObjectsByType<SoldierAI>(FindObjectsSortMode.None)) Hide(item);
        foreach (Sweet item in FindObjectsByType<Sweet>(FindObjectsSortMode.None)) Hide(item);

        CastleGate gate = FindAnyObjectByType<CastleGate>();
        if (gate != null) gate.SetOpen(true);

        cam = Camera.main.transform;
        cam.position = WideCamera;
        look = WideLook;
        MoveCamera(WideCamera, WideLook, 1f);
        playing = true;
    }

    void Hide(Component owner)
    {
        foreach (Renderer item in owner.GetComponentsInChildren<Renderer>())
        {
            if (!item.enabled) continue;
            item.enabled = false;
            hidden.Add(item);
        }
    }

    static Animator CreateActor(GameObject source, RuntimeAnimatorController controller, Vector3 position)
    {
        GameObject actor = Instantiate(source, source.transform.parent);
        foreach (MonoBehaviour script in actor.GetComponents<MonoBehaviour>()) script.enabled = false;
        actor.transform.SetParent(null, true);
        position.y = source.transform.position.y;
        actor.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 180f, 0f));

        Animator animator = actor.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.speed = 1f;
        return animator;
    }

    void ClearStage()
    {
        playing = false;
        Destroy(princess.gameObject);
        Destroy(soldier.gameObject);
        foreach (Renderer item in hidden) item.enabled = true;
        hidden.Clear();
    }

    void Update()
    {
        if (!playing) return;
        if (Input.GetKeyDown(KeyCode.Escape)) skipped = true;

        float step = 1f - Mathf.Exp(-UiKit.DeltaTime * cameraSpeed);
        shake = Mathf.MoveTowards(shake, 0f, UiKit.DeltaTime * 0.35f);
        cam.position = Vector3.Lerp(cam.position, cameraGoal, step);
        look = Vector3.Lerp(look, lookGoal, step);
        cam.LookAt(look + Random.insideUnitSphere * shake);
    }

    void MoveCamera(Vector3 position, Vector3 target, float speed)
    {
        cameraGoal = position;
        lookGoal = target;
        cameraSpeed = speed;
    }

    static bool Pressed()
    {
        return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
    }

    static void Pose(Animator actor, string state)
    {
        actor.CrossFadeInFixedTime(state, 0.25f, 0, 0f);
    }

    IEnumerator WalkToUs()
    {
        Pose(princess, "Walk");
        yield return Walk(princess.transform, TalkSpot, WalkTime, true);
        Pose(princess, "Idle");
        yield return Wait(0.5f);
    }

    IEnumerator Walk(Transform actor, Vector3 target, float duration, bool zoom = false)
    {
        Vector3 start = actor.position;
        target.y = start.y;
        actor.rotation = Quaternion.LookRotation(target - start);
        for (float time = 0f; time < duration && !skipped; time += UiKit.DeltaTime)
        {
            // Prenses yaklasirken kamera da ona yaklasir.
            if (zoom && time > duration * 0.3f) MoveCamera(NearCamera, NearLook, 1.4f);
            actor.position = Vector3.Lerp(start, target, time / duration);
            yield return null;
            // Sahne erken kapandiysa oyuncu silinmis olabilir.
            if (actor == null) yield break;
        }
        actor.position = target;
    }

    // Uc kere cama vurur: el uzanir, ekran titrer, halkalar yayilir.
    IEnumerator Knock()
    {
        float[] hits = { 0.02f, 0.26f, 0.5f };
        Vector3 rest = princess.transform.position + new Vector3(-0.32f, 2.5f, -1f);
        for (float time = 0f; time < 0.35f && !skipped; time += UiKit.DeltaTime)
        {
            hand.target = rest;
            hand.weight = Mathf.SmoothStep(0f, 1f, time / 0.35f);
            yield return null;
        }

        if (!skipped) GameAudio.Play("Knock", 1.5f);
        int next = 0;
        Vector2 center = Vector2.zero;
        for (float time = 0f; time < 1.1f && !skipped; time += UiKit.DeltaTime)
        {
            hand.weight = 1f - Mathf.Clamp01((time - 0.8f) / 0.3f);
            float push = 0f;
            for (int i = 0; i < hits.Length; i++)
            {
                push = Mathf.Max(push, 1f - Mathf.Abs(time - hits[i]) / 0.09f);
                // Halka, vurulan yerden disari dogru buyur.
                float t = (time - hits[i]) / 0.5f;
                rings[i].enabled = t > 0f && t < 1f;
                rings[i].rectTransform.anchoredPosition = center;
                rings[i].transform.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, t);
                rings[i].color = new Color(1f, 1f, 1f, 1f - t);
            }
            hand.target = rest + Vector3.back * (0.22f * push);
            if (next < hits.Length && time >= hits[next])
            {
                next++;
                shake = 0.05f;
                Vector2 point = Camera.main.WorldToScreenPoint(hand.target);
                center = UiKit.ScreenToCanvas((RectTransform)transform, point);
            }
            yield return null;
        }
        hand.weight = 0f;
        foreach (Image image in rings) image.enabled = false;
    }

    IEnumerator SoldierComes()
    {
        if (skipped) yield break;
        dialog.gameObject.SetActive(false);
        Pose(princess, "Idle");
        princess.transform.rotation = Quaternion.Euler(0f, 130f, 0f);
        soldier.gameObject.SetActive(true);
        Pose(soldier, "Run");
        GameAudio.Play("Caught");
        MoveCamera(SoldierCamera, SoldierLook, 2.5f);
        yield return Walk(soldier.transform, SoldierSpot, 1.5f);
        soldier.transform.rotation = Quaternion.Euler(0f, 190f, 0f);
    }

    // Yazi sesle birlikte harf harf gelir. Ilk tiklama yaziyi tamamlar, ikincisi gecer.
    IEnumerator Say(string voice, string sentence, string pose, bool bySoldier = false)
    {
        if (skipped) yield break;
        Pose(bySoldier ? soldier : princess, pose);
        dialog.gameObject.SetActive(true);
        speaker.text = bySoldier ? "Gingerbread Soldier" : "Princess";
        tagImage.color = bySoldier ? new Color(0.85f, 0.5f, 0.25f) : new Color(1f, 0.45f, 0.72f);
        text.text = sentence;
        text.maxVisibleCharacters = 0;
        yield return null;

        float length = Mathf.Max(GameAudio.Say(voice), sentence.Length / 22f);
        bool full = false;
        for (float time = 0f; time < length + 0.8f && !skipped; time += UiKit.DeltaTime)
        {
            float typed = time / (length * 0.8f);
            if (Pressed())
            {
                if (full || typed >= 1f) break;
                full = true;
            }
            text.maxVisibleCharacters = full ? sentence.Length : (int)(typed * sentence.Length);
            dialog.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, UiKit.EaseOutBack(time / 0.25f));
            yield return null;
        }
        GameAudio.StopVoice();
        if (!bySoldier) yield break;
        Pose(soldier, "Idle");
    }

    IEnumerator Ask()
    {
        if (skipped) yield break;
        dialog.gameObject.SetActive(false);
        question.gameObject.SetActive(true);
        yes.gameObject.SetActive(true);
        Pose(princess, "Idle");
        yield return null;

        for (float time = 0f; !skipped; time += UiKit.DeltaTime)
        {
            float appear = UiKit.EaseOutBack(time / 0.35f);
            bool hover = RectTransformUtility.RectangleContainsScreenPoint(yes, Input.mousePosition);
            yes.localScale = Vector3.one * (appear * (hover ? 1.12f : 1f + 0.04f * Mathf.Sin(time * 4f)));
            question.transform.localScale = Vector3.one * appear;

            bool key = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
            if (key) ClickBubbles.Pop(yes.position);
            if (key || hover && Input.GetMouseButtonDown(0)) break;
            yield return null;
        }
        yes.gameObject.SetActive(false);
        question.gameObject.SetActive(false);
    }

    // Prenses sevinir, asker kacar.
    IEnumerator Celebrate()
    {
        if (skipped) yield break;
        GameAudio.Play("Sparkle");
        Sparkles.Burst(TalkSpot + new Vector3(-1.2f, 2.8f, 0f), UiKit.Candy[0]);
        Sparkles.Burst(TalkSpot + new Vector3(1.2f, 2.8f, 0f), UiKit.Candy[1]);
        Pose(soldier, "Run");
        StartCoroutine(Walk(soldier.transform, SoldierFar, 1.6f));
        StartCoroutine(Hop());
        yield return Say("Voice_P5", "Yay! Thank you! Let's go save the ball!", "Wave");
    }

    IEnumerator Hop()
    {
        Vector3 ground = princess.transform.position;
        for (float time = 0f; time < 1.2f && playing; time += UiKit.DeltaTime)
        {
            princess.transform.position = ground + Vector3.up * (Mathf.Abs(Mathf.Sin(time / 0.4f * Mathf.PI)) * 0.3f);
            yield return null;
        }
        if (playing) princess.transform.position = ground;
    }

    IEnumerator Wait(float seconds)
    {
        for (float time = 0f; time < seconds && !skipped; time += UiKit.DeltaTime) yield return null;
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < 1f; t += UiKit.DeltaTime * 2.5f)
        {
            veil.color = new Color(Pink.r, Pink.g, Pink.b, Mathf.Lerp(from, to, t));
            yield return null;
        }
        veil.color = new Color(Pink.r, Pink.g, Pink.b, to);
    }
}
