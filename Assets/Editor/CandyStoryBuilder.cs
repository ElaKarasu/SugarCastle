using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Create Story and Sounds: hikayeyi, sesleri, baloncuk tiklamayi ve seker kolu kurar.
public static class CandyStoryBuilder
{
    const string PrincessFolder = "Assets/Models/Princess 3/Princess_";
    const string SoldierFolder = "Assets/Models/Soldier/Soldier_";
    const string LeverName = "LeverVisual";

    [MenuItem("Tools/Create Story and Sounds")]
    public static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Story and Sounds", "Once Play modundan cik.", "Tamam");
            return;
        }
        BridgeLever lever = Object.FindAnyObjectByType<BridgeLever>();
        if (lever == null || Object.FindAnyObjectByType<StartScreen>() == null)
        {
            Debug.LogError("Story: once Tools > Create Start Screen and Bridge calistir.");
            return;
        }

        GameAudio audio = Recreate<GameAudio>("GameAudio");
        audio.clips = LoadClips();

        ClickBubbles bubbles = Recreate<ClickBubbles>("ClickBubbles");
        bubbles.bubble = CandyPowerBuilder.LoadSprite("FX_Bubble");
        bubbles.star = CandyPowerBuilder.LoadSprite("FX_Star");

        StoryIntro story = Recreate<StoryIntro>("StoryIntro");
        story.box = CandyPowerBuilder.LoadSprite("Story_Box");
        story.nameTag = CandyPowerBuilder.LoadSprite("Name_Tag");
        story.button = CandyPowerBuilder.LoadSprite("Start_Button");
        story.ring = CandyPowerBuilder.LoadSprite("FX_Ring");
        story.star = CandyPowerBuilder.LoadSprite("FX_Star");
        story.princessAnimator = BuildPrincess();
        story.soldierAnimator = BuildSoldier();

        BuildLever(lever);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(lever.gameObject.scene);
        Debug.Log("Story and Sounds hazir. Kaydetmek icin Ctrl+S.");
    }

    internal static AudioClip[] LoadClips()
    {
        return AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" })
            .Select(id => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
    }

    internal static T Recreate<T>(string name) where T : Component
    {
        T old = Object.FindAnyObjectByType<T>();
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        T created = new GameObject(name).AddComponent<T>();
        Undo.RegisterCreatedObjectUndo(created.gameObject, "Create Story");
        return created;
    }

    static AnimatorController BuildPrincess()
    {
        Avatar avatar = LoadAvatar(PrincessFolder + "Idle.fbx");
        string[] names = { "Walk", "Wave", "Sad", "Talk" };
        foreach (string name in names) CandyDanceBuilder.ImportDance(PrincessFolder + name + ".fbx", avatar);
        // Beklerken de bize baksin diye konusma durusu kullanilir.
        return BuildController(PrincessFolder, "Talk", names);
    }

    static AnimatorController BuildSoldier()
    {
        CandyDanceBuilder.ImportDance(SoldierFolder + "Angry.fbx", LoadAvatar(SoldierFolder + "Walk.fbx"));
        return BuildController(SoldierFolder, "Look", new[] { "Run", "Angry" });
    }

    static Avatar LoadAvatar(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().First();
    }

    static AnimatorController BuildController(string folder, string idleFile, string[] names)
    {
        string path = folder + "Story.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);

        // IK Pass acik olmali, yoksa el cama uzanamaz.
        AnimatorControllerLayer[] layers = controller.layers;
        layers[0].iKPass = true;
        controller.layers = layers;

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);
        machine.AddState("Idle").motion = CandyDanceBuilder.LoadClip(folder + idleFile + ".fbx");
        foreach (string name in names) machine.AddState(name).motion = CandyDanceBuilder.LoadClip(folder + name + ".fbx");
        EditorUtility.SetDirty(controller);
        return controller;
    }

    // Kirmizi kutunun yerine: cikolata taban, seker bastonu kol, pembe topuz ve E balonu.
    static void BuildLever(BridgeLever lever)
    {
        Transform root = lever.transform;
        Transform old = root.Find(LeverName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        CandyCastleBuilder.HideRenderer(lever.gameObject);
        Undo.RecordObject(lever, "Create Lever");
        lever.interactDistance = 3f;
        EditorUtility.SetDirty(lever);

        GameObject visual = new GameObject(LeverName);
        Undo.RegisterCreatedObjectUndo(visual, "Create Lever");
        visual.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        visual.transform.position = new Vector3(root.position.x, 0f, root.position.z);

        Material chocolate = LoadColor("M_LeverChocolate", new Color(0.36f, 0.18f, 0.1f), 0.5f);
        Material pink = LoadColor("M_LeverPink", new Color(1f, 0.42f, 0.7f), 0.85f);
        Material white = LoadColor("M_LeverWhite", new Color(1f, 0.96f, 0.95f), 0.6f);
        Material red = LoadColor("M_LeverRed", new Color(0.93f, 0.15f, 0.3f), 0.7f);
        Material gold = LoadColor("M_LeverGold", new Color(1f, 0.78f, 0.25f), 0.8f);

        Transform body = visual.transform;
        AddShape(body, PrimitiveType.Cylinder, chocolate, new Vector3(0f, 0.15f, 0f), new Vector3(1.5f, 0.15f, 1.5f));
        AddShape(body, PrimitiveType.Cylinder, gold, new Vector3(0f, 0.32f, 0f), new Vector3(1.25f, 0.04f, 1.25f));
        AddShape(body, PrimitiveType.Sphere, pink, new Vector3(0f, 0.34f, 0f), new Vector3(1.05f, 0.6f, 1.05f));

        Transform handle = new GameObject("Handle").transform;
        handle.SetParent(body, false);
        handle.localPosition = new Vector3(0f, 0.45f, 0f);
        for (int i = 0; i < 7; i++)
            AddShape(handle, PrimitiveType.Cylinder, i % 2 == 0 ? white : red, new Vector3(0f, 0.11f + i * 0.2f, 0f), new Vector3(0.26f, 0.1f, 0.26f));
        AddShape(handle, PrimitiveType.Sphere, pink, new Vector3(0f, 1.6f, 0f), Vector3.one * 0.62f);

        LeverVisual script = visual.AddComponent<LeverVisual>();
        script.lever = lever;
        script.handle = handle;
        script.glow = AddSprite(handle, "FX_Glow", new Vector3(0f, 1.6f, 0f), 4);
        script.glow.color = new Color(1f, 0.85f, 0.5f, 0.6f);

        // Balonun alt ucu kolun ustune gelir.
        script.bubble = new GameObject("Bubble").transform;
        script.bubble.SetParent(body, false);
        AddSprite(script.bubble, "Lever_Bubble", new Vector3(0f, 1.6f, 0f), 8);
        script.key = AddSprite(script.bubble, "Key_E", new Vector3(0f, 1.85f, -0.02f), 9).transform;

        visual.transform.SetParent(root, true);
    }

    static void AddShape(Transform parent, PrimitiveType type, Material material, Vector3 position, Vector3 scale)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(shape.GetComponent<Collider>());
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position;
        shape.transform.localScale = scale;
        shape.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    static SpriteRenderer AddSprite(Transform parent, string sprite, Vector3 position, int order)
    {
        SpriteRenderer renderer = new GameObject(sprite).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.transform.localPosition = position;
        renderer.sprite = CandyPowerBuilder.LoadSprite(sprite);
        renderer.sortingOrder = order;
        return renderer;
    }

    static Material LoadColor(string name, Color color, float smoothness)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
