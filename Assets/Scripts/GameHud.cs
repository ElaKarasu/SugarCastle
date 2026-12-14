using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Sol ustteki butonlar: dalgalanan bayrak, sallanan seker ve yanip sonen kalp.
public class GameHud : MonoBehaviour
{
    public Sprite button;
    public Sprite flag;
    public Sprite candy;
    public Sprite heart;
    public Sprite clock;

    const int Round = 0, Sweets = 1, Lives = 2;

    readonly RectTransform[] buttons = new RectTransform[3];
    readonly Image[] icons = new Image[3];
    readonly TMP_Text[] texts = new TMP_Text[3];
    readonly float[] pops = new float[3];
    int lives = 3;
    TMP_Text timeText;
    Image clockIcon;

    void Awake()
    {
        UiKit.SetupCanvas(gameObject, 1);
        Sprite[] sprites = { flag, candy, heart };
        for (int i = 0; i < 3; i++)
        {
            Image image = UiKit.CreateImage(transform, button, new Vector2(232f, -85f - i * 118f), new Vector2(340f, 105f));
            buttons[i] = image.rectTransform;
            UiKit.SetAnchor(buttons[i], 0f, 1f);

            texts[i] = UiKit.CreateText(buttons[i], "", 40f, new Vector2(38f, 4f), new Vector2(250f, 80f));
            icons[i] = UiKit.CreateImage(buttons[i], sprites[i], new Vector2(-132f, 4f), Vector2.one * 108f);
        }

        // Sure ortada, yukarida durur.
        Image timer = UiKit.CreateImage(transform, button, new Vector2(0f, -75f), new Vector2(340f, 105f));
        UiKit.SetAnchor(timer.rectTransform, 0.5f, 1f);
        timeText = UiKit.CreateText(timer.transform, "00:00", 50f, new Vector2(38f, 4f), new Vector2(250f, 80f));
        clockIcon = UiKit.CreateImage(timer.transform, clock, new Vector2(-128f, 6f), Vector2.one * 112f);

        // Bayrak direginden, seker tepesinden sallanir.
        SetPivot(icons[Round].rectTransform, new Vector2(0.23f, 0.1f));
        SetPivot(icons[Sweets].rectTransform, new Vector2(0.5f, 1f));
    }

    public void Show(int round, int totalRounds, int sweets, int totalSweets, int newLives)
    {
        lives = newLives;
        SetText(Round, "Round " + round + "/" + totalRounds);
        SetText(Sweets, "Sweets " + sweets + "/" + totalSweets);
        SetText(Lives, "Lives " + newLives);
    }

    public void ShowTime(float time)
    {
        string content = HighScores.FormatTime(time);
        if (timeText.text != content) timeText.text = content;
        // Saat her saniye tik tak sallanir.
        float side = Mathf.FloorToInt(time) % 2 == 0 ? 8f : -8f;
        clockIcon.transform.localRotation = Quaternion.Lerp(clockIcon.transform.localRotation, Quaternion.Euler(0f, 0f, side), UiKit.DeltaTime * 12f);
    }

    void SetText(int index, string content)
    {
        if (texts[index].text == content) return;
        texts[index].text = content;
        // Deger degisince buton hoplar.
        pops[index] = 1f;
    }

    void Update()
    {
        float time = Time.unscaledTime;
        for (int i = 0; i < 3; i++)
        {
            pops[i] = Mathf.MoveTowards(pops[i], 0f, UiKit.DeltaTime * 2.5f);
            buttons[i].localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(pops[i] * Mathf.PI));
        }

        icons[Round].transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 2.2f) * 7f);
        icons[Round].transform.localScale = new Vector3(1f + Mathf.Sin(time * 5f) * 0.07f, 1f, 1f);
        icons[Sweets].transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 3f) * 18f);

        // Son canda kalp daha hizli atar.
        float beat = Mathf.Abs(Mathf.Sin(time * (lives <= 1 ? 6f : 3f)));
        icons[Lives].transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.15f, beat);
        icons[Lives].color = new Color(1f, 1f, 1f, Mathf.Lerp(0.45f, 1f, beat));
    }

    // Donme noktasini degistirir ama ikonu yerinde tutar.
    static void SetPivot(RectTransform rect, Vector2 pivot)
    {
        rect.anchoredPosition += Vector2.Scale(pivot - rect.pivot, rect.sizeDelta);
        rect.pivot = pivot;
    }
}
