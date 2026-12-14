using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ekrana gelen buyuk guc karti ve sag ustteki sure ikonlari.
// Arayuzu kendisi kurar, Canvas'ta elle bir sey yapmak gerekmez.
public class PowerCard : MonoBehaviour
{
    public float showTime = 3f;

    [Header("Set by Tools > Create Power Ups")]
    public Sprite invisibleCard;
    public Sprite slowCard;
    public Sprite invisibleIcon;
    public Sprite slowIcon;
    public Sprite rays;
    public Sprite star;

    const float InTime = 0.5f;
    const float OutTime = 0.4f;
    const int StarCount = 18;

    readonly Image[] timerBacks = new Image[2];
    readonly Image[] timers = new Image[2];
    readonly Image[] stars = new Image[StarCount];

    GameObject screen;
    Image dim;
    Image raysImage;
    Image cardImage;
    Image iconImage;
    TMP_Text title;
    TMP_Text description;

    void Awake()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        CreateTimer(PowerType.Invisible, invisibleIcon);
        CreateTimer(PowerType.SlowSoldiers, slowIcon);

        screen = new GameObject("CardScreen", typeof(RectTransform));
        screen.transform.SetParent(transform, false);
        Stretch((RectTransform)screen.transform);

        dim = CreateImage("Dim", screen.transform, null, Vector2.zero);
        Stretch(dim.rectTransform);
        raysImage = CreateImage("Rays", screen.transform, rays, new Vector2(1700f, 1700f));
        for (int i = 0; i < StarCount; i++)
            stars[i] = CreateImage("Star", screen.transform, star, new Vector2(70f, 70f));

        cardImage = CreateImage("Card", screen.transform, null, new Vector2(620f, 860f));
        iconImage = CreateImage("Icon", cardImage.transform, null, new Vector2(400f, 400f));
        title = CreateText("Title", 66f, -198f, 80f);
        title.fontStyle = FontStyles.Bold;
        description = CreateText("Description", 36f, -290f, 100f);

        screen.SetActive(false);
    }

    // Oyun donmusken calisir, o yuzden unscaledDeltaTime kullanir.
    public IEnumerator Show(PowerType type, Sprite icon, string titleText, string descriptionText)
    {
        bool invisible = type == PowerType.Invisible;
        Color glow = invisible ? new Color(0.85f, 0.7f, 1f) : new Color(0.6f, 1f, 0.95f);
        Color dark = invisible ? new Color(0.36f, 0.2f, 0.66f) : new Color(0.08f, 0.4f, 0.5f);

        cardImage.sprite = invisible ? invisibleCard : slowCard;
        iconImage.sprite = icon;
        title.text = titleText;
        title.color = dark;
        description.text = descriptionText;
        description.color = dark;
        screen.SetActive(true);

        for (float time = 0f; time < showTime; time += Time.unscaledDeltaTime)
        {
            float show = Mathf.Clamp01(time / InTime);
            float hide = Mathf.Clamp01((time - (showTime - OutTime)) / OutTime);
            float visible = Mathf.SmoothStep(0f, 1f, show) * (1f - hide);

            dim.color = new Color(0.16f, 0.08f, 0.25f, 0.65f * visible);
            raysImage.color = new Color(glow.r, glow.g, glow.b, 0.75f * visible);
            raysImage.transform.localRotation = Quaternion.Euler(0f, 0f, time * 35f);
            raysImage.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, show);

            // Kart donerek ve ziplayarak gelir, sonunda kuculerek sag uste ucar.
            float scale = EaseOutBack(show) * (1f - hide * hide);
            float flip = Mathf.Cos((1f - Mathf.SmoothStep(0f, 1f, show)) * Mathf.PI * 2f);
            cardImage.transform.localScale = new Vector3(scale * flip, scale, 1f);
            cardImage.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 3f) * 2f);
            cardImage.rectTransform.anchoredPosition = new Vector2(780f, 420f) * (hide * hide);
            iconImage.rectTransform.anchoredPosition = new Vector2(0f, 112f + Mathf.Sin(time * 4f) * 12f);

            MoveStars(time, glow, 1f - hide);
            yield return null;
        }

        screen.SetActive(false);
    }

    // left: 1 dolu, 0 bitti.
    public void ShowTimer(PowerType type, float left)
    {
        int i = (int)type;
        bool active = left > 0f;
        timerBacks[i].gameObject.SetActive(active);
        if (active) timers[i].fillAmount = left;
    }

    void MoveStars(float time, Color color, float alpha)
    {
        for (int i = 0; i < StarCount; i++)
        {
            // Yildizlar kartin arkasindan surekli disari sacilir.
            float life = Mathf.Repeat(time * 0.8f + i * 0.37f, 1f);
            float angle = i * Mathf.PI * 2f / StarCount + i;
            float distance = Mathf.Lerp(250f, 800f, life);
            stars[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            stars[i].transform.localScale = Vector3.one * (Mathf.Sin(life * Mathf.PI) * (0.6f + i % 3 * 0.35f));
            stars[i].transform.localRotation = Quaternion.Euler(0f, 0f, time * 120f + i * 40f);
            Color starColor = i % 2 == 0 ? Color.white : color;
            starColor.a = alpha * Mathf.Clamp01(time / InTime);
            stars[i].color = starColor;
        }
    }

    void CreateTimer(PowerType type, Sprite icon)
    {
        int i = (int)type;
        // Arkada soluk ikon, onde sure azaldikca silinen ikon.
        timerBacks[i] = CreateImage("Timer_" + type, transform, icon, new Vector2(130f, 130f));
        timerBacks[i].color = new Color(1f, 1f, 1f, 0.3f);
        RectTransform rect = timerBacks[i].rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.anchoredPosition = new Vector2(-100f - i * 150f, -100f);

        timers[i] = CreateImage("Fill", rect, icon, new Vector2(130f, 130f));
        timers[i].type = Image.Type.Filled;
        timers[i].fillMethod = Image.FillMethod.Radial360;
        timers[i].fillOrigin = (int)Image.Origin360.Top;
        timerBacks[i].gameObject.SetActive(false);
    }

    static Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 size)
    {
        Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = size;
        return image;
    }

    TMP_Text CreateText(string name, float size, float y, float height)
    {
        TextMeshProUGUI text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(cardImage.transform, false);
        // Uzun yazi tek satira sigmazsa kuculur.
        text.enableAutoSizing = true;
        text.fontSizeMin = 20f;
        text.fontSizeMax = size;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.sizeDelta = new Vector2(460f, height);
        text.rectTransform.anchoredPosition = new Vector2(0f, y);
        return text;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // Hedefi biraz gecip geri gelen yumusak hareket.
    static float EaseOutBack(float t)
    {
        t -= 1f;
        return 1f + t * t * (2.7f * t + 1.7f);
    }
}
