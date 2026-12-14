using UnityEngine;
using UnityEngine.UI;

// Askerler yavaslayinca ekranin kenarlari buz tutar ve kar yagar.
public class SnowScreen : MonoBehaviour
{
    public Sprite frost;
    public Sprite snowflake;
    public float fadeTime = 0.5f;

    const int FlakeCount = 50;

    CanvasGroup group;
    RectTransform[] flakes;
    float[] speeds;

    void Awake()
    {
        // Arayuzu kendisi kurar. Sirasi -1: yazilarin arkasinda kalir.
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        Image tint = CreateImage(null, new Color(0.6f, 0.85f, 1f, 0.16f));
        Stretch(tint.rectTransform);
        Image edge = CreateImage(frost, Color.white);
        Stretch(edge.rectTransform);

        flakes = new RectTransform[FlakeCount];
        speeds = new float[FlakeCount];
        for (int i = 0; i < FlakeCount; i++)
        {
            flakes[i] = CreateImage(snowflake, new Color(1f, 1f, 1f, Random.Range(0.5f, 1f))).rectTransform;
            flakes[i].sizeDelta = Vector2.one * Random.Range(22f, 60f);
            flakes[i].anchoredPosition = new Vector2(Random.Range(-1000f, 1000f), Random.Range(-600f, 600f));
            speeds[i] = Random.Range(120f, 280f);
        }
    }

    void Update()
    {
        float target = PowerUps.SoldiersSlowed ? 1f : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, target, Time.deltaTime / fadeTime);
        if (group.alpha <= 0f) return;

        for (int i = 0; i < FlakeCount; i++)
        {
            Vector2 pos = flakes[i].anchoredPosition;
            pos.y -= speeds[i] * Time.deltaTime;
            pos.x += Mathf.Sin(Time.time * 1.5f + i) * 50f * Time.deltaTime;
            if (pos.y < -620f) pos = new Vector2(Random.Range(-1000f, 1000f), 620f);
            flakes[i].anchoredPosition = pos;
            flakes[i].localRotation = Quaternion.Euler(0f, 0f, Time.time * 40f + i * 25f);
        }
    }

    Image CreateImage(Sprite sprite, Color color)
    {
        Image image = new GameObject("Snow", typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(transform, false);
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
