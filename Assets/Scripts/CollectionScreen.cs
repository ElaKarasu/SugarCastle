using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Giris ekranindaki koleksiyon: 12 kart, ilerlemeler ve gorevler.
public class CollectionScreen : MonoBehaviour
{
    public Sprite[] cards;
    public Sprite[] silverCards;
    public Sprite button;
    public Sprite box;
    public Sprite star;
    public Sprite glow;
    public Sprite crown;
    public Sprite slipper;

    const int Columns = 6;
    const int GlitterCount = 40;
    const float CardWidth = 250f;

    static CollectionScreen instance;

    readonly CardView[] views = new CardView[Cards.All.Length];
    readonly Image[] glitter = new Image[GlitterCount];
    GameObject screen;
    TMP_Text title;
    TMP_Text detail;
    RectTransform back;

    RectTransform openButton;
    TMP_Text openText;
    string shownName;
    float time;

    public bool IsOpen
    {
        get { return screen.activeSelf; }
    }

    // Ismin yanindaki minik isaret: hepsi tamamsa tac, Cinderella ise cam ayakkabi.
    public static Sprite GetBadge(string playerName)
    {
        if (instance == null) return null;
        string special = Cards.GetTitle(playerName);
        if (special == "") return null;
        return special == "Cinderella" ? instance.slipper : instance.crown;
    }

    void Awake()
    {
        instance = this;
        UiKit.SetupCanvas(gameObject, 55);
        screen = UiKit.CreateScreen(transform);
        Transform root = screen.transform;

        Image veil = UiKit.CreateImage(root, null, Vector2.zero, Vector2.zero);
        veil.color = new Color(0.99f, 0.8f, 0.9f, 0.97f);
        UiKit.Stretch(veil.rectTransform);
        for (int i = 0; i < GlitterCount; i++)
        {
            glitter[i] = UiKit.CreateImage(root, i % 2 == 0 ? star : glow, Vector2.zero, Vector2.one * Random.Range(18f, 50f));
            glitter[i].color = UiKit.Candy[i % UiKit.Candy.Length];
        }

        title = UiKit.CreateText(root, "", 84f, new Vector2(0f, 465f), new Vector2(1300f, 120f));
        title.color = new Color(1f, 0.38f, 0.66f);
        UiKit.AddOutline(title, Color.white);

        Image detailBox = UiKit.CreateImage(root, box, new Vector2(0f, -440f), new Vector2(1500f, 170f));
        detail = UiKit.CreateText(detailBox.transform, "", 38f, Vector2.zero, new Vector2(1380f, 120f));

        for (int i = 0; i < views.Length; i++)
        {
            Vector2 spot = new Vector2((i % Columns - (Columns - 1) * 0.5f) * 285f, i < Columns ? 205f : -160f);
            views[i] = new CardView(root, spot, CardWidth);
        }

        back = UiKit.CreateImage(root, button, new Vector2(820f, 465f), new Vector2(230f, 80f)).rectTransform;
        UiKit.CreateText(back, "Back", 38f, new Vector2(0f, 3f), new Vector2(220f, 70f));
    }

    // Giris ekrani bu butonu kendi uzerine koyar.
    public void AddButton(Transform parent)
    {
        if (openButton != null) return;
        openButton = UiKit.CreateImage(parent, button, new Vector2(645f, -470f), new Vector2(460f, 110f)).rectTransform;
        openText = UiKit.CreateText(openButton, "", 40f, new Vector2(0f, 4f), new Vector2(430f, 90f));
        shownName = null;
    }

    // Giris ekrani her karede cagirir. Tiklaninca koleksiyonu acar.
    public void UpdateButton(string playerName)
    {
        if (shownName != playerName)
        {
            shownName = playerName;
            openText.text = "My Cards  " + Cards.Count(playerName.Trim()) + "/" + Cards.All.Length;
        }
        if (IsOpen) return;
        bool hover = IsOver(openButton);
        openButton.localScale = Vector3.one * (hover ? 1.1f : 1f);
        if (hover && Input.GetMouseButtonDown(0)) Open(playerName);
    }

    public void Open(string playerName)
    {
        playerName = playerName.Trim();
        string owner = playerName == "" ? "My Cards" : playerName + "'s Cards";
        title.text = owner + "   " + Cards.Count(playerName) + "/" + Cards.All.Length;
        for (int i = 0; i < views.Length; i++)
        {
            bool open = Cards.IsOpen(playerName, i);
            Cards.Info info = Cards.All[i];
            string progress = open ? "Collected!" : Cards.GetProgress(playerName, i) + " / " + info.goal;
            views[i].Set(open ? cards[i] : silverCards[i], info.title, "<size=145%>" + progress + "</size>", open);
        }
        time = 0f;
        screen.SetActive(true);
    }

    void Update()
    {
        if (!IsOpen) return;
        time += UiKit.DeltaTime;
        Countdown.DropGlitter(glitter, time);

        detail.text = "Point at a card to see its task!\n<size=80%>Collect all 12 to become One of a Kind and win the crown.</size>";
        for (int i = 0; i < views.Length; i++)
        {
            // Kartlar sirayla ziplayarak gelir, uzerine gelince buyur.
            float appear = UiKit.EaseOutBack((time - i * 0.04f) / 0.35f);
            bool hover = IsOver(views[i].rect);
            float goal = hover ? 1.12f : 1f;
            float size = Mathf.Lerp(views[i].rect.localScale.x, goal, UiKit.DeltaTime * 14f);
            views[i].rect.localScale = Vector3.one * (time < 0.9f ? appear : size);
            views[i].rect.localRotation = Quaternion.Euler(0f, 0f, hover ? Mathf.Sin(time * 7f) * 2.5f : 0f);
            if (hover) detail.text = "<color=#E0559A>" + Cards.All[i].title + "</color>\n" + Cards.All[i].task;
        }

        bool overBack = IsOver(back);
        back.localScale = Vector3.one * (overBack ? 1.12f : 1f);
        if (Input.GetKeyDown(KeyCode.Escape) || overBack && Input.GetMouseButtonDown(0)) screen.SetActive(false);
    }

    static bool IsOver(RectTransform rect)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition);
    }
}
