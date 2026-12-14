using System.Collections;
using UnityEngine;

// Parilti patlamasi: Sparkles.Burst(yer, renk) diye her yerden cagrilir.
public class Sparkles : MonoBehaviour
{
    public Sprite star;
    public Sprite glow;

    const int Count = 20;
    const float LifeTime = 1f;

    static readonly Color Pink = new Color(1f, 0.4f, 0.7f);

    static Sparkles instance;

    void Awake()
    {
        instance = this;
    }

    public static void Burst(Vector3 position, Color color)
    {
        if (instance != null) instance.StartCoroutine(instance.BurstRoutine(position, color));
    }

    IEnumerator BurstRoutine(Vector3 position, Color color)
    {
        Transform cam = Camera.main.transform;
        Transform root = new GameObject("Sparkles").transform;
        root.SetPositionAndRotation(position, cam.rotation);

        SpriteRenderer light = CreateSprite(root, glow, color);
        SpriteRenderer[] stars = new SpriteRenderer[Count];
        Vector2[] directions = new Vector2[Count];
        for (int i = 0; i < Count; i++)
        {
            stars[i] = CreateSprite(root, star, i % 2 == 0 ? Pink : color);
            float angle = (i + Random.value * 0.6f) * Mathf.PI * 2f / Count;
            directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.8f, 3.4f);
        }

        for (float time = 0f; time < LifeTime; time += Time.deltaTime)
        {
            float t = time / LifeTime;
            float spread = 1f - (1f - t) * (1f - t);
            root.rotation = cam.rotation;

            light.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, 3f, spread);
            light.color = new Color(color.r, color.g, color.b, 1f - t);
            for (int i = 0; i < Count; i++)
            {
                stars[i].transform.localPosition = directions[i] * spread;
                stars[i].transform.localRotation = Quaternion.Euler(0f, 0f, t * 180f);
                stars[i].transform.localScale = Vector3.one * ((1f - t) * 0.8f);
            }
            yield return null;
        }
        Destroy(root.gameObject);
    }

    static SpriteRenderer CreateSprite(Transform parent, Sprite sprite, Color color)
    {
        SpriteRenderer renderer = new GameObject("Sprite").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = 5;
        return renderer;
    }
}
