using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Giris ekrani: oyunun amaci, kontroller, isim yazma ve siralama.
public class StartScreen : MonoBehaviour
{
    public Sprite panel;
    public Sprite keys;
    public Sprite keyE;
    public Sprite ghost;
    public Sprite snail;
    public Sprite nameField;
    public Sprite startButton;
    public Sprite star;
    public Sprite glow;
    public Sprite[] crowns;

    [Header("Title camera")]
    public Vector3 cameraPosition = new Vector3(0f, 8f, -3f);
    public Vector3 cameraTarget = new Vector3(0f, 5f, 18f);

    const int MaxLetters = 12;
    const int GlitterCount = 40;
    const string NameKey = "SugarCastleName";

    readonly Image[] glitter = new Image[GlitterCount];
    GameObject screen;
    CanvasGroup group;
    RectTransform title;
    RectTransform field;
    RectTransform button;
    TMP_Text nameText;
    TMP_Text hint;
    ScoreBoard board;
    CollectionScreen collection;
    Image badge;
    string badgeName;
    bool replaceName;
    float shakeLeft;

    public string PlayerName { get; private set; }

    void Awake()
    {
        UiKit.SetupCanvas(gameObject, 50);
        screen = UiKit.CreateScreen(transform);
        group = screen.AddComponent<CanvasGroup>();

        Image veil = UiKit.CreateImage(screen.transform, null, Vector2.zero, Vector2.zero);
        veil.color = new Color(1f, 0.75f, 0.88f, 0.18f);
        UiKit.Stretch(veil.rectTransform);
        for (int i = 0; i < GlitterCount; i++)
        {
            glitter[i] = UiKit.CreateImage(screen.transform, i % 2 == 0 ? star : glow, Vector2.zero, Vector2.one * Random.Range(18f, 50f));
            glitter[i].color = UiKit.Candy[i % UiKit.Candy.Length];
        }

        TMP_Text titleText = UiKit.CreateText(screen.transform, "Sugar Castle Escape", 125f, new Vector2(0f, 440f), new Vector2(1800f, 170f));
        titleText.color = new Color(1f, 0.38f, 0.66f);
        UiKit.AddOutline(titleText, Color.white);
        title = titleText.rectTransform;

        CreateHowToPlay();

        Transform scores = CreatePanel(645f, "Best Times");
        board = new ScoreBoard(scores, crowns, new Vector2(0f, -35f), 450f, 94f, 5);

        field = UiKit.CreateImage(screen.transform, nameField, new Vector2(0f, -255f), new Vector2(560f, 117f)).rectTransform;
        nameText = UiKit.CreateText(field, "", 50f, new Vector2(0f, 2f), new Vector2(520f, 90f));
        TMP_Text label = UiKit.CreateText(screen.transform, "Write your name", 42f, new Vector2(0f, -165f), new Vector2(700f, 60f));
        UiKit.AddOutline(label, Color.white);

        // Taci veya cam ayakkabisi olanin isareti isminin yaninda cikar.
        badge = UiKit.CreateImage(screen.transform, null, new Vector2(-330f, -250f), Vector2.one * 92f);
        badge.enabled = false;

        button = UiKit.CreateImage(screen.transform, startButton, new Vector2(0f, -385f), new Vector2(400f, 124f)).rectTransform;
        TMP_Text start = UiKit.CreateText(button, "START", 58f, new Vector2(0f, 5f), new Vector2(380f, 100f));
        UiKit.AddOutline(start, Color.white);
        hint = UiKit.CreateText(screen.transform, "or press Enter", 32f, new Vector2(0f, -472f), new Vector2(600f, 50f));
        UiKit.AddOutline(hint, Color.white);
    }

    Transform CreatePanel(float x, string header)
    {
        Transform box = UiKit.CreateImage(screen.transform, panel, new Vector2(x, -70f), new Vector2(580f, 677f)).transform;
        TMP_Text text = UiKit.CreateText(box, header, 50f, new Vector2(0f, 245f), new Vector2(500f, 70f));
        text.color = new Color(1f, 0.38f, 0.66f);
        return box;
    }

    void CreateHowToPlay()
    {
        Transform box = CreatePanel(-645f, "How to Play");
        UiKit.CreateText(box, "Find your 5 candy friends, hide from the soldiers and take everyone to the castle!\nBe fast, finish 5 rounds!",
            28f, new Vector2(0f, 133f), new Vector2(470f, 170f));

        UiKit.CreateImage(box, keys, new Vector2(0f, -25f), new Vector2(400f, 125f));
        UiKit.CreateText(box, "Move", 28f, new Vector2(0f, -108f), new Vector2(300f, 40f));

        CreateLine(box, keyE, -158f, "Raise the bridge (candy lever)");
        CreateLine(box, ghost, -212f, "Soldiers can't see you");
        CreateLine(box, snail, -266f, "Soldiers slow down");
    }

