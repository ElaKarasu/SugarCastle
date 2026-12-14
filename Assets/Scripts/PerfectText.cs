using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Butun dostlar toplaninca ekrana gelen rengarenk "PERFECT!" yazisi. Oyunu durdurmaz.
public class PerfectText : MonoBehaviour
{
    public Sprite star;
    public float showTime = 2.5f;

    const string Word = "PERFECT!";
    const int StarCount = 20;

    readonly Color[] colors =
    {
        new Color(1f, 0.35f, 0.6f), new Color(1f, 0.6f, 0.25f), new Color(1f, 0.8f, 0.2f), new Color(0.35f, 0.8f, 0.5f),
        new Color(0.3f, 0.75f, 0.95f), new Color(0.6f, 0.5f, 1f), new Color(0.9f, 0.45f, 0.9f), new Color(1f, 0.35f, 0.6f)
    };
    readonly TMP_Text[] letters = new TMP_Text[Word.Length];
    readonly Image[] stars = new Image[StarCount];

    GameObject screen;
    CanvasGroup group;
    TMP_Text subtitle;
    Coroutine routine;

    void Awake()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        screen = new GameObject("PerfectScreen", typeof(RectTransform), typeof(CanvasGroup));
        screen.transform.SetParent(transform, false);
        group = screen.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        for (int i = 0; i < StarCount; i++)
        {
            stars[i] = new GameObject("Star", typeof(RectTransform)).AddComponent<Image>();
            stars[i].transform.SetParent(screen.transform, false);
            stars[i].sprite = star;
            stars[i].color = colors[i % colors.Length];
            stars[i].raycastTarget = false;
            stars[i].rectTransform.sizeDelta = Vector2.one * 80f;
        }

        for (int i = 0; i < Word.Length; i++)
        {
            letters[i] = CreateText(Word[i].ToString(), 190f);
            letters[i].color = colors[i];
            AddOutline(letters[i]);
        }
        subtitle = CreateText("Take them to the castle!", 54f);
        subtitle.color = new Color(0.45f, 0.25f, 0.4f);
        AddOutline(subtitle);
        screen.SetActive(false);
    }

    public void Show()
    {
        if (routine != null) StopCoroutine(routine);
        GameAudio.Play("Perfect");
        // Prensesin "Perfect!" sesi, dosya varsa calar.
        GameAudio.Say("Voice_Perfect");
        routine = StartCoroutine(ShowRoutine());
    }

    public void Hide()
    {
        if (routine != null) StopCoroutine(routine);
        screen.SetActive(false);
    }

    IEnumerator ShowRoutine()
    {
        screen.SetActive(true);
        for (float time = 0f; time < showTime; time += Time.deltaTime)
        {
            group.alpha = Mathf.Clamp01((showTime - time) / 0.4f);

            for (int i = 0; i < letters.Length; i++)
            {
                // Harfler sirayla ziplayarak gelir, sonra dalgalanir.
                float t = Mathf.Clamp01((time - i * 0.06f) / 0.35f);
                float wave = Mathf.Sin(time * 6f - i * 0.6f) * 14f * t;
                letters[i].rectTransform.anchoredPosition = new Vector2((i - (Word.Length - 1) * 0.5f) * 135f, 210f + wave);
                letters[i].transform.localScale = Vector3.one * EaseOutBack(t);
            }
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, 60f);
            subtitle.transform.localScale = Vector3.one * EaseOutBack(Mathf.Clamp01((time - 0.6f) / 0.3f));

            for (int i = 0; i < StarCount; i++)
            {
                float life = Mathf.Repeat(time * 0.7f + i * 0.37f, 1f);
                float angle = i * 2.4f;
                Vector2 direction = new Vector2(Mathf.Cos(angle) * 1.6f, Mathf.Sin(angle) * 0.7f);
                stars[i].rectTransform.anchoredPosition = new Vector2(0f, 180f) + direction * Mathf.Lerp(120f, 560f, life);
                stars[i].transform.localScale = Vector3.one * Mathf.Sin(life * Mathf.PI);
                stars[i].transform.localRotation = Quaternion.Euler(0f, 0f, time * 150f);
            }
            yield return null;
        }
        screen.SetActive(false);
    }

    TMP_Text CreateText(string content, float size)
    {
        TextMeshProUGUI text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(screen.transform, false);
        text.text = content;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    static void AddOutline(TMP_Text text)
    {
        Material material = text.fontMaterial;
        material.EnableKeyword("OUTLINE_ON");
        material.SetFloat("_FaceDilate", 0.25f);
        material.SetFloat("_OutlineWidth", 0.25f);
        material.SetColor("_OutlineColor", Color.white);
        text.UpdateMeshPadding();
    }

    static float EaseOutBack(float t)
    {
        t -= 1f;
        return 1f + t * t * (2.7f * t + 1.7f);
    }
}
