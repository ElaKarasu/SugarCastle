using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Fareyle tiklanan yerde sabun balonu patlar ve parilti sacar.
public class ClickBubbles : MonoBehaviour
{
    public Sprite bubble;
    public Sprite star;

    const int StarCount = 10;
    const int SmallCount = 5;
    const float GrowTime = 0.12f;
    const float TotalTime = 0.75f;

    static ClickBubbles instance;

    void Awake()
    {
        instance = this;
        UiKit.SetupCanvas(gameObject, 100);
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0)) Pop(Input.mousePosition);
    }

    // screenPoint: ekrandaki yer (piksel).
    public static void Pop(Vector2 screenPoint)
    {
        GameAudio.Play("Click");
        if (instance != null) instance.StartCoroutine(instance.PopRoutine(screenPoint));
    }

    IEnumerator PopRoutine(Vector2 screenPoint)
    {
        RectTransform root = new GameObject("Pop", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        root.anchoredPosition = UiKit.ScreenToCanvas((RectTransform)transform, screenPoint);

        Image big = UiKit.CreateImage(root, bubble, Vector2.zero, Vector2.one * 130f);
        Image[] stars = new Image[StarCount];
        for (int i = 0; i < StarCount; i++)
        {
            stars[i] = UiKit.CreateImage(root, star, Vector2.zero, Vector2.one * Random.Range(28f, 52f));
            stars[i].color = UiKit.Candy[i % UiKit.Candy.Length];
        }
        Image[] small = new Image[SmallCount];
        for (int i = 0; i < SmallCount; i++)
            small[i] = UiKit.CreateImage(root, bubble, Vector2.zero, Vector2.one * Random.Range(22f, 44f));

        for (float time = 0f; time < TotalTime; time += UiKit.DeltaTime)
        {
            // Buyuk balon siser, sonra "pop" diye kaybolur.
            float grow = Mathf.Clamp01(time / GrowTime);
            big.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.1f, grow);
            big.enabled = grow < 1f;

            float t = Mathf.Clamp01((time - GrowTime) / (TotalTime - GrowTime));
            float spread = 1f - (1f - t) * (1f - t);
            for (int i = 0; i < StarCount; i++)
            {
                float angle = i * Mathf.PI * 2f / StarCount;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                stars[i].enabled = grow >= 1f;
                stars[i].rectTransform.anchoredPosition = direction * Mathf.Lerp(45f, i % 2 == 0 ? 130f : 95f, spread);
                stars[i].transform.localScale = Vector3.one * (1f - t);
                stars[i].transform.localRotation = Quaternion.Euler(0f, 0f, t * 200f);
            }
            // Kucuk balonlar yukari suzulur.
            for (int i = 0; i < SmallCount; i++)
            {
                small[i].enabled = grow >= 1f;
                float x = (i - (SmallCount - 1) * 0.5f) * 32f + Mathf.Sin(time * 9f + i * 2f) * 8f;
                small[i].rectTransform.anchoredPosition = new Vector2(x, t * (90f + i % 3 * 35f));
                small[i].color = new Color(1f, 1f, 1f, 1f - t);
            }
            yield return null;
        }
        Destroy(root.gameObject);
    }
}
