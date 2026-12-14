using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Son ekran: prenses kenardan cikar, goz kirpar ve balo davetini soyler.
public class EndingScreen : MonoBehaviour
{
    public Sprite princessOpen;
    public Sprite princessWink;
    public Sprite box;
    public Sprite star;
    public Sprite glow;
    public Sprite[] crowns;
    public float messageTime = 4f;
    public float boardTime = 7f;
    public float lettersPerSecond = 32f;
    [TextArea(4, 8)] public string message =
        "You saved all our friends and became the Princess of the Ball!\n" +
        "After this tough mission, we made peace with the soldiers and invited them to the ball too.\n" +
        "Let the party begin!";

    const int GlitterCount = 40;

    readonly Image[] glitter = new Image[GlitterCount];
    GameObject screen;
    Image veil;
    Image princess;
    RectTransform dialog;
    TMP_Text title;
    TMP_Text text;
    TMP_Text hint;
    ScoreBoard board;
    string playerName;
    string titleAfter;

    void Awake()
    {
        UiKit.SetupCanvas(gameObject, 30);
        screen = UiKit.CreateScreen(transform);

        veil = UiKit.CreateImage(screen.transform, null, Vector2.zero, Vector2.zero);
        UiKit.Stretch(veil.rectTransform);
        for (int i = 0; i < GlitterCount; i++)
        {
            glitter[i] = UiKit.CreateImage(screen.transform, i % 2 == 0 ? star : glow, Vector2.zero, Vector2.one * Random.Range(20f, 55f));
            glitter[i].color = UiKit.Candy[i % UiKit.Candy.Length];
        }

        title = UiKit.CreateText(screen.transform, "Ball saved!", 130f, new Vector2(300f, 330f), new Vector2(1200f, 180f));
        title.color = new Color(1f, 0.4f, 0.68f);
        UiKit.AddOutline(title, Color.white);

        dialog = UiKit.CreateImage(screen.transform, box, new Vector2(330f, -20f), new Vector2(1180f, 452f)).rectTransform;
        text = UiKit.CreateText(dialog, message, 42f, Vector2.zero, new Vector2(1000f, 340f));
        text.paragraphSpacing = 18f;
        board = new ScoreBoard(dialog, crowns, Vector2.zero, 900f, 70f, 5);
        board.root.SetActive(false);
        hint = UiKit.CreateText(screen.transform, "Press R to play again", 44f, new Vector2(330f, -320f), new Vector2(1180f, 80f));
        UiKit.AddOutline(hint, Color.white);

        princess = UiKit.CreateImage(screen.transform, princessOpen, Vector2.zero, Vector2.one * 780f);
        UiKit.SetAnchor(princess.rectTransform, 0f, 0f);
        princess.rectTransform.pivot = new Vector2(0.5f, 0f);
    }

    // rank: siralamadaki yeri (0 = birinci).
    public void Show(string newName, float time, int rank)
    {
        playerName = newName;
        hint.text = "Your time " + HighScores.FormatTime(time) + "   -   Press R to play again";
        titleAfter = rank >= 0 && rank < HighScores.Titles.Length
            ? newName + " is the " + HighScores.Titles[rank] + "!"
            : "Number " + (rank + 1) + " on the list!";
        screen.SetActive(true);
        GameAudio.Play("Win");
        StartCoroutine(ShowRoutine());
    }

    IEnumerator ShowRoutine()
    {
        text.maxVisibleCharacters = 0;
        int length = message.Length;
        float time = 0f;
        float boardShownAt = 0f;
        DanceParty party = FindAnyObjectByType<DanceParty>();
        while (true)
        {
            veil.color = new Color(0.98f, 0.72f, 0.86f, 0.55f * Mathf.Clamp01(time / 0.5f));
            Countdown.DropGlitter(glitter, time);

            // Prenses sol kenardan egilerek cikar, sonra hafifce sallanir.
            float enter = UiKit.EaseOutBack((time - 0.3f) / 0.7f);
            princess.rectTransform.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-480f, 350f, enter), -15f);
            float sway = Mathf.Sin(time * 2f) * 2.5f;
            princess.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(30f, -5f, enter) + sway);

            // Iki saniyede bir goz kirpar.
            bool wink = time > 1.6f && Mathf.Repeat(time - 1.6f, 2.2f) < 0.65f;
            princess.sprite = wink ? princessWink : princessOpen;

            title.transform.localScale = Vector3.one * (UiKit.EaseOutBack((time - 0.1f) / 0.5f) * (1f + 0.03f * Mathf.Sin(time * 4f)));
            dialog.localScale = Vector3.one * UiKit.EaseOutBack((time - 0.9f) / 0.4f);

            // Yazi harf harf gelir.
            int letters = Mathf.FloorToInt((time - 1.4f) * lettersPerSecond);
            text.maxVisibleCharacters = Mathf.Clamp(letters, 0, length);
            // Mesaj okununca (ya da tiklayinca) siralama gelir.
            float readTime = 1.4f + length / lettersPerSecond + messageTime;
            bool skip = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
            // Ilk tiklama yaziyi tamamlar, sonraki siralamaya gecer.
            if (skip && letters < length)
            {
                time = 1.4f + length / lettersPerSecond;
                skip = false;
            }
            if (!board.root.activeSelf)
            {
                if (time > readTime || skip)
                {
                    ShowBoard();
                    boardShownAt = time;
                }
            }
            else if (party != null && (time > boardShownAt + boardTime || skip))
            {
                yield return PartyRoutine(party);
                yield break;
            }
            hint.alpha = letters > length ? 0.6f + 0.4f * Mathf.Sin(time * 4f) : 0f;

            time += UiKit.DeltaTime;
            yield return null;
        }
    }

    // Ekran pembeye doner, arkasinda balo kurulur, sonra dans baslar.
    IEnumerator PartyRoutine(DanceParty party)
    {
        princess.gameObject.SetActive(false);
        dialog.gameObject.SetActive(false);
        hint.gameObject.SetActive(false);
        title.gameObject.SetActive(false);
        Color pink = new Color(1f, 0.8f, 0.9f);
        for (float t = 0f; t < 1f; t += UiKit.DeltaTime * 2.5f)
        {
            veil.color = new Color(pink.r, pink.g, pink.b, Mathf.Lerp(0.55f, 1f, t));
            yield return null;
        }

        party.Begin();
        title.text = "Let the party begin!";
        title.fontSize = 120f;
        title.rectTransform.anchoredPosition = new Vector2(0f, 400f);
        title.rectTransform.sizeDelta = new Vector2(1700f, 180f);
        title.gameObject.SetActive(true);
        hint.text = "Press R to play again";
        hint.rectTransform.anchoredPosition = new Vector2(0f, -490f);
        hint.gameObject.SetActive(true);

        for (float time = 0f; ; time += Time.deltaTime)
        {
            veil.color = new Color(pink.r, pink.g, pink.b, 1f - Mathf.Clamp01(time / 0.8f));
            float size = UiKit.EaseOutBack((time - 0.5f) / 0.5f) * (1f - Mathf.Clamp01((time - 5f) / 0.4f));
            title.transform.localScale = Vector3.one * (size * (1f + 0.04f * Mathf.Sin(time * 8f)));
            hint.alpha = 0.6f + 0.4f * Mathf.Sin(time * 4f);
            Countdown.DropGlitter(glitter, time);
            yield return null;
        }
    }

    void ShowBoard()
    {
        text.gameObject.SetActive(false);
        board.Refresh(playerName);
        board.root.SetActive(true);
        title.text = titleAfter;
        title.fontSize = 76f;
    }
}
