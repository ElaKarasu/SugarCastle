using TMPro;
using UnityEngine;

// Oyuncunun adi prensesin ustunde hafif soluk yazar. Unvani ve taci varsa onlar da gorunur.
public class NameTag : MonoBehaviour
{
    public float height = 4.6f;
    [Range(0f, 1f)] public float alpha = 0.7f;

    Transform player;
    TextMeshPro text;
    SpriteRenderer badge;

    void Awake()
    {
        player = GameObject.FindWithTag("Player").transform;

        text = new GameObject("Name").AddComponent<TextMeshPro>();
        text.transform.SetParent(transform, false);
        text.fontSize = 7f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.sortingOrder = 6;
        UiKit.AddOutline(text, Color.white);

        badge = new GameObject("Badge").AddComponent<SpriteRenderer>();
        badge.transform.SetParent(transform, false);
        badge.sortingOrder = 6;
        SetVisible(false);
    }

    public void Show(string playerName)
    {
        string special = Cards.GetTitle(playerName);
        text.text = special == "" ? playerName : playerName + "\n<size=62%>" + special + "</size>";
        // Unvan varsa yazi biraz yukari cikar, prensesin basini kapatmaz.
        float up = special == "" ? 0f : 0.9f;
        text.transform.localPosition = new Vector3(0f, up, 0f);

        badge.sprite = CollectionScreen.GetBadge(playerName);
        if (badge.sprite == null) return;
        // Minik tac ismin sol yaninda durur.
        float nameWidth = text.GetPreferredValues(playerName).x;
        badge.transform.localScale = Vector3.one * (0.95f / badge.sprite.bounds.size.x);
        badge.transform.localPosition = new Vector3(-nameWidth * 0.5f - 0.65f, up + 0.3f, 0f);
    }

    void LateUpdate()
    {
        GameManager game = GameManager.Instance;
        SetVisible(!game.Waiting && !game.Entering && !game.IsOver);

        transform.position = new Vector3(player.position.x, height, player.position.z);
        transform.rotation = Camera.main.transform.rotation;

        // Hayaletken isim de iyice solar.
        float fade = PowerUps.PlayerInvisible ? alpha * 0.45f : alpha;
        text.color = new Color(1f, 0.36f, 0.64f);
        text.alpha = fade;
        badge.color = new Color(1f, 1f, 1f, Mathf.Min(1f, fade + 0.2f));
    }

    void SetVisible(bool visible)
    {
        text.gameObject.SetActive(visible);
        badge.gameObject.SetActive(visible);
    }
}
