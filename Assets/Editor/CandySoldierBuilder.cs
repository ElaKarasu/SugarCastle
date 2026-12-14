using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Place Gingerbread Soldiers: kapsul askerlerin yerine kurabiye askerleri koyar.
public static class CandySoldierBuilder
{
    const string Folder = "Assets/Models/Soldier/";
    const string VisualName = "Visual";
    const float Height = 3.6f;

    [MenuItem("Tools/Place Gingerbread Soldiers")]
    public static void Place()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Gingerbread Soldiers", "Once Play modundan cik.", "Tamam");
            return;
        }

        SoldierAI[] soldiers = Object.FindObjectsByType<SoldierAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (soldiers.Length == 0 || AssetImporter.GetAtPath(Folder + "Soldier_Walk.fbx") == null)
        {
            Debug.LogError("Gingerbread Soldiers: sahnede asker veya " + Folder + " icinde model yok.");
            return;
        }

        // Yurume dosyasinda model de var, digerleri onun iskeletini kullanir.
        ImportModel("Walk", null, true);
        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(Folder + "Soldier_Walk.fbx").OfType<Avatar>().First();
        ImportModel("Run", avatar, true);
        ImportModel("Look", avatar, true);
        ImportModel("Fall", avatar, true);
        ImportModel("Throw", avatar, false);

        AnimatorController controller = BuildController();
        Material material = LoadMaterial();
        CandyBall ball = LoadBall();
        foreach (SoldierAI soldier in soldiers)
        {
            PlaceOne(soldier, avatar, controller, material);
            Undo.RecordObject(soldier, "Place Gingerbread Soldiers");
            soldier.candyBall = ball;
            EditorUtility.SetDirty(soldier);
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(soldiers[0].gameObject.scene);
        Debug.Log("Gingerbread Soldiers hazir: " + soldiers.Length + " asker. Kaydetmek icin Ctrl+S.");
    }

    static void PlaceOne(SoldierAI soldier, Avatar avatar, AnimatorController controller, Material material)
    {
        Transform root = soldier.transform;
        Transform old = root.Find(VisualName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        // Eski kapsulu ve burnunu gizle.
        foreach (MeshRenderer renderer in soldier.GetComponentsInChildren<MeshRenderer>(true))
        {
            Undo.RecordObject(renderer, "Place Gingerbread Soldiers");
            renderer.enabled = false;
        }

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Soldier_Walk.fbx");
        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
        Undo.RegisterCreatedObjectUndo(visual, "Place Gingerbread Soldiers");
        visual.name = VisualName;
        float scale = Height / CandyTreeBuilder.GetBounds(visual).size.y;

        visual.transform.SetParent(root, false);
        visual.transform.localScale *= scale;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.position = new Vector3(root.position.x, 0f, root.position.z);

        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();

        Animator animator = visual.GetComponent<Animator>();
        if (animator == null) animator = visual.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        // Kamera disindayken de oynasin, ekrana girince poz bozuk gorunmesin.
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        visual.AddComponent<SoldierAnim>();
    }

    static void ImportModel(string name, Avatar avatar, bool loop)
    {
        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(Folder + "Soldier_" + name + ".fbx");
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = avatar == null
            ? ModelImporterAvatarSetup.CreateFromThisModel
            : ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;
        importer.generateMeshLods = true;

        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            clip.name = name;
            clip.loopTime = loop;
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = true;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    static AnimatorController BuildController()
    {
        string path = Folder + "SoldierAnimator.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);

        // Gecisleri SoldierAnim.cs yapar, burada sadece animasyonlar durur.
        foreach (string name in new[] { "Look", "Walk", "Run", "Fall", "Throw" })
        {
            machine.AddState(name).motion = AssetDatabase
                .LoadAllAssetsAtPath(Folder + "Soldier_" + name + ".fbx")
                .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        }
        EditorUtility.SetDirty(controller);
        return controller;
    }

    static CandyBall LoadBall()
    {
        const string path = "Assets/Prefabs/CandyBall.prefab";
        CandyBall saved = AssetDatabase.LoadAssetAtPath<CandyBall>(path);
        if (saved != null) return saved;

        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", new Color(1f, 0.35f, 0.65f));
        material.SetFloat("_Smoothness", 0.8f);
        AssetDatabase.CreateAsset(material, "Assets/Materials/M_CandyBall.mat");

        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(ball.GetComponent<Collider>());
        ball.transform.localScale = Vector3.one * 0.7f;
        ball.GetComponent<MeshRenderer>().sharedMaterial = material;
        ball.AddComponent<CandyBall>();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(ball, path);
        Object.DestroyImmediate(ball);
        return prefab.GetComponent<CandyBall>();
    }

    static Material LoadMaterial()
    {
        string normalPath = Folder + "Soldier_normal.png";
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }

        string path = "Assets/Materials/M_GingerSoldier.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Soldier_basecolor.png"));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);
        return material;
    }
}
