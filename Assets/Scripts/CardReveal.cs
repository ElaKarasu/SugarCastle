using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// Yeni kart acilinca: gumus kart gelir, ekran titrer, kart doner ve renklenir.
// Cinderella icin saat gece yarisini vurur, 12 kart tamamlaninca tac gelir.
public class CardReveal : MonoBehaviour
{
    public Sprite[] cards;
    public Sprite[] silverCards;
    public Sprite rays;
    public Sprite glow;
    public Sprite star;
    public Sprite clock;
    public Sprite crown;

    const int StarCount = 90;
    const int GlitterCount = 45;

    static readonly Color Gold = new Color(1f, 0.83f, 0.35f);
    static readonly Color PlumVeil = new Color(0.3f, 0.12f, 0.36f, 0.82f);
    static readonly Color NightVeil = new Color(0.05f, 0.06f, 0.24f, 0.97f);

    readonly Image[] glitter = new Image[GlitterCount];
    readonly Image[] stars = new Image[StarCount];
    readonly Vector2[] starStarts = new Vector2[StarCount];
    readonly Vector2[] starSpeeds = new Vector2[StarCount];
    readonly float[] starAges = new float[StarCount];
    readonly CardView[] ring = new CardView[Cards.All.Length];

    GameObject screen;
    RectTransform shaker;
    CanvasGroup group;
    Image veil;
    Image raysImage;
    Image glowImage;
    Image flash;
    Image clockImage;
    Image crownImage;
    RectTransform hourHand;
    RectTransform minuteHand;
    CardView card;
    TMP_Text header;
    TMP_Text footer;
    TMP_Text bigName;

    Transform cam;
    Quaternion camRotation;
    bool busy;
    float now;
    float shake;
    float shine;
    int nextStar;

    void Awake()
    {
        UiKit.SetupCanvas(gameObject, 90);
        screen = UiKit.CreateScreen(transform);
        group = screen.AddComponent<CanvasGroup>();
        Transform root = screen.transform;

        veil = UiKit.CreateImage(root, null, Vector2.zero, Vector2.zero);
        UiKit.Stretch(veil.rectTransform);
        for (int i = 0; i < GlitterCount; i++)
        {
            glitter[i] = UiKit.CreateImage(root, i % 3 == 0 ? star : glow, Vector2.zero, Vector2.one * Random.Range(16f, 46f));
            glitter[i].color = UiKit.Candy[i % UiKit.Candy.Length];
        }

        shaker = new GameObject("Shaker", typeof(RectTransform)).GetComponent<RectTransform>();
        shaker.SetParent(root, false);
        raysImage = UiKit.CreateImage(shaker, rays, Vector2.zero, Vector2.one * 1900f);
        glowImage = UiKit.CreateImage(shaker, glow, Vector2.zero, Vector2.one * 1300f);

        clockImage = UiKit.CreateImage(shaker, clock, Vector2.zero, Vector2.one * 620f);
        hourHand = CreateHand(170f, 26f);
        minuteHand = CreateHand(235f, 16f);

        for (int i = 0; i < ring.Length; i++) ring[i] = new CardView(shaker, Vector2.zero, 190f);
        card = new CardView(shaker, Vector2.zero, 450f);
        crownImage = UiKit.CreateImage(shaker, crown, Vector2.zero, Vector2.one * 330f);

        for (int i = 0; i < StarCount; i++)
        {
            stars[i] = UiKit.CreateImage(shaker, star, Vector2.zero, Vector2.one * Random.Range(45f, 95f));
            starAges[i] = 1f;
        }

        header = CreateTitle(120f, 430f);
        footer = CreateTitle(46f, -440f);
        bigName = CreateTitle(190f, -70f);

        flash = UiKit.CreateImage(root, null, Vector2.zero, Vector2.zero);
        UiKit.Stretch(flash.rectTransform);
    }

    TMP_Text CreateTitle(float size, float y)
    {
        TMP_Text text = UiKit.CreateText(shaker, "", size, new Vector2(0f, y), new Vector2(1800f, size * 1.7f));
        text.color = new Color(1f, 0.38f, 0.66f);
        UiKit.AddOutline(text, Color.white);
        return text;
    }

