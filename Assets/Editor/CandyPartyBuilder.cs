using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Create River and Ball Screens: nehri, karakter boylarini, butonlari, geri sayimi ve sonu kurar.
public static class CandyPartyBuilder
{
    const float PrincessHeight = 3.94f;
    const float SoldierHeight = 3.6f;

    [MenuItem("Tools/Create River and Ball Screens")]
    public static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Ball", "Once Play modundan cik.", "Tamam");
            return;
        }

        GameObject river = GameObject.Find("River");
        if (river == null)
        {
            Debug.LogError("Ball: sahnede River bulunamadi.");
            return;
        }

        BuildRiver(river);
        ResizeCharacters();
        BuildScreens();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(river.scene);
        Debug.Log("River and Ball Screens hazir. Kaydetmek icin Ctrl+S.");
    }

    static void BuildRiver(GameObject river)
    {
        Material chocolate = LoadMaterial("M_ChocolateRiver", "Candy/Chocolate River");
        Material bubble = LoadMaterial("M_ChocolateBubble", "Universal Render Pipeline/Lit");
        bubble.SetColor("_BaseColor", new Color(0.5f, 0.26f, 0.13f));
        bubble.SetFloat("_Smoothness", 0.85f);

        GameObject root = Recreate("RiverBubbles");
        GameObject outside = GameObject.Find("River_Outside");
        SetMaterial(river, chocolate);
        Bounds inside = river.GetComponent<Renderer>().bounds;
        AddBubbles(root, inside, 42, bubble);

        if (outside != null)
        {
            // Duvarin disinda sadece kameranin gordugu kisim fokurdar.
            SetMaterial(outside, chocolate);
            Bounds bounds = outside.GetComponent<Renderer>().bounds;
            bounds.SetMinMax(new Vector3(bounds.max.x - 12f, bounds.min.y, bounds.min.z), bounds.max);
            AddBubbles(root, bounds, 18, bubble);
        }
    }

    static void AddBubbles(GameObject root, Bounds bounds, int count, Material material)
    {
        RiverBubbles bubbles = new GameObject("Bubbles").AddComponent<RiverBubbles>();
        bubbles.transform.SetParent(root.transform, false);
        bubbles.transform.position = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        bubbles.area = new Vector2(bounds.size.x - 1f, bounds.size.z - 1f);
        bubbles.count = count;
        bubbles.sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        bubbles.material = material;
        bubbles.ring = CandyPowerBuilder.LoadSprite("FX_Ring");
    }

    // Sadece gorunusu buyutur; yurume ve yakalanma mesafeleri ayni kalir.
    static void ResizeCharacters()
    {
        PrincessAnim princess = Object.FindAnyObjectByType<PrincessAnim>();
        if (princess != null) SetHeight(princess.gameObject, PrincessHeight);
        foreach (SoldierAnim soldier in Object.FindObjectsByType<SoldierAnim>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            SetHeight(soldier.gameObject, SoldierHeight);
    }

    static void SetHeight(GameObject model, float height)
    {
        Undo.RecordObject(model.transform, "Resize");
        model.transform.localScale *= height / CandyTreeBuilder.GetBounds(model).size.y;
    }

    static void BuildScreens()
    {
        GameObject root = Recreate("BallScreens");
        Sprite star = CandyPowerBuilder.LoadSprite("FX_Star");
        Sprite glow = CandyPowerBuilder.LoadSprite("FX_Glow");

        GameHud hud = AddScreen<GameHud>(root, "GameHud");
        hud.button = CandyPowerBuilder.LoadSprite("HUD_Button");
        hud.flag = CandyPowerBuilder.LoadSprite("HUD_Flag");
        hud.candy = CandyPowerBuilder.LoadSprite("HUD_Candy");
        hud.heart = CandyPowerBuilder.LoadSprite("HUD_Heart");
        hud.clock = CandyPowerBuilder.LoadSprite("HUD_Clock");

        Countdown countdown = AddScreen<Countdown>(root, "Countdown");
        countdown.frame = CandyPowerBuilder.LoadSprite("Ball_Frame");
        countdown.rays = CandyPowerBuilder.LoadSprite("FX_Rays");
        countdown.glow = glow;
        countdown.star = star;

        EndingScreen ending = AddScreen<EndingScreen>(root, "EndingScreen");
        ending.princessOpen = CandyPowerBuilder.LoadSprite("Princess_Open");
        ending.princessWink = CandyPowerBuilder.LoadSprite("Princess_Wink");
        ending.box = CandyPowerBuilder.LoadSprite("Dialog_Box");
        ending.star = star;
        ending.glow = glow;
        ending.crowns = LoadCrowns();
    }

    internal static Sprite[] LoadCrowns()
    {
        return new[] { CandyPowerBuilder.LoadSprite("Crown_1"), CandyPowerBuilder.LoadSprite("Crown_2"), CandyPowerBuilder.LoadSprite("Crown_3") };
    }

    static T AddScreen<T>(GameObject root, string name) where T : Component
    {
        T screen = new GameObject(name).AddComponent<T>();
        screen.transform.SetParent(root.transform, false);
        return screen;
    }

    static GameObject Recreate(string name)
    {
        GameObject old = GameObject.Find(name);
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject root = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(root, "Create " + name);
        return root;
    }

    static void SetMaterial(GameObject go, Material material)
    {
        Renderer renderer = go.GetComponent<Renderer>();
        Undo.RecordObject(renderer, "Set Material");
        renderer.sharedMaterial = material;
    }

    static Material LoadMaterial(string name, string shader)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find(shader));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
