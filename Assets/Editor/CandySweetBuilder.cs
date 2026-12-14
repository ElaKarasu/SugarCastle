using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Place Candy Friends: sahnedeki Sweet toplarinin yerine seker karakterleri koyar.
// Iskeletsiz modellere kol ve bacaklar icin 4 kemikli kucuk bir iskelet takar.
public static class CandySweetBuilder
{
    const string SweetsFolder = "Assets/Models/Sweets";
    const string VisualName = "Visual";
    const float Height = 1.9f;
    // Govde, eninin en az bu kadari kadar kalin olsun (yandan basik durmasin).
    const float MinThickness = 0.45f;
    const float MaxThicken = 1.6f;
    const float FollowSpacing = 1.4f;

    [MenuItem("Tools/Place Candy Friends")]
    public static void Place()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Candy Friends", "Once Play modundan cik.", "Tamam");
            return;
        }

        string[] folders = AssetDatabase.GetSubFolders(SweetsFolder).OrderBy(f => f).ToArray();
        Sweet[] sweets = Object.FindObjectsByType<Sweet>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .OrderBy(s => s.name).ToArray();
        if (folders.Length == 0 || sweets.Length == 0)
        {
            Debug.LogError("Candy Friends: " + SweetsFolder + " icinde model veya sahnede Sweet yok.");
            return;
        }

        for (int i = 0; i < sweets.Length; i++)
            PlaceOne(sweets[i], folders[i % folders.Length]);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(sweets[0].gameObject.scene);
        Debug.Log("Candy Friends hazir: " + sweets.Length + " seker. Kaydetmek icin Ctrl+S.");
    }

    static void PlaceOne(Sweet sweet, string folder)
    {
        string modelPath = CandyTreeBuilder.FindAsset("t:Model", folder, "");
        string texturePath = CandyTreeBuilder.FindAsset("t:Texture2D", folder, "basecolor");
        if (modelPath == null || texturePath == null)
        {
            Debug.LogWarning("Candy Friends: " + folder + " icinde model veya basecolor yok, atlandi.");
            return;
        }

        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        if (!importer.isReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        string name = Path.GetFileName(folder);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        Mesh mesh = BuildRiggedMesh(model, out Vector3[] pivots);
        mesh = SaveMesh(mesh, folder + "/" + name + "_Rigged.asset");

        Transform root = sweet.transform;
        Transform old = root.Find(VisualName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        // Visual'in merkezi ayaklarin altinda, boylece ziplayip ezilirken yere basar.
        GameObject visual = new GameObject(VisualName);
        Undo.RegisterCreatedObjectUndo(visual, "Place Candy Friends");
        visual.transform.SetParent(root, false);
        visual.transform.localScale = Vector3.one / root.lossyScale.y;
        visual.transform.position = new Vector3(root.position.x, 0f, root.position.z);

        string[] boneNames = { "LeftArm", "RightArm", "LeftLeg", "RightLeg" };
        Transform[] bones = new Transform[5];
        bones[0] = visual.transform;
        for (int i = 0; i < 4; i++)
        {
            bones[i + 1] = new GameObject(boneNames[i]).transform;
            bones[i + 1].SetParent(visual.transform, false);
            bones[i + 1].localPosition = pivots[i];
        }

        GameObject body = new GameObject("Body");
        body.transform.SetParent(visual.transform, false);
        SkinnedMeshRenderer renderer = body.AddComponent<SkinnedMeshRenderer>();
        renderer.sharedMesh = mesh;
        renderer.bones = bones;
        renderer.rootBone = visual.transform;
        renderer.sharedMaterial = LoadMaterial(name, texturePath);
        Bounds bounds = mesh.bounds;
        bounds.Expand(1f);
        renderer.localBounds = bounds;

        // Eski sari topu gizle.
        MeshRenderer ball = sweet.GetComponent<MeshRenderer>();
        if (ball != null)
        {
            Undo.RecordObject(ball, "Place Candy Friends");
            ball.enabled = false;
        }

        Undo.RecordObject(sweet, "Place Candy Friends");
        sweet.followSpacing = FollowSpacing;

        SweetAnim anim = sweet.GetComponent<SweetAnim>();
        if (anim == null) anim = Undo.AddComponent<SweetAnim>(sweet.gameObject);
        anim.visual = visual.transform;
        anim.leftArm = bones[1];
        anim.rightArm = bones[2];
        anim.leftLeg = bones[3];
        anim.rightLeg = bones[4];
        EditorUtility.SetDirty(anim);
    }

    // Modeli ayaklari yerde, Height boyunda bir mesh'e cevirir; kol ve bacaklari kemiklere baglar.
    static Mesh BuildRiggedMesh(GameObject model, out Vector3[] pivots)
    {
        MeshFilter filter = model.GetComponentInChildren<MeshFilter>();
        Mesh source = filter.sharedMesh;
        Matrix4x4 toModel = filter.transform.localToWorldMatrix;
        Vector3[] vertices = source.vertices.Select(v => toModel.MultiplyPoint3x4(v)).ToArray();
        Vector3[] normals = source.normals.Select(n => toModel.MultiplyVector(n).normalized).ToArray();

        Bounds bounds = GeometryUtility.CalculateBounds(vertices, Matrix4x4.identity);
        Vector3 feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        float scale = Height / bounds.size.y;
        for (int i = 0; i < vertices.Length; i++) vertices[i] = (vertices[i] - feet) * scale;

        float shoulder = FindShoulder(vertices);
        float hip = FindHip(vertices);

        // Yandan ince olanlari kalinlastir.
        float depth = bounds.size.z * scale;
        float thicken = Mathf.Clamp(MinThickness * shoulder * 2f / depth, 1f, MaxThicken);
        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i].z *= thicken;
            normals[i] = new Vector3(normals[i].x, normals[i].y, normals[i].z / thicken).normalized;
        }

        Vector3[] arms = vertices.Where(v => Mathf.Abs(v.x) > shoulder).ToArray();
        Vector3[] legs = vertices.Where(v => v.y < hip).ToArray();
        float armY = arms.Average(v => v.y);
        float armZ = arms.Average(v => v.z);
        float legX = legs.Average(v => Mathf.Abs(v.x));
        float legZ = legs.Average(v => v.z);
        pivots = new[]
        {
            new Vector3(-shoulder, armY, armZ),
            new Vector3(shoulder, armY, armZ),
            new Vector3(-legX, hip, legZ),
            new Vector3(legX, hip, legZ)
        };

        // Eklem yerleri kirilmasin diye agirlik yumusak gecer.
        float blend = Height * 0.04f;
        BoneWeight[] weights = new BoneWeight[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 v = vertices[i];
            float arm = Mathf.SmoothStep(0f, 1f, (Mathf.Abs(v.x) - shoulder) / blend);
            float leg = Mathf.SmoothStep(0f, 1f, (hip - v.y) / blend);
            bool isArm = arm > 0f;
            float weight = isArm ? arm : leg;
            weights[i].boneIndex0 = (isArm ? 1 : 3) + (v.x > 0f ? 1 : 0);
            weights[i].weight0 = weight;
            weights[i].boneIndex1 = 0;
            weights[i].weight1 = 1f - weight;
        }

        Mesh mesh = new Mesh();
        mesh.indexFormat = source.indexFormat;
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = source.uv;
        mesh.triangles = source.triangles;
        mesh.boneWeights = weights;
        mesh.bindposes = new[] { Matrix4x4.identity }
            .Concat(pivots.Select(p => Matrix4x4.Translate(-p))).ToArray();
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    // Disaridan iceri gelir: ince kol bitip govde basladigi yer omuzdur.
    static float FindShoulder(Vector3[] vertices)
    {
        const int steps = 60;
        float max = vertices.Max(v => Mathf.Abs(v.x));
        float step = max / steps;
        for (int i = steps - 1; i > 0; i--)
        {
            float[] ys = vertices.Where(v => (int)(Mathf.Abs(v.x) / step) == i).Select(v => v.y).ToArray();
            if (ys.Length > 1 && ys.Max() - ys.Min() > Height * 0.16f) return (i + 1) * step;
        }
        return max * 0.5f;
    }

    // Asagidan yukari cikar: iki ince bacak bitip govde basladigi yer kalcadir.
    static float FindHip(Vector3[] vertices)
    {
        const int steps = 60;
        float step = Height / steps;
        float legWidth = vertices.Where(v => v.y < Height * 0.12f).Max(v => Mathf.Abs(v.x));
        for (int i = 4; i < steps; i++)
        {
            float[] xs = vertices.Where(v => (int)(v.y / step) == i).Select(v => Mathf.Abs(v.x)).ToArray();
            if (xs.Length > 0 && xs.Max() > legWidth * 1.35f) return i * step;
        }
        return Height * 0.25f;
    }

    static Mesh SaveMesh(Mesh mesh, string path)
    {
        mesh.name = Path.GetFileNameWithoutExtension(path);
        Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, saved);
        Object.DestroyImmediate(mesh);
        return saved;
    }

    static Material LoadMaterial(string name, string texturePath)
    {
        string path = "Assets/Materials/M_Sweet" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetFloat("_Smoothness", 0.35f);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        EditorUtility.SetDirty(material);
        return material;
    }
}
