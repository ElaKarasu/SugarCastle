using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Create Dance Party: danslari karakterlere baglar ve final balosunu kurar.
public static class CandyDanceBuilder
{
    const string PrincessFolder = "Assets/Models/Princess 3/Princess_";
    const string SoldierFolder = "Assets/Models/Soldier/Soldier_";

    [MenuItem("Tools/Create Dance Party")]
    public static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Dance Party", "Once Play modundan cik.", "Tamam");
            return;
        }
        if (Object.FindAnyObjectByType<EndingScreen>() == null)
        {
            Debug.LogError("Dance Party: once Tools > Create Start Screen and Bridge calistir.");
            return;
        }

        GameObject old = GameObject.Find("DanceParty");
        if (old != null) Undo.DestroyObjectImmediate(old);
        DanceParty party = new GameObject("DanceParty").AddComponent<DanceParty>();
        Undo.RegisterCreatedObjectUndo(party.gameObject, "Create Dance Party");

        party.princessDance = BuildController(PrincessFolder, "Idle", "Idle");
        party.soldierDance = BuildController(SoldierFolder, "Walk", "Look");
        party.confettiMaterial = LoadConfetti();
        party.confettiMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(party.gameObject.scene);
        Debug.Log("Dance Party hazir. Kaydetmek icin Ctrl+S.");
    }

    // avatarFile: iskeletin alindigi dosya, idleFile: dans etmezken oynayan animasyon.
    static AnimatorController BuildController(string folder, string avatarFile, string idleFile)
    {
        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(folder + avatarFile + ".fbx").OfType<Avatar>().First();
        ImportDance(folder + "Dance1.fbx", avatar);
        ImportDance(folder + "Dance2.fbx", avatar);

        string path = folder + "Dance.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);

        // Ilk eklenen (Idle) baslangic hareketi olur.
        machine.AddState("Idle").motion = LoadClip(folder + idleFile + ".fbx");
        machine.AddState("Dance1").motion = LoadClip(folder + "Dance1.fbx");
        machine.AddState("Dance2").motion = LoadClip(folder + "Dance2.fbx");
        EditorUtility.SetDirty(controller);
        return controller;
    }

    internal static void ImportDance(string path, Avatar avatar)
    {
        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;

        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            clip.name = "Dance";
            clip.loopTime = true;
            // Donusler ve yere inmeler gorunsun, ama karakter yerinden kaymasin.
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = true;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    internal static AnimationClip LoadClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
    }

    static Material LoadConfetti()
    {
        const string path = "Assets/Materials/M_Confetti.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        material.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
