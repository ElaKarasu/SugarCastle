using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Siralama listesi. Hem giris ekrani hem son ekran kullanir.
public class ScoreBoard
{
    public readonly GameObject root;

    readonly TMP_Text[] ranks;
    readonly TMP_Text[] names;
    readonly TMP_Text[] times;
    readonly Image[] crowns;
    readonly Image[] badges;
    readonly TMP_Text emptyText;

    public ScoreBoard(Transform parent, Sprite[] crownSprites, Vector2 position, float width, float rowHeight, int rowCount)
    {
        root = new GameObject("ScoreBoard", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        root.GetComponent<RectTransform>().anchoredPosition = position;

        ranks = new TMP_Text[rowCount];
        names = new TMP_Text[rowCount];
        times = new TMP_Text[rowCount];
        crowns = new Image[crownSprites.Length];
        badges = new Image[rowCount];
        float left = -width * 0.5f;

        for (int i = 0; i < rowCount; i++)
        {
            float y = ((rowCount - 1) * 0.5f - i) * rowHeight;
            if (i < crowns.Length)
                crowns[i] = UiKit.CreateImage(root.transform, crownSprites[i], new Vector2(left + 35f, y), Vector2.one * 62f);
            ranks[i] = UiKit.CreateText(root.transform, "", 34f, new Vector2(left + 35f, y), new Vector2(70f, rowHeight));
            names[i] = UiKit.CreateText(root.transform, "", 34f, new Vector2(20f, y), new Vector2(width - 120f, rowHeight));
            names[i].alignment = TextAlignmentOptions.Left;
            names[i].lineSpacing = -15f;
            names[i].textWrappingMode = TextWrappingModes.NoWrap;
            times[i] = UiKit.CreateText(root.transform, "", 34f, new Vector2(width * 0.5f - 80f, y), new Vector2(160f, rowHeight));
            times[i].alignment = TextAlignmentOptions.Right;
            badges[i] = UiKit.CreateImage(root.transform, null, Vector2.zero, Vector2.one * 44f);
        }
        emptyText = UiKit.CreateText(root.transform, "No one yet!\nBe the first Ball Queen!", 34f, Vector2.zero, new Vector2(width, 200f));
    }

    // highlight: bu isim pembe yazilir.
    public void Refresh(string highlight)
    {
        List<HighScores.Entry> entries = HighScores.Load();
        emptyText.gameObject.SetActive(entries.Count == 0);

        for (int i = 0; i < names.Length; i++)
        {
            bool used = i < entries.Count;
            string title = used ? HighScores.GetTitle(entries[i], i) : "";
            bool crowned = title != "";

            if (i < crowns.Length) crowns[i].enabled = crowned;
            ranks[i].text = used && !crowned ? (i + 1) + "." : "";
            names[i].text = used ? entries[i].name + (crowned ? "\n<size=72%><color=#E0559A>" + title + "</color></size>" : "") : "";
            times[i].text = !used ? "" : entries[i].finished ? HighScores.FormatTime(entries[i].time) : "Round " + entries[i].round;

            // Kart unvani olanlarin isminin yaninda minik tac ya da cam ayakkabi durur.
            badges[i].sprite = used ? CollectionScreen.GetBadge(entries[i].name) : null;
            badges[i].enabled = badges[i].sprite != null;
            if (badges[i].enabled)
            {
                RectTransform row = names[i].rectTransform;
                float left = row.anchoredPosition.x - row.sizeDelta.x * 0.5f;
                float end = left + names[i].GetPreferredValues(entries[i].name).x;
                badges[i].rectTransform.anchoredPosition = new Vector2(end + 30f, row.anchoredPosition.y + (crowned ? 14f : 0f));
            }

            bool mine = used && HighScores.IsSame(entries[i].name, highlight);
            names[i].color = times[i].color = mine ? new Color(1f, 0.3f, 0.6f) : UiKit.Plum;
        }
    }
}
