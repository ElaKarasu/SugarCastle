using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// Cikolata nehrinde baloncuklar sisirir, patlatir ve damla sicratir.
public class RiverBubbles : MonoBehaviour
{
    public Vector2 area = new Vector2(23f, 3.2f);
    public int count = 40;
    public float minSize = 0.25f;
    public float maxSize = 0.85f;
    public Mesh sphere;
    public Material material;
    public Sprite ring;

    const int DropCount = 3;

    void Start()
    {
        for (int i = 0; i < count; i++) StartCoroutine(BubbleLoop());
    }

    IEnumerator BubbleLoop()
    {
        Transform bubble = CreateSphere("Bubble");
        Transform[] drops = new Transform[DropCount];
        for (int i = 0; i < DropCount; i++) drops[i] = CreateSphere("Drop");
        Vector3[] speeds = new Vector3[DropCount];

        SpriteRenderer wave = new GameObject("Ring").AddComponent<SpriteRenderer>();
        wave.transform.SetParent(transform, false);
        wave.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        wave.sprite = ring;
        wave.enabled = false;

        yield return new WaitForSeconds(Random.Range(0f, 2.5f));
        while (true)
        {
            Vector3 spot = new Vector3(Random.Range(-0.5f, 0.5f) * area.x, 0f, Random.Range(-0.5f, 0.5f) * area.y);
            float size = Random.Range(minSize, maxSize);
            float growTime = Random.Range(0.5f, 1.3f);

            // Siser ve titrer.
            bubble.localPosition = spot;
            for (float t = 0f; t < 1f; t += Time.deltaTime / growTime)
            {
                float wobble = Mathf.Sin(Time.time * 14f + spot.x * 5f) * 0.07f * t;
                float grow = size * Mathf.Sqrt(t);
                bubble.localScale = new Vector3(grow * (1f + wobble), grow * (0.8f - wobble), grow * (1f + wobble));
                yield return null;
            }
            bubble.localScale = Vector3.zero;

            // Patlar: halka yayilir, damlalar sicrar.
            wave.enabled = true;
            wave.transform.localPosition = spot + Vector3.up * 0.02f;
            for (int i = 0; i < DropCount; i++)
            {
                Vector2 side = Random.insideUnitCircle * 0.9f;
                speeds[i] = new Vector3(side.x, Random.Range(1.6f, 2.6f), side.y);
            }
            for (float time = 0f; time < 0.55f; time += Time.deltaTime)
            {
                float t = time / 0.55f;
                wave.transform.localScale = Vector3.one * (size * Mathf.Lerp(0.9f, 2.2f, t));
                wave.color = new Color(0.85f, 0.6f, 0.42f, 0.8f * (1f - t));
                for (int i = 0; i < DropCount; i++)
                {
                    drops[i].localPosition = spot + speeds[i] * time + Vector3.down * (4.5f * time * time);
                    drops[i].localScale = Vector3.one * (size * 0.22f);
                }
                yield return null;
            }
            wave.enabled = false;
            foreach (Transform drop in drops) drop.localScale = Vector3.zero;

            yield return new WaitForSeconds(Random.Range(0.1f, 1.2f));
        }
    }

    Transform CreateSphere(string objectName)
    {
        GameObject go = new GameObject(objectName, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.zero;
        go.GetComponent<MeshFilter>().sharedMesh = sphere;
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return go.transform;
    }
}