    RectTransform CreateHand(float length, float width)
    {
        Image hand = UiKit.CreateImage(clockImage.transform, null, Vector2.zero, new Vector2(width, length));
        hand.color = new Color(0.23f, 0.2f, 0.44f);
        hand.rectTransform.pivot = new Vector2(0.5f, 0.08f);
        return hand.rectTransform;
    }

    void Update()
    {
        if (!busy)
        {
            if (Cards.NewCards.Count > 0 && CanInterrupt()) StartCoroutine(InterruptRoutine());
            return;
        }

        float delta = UiKit.DeltaTime;
        now += delta;
        Countdown.DropGlitter(glitter, now);
        raysImage.transform.localRotation = Quaternion.Euler(0f, 0f, now * 30f);
        raysImage.color = new Color(Gold.r, Gold.g, Gold.b, 0.75f * shine);
        glowImage.color = new Color(1f, 0.93f, 0.7f, shine);
        glowImage.transform.localScale = Vector3.one * (0.6f + 0.5f * shine + 0.04f * Mathf.Sin(now * 9f));

        // Hem arayuz hem oyun kamerasi titrer.
        shake = Mathf.MoveTowards(shake, 0f, delta * 1.5f);
        shaker.anchoredPosition = Random.insideUnitCircle * (shake * 34f);
        cam.rotation = camRotation * Quaternion.Euler(Random.insideUnitSphere * (shake * 1.6f));

        Color white = flash.color;
        white.a = Mathf.MoveTowards(white.a, 0f, delta * 1.8f);
        flash.color = white;
        MoveStars(delta);
    }

    // Oyun oynanirken araya girebilir. Geri sayimda, guc kartinda ve kale sahnesinde bekler.
    static bool CanInterrupt()
    {
        GameManager game = GameManager.Instance;
        return Time.timeScale > 0f && !game.Waiting && !game.Entering && !game.IsOver;
    }

    IEnumerator InterruptRoutine()
    {
        Time.timeScale = 0f;
        yield return ShowAll();
        if (!GameManager.Instance.IsOver) Time.timeScale = 1f;
    }

    // Sirada bekleyen butun yeni kartlari gosterir.
    public IEnumerator ShowAll()
    {
        // Baska bir kart aciliyorsa once onun bitmesini bekler.
        while (busy) yield return null;
        if (Cards.NewCards.Count == 0) yield break;
        cam = Camera.main.transform;
        camRotation = cam.rotation;
        busy = true;
        while (Cards.NewCards.Count > 0)
        {
            int index = Cards.NewCards.Dequeue();
            Prepare();
            if (index == Cards.All.Length) yield return ShowEverything();
            else if (index == (int)CardId.Cinderella) yield return ShowCinderella();
            else yield return ShowCard(index);

            yield return Over(0.3f, t => group.alpha = 1f - t);
            screen.SetActive(false);
        }
        busy = false;
        cam.rotation = camRotation;
    }

    void Prepare()
    {
        header.text = footer.text = bigName.text = "";
        card.rect.localScale = Vector3.zero;
        clockImage.transform.localScale = Vector3.zero;
        crownImage.enabled = false;
        foreach (CardView view in ring) view.rect.localScale = Vector3.zero;
        for (int i = 0; i < StarCount; i++) starAges[i] = 1f;
        flash.color = new Color(1f, 1f, 1f, 0f);
        veil.color = PlumVeil;
        shine = shake = 0f;
        group.alpha = 0f;
        screen.SetActive(true);
    }

    IEnumerator ShowCard(int index)
    {
        yield return OpenCard(index, 1.2f, 0.7f, 1, "CardOpen");
        yield return PopText(header, "New Card!", 120f);
        int count = Cards.Count(Cards.CurrentPlayer);
        yield return PopText(footer, "My Cards " + count + "/" + Cards.All.Length + "   -   Click to continue", 46f);
        yield return Hold(2.2f, 0f);
    }