    static void CreateLine(Transform box, Sprite icon, float y, string content)
    {
        UiKit.CreateImage(box, icon, new Vector2(-212f, y), Vector2.one * 52f);
        TMP_Text text = UiKit.CreateText(box, content, 25f, new Vector2(35f, y), new Vector2(420f, 50f));
        text.alignment = TextAlignmentOptions.Left;
    }

    // Oyuncu baslayana kadar bekler.
    public IEnumerator Play()
    {
        PlayerName = PlayerPrefs.GetString(NameKey, "");
        // Yeni oyuncu yazmaya baslayinca eski isim silinir.
        replaceName = PlayerName != "";
        board.Refresh("");
        screen.SetActive(true);

        collection = FindAnyObjectByType<CollectionScreen>();
        if (collection != null) collection.AddButton(screen.transform);

        Transform cam = Camera.main.transform;
        float time = 0f;
        yield return null;

        while (true)
        {
            time += UiKit.DeltaTime;
            if (collection != null)
            {
                collection.UpdateButton(PlayerName);
                ShowBadge();
                // Koleksiyon acikken isim yazilmaz.
                if (collection.IsOpen)
                {
                    yield return null;
                    continue;
                }
            }
            bool start = ReadKeyboard();
            if (start) ClickBubbles.Pop(button.position);
            bool hover = RectTransformUtility.RectangleContainsScreenPoint(button, Input.mousePosition);
            if (hover && Input.GetMouseButtonDown(0)) start = true;

            if (start && PlayerName.Trim() != "") break;
            if (start)
            {
                hint.text = "Write your name first!";
                shakeLeft = 0.4f;
            }

            Animate(time, hover);
            cam.position = cameraPosition + new Vector3(Mathf.Sin(time * 0.3f) * 1.5f, 0f, 0f);
            cam.LookAt(cameraTarget);
            yield return null;
        }

        PlayerName = PlayerName.Trim();
        PlayerPrefs.SetString(NameKey, PlayerName);
        for (float t = 0f; t < 1f; t += UiKit.DeltaTime * 4f)
        {
            // Buton balon gibi sisip kaybolur.
            button.localScale = Vector3.one * (1.12f + 0.4f * t);
            group.alpha = 1f - t;
            yield return null;
        }
        screen.SetActive(false);
    }

    void ShowBadge()
    {
        if (badgeName == PlayerName) return;
        badgeName = PlayerName;
        badge.sprite = CollectionScreen.GetBadge(PlayerName.Trim());
        badge.enabled = badge.sprite != null;
    }

    // Enter'a basilinca true dondurur.
    bool ReadKeyboard()
    {
        foreach (char c in Input.inputString)
        {
            if (c == '\n' || c == '\r') return true;
            GameAudio.Play("Type");
            if (c == '\b')
            {
                if (replaceName) PlayerName = "";
                else if (PlayerName.Length > 0) PlayerName = PlayerName.Substring(0, PlayerName.Length - 1);
                replaceName = false;
            }
            else if (char.IsLetterOrDigit(c) || c == ' ')
            {
                if (replaceName) PlayerName = "";
                replaceName = false;
                if (PlayerName.Length < MaxLetters) PlayerName += c;
            }
        }
        return false;
    }

    void Animate(float time, bool hover)
    {
        group.alpha = Mathf.Clamp01(time / 0.4f);
        Countdown.DropGlitter(glitter, time);
        title.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(time * 2.5f));
        title.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.6f) * 1.2f);
        button.localScale = Vector3.one * (hover ? 1.12f : 1f + 0.04f * Mathf.Sin(time * 4f));

        shakeLeft = Mathf.Max(0f, shakeLeft - UiKit.DeltaTime);
        field.anchoredPosition = new Vector2(Mathf.Sin(time * 50f) * shakeLeft * 40f, field.anchoredPosition.y);

        // Yanip sonen imlec.
        string caret = Mathf.Repeat(time, 1f) < 0.5f ? "|" : "<alpha=#00>|";
        nameText.text = PlayerName + caret;
        nameText.color = replaceName ? new Color(0.75f, 0.55f, 0.68f) : UiKit.Plum;
    }
}
