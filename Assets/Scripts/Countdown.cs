using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyunun basindaki isiltili 3-2-1 geri sayimi.
public class Countdown : MonoBehaviour
{
    public Sprite frame;
    public Sprite rays;
    public Sprite glow;
    public Sprite star;
    public float stepTime = 0.95f;

    const int StarCount = 18;
    const int GlitterCount = 45;

    static readonly string[] Steps = { "3", "2", "1", "GO!" };

    readonly Image[] stars = new Image[StarCount];
    readonly Image[] glitter = new Image[GlitterCount];
    GameObject screen;
    CanvasGroup group;
    Image raysImage;
    Image glowImage;
    RectTransform medal;
    TMP_Text number;
    TMP_Text title;

    void Awake()
    {
        UiKit.SetupCanvas(gameObject, 40);
        screen = UiKit.CreateScreen(transform);
        group = screen.AddComponent<CanvasGroup>();

        Image veil = UiKit.CreateImage(screen.transform, null, Vector2.zero, Vector2.zero);
        veil.color = new Color(0.36f, 0.16f, 0.42f, 0.6f);
        UiKit.Stretch(veil.rectTransform);

        raysImage = UiKit.CreateImage(screen.transform, rays, new Vector2(0f, 30f), Vector2.one * 1700f);
        raysImage.color = new Color(1f, 0.85f, 0.5f, 0.4f);
        glowImage = UiKit.CreateImage(screen.transform, glow, new Vector2(0f, 30f), Vector2.one * 1100f);

        for (int i = 0; i < GlitterCount; i++)
        {
            glitter[i] = UiKit.CreateImage(screen.transform, i % 3 == 0 ? star : glow, Vector2.zero, Vector2.one * Random.Range(18f, 48f));
            glitter[i].color = UiKit.Candy[i % UiKit.Candy.Length];
        }
        for (int i = 0; i < StarCount; i++)
        {
            stars[i] = UiKit.CreateImage(screen.transform, star, Vector2.zero, Vector2.one * 95f);
            stars[i].color = UiKit.Candy[i % UiKit.Candy.Length];
        }

        medal = UiKit.CreateImage(screen.transform, frame, new Vector2(0f, 60f), Vector2.one * 640f).rectTransform;
        number = UiKit.CreateText(medal, "", 300f, new Vector2(0f, -32f), new Vector2(520f, 420f));
        number.color = new Color(1f, 0.35f, 0.62f);
        UiKit.AddOutline(number, Color.white);
        title = UiKit.CreateText(screen.transform, "The ball is about to begin!", 64f, new Vector2(0f, -365f), new Vector2(1500f, 100f));
        UiKit.AddOutline(title, Color.white);
    }

    public IEnumerator Play()
    {
        screen.SetActive(true);
        float total = Steps.Length * stepTime;
        int lastStep = -1;
        for (float time = 0f; time < total; time += UiKit.DeltaTime)
        {
            int step = Mathf.Min((int)(time / stepTime), Steps.Length - 1);
            float t = time / stepTime - step;
            bool last = step == Steps.Length - 1;

            number.text = Steps[step];
            if (step != lastStep) GameAudio.Play(last ? "Go" : "Tick");
            lastStep = step;
            number.fontSize = last ? 190f : 300f;
            // Sayi ziplayarak gelir, sonunda kuculur.
            float size = UiKit.EaseOutBack(t / 0.35f) * (last ? 1f : 1f - Mathf.Clamp01((t - 0.82f) / 0.18f));
            number.transform.localScale = Vector3.one * size;
            number.transform.localRotation = Quaternion.Euler(0f, 0f, (1f - Mathf.Clamp01(t / 0.35f)) * 25f);

            medal.localScale = Vector3.one * (UiKit.EaseOutBack(time / 0.5f) * (1f + 0.05f * Mathf.Sin(t * Mathf.PI)));
            medal.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 2.5f) * 3f);
            raysImage.transform.localRotation = Quaternion.Euler(0f, 0f, time * 25f);
            glowImage.color = new Color(1f, 0.92f, 0.75f, Mathf.Lerp(0.9f, 0.35f, t));
            title.transform.localScale = Vector3.one * (UiKit.EaseOutBack((time - 0.2f) / 0.4f) * (1f + 0.03f * Mathf.Sin(time * 6f)));

            // Her sayida cercevenin arkasindan yildizlar sacilir.
            float spread = 1f - (1f - t) * (1f - t);
            for (int i = 0; i < StarCount; i++)
            {
                float angle = (i + step * 0.5f) * Mathf.PI * 2f / StarCount;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                stars[i].rectTransform.anchoredPosition = new Vector2(0f, 30f) + direction * Mathf.Lerp(240f, i % 2 == 0 ? 620f : 480f, spread);
                stars[i].transform.localScale = Vector3.one * (1f - t);
                stars[i].transform.localRotation = Quaternion.Euler(0f, 0f, time * 160f);
            }

            DropGlitter(glitter, time);
            group.alpha = Mathf.Min(Mathf.Clamp01(time / 0.25f), Mathf.Clamp01((total - time) / 0.3f));
            yield return null;
        }
        screen.SetActive(false);
    }

    // Yukaridan suzulen, goz kirpan simler. Son ekranda da kullanilir.
    public static void DropGlitter(Image[] pieces, float time)
    {
        for (int i = 0; i < pieces.Length; i++)
        {
            float x = Mathf.Repeat(i * 0.618f, 1f) * 2000f - 1000f + Mathf.Sin(time + i) * 40f;
            float y = 620f - Mathf.Repeat(i * 0.37f + time * (0.1f + 0.02f * (i % 5)), 1f) * 1240f;
            pieces[i].rectTransform.anchoredPosition = new Vector2(x, y);
            pieces[i].transform.localRotation = Quaternion.Euler(0f, 0f, time * 60f + i * 30f);
            pieces[i].transform.localScale = Vector3.one * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(time * 3f + i)));
        }
    }
}