    // Gumus kart gelir, titrer, doner ve renklenir.
    IEnumerator OpenCard(int index, float shakeTime, float flipTime, int turns, string sound)
    {
        Cards.Info info = Cards.All[index];
        card.Set(silverCards[index], info.title, info.task, false);
        yield return Over(0.45f, t =>
        {
            group.alpha = Mathf.Max(group.alpha, t);
            card.rect.localScale = Vector3.one * UiKit.EaseOutBack(t);
        });

        GameAudio.Play("CardShake");
        yield return Over(shakeTime, t =>
        {
            shake = 0.2f + t * 0.8f;
            shine = t * 0.7f;
            card.rect.localScale = Vector3.one * (1f + 0.12f * t);
            card.rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 55f) * 5f * t);
        });

        bool colored = false;
        yield return Over(flipTime, t =>
        {
            float angle = (1f - (1f - t) * (1f - t)) * 360f * turns;
            if (!colored && angle > 90f)
            {
                // Tam yan dondugu an renkli yuzu gelir.
                colored = true;
                card.Set(cards[index], info.title, info.task, true);
                flash.color = new Color(1f, 1f, 1f, 0.9f);
                shine = 1f;
                shake = 1f;
                Burst(Vector2.zero, 32, 1100f);
                GameAudio.Play(sound);
            }
            card.rect.localScale = new Vector3(Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad)), 1f, 1f) * 1.08f;
            card.rect.localRotation = Quaternion.identity;
        });
    }

    // En zor kart: saat gece yarisina gelir, uc kere calar, sonra kart acilir.
    IEnumerator ShowCinderella()
    {
        veil.color = NightVeil;
        StartCoroutine(PopText(header, "The clock strikes midnight...", 84f));
        int ticks = 0;
        yield return Over(2.6f, t =>
        {
            group.alpha = Mathf.Max(group.alpha, t * 6f);
            clockImage.transform.localScale = Vector3.one * UiKit.EaseOutBack(t * 5f);
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, 90f * (1f - t));
            hourHand.localRotation = Quaternion.Euler(0f, 0f, 7.5f * (1f - t));
            shine = 0.35f * t;
            if (t * 6f > ticks)
            {
                ticks++;
                GameAudio.Play("Tick", 0.7f);
            }
        });

        for (int i = 0; i < 3; i++)
        {
            GameAudio.Play("Gong");
            shake = 0.9f;
            Burst(Vector2.zero, 14, 800f);
            yield return Over(0.8f, t => clockImage.transform.localScale = Vector3.one * (1f + 0.15f * (1f - t)));
        }
        yield return Over(0.25f, t =>
        {
            clockImage.transform.localScale = Vector3.one * (1f - t);
            header.transform.localScale = Vector3.one * (1f - t);
        });

        yield return OpenCard((int)CardId.Cinderella, 1.9f, 1.4f, 3, "Cinderella");
        header.color = Gold;
        yield return PopText(header, "CINDERELLA", 160f);
        yield return PopText(footer, Cards.CurrentPlayer + " is the new Cinderella of the ball!", 58f);
        yield return Hold(7f, 0.45f);
        header.color = new Color(1f, 0.38f, 0.66f);
    }

    // 12 kart tamam: hepsi halka olup doner, ortada birlesir ve isme tac iner.
    IEnumerator ShowEverything()
    {
        veil.color = new Color(0.36f, 0.1f, 0.4f, 0.96f);
        for (int i = 0; i < ring.Length; i++) ring[i].Set(cards[i], Cards.All[i].title, "", true);
        StartCoroutine(PopText(header, "All 12 cards!", 100f));
        yield return Over(3.4f, t =>
        {
            group.alpha = Mathf.Max(group.alpha, t * 8f);
            shine = t * 0.6f;
            MoveRing(t, 1f);
        });
        GameAudio.Play("CardShake");
        yield return Over(1.2f, t =>
        {
            shake = t;
            shine = 0.6f + 0.4f * t;
            MoveRing(1f + t * 0.8f, 1f - t * t);
        });

        foreach (CardView view in ring) view.rect.localScale = Vector3.zero;
        flash.color = Color.white;
        shake = 1f;
        Burst(Vector2.zero, 50, 1300f);
        GameAudio.Play("OneOfAKind");

        bigName.text = Cards.CurrentPlayer;
        crownImage.enabled = true;
        yield return Over(0.9f, t =>
        {
            bigName.transform.localScale = Vector3.one * UiKit.EaseOutBack(t * 2f);
            // Tac yukaridan iner, konunca hafif ziplar.
            float fall = Mathf.Clamp01(t * 1.6f);
            float bounce = Mathf.Sin(Mathf.Clamp01((t - 0.62f) / 0.38f) * Mathf.PI) * 35f;
            crownImage.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(800f, 165f, fall * fall) + bounce);
        });
        header.color = Gold;
        yield return PopText(header, "ONE OF A KIND", 130f);
        yield return PopText(footer, "You will wear this crown in every game!", 54f);
        yield return Hold(7f, 0.4f);
        header.color = new Color(1f, 0.38f, 0.66f);
    }

    void MoveRing(float turn, float size)
    {
        for (int i = 0; i < ring.Length; i++)
        {
            float angle = (i / (float)ring.Length + turn * 0.45f) * Mathf.PI * 2f;
            ring[i].rect.anchoredPosition = new Vector2(Mathf.Cos(angle) * 700f, Mathf.Sin(angle) * 265f - 60f) * size;
            float appear = turn < 1f ? UiKit.EaseOutBack((turn - i * 0.04f) / 0.15f) : 1f;
            ring[i].rect.localScale = Vector3.one * (appear * Mathf.Lerp(0.4f, 1f, size));
        }
    }

    IEnumerator PopText(TMP_Text text, string content, float size)
    {
        text.text = content;
        text.fontSize = size;
        yield return Over(0.35f, t => text.transform.localScale = Vector3.one * UiKit.EaseOutBack(t));
    }

    // Bekler, tiklayinca gecer. burstEvery > 0 ise havai fisek gibi patlar.
    IEnumerator Hold(float seconds, float burstEvery)
    {
        float nextBurst = burstEvery;
        for (float time = 0f; time < seconds; time += UiKit.DeltaTime)
        {
            card.rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 2.5f) * 2f);
            header.transform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(time * 5f));
            if (burstEvery > 0f && time > nextBurst)
            {
                nextBurst += burstEvery;
                Burst(new Vector2(Random.Range(-800f, 800f), Random.Range(-200f, 420f)), 16, 420f);
                GameAudio.Play("Confetti", 0.4f);
            }
            if (time > 0.4f && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))) break;
            yield return null;
        }
    }

    static IEnumerator Over(float duration, Action<float> step)
    {
        for (float time = 0f; time < duration; time += UiKit.DeltaTime)
        {
            step(time / duration);
            yield return null;
        }
        step(1f);
    }

    void Burst(Vector2 center, int count, float power)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (i + Random.value * 0.7f) * Mathf.PI * 2f / count;
            starStarts[nextStar] = center;
            starSpeeds[nextStar] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (power * Random.Range(0.55f, 1f));
            starAges[nextStar] = 0f;
            stars[nextStar].color = i % 3 == 0 ? Color.white : UiKit.Candy[Random.Range(0, UiKit.Candy.Length)];
            nextStar = (nextStar + 1) % StarCount;
        }
    }

    void MoveStars(float delta)
    {
        for (int i = 0; i < StarCount; i++)
        {
            starAges[i] = Mathf.Min(1f, starAges[i] + delta / 1.1f);
            float t = starAges[i];
            float spread = 1f - (1f - t) * (1f - t);
            stars[i].enabled = t < 1f;
            stars[i].rectTransform.anchoredPosition = starStarts[i] + starSpeeds[i] * spread + Vector2.down * (t * t * 160f);
            stars[i].transform.localScale = Vector3.one * (1f - t);
            stars[i].transform.localRotation = Quaternion.Euler(0f, 0f, t * 260f + i * 20f);
        }
    }
}
