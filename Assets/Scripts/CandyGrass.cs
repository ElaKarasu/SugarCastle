using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Haritanin cevresine seker cimeni eker. Ayarlari degistirince cimen yenilenir.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CandyGrass : MonoBehaviour
{
    [Range(0.2f, 4f)] public float density = 1.8f;
    [Range(0.1f, 1.5f)] public float height = 0.5f;
    [Range(0.03f, 0.3f)] public float bladeWidth = 0.13f;
    [Range(0f, 0.5f)] public float pinkAmount = 0.08f;
    public int seed = 7;

    [Header("Flowers")]
    [Range(0f, 1f)] public float flowerDensity = 0.35f;
    [Range(0.05f, 0.5f)] public float flowerSize = 0.2f;

    const int BladesPerTuft = 5;
    const int FlowersPerCluster = 4;
    const int PetalCount = 5;

    // Palette dokusundaki sutunlar: 0-2 yesil, 3 pembe uclu cimen,
    // 4 pembe, 5 mor, 6 sari cicek, 7 cicek gobegi.
    const int PaletteColumns = 8;
    const int PinkTipColumn = 3;
    const int FirstFlowerColumn = 4;
    const int CenterColumn = 7;
    const float GroundY = -0.06f;

    // Harita duvarlarinin disinda kalan dort alan (x, z, genislik, derinlik).
    static readonly Rect[] Areas =
    {
        new Rect(-45f, -36f, 28.7f, 81f),
        new Rect(16.3f, -36f, 28.7f, 81f),
        new Rect(-16.3f, 21.3f, 32.6f, 23.7f),
        new Rect(-16.3f, -36f, 32.6f, 14.7f)
    };

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> triangles = new List<int>();

    Mesh mesh;
    System.Random random;
    bool dirty;

    void OnEnable()
    {
        Build();
    }

    void OnDisable()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
    }

    void OnValidate()
    {
        dirty = true;
    }

    void Update()
    {
        if (dirty) Build();
    }

    void Build()
    {
        dirty = false;
        random = new System.Random(seed);
        vertices.Clear();
        normals.Clear();
        uvs.Clear();
        triangles.Clear();

        foreach (Rect area in Areas)
        {
            int count = Mathf.RoundToInt(area.width * area.height * density);
            for (int i = 0; i < count; i++)
            {
                float x = Range(area.xMin, area.xMax);
                float z = Range(area.yMin, area.yMax);
                if (!IsRiver(x, z)) AddTuft(new Vector3(x, GroundY, z));
            }
        }

        // Ayri tohum: cicek ayarlari degisince cimenin yeri degismez.
        random = new System.Random(seed + 1000);
        foreach (Rect area in Areas) AddFlowerClusters(area);

        if (mesh == null)
        {
            mesh = new Mesh { name = "CandyGrass", hideFlags = HideFlags.DontSave };
            mesh.indexFormat = IndexFormat.UInt32;
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    static bool IsRiver(float x, float z)
    {
        return x < 0f && z > 1.5f && z < 6.5f;
    }

    void AddTuft(Vector3 center)
    {
        float size = Range(0.7f, 1.25f);
        float u = ColumnU(random.NextDouble() < pinkAmount ? PinkTipColumn : random.Next(0, 3));

        for (int i = 0; i < BladesPerTuft; i++)
        {
            float angle = (i + Range(-0.3f, 0.3f)) * Mathf.PI * 2f / BladesPerTuft;
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            AddBlade(center + outward * 0.06f, outward, size * Range(0.8f, 1.15f), u);
        }
    }

    void AddBlade(Vector3 root, Vector3 outward, float size, float u)
    {
        Vector3 side = Vector3.Cross(Vector3.up, outward) * bladeWidth * size * 0.5f;
        Vector3 middle = root + (Vector3.up * 0.6f + outward * 0.2f) * height * size;
        Vector3 tip = root + (Vector3.up + outward * 0.65f) * height * size;

        int start = vertices.Count;
        AddVertex(root - side, u, 0f);
        AddVertex(root + side, u, 0f);
        AddVertex(middle - side * 0.8f, u, 0.55f);
        AddVertex(middle + side * 0.8f, u, 0.55f);
        AddVertex(tip, u, 1f);

        triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
        triangles.Add(start + 1); triangles.Add(start + 2); triangles.Add(start + 3);
        triangles.Add(start + 2); triangles.Add(start + 4); triangles.Add(start + 3);
    }

    // Cicekler dogal dursun diye ayni renkten kucuk kumeler halinde acar.
    void AddFlowerClusters(Rect area)
    {
        int clusters = Mathf.RoundToInt(area.width * area.height * flowerDensity / FlowersPerCluster);
        for (int i = 0; i < clusters; i++)
        {
            Vector2 middle = new Vector2(Range(area.xMin, area.xMax), Range(area.yMin, area.yMax));
            int column = FirstFlowerColumn + random.Next(0, 3);

            for (int j = 0; j < FlowersPerCluster; j++)
            {
                Vector2 spot = middle + new Vector2(Range(-0.9f, 0.9f), Range(-0.9f, 0.9f));
                if (area.Contains(spot) && !IsRiver(spot.x, spot.y))
                    AddFlower(new Vector3(spot.x, GroundY, spot.y), column);
            }
        }
    }

    void AddFlower(Vector3 root, int column)
    {
        float radius = flowerSize * Range(0.8f, 1.25f);
        Vector3 head = root + Vector3.up * (height * Range(1f, 1.3f));
        float startAngle = Range(0f, Mathf.PI * 2f);

        AddStem(root, head);

        float petalU = ColumnU(column);
        for (int i = 0; i < PetalCount; i++)
            AddPetal(head, startAngle + i * Mathf.PI * 2f / PetalCount, radius, petalU);

        AddCenter(head + Vector3.up * 0.025f, radius * 0.32f, column);
    }

    void AddStem(Vector3 root, Vector3 head)
    {
        Vector3 side = Vector3.right * 0.02f;
        float u = ColumnU(0);
        int start = vertices.Count;
        AddVertex(root - side, u, 0f);
        AddVertex(root + side, u, 0f);
        AddVertex(head, u, 0.4f);
        triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
    }

    void AddPetal(Vector3 head, float angle, float radius, float u)
    {
        Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        Vector3 side = Vector3.Cross(Vector3.up, outward);
        Vector3 lift = Vector3.up * radius * 0.2f;

        int start = vertices.Count;
        AddVertex(head, u, 0f);
        AddVertex(head + (outward * 0.6f - side * 0.42f) * radius, u, 0.5f);
        AddVertex(head + (outward * 0.6f + side * 0.42f) * radius, u, 0.5f);
        AddVertex(head + (outward - side * 0.22f) * radius + lift, u, 0.98f);
        AddVertex(head + (outward + side * 0.22f) * radius + lift, u, 0.98f);

        triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        triangles.Add(start + 1); triangles.Add(start + 3); triangles.Add(start + 2);
        triangles.Add(start + 2); triangles.Add(start + 3); triangles.Add(start + 4);
    }

    void AddCenter(Vector3 center, float radius, int flowerColumn)
    {
        // Sari cicegin gobegi pembe, digerlerininki sari olur.
        float v = flowerColumn == CenterColumn - 1 ? 0.98f : 0.02f;
        float u = ColumnU(CenterColumn);
        const int corners = 6;

        int start = vertices.Count;
        for (int i = 0; i < corners; i++)
        {
            float angle = i * Mathf.PI * 2f / corners;
            AddVertex(center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius, u, v);
        }
        for (int i = 1; i < corners - 1; i++)
        {
            triangles.Add(start); triangles.Add(start + i + 1); triangles.Add(start + i);
        }
    }

    static float ColumnU(int column)
    {
        return (column + 0.5f) / PaletteColumns;
    }

    void AddVertex(Vector3 position, float u, float v)
    {
        vertices.Add(position);
        // Yukari bakan normal, cimeni zeminle ayni yumusak isikta gosterir.
        normals.Add(Vector3.up);
        uvs.Add(new Vector2(u, v));
    }

    float Range(float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }
}