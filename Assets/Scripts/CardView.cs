using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ekrandaki tek bir kart: resmi, adi ve altindaki kucuk yazisi.
public class CardView
{
    const float Ratio = 499f / 360f;

    public readonly RectTransform rect;
    readonly Image image;
    readonly TMP_Text title;
    readonly TMP_Text info;

    public CardView(Transform parent, Vector2 position, float width)
    {
        float height = width * Ratio;
        image = UiKit.CreateImage(parent, null, position, new Vector2(width, height));
        rect = image.rectTransform;

        title = UiKit.CreateText(rect, "", width * 0.1f, new Vector2(0f, height * -0.208f), new Vector2(width * 0.72f, height * 0.09f));
        title.textWrappingMode = TextWrappingModes.NoWrap;
        info = UiKit.CreateText(rect, "", width * 0.058f, new Vector2(0f, height * -0.322f), new Vector2(width * 0.7f, height * 0.13f));
    }

    public void Set(Sprite sprite, string titleText, string infoText, bool open)
    {
        image.sprite = sprite;
        title.text = titleText;
        info.text = infoText;
        // Kapali kartin yazisi da gumus gri olur.
        title.color = info.color = open ? UiKit.Plum : new Color(0.45f, 0.48f, 0.58f);
    }
}
