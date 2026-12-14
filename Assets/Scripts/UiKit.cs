using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ekranlarin ortak parcalari: canvas, resim, yazi ve ziplama egrisi.
public static class UiKit
{
    public static readonly Color Plum = new Color(0.48f, 0.2f, 0.4f);

    public static readonly Color[] Candy =
    {
        new Color(1f, 0.5f, 0.75f), new Color(1f, 0.85f, 0.35f), new Color(0.55f, 0.85f, 1f),
        new Color(0.75f, 0.6f, 1f), new Color(0.6f, 0.92f, 0.75f)
    };

    // Oyun donukken de calisir, yukleme takilmalarini yumusatir.
    public static float DeltaTime
    {
        get { return Mathf.Min(Time.unscaledDeltaTime, 0.05f); }
    }

    public static void SetupCanvas(GameObject go, int order)
    {
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    public static GameObject CreateScreen(Transform parent)
    {
        GameObject screen = new GameObject("Screen", typeof(RectTransform));
        screen.transform.SetParent(parent, false);
        Stretch(screen.GetComponent<RectTransform>());
        screen.SetActive(false);
        return screen;
    }

    public static Image CreateImage(Transform parent, Sprite sprite, Vector2 position, Vector2 size)
    {
        Image image = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.raycastTarget = false;
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        return image;
    }

    public static TMP_Text CreateText(Transform parent, string content, float fontSize, Vector2 position, Vector2 size)
    {
        TextMeshProUGUI text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = Plum;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = size;
        return text;
    }

    public static void SetAnchor(RectTransform rect, float x, float y)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(x, y);
    }

    // Ekrandaki pikseli canvas icindeki yere cevirir.
    public static Vector2 ScreenToCanvas(RectTransform canvas, Vector2 screenPoint)
    {
        Vector2 point;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screenPoint, null, out point);
        return point;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public static void AddOutline(TMP_Text text, Color color)
    {
        Material material = text.fontMaterial;
        material.EnableKeyword("OUTLINE_ON");
        material.SetFloat("_FaceDilate", 0.25f);
        material.SetFloat("_OutlineWidth", 0.25f);
        material.SetColor("_OutlineColor", color);
        text.UpdateMeshPadding();
    }

    // 0'dan 1'e gider, sonda hafifce tasip geri gelir.
    public static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + t * t * (2.7f * t + 1.7f);
    }
}
