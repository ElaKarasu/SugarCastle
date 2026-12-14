using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Tools > Create Start Screen and Bridge: kopruyu, giris ekranini, sureyi ve calilarin yeni yerini kurar.
public static class CandyStartBuilder
{
    const string BridgeFolder = "Assets/Models/Bridge/";
    const string BridgeVisual = "BridgeVisual";
    const float BridgeWidth = 3.6f;
    const float BridgeLength = 5.3f;

    [MenuItem("Tools/Create Start Screen and Bridge")]
    public static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Start Screen", "Once Play modundan cik.", "Tamam");
            return;
        }

        GameObject bridge = FindBridge();
        NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();
        if (bridge == null || surface == null)
        {
            Debug.LogError("Start Screen: sahnede Bridge veya NavMeshSurface bulunamadi.");
            return;
        }

        CandyPartyBuilder.Create();
        BuildBridge(bridge);
        MoveHedges();
        Bake(surface);
        BuildStartScreen();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(bridge.scene);
        Debug.Log("Start Screen and Bridge hazir. Kaydetmek icin Ctrl+S.");
    }

    // Sadece kopruyu yeniden kurar, baska hicbir seye dokunmaz.
    [MenuItem("Tools/Fix Bridge")]
    public static void FixBridge()
    {
        GameObject bridge = FindBridge();
        if (EditorApplication.isPlaying || bridge == null)
        {
            EditorUtility.DisplayDialog("Fix Bridge", "Play modundan cik ve oyun sahnesini ac.", "Tamam");
            return;
        }
        BuildBridge(bridge);
        EditorSceneManager.MarkSceneDirty(bridge.scene);
        Debug.Log("Kopru hazir. Kaydetmek icin Ctrl+S.");
    }

    // Kopruyu kolun baglantisindan bulur, cunku ayni isimde baska obje olabilir.
    static GameObject FindBridge()
    {
        BridgeLever lever = Object.FindAnyObjectByType<BridgeLever>();
        return lever != null && lever.bridge != null ? lever.bridge.gameObject : null;
    }

    [MenuItem("Tools/Clear Best Times")]
    public static void ClearScores()
    {
        HighScores.Clear();
        Debug.Log("Siralama temizlendi.");
    }

    static void BuildBridge(GameObject bridge)
    {
        // Model ayari sahneye koymadan once yapilir, yoksa koprunun donusu sifirlanir.
        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(BridgeFolder + "Bridge.fbx");
        if (!importer.isReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        CandyCastleBuilder.HideRenderer(bridge);
        Transform old = bridge.transform.Find(BridgeVisual);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject visual = new GameObject(BridgeVisual);
        Undo.RegisterCreatedObjectUndo(visual, "Create Bridge");
        visual.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BridgeFolder + "Bridge.fbx"));
        model.name = "BridgeModel";
        model.transform.SetParent(visual.transform, false);
        Material material = CandyCastleBuilder.LoadMaterial("M_Bridge", BridgeFolder + "Bridge", false);
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();

        // Modelin uzun kenari nehrin ustunden gecsin diye cevrilir ve olculur.
        model.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * model.transform.rotation;
        Bounds bounds = CandyTreeBuilder.GetBounds(model);
        float deck = DeckHeight(model, bounds);
        model.transform.position -= new Vector3(bounds.center.x, deck, bounds.center.z);

        // Yurunen yuzey eski kirmizi kutunun ustuyle ayni yukseklikte.
        Vector3 size = bridge.transform.lossyScale;
        Vector3 scale = new Vector3(BridgeWidth / bounds.size.x, BridgeLength / bounds.size.z, BridgeLength / bounds.size.z);
        visual.transform.localScale = scale;
        visual.transform.position = bridge.transform.position + Vector3.up * (size.y * 0.5f);
        visual.transform.SetParent(bridge.transform, true);
    }

    // Korkuluklari saymadan, ortadaki yuzeyin yuksekligini bulur.
    static float DeckHeight(GameObject model, Bounds bounds)
    {
        float top = float.MinValue;
        foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
        {
            foreach (Vector3 vertex in filter.sharedMesh.vertices)
            {
                Vector3 point = filter.transform.TransformPoint(vertex) - bounds.center;
                if (Mathf.Abs(point.x) < bounds.size.x * 0.3f && Mathf.Abs(point.z) < bounds.size.z * 0.3f)
                    top = Mathf.Max(top, point.y + bounds.center.y);
            }
        }
        return top;
    }

    // Kaleyle calilarin arasinda rahat gecilecek yol acar.
    static void MoveHedges()
    {
        PlaceHedge("Hedge_3", new Vector3(-8f, 0.75f, 10f), new Vector3(1f, 1.5f, 4f));
        PlaceHedge("Hedge_4", new Vector3(7f, 0.75f, 10.5f), new Vector3(5f, 1.5f, 1f));
        CandyCastleBuilder.BuildHedges();
    }

    static void PlaceHedge(string name, Vector3 position, Vector3 scale)
    {
        GameObject hedge = GameObject.Find(name);
        if (hedge == null) return;
        Undo.RecordObject(hedge.transform, "Move Hedge");
        hedge.transform.position = position;
        hedge.transform.localScale = scale;
    }

    // Yurunen alani yeniden hesaplar. Gizli kutular olcum icin bir an gorunur yapilir.
    static void Bake(NavMeshSurface surface)
    {
        string path = AssetDatabase.GetAssetPath(surface.navMeshData);
        List<MeshRenderer> hidden = surface.GetComponentsInChildren<MeshRenderer>().Where(r => !r.enabled).ToList();
        foreach (MeshRenderer renderer in hidden) renderer.enabled = true;
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        foreach (MeshRenderer renderer in hidden) renderer.enabled = false;

        if (!string.IsNullOrEmpty(path)) AssetDatabase.CreateAsset(surface.navMeshData, path);
        surface.RemoveData();
        surface.AddData();
        EditorUtility.SetDirty(surface);
    }

    static void BuildStartScreen()
    {
        GameObject old = GameObject.Find("StartScreen");
        if (old != null) Undo.DestroyObjectImmediate(old);
        StartScreen screen = new GameObject("StartScreen").AddComponent<StartScreen>();
        Undo.RegisterCreatedObjectUndo(screen.gameObject, "Create Start Screen");

        screen.panel = CandyPowerBuilder.LoadSprite("Panel_Tall");
        screen.keys = CandyPowerBuilder.LoadSprite("Keys_Move");
        screen.keyE = CandyPowerBuilder.LoadSprite("Key_E");
        screen.ghost = CandyPowerBuilder.LoadSprite("Icon_Invisible");
        screen.snail = CandyPowerBuilder.LoadSprite("Icon_Slow");
        screen.nameField = CandyPowerBuilder.LoadSprite("Name_Field");
        screen.startButton = CandyPowerBuilder.LoadSprite("Start_Button");
        screen.star = CandyPowerBuilder.LoadSprite("FX_Star");
        screen.glow = CandyPowerBuilder.LoadSprite("FX_Glow");
        screen.crowns = CandyPartyBuilder.LoadCrowns();
    }
}
