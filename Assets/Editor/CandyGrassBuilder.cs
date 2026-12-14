using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Tools > Create Candy Grass: cimeni, rengini ve cevre zeminini tek tikla kurar.
public static class CandyGrassBuilder
{
    const string PalettePath = "Assets/Textures/T_GrassPalette.png";
    const string GrassPath = "Assets/Materials/M_Grass.mat";
    const string GroundPath = "Assets/Materials/M_GrassGround.mat";

    [MenuItem("Tools/Create Candy Grass")]
    static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Candy Grass", "Once Play modundan cik.", "Tamam");
            return;
        }

        Material grass = LoadOrCreateMaterial(GrassPath, Color.white);
        grass.SetTexture("_BaseMap", LoadOrCreatePalette());
        grass.SetFloat("_Cull", (float)CullMode.Off);
        Material ground = LoadOrCreateMaterial(GroundPath, Hex("A3DCB8"));

        foreach (string name in new[] { "Outer_West", "Outer_East", "Outer_North", "Outer_South" })
        {
            GameObject outer = GameObject.Find(name);
            if (outer == null)
            {
                Debug.LogWarning("Candy Grass: " + name + " bulunamadi.");
                continue;
            }
            MeshRenderer outerRenderer = outer.GetComponent<MeshRenderer>();
            Undo.RecordObject(outerRenderer, "Create Candy Grass");
            outerRenderer.sharedMaterial = ground;
        }

        CandyGrass existing = Object.FindAnyObjectByType<CandyGrass>(FindObjectsInactive.Include);
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject("CandyGrass", typeof(CandyGrass));
            Undo.RegisterCreatedObjectUndo(go, "Create Candy Grass");
            GameObject environment = GameObject.Find("Environment");
            if (environment != null) go.transform.SetParent(environment.transform, false);
        }

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        Undo.RecordObject(renderer, "Create Candy Grass");
        renderer.sharedMaterial = grass;
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log("Candy Grass hazir! Kaydetmek icin Ctrl+S.");
    }

    static Material LoadOrCreateMaterial(string path, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.05f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Texture2D LoadOrCreatePalette()
    {
        Texture2D saved = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
        if (saved != null) return saved;

        // Sutunlar: 4 cimen, sonra pembe, mor, sari cicek ve cicek gobegi.
        Color[] bottoms = { Hex("8FD1A9"), Hex("7FC9AE"), Hex("9BD6A3"), Hex("8FD1A9"), Hex("F0609A"), Hex("9460D6"), Hex("FFBE2E"), Hex("FFD84D") };
        Color[] tips = { Hex("D6F5DC"), Hex("BFEEDB"), Hex("EAF9D2"), Hex("FFBFDA"), Hex("FFA3C9"), Hex("CBA6F5"), Hex("FFEB85"), Hex("FF7FAF") };

        Texture2D texture = new Texture2D(128, 64, TextureFormat.RGB24, false);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 128; x++)
                texture.SetPixel(x, y, Color.Lerp(bottoms[x / 16], tips[x / 16], y / 63f));
        File.WriteAllBytes(PalettePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(PalettePath);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(PalettePath);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }
}