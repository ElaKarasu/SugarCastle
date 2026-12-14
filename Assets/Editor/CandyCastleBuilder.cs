using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

// Tools > Create Castle and Effects: kaleyi, acilan kapiyi, cim calilari ve ekran efektlerini kurar.
public static class CandyCastleBuilder
{
    const string CastleFolder = "Assets/Models/Castle/";
    const string DoorFolder = "Assets/Models/CastleDoor/";
    const string VisualName = "HedgeVisual";
    const float CastleWidth = 14f;
    const float DoorZ = 16.2f;

    [MenuItem("Tools/Create Castle and Effects")]
    public static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Castle", "Once Play modundan cik.", "Tamam");
            return;
        }

        GameObject oldCastle = GameObject.Find("Castle");
        GameObject oldDoor = GameObject.Find("CastleDoor");
        if (oldCastle == null || oldDoor == null)
        {
            Debug.LogError("Castle: sahnede Castle veya CastleDoor bulunamadi.");
            return;
        }

        // Eski kutular gorunmez olur ama carpismalari kalir.
        HideRenderer(oldCastle);
        HideRenderer(oldDoor);

        BuildCastle();
        BuildHedges();
        BuildEffects();
        PrepareSweetGlow();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(oldCastle.scene);
        Debug.Log("Castle and Effects hazir. Kaydetmek icin Ctrl+S.");
    }

    // ---------- Kale ve kapi ----------

    static void BuildCastle()
    {
        GameObject old = GameObject.Find("CastleModel");
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject root = new GameObject("CastleModel");
        Undo.RegisterCreatedObjectUndo(root, "Create Castle");
        GameObject environment = GameObject.Find("Environment");
        if (environment != null) root.transform.SetParent(environment.transform, false);

        // Modelin yuzu arkaya bakiyor, oyuncuya cevrilir.
        MeshData castle = ReadMesh(CastleFolder + "Castle.fbx");
        Bounds bounds = castle.GetBounds();
        float scale = CastleWidth / bounds.size.x;
        castle.Transform(-new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), Vector3.one * scale);

        // Kapi kemerinin boyu, eni ve on yuzu modelden olculur.
        float archTop = castle.vertices.Where(v => Mathf.Abs(v.x) < 0.12f).Min(v => v.y);
        float archHalf = castle.vertices.Where(v => v.y > archTop * 0.2f && v.y < archTop * 0.5f).Min(v => Mathf.Abs(v.x));
        float archZ = castle.vertices.Where(v => Mathf.Abs(v.x) < archHalf * 0.5f && v.y < archTop * 1.04f).Min(v => v.z);
        float front = castle.vertices.Min(v => v.z);
        float back = castle.vertices.Max(v => v.z);
        root.transform.position = new Vector3(0f, 0f, DoorZ - archZ);

        Mesh castleMesh = SaveMesh(castle.ToMesh(), CastleFolder + "Castle_Mesh.asset");
        CreateMeshObject("Castle", root.transform, castleMesh, LoadMaterial("M_Castle", CastleFolder + "Castle", false));

        // Kulelerin icinden gecilmesin: NavMesh'i oyar, yeniden Bake gerekmez.
        float side = CastleWidth * 0.5f - archHalf;
        for (int i = -1; i <= 1; i += 2)
        {
            GameObject block = new GameObject("CastleBlock");
            block.transform.SetParent(root.transform, false);
            Vector3 center = new Vector3(i * (archHalf + side * 0.5f), 3f, (front + back) * 0.5f);
            Vector3 size = new Vector3(side, 6f, back - front);
            BoxCollider collider = block.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
            NavMeshObstacle obstacle = block.AddComponent<NavMeshObstacle>();
            obstacle.center = center;
            obstacle.size = size;
            obstacle.carving = true;
        }

        BuildGate(root.transform, archHalf, archTop, archZ);
        Debug.Log("Castle: kemer " + (archHalf * 2f).ToString("F2") + " x " + archTop.ToString("F2") + " m");
    }

    static void BuildGate(Transform root, float archHalf, float archTop, float archZ)
    {
        GameObject gateObject = new GameObject("Gate");
        gateObject.transform.SetParent(root, false);
        gateObject.transform.localPosition = new Vector3(0f, 0f, archZ + 0.25f);
        CastleGate gate = gateObject.AddComponent<CastleGate>();

        MeshData door = ReadMesh(DoorFolder + "CastleDoor.fbx");
        Bounds bounds = door.GetBounds();
        float half = archHalf * 1.06f;
        float scaleX = half * 2f / bounds.size.x;
        float scaleY = archTop * 1.03f / bounds.size.y;
        door.Transform(-new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), new Vector3(scaleX, scaleY, (scaleX + scaleY) * 0.5f));

        Material material = LoadMaterial("M_CastleDoor", DoorFolder + "CastleDoor", true);
        gate.leftLeaf = BuildLeaf(door, -1, half, gateObject.transform, material);
        gate.rightLeaf = BuildLeaf(door, 1, half, gateObject.transform, material);

        // Iceride sicak sari isik.
        GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        glow.name = "InsideGlow";
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        glow.transform.SetParent(gateObject.transform, false);
        glow.transform.localPosition = new Vector3(0f, archTop * 0.5f, 2.2f);
        glow.transform.localScale = new Vector3(archHalf * 2.4f, archTop * 1.2f, 1f);
        MeshRenderer glowRenderer = glow.GetComponent<MeshRenderer>();
        glowRenderer.sharedMaterial = LoadGlowMaterial();
        glowRenderer.shadowCastingMode = ShadowCastingMode.Off;

        Light light = new GameObject("InsideLight").AddComponent<Light>();
        light.transform.SetParent(gateObject.transform, false);
        light.transform.localPosition = new Vector3(0f, archTop * 0.55f, 0.6f);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.82f, 0.5f);
        light.range = 8f;
        light.intensity = 0f;
        gate.insideLight = light;
    }

    // Tek parca kapinin bir yarisini keser ve mentesesinden donecek sekilde kurar.
    static Transform BuildLeaf(MeshData door, int side, float half, Transform parent, Material material)
    {
        string name = side < 0 ? "LeftLeaf" : "RightLeaf";
        Vector3 hinge = new Vector3(side * half, 0f, 0f);
        MeshData leaf = door.CutHalf(side);
        leaf.Transform(-hinge, Vector3.one);
        Mesh mesh = SaveMesh(leaf.ToMesh(), DoorFolder + name + ".asset");
        GameObject go = CreateMeshObject(name, parent, mesh, material);
        go.transform.localPosition = hinge;
        return go.transform;
    }

    // ---------- Cim calilar ----------

    internal static void BuildHedges()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Hedge.mat");
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetFloat("_Smoothness", 0.25f);
            AssetDatabase.CreateAsset(material, "Assets/Materials/M_Hedge.mat");
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/T_Hedge.jpeg"));
        if (!AssetDatabase.IsValidFolder("Assets/Models/Hedges")) AssetDatabase.CreateFolder("Assets/Models", "Hedges");

        IEnumerable<BoxCollider> hedges = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
            .Where(c => c.name.StartsWith("Hedge_"));
        foreach (BoxCollider hedge in hedges)
        {
            HideRenderer(hedge.gameObject);
            Transform old = hedge.transform.Find(VisualName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            Vector3 size = hedge.transform.lossyScale;
            Mesh mesh = SaveMesh(HedgeMesh(size + new Vector3(0.15f, 0.1f, 0.15f), hedge.transform.position),
                "Assets/Models/Hedges/" + hedge.name + ".asset");
            GameObject visual = CreateMeshObject(VisualName, hedge.transform, mesh, material);
            Undo.RegisterCreatedObjectUndo(visual, "Create Hedge");
            visual.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            visual.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            // Ileride Bake yapilirsa yurunecek alani bozmasin.
            visual.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }
    }

    // Koseleri yuvarlak, yuzeyi yaprak gibi kabarik kutu.
    static Mesh HedgeMesh(Vector3 size, Vector3 seed)
    {
        const float step = 0.12f;
        const float radius = 0.35f;
        const float textureSize = 4f;
        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();
        Vector3 half = new Vector3(size.x * 0.5f, size.y * 0.5f, size.z * 0.5f);

        Vector3[] faces = { Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        foreach (Vector3 face in faces)
        {
            Vector3 right = face == Vector3.up ? Vector3.right : Vector3.Cross(Vector3.up, face) * -1f;
            Vector3 up = Vector3.Cross(face, right) * (face == Vector3.up ? 1f : -1f);
            if (face != Vector3.up) up = Vector3.up;
            float width = Mathf.Abs(Vector3.Dot(right, size));
            float height = Mathf.Abs(Vector3.Dot(up, size));
            int countX = Mathf.CeilToInt(width / step);
            int countY = Mathf.CeilToInt(height / step);
            int start = vertices.Count;

            for (int y = 0; y <= countY; y++)
            {
                for (int x = 0; x <= countX; x++)
                {
                    float a = ((float)x / countX - 0.5f) * width;
                    float b = ((float)y / countY - 0.5f) * height;
                    Vector3 point = Vector3.Scale(face, half) + right * a + up * b;

                    // Alt kenar duz kalir, diger koseler yuvarlanir.
                    Vector3 inner = new Vector3(
                        Mathf.Clamp(point.x, -half.x + radius, half.x - radius),
                        Mathf.Clamp(point.y, -half.y, half.y - radius),
                        Mathf.Clamp(point.z, -half.z + radius, half.z - radius));
                    Vector3 normal = (point - inner).normalized;
                    point = inner + normal * radius;
                    Vector3 n = (point + seed) * 2.6f;
                    float bump = Mathf.PerlinNoise(n.x + n.y * 0.7f + 50f, n.z + n.y * 0.7f + 50f) - 0.4f;
                    point += normal * (bump * 0.22f);

                    vertices.Add(point + Vector3.up * half.y);
                    normals.Add(normal);
                    uvs.Add(new Vector2(a + seed.x, b + seed.z) / textureSize);
                }
            }

            bool flip = Vector3.Dot(Vector3.Cross(up, right), face) < 0f;
            for (int y = 0; y < countY; y++)
            {
                for (int x = 0; x < countX; x++)
                {
                    int i = start + y * (countX + 1) + x;
                    int j = i + countX + 1;
                    triangles.AddRange(flip ? new[] { i, i + 1, j, i + 1, j + 1, j } : new[] { i, j, i + 1, i + 1, j, j + 1 });
                }
            }
        }

        Mesh mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- Efektler ----------

    static void BuildEffects()
    {
        GameObject old = GameObject.Find("Effects");
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject root = new GameObject("Effects");
        Undo.RegisterCreatedObjectUndo(root, "Create Effects");

        Sprite star = CandyPowerBuilder.LoadSprite("FX_Star");
        Sparkles sparkles = root.AddComponent<Sparkles>();
        sparkles.star = star;
        sparkles.glow = CandyPowerBuilder.LoadSprite("FX_Glow");

        SnowScreen snow = new GameObject("SnowScreen").AddComponent<SnowScreen>();
        snow.transform.SetParent(root.transform, false);
        snow.frost = CandyPowerBuilder.LoadSprite("FX_Frost");
        snow.snowflake = CandyPowerBuilder.LoadSprite("FX_Snowflake");

        PerfectText perfect = new GameObject("PerfectText").AddComponent<PerfectText>();
        perfect.transform.SetParent(root.transform, false);
        perfect.star = star;
    }

    // Seker materyallerinde parlama ozelligini acar (normalde siyah, yani kapali gibi).
    static void PrepareSweetGlow()
    {
        foreach (string guid in AssetDatabase.FindAssets("M_Sweet t:Material", new[] { "Assets/Materials" }))
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.SetColor("_EmissionColor", Color.black);
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
        }
    }

    // ---------- Yardimcilar ----------

    internal static void HideRenderer(GameObject go)
    {
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer == null) return;
        Undo.RecordObject(renderer, "Hide");
        renderer.enabled = false;
    }

    static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material material)
    {
        GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    internal static Material LoadMaterial(string name, string texturePath, bool doubleSided)
    {
        string normalPath = texturePath + "_normal.png";
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }

        string path = "Assets/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetFloat("_Smoothness", 0.25f);
            if (doubleSided) material.SetFloat("_Cull", (float)CullMode.Off);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath + "_basecolor.png"));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material LoadGlowMaterial()
    {
        const string path = "Assets/Materials/M_CastleGlow.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.SetColor("_BaseColor", new Color(1f, 0.9f, 0.65f));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Mesh SaveMesh(Mesh mesh, string path)
    {
        mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
        Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        // Kayitli mesh bosaltilip yeniden doldurulur, boylece boyu degisince bozulmaz.
        saved.Clear();
        saved.indexFormat = mesh.indexFormat;
        saved.vertices = mesh.vertices;
        saved.normals = mesh.normals;
        saved.tangents = mesh.tangents;
        saved.uv = mesh.uv;
        saved.triangles = mesh.triangles;
        saved.RecalculateBounds();
        EditorUtility.SetDirty(saved);
        Object.DestroyImmediate(mesh);
        return saved;
    }

    static MeshData ReadMesh(string path)
    {
        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (!importer.isReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        MeshFilter filter = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshFilter>();
        Mesh mesh = filter.sharedMesh;
        Matrix4x4 matrix = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)) * filter.transform.localToWorldMatrix;
        return new MeshData
        {
            vertices = mesh.vertices.Select(v => matrix.MultiplyPoint3x4(v)).ToList(),
            normals = mesh.normals.Select(n => matrix.MultiplyVector(n).normalized).ToList(),
            uvs = mesh.uv.ToList(),
            triangles = mesh.triangles.ToList()
        };
    }

    class MeshData
    {
        public List<Vector3> vertices = new List<Vector3>();
        public List<Vector3> normals = new List<Vector3>();
        public List<Vector2> uvs = new List<Vector2>();
        public List<int> triangles = new List<int>();

        public Bounds GetBounds()
        {
            return GeometryUtility.CalculateBounds(vertices.ToArray(), Matrix4x4.identity);
        }

        public void Transform(Vector3 move, Vector3 scale)
        {
            for (int i = 0; i < vertices.Count; i++) vertices[i] = Vector3.Scale(vertices[i] + move, scale);
        }

        // x = 0 cizgisinden keser; side -1 sol, 1 sag yariyi verir.
        public MeshData CutHalf(int side)
        {
            MeshData result = new MeshData();
            int[] map = Enumerable.Repeat(-1, vertices.Count).ToArray();
            List<int> polygon = new List<int>();
            for (int t = 0; t < triangles.Count; t += 3)
            {
                polygon.Clear();
                for (int k = 0; k < 3; k++)
                {
                    int a = triangles[t + k];
                    int b = triangles[t + (k + 1) % 3];
                    float da = vertices[a].x * side;
                    float db = vertices[b].x * side;
                    if (da >= 0f)
                    {
                        if (map[a] < 0) map[a] = result.Add(vertices[a], normals[a], uvs[a]);
                        polygon.Add(map[a]);
                    }
                    if (da >= 0f != db >= 0f)
                    {
                        float m = da / (da - db);
                        polygon.Add(result.Add(Vector3.Lerp(vertices[a], vertices[b], m),
                            Vector3.Lerp(normals[a], normals[b], m).normalized, Vector2.Lerp(uvs[a], uvs[b], m)));
                    }
                }
                for (int k = 2; k < polygon.Count; k++)
                    result.triangles.AddRange(new[] { polygon[0], polygon[k - 1], polygon[k] });
            }
            return result;
        }

        int Add(Vector3 vertex, Vector3 normal, Vector2 uv)
        {
            vertices.Add(vertex);
            normals.Add(normal);
            uvs.Add(uv);
            return vertices.Count - 1;
        }

        public Mesh ToMesh()
        {
            Mesh mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
