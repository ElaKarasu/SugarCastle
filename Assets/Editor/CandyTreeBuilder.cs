using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Create Candy Trees: agaclarin materyallerini yapar ve bahceye yerlestirir.
public static class CandyTreeBuilder
{
    const string TreesFolder = "Assets/Models/Trees";
    const string RainbowFolder = "Tree4";
    const float GroundY = -0.06f;

    // Agaclarin cikabilecegi alanlar (x, z, genislik, derinlik).
    static readonly Rect West = new Rect(-31f, -19f, 13f, 41f);
    static readonly Rect East = new Rect(18f, -19f, 13f, 41f);
    static readonly Rect South = new Rect(-15f, -30f, 30f, 6f);

    class TreeType
    {
        public string name;
        public GameObject model;
        public Material material;
    }

    [MenuItem("Tools/Create Candy Trees")]
    public static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Candy Trees", "Once Play modundan cik.", "Tamam");
            return;
        }

        CandyTrees settings = Object.FindAnyObjectByType<CandyTrees>(FindObjectsInactive.Include);
        if (settings == null)
        {
            GameObject go = new GameObject("CandyTrees", typeof(CandyTrees));
            Undo.RegisterCreatedObjectUndo(go, "Create Candy Trees");
            GameObject environment = GameObject.Find("Environment");
            if (environment != null) go.transform.SetParent(environment.transform, false);
            settings = go.GetComponent<CandyTrees>();
        }

        Rebuild(settings);
        Selection.activeGameObject = settings.gameObject;
    }

    public static void Rebuild(CandyTrees settings)
    {
        List<TreeType> types = LoadTypes();
        if (types.Count == 0)
        {
            Debug.LogError("Candy Trees: " + TreesFolder + " icinde agac bulunamadi.");
            return;
        }

        Transform parent = settings.transform;
        for (int i = parent.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(parent.GetChild(i).gameObject);

        System.Random random = new System.Random(settings.seed);
        List<Vector2> used = new List<Vector2>();

        // Iki dev rainbow, satonun iki yaninda nobet tutar.
        TreeType rainbow = types.Find(t => t.name == RainbowFolder);
        if (rainbow != null)
        {
            foreach (float x in new[] { -10f, 10f })
            {
                Vector2 spot = new Vector2(x, 24f);
                used.Add(spot);
                Place(rainbow, parent, spot, settings.rainbowHeight, x < 0f ? 160f : 200f, settings.fullness);
            }
        }

        foreach (TreeType type in types.Where(t => t != rainbow))
        {
            for (int i = 0; i < settings.countPerType; i++)
            {
                // Siraya gore bati, dogu; her altincisi guney. Guneydekiler kamerayi kapatmasin diye kucuk.
                bool south = i % 6 == 5;
                Rect area = south ? South : (i % 2 == 0 ? West : East);
                if (!TryFindSpot(random, area, used, out Vector2 spot)) continue;

                float height = Range(random, settings.minHeight, Mathf.Max(settings.minHeight, settings.maxHeight));
                if (south) height = Mathf.Min(height * 0.5f, 2.2f);
                used.Add(spot);
                Place(type, parent, spot, height, Range(random, 0f, 360f), settings.fullness);
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(settings.gameObject.scene);
        Debug.Log("Candy Trees hazir: " + parent.childCount + " agac. Kaydetmek icin Ctrl+S.");
    }

    static bool TryFindSpot(System.Random random, Rect area, List<Vector2> used, out Vector2 spot)
    {
        for (int attempt = 0; attempt < 60; attempt++)
        {
            spot = new Vector2(Range(random, area.xMin, area.xMax), Range(random, area.yMin, area.yMax));
            Vector2 candidate = spot;
            bool river = spot.x < 0f && spot.y > 0f && spot.y < 8f;
            if (!river && used.All(other => Vector2.Distance(other, candidate) > 4.5f)) return true;
        }
        spot = Vector2.zero;
        return false;
    }

    static void Place(TreeType type, Transform parent, Vector2 spot, float height, float angle, float fullness)
    {
        GameObject root = new GameObject(type.name);
        Undo.RegisterCreatedObjectUndo(root, "Create Candy Trees");

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(type.model, root.transform);
        Bounds bounds = GetBounds(model);
        float scale = height / bounds.size.y;
        // Ince kalan yonu, genis yon kadar doldur.
        float widest = Mathf.Max(bounds.size.x, bounds.size.z);
        float scaleX = scale * Mathf.Lerp(1f, widest / bounds.size.x, fullness);
        float scaleZ = scale * Mathf.Lerp(1f, widest / bounds.size.z, fullness);
        // Modelin tabaninin ortasi agacin merkezine gelsin.
        model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

        foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.sharedMaterials = Enumerable.Repeat(type.material, renderer.sharedMaterials.Length).ToArray();
        }

        root.transform.SetParent(parent, false);
        root.transform.localPosition = new Vector3(spot.x, GroundY, spot.y);
        root.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
        root.transform.localScale = new Vector3(scaleX, scale, scaleZ);
    }

    static List<TreeType> LoadTypes()
    {
        List<TreeType> types = new List<TreeType>();
        foreach (string folder in AssetDatabase.GetSubFolders(TreesFolder).OrderBy(f => f))
        {
            string modelPath = FindAsset("t:Model", folder, "");
            string texturePath = FindAsset("t:Texture2D", folder, "basecolor");
            if (modelPath == null || texturePath == null)
            {
                Debug.LogWarning("Candy Trees: " + folder + " icinde model veya basecolor yok, atlandi.");
                continue;
            }

            // Cok poligonlu agaclar uzaktayken daha hafif halini kullansin.
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (!importer.generateMeshLods)
            {
                importer.generateMeshLods = true;
                importer.SaveAndReimport();
            }

            string name = System.IO.Path.GetFileName(folder);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            types.Add(new TreeType { name = name, model = model, material = LoadMaterial(name, model, texture) });
        }
        return types;
    }

    internal static string FindAsset(string filter, string folder, string nameEnd)
    {
        return AssetDatabase.FindAssets(filter, new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p).EndsWith(nameEnd));
    }

    static Material LoadMaterial(string name, GameObject model, Texture2D texture)
    {
        string path = "Assets/Materials/M_" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("SugarCastle/Candy Tree"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetTexture("_BaseMap", texture);
        // Sallanma orani icin: agacin 1 birim olcekteki boyu.
        MeshRenderer renderer = model.GetComponentInChildren<MeshRenderer>();
        material.SetFloat("_MeshHeight", GetBounds(model).size.y / renderer.transform.lossyScale.x);
        EditorUtility.SetDirty(material);
        return material;
    }

    internal static Bounds GetBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static float Range(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }
}

[CustomEditor(typeof(CandyTrees))]
public class CandyTreesEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
        {
            if (GUILayout.Button("Rebuild Trees", GUILayout.Height(30f)))
            {
                CandyTreeBuilder.Rebuild((CandyTrees)target);
                GUIUtility.ExitGUI();
            }
        }
    }
}
