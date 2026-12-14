using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Tools > Create Power Ups: gorunmezlik ve yavaslatma guclerini sahneye kurar.
public static class CandyPowerBuilder
{
    const string Folder = "Assets/Textures/PowerUps/";

    [MenuItem("Tools/Create Power Ups")]
    public static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Power Ups", "Once Play modundan cik.", "Tamam");
            return;
        }

        GameObject player = GameObject.FindWithTag("Player");
        SkinnedMeshRenderer princess = player == null ? null : player.GetComponentInChildren<SkinnedMeshRenderer>();
        if (princess == null)
        {
            Debug.LogError("Power Ups: sahnede Player etiketli prenses bulunamadi.");
            return;
        }

        PowerUps powers = Object.FindAnyObjectByType<PowerUps>(FindObjectsInactive.Include);
        if (powers == null)
        {
            GameObject go = new GameObject("PowerUps", typeof(PowerUps));
            GameObject cardObject = new GameObject("PowerCard", typeof(PowerCard));
            cardObject.transform.SetParent(go.transform, false);
            Undo.RegisterCreatedObjectUndo(go, "Create Power Ups");
            powers = go.GetComponent<PowerUps>();
        }

        PowerCard card = powers.GetComponentInChildren<PowerCard>(true);
        Undo.RecordObjects(new Object[] { powers, card }, "Create Power Ups");
        powers.card = card;
        powers.invisibleIcon = card.invisibleIcon = LoadSprite("Icon_Invisible");
        powers.slowIcon = card.slowIcon = LoadSprite("Icon_Slow");
        card.invisibleCard = LoadSprite("Card_Invisible");
        card.slowCard = LoadSprite("Card_Slow");
        card.rays = LoadSprite("FX_Rays");
        card.star = LoadSprite("FX_Star");
        powers.ghostMaterial = LoadGhostMaterial(princess.sharedMaterials.First(m => m != null).mainTexture);
        powers.slowSoldierMaterial = LoadSlowSoldierMaterial();
        EditorUtility.SetDirty(powers);
        EditorUtility.SetDirty(card);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(powers.gameObject.scene);
        Selection.activeGameObject = powers.gameObject;
        Debug.Log("Power Ups hazir. Kaydetmek icin Ctrl+S.");
    }

    // Yavaslayan askerin buz mavisi hali.
    static Material LoadSlowSoldierMaterial()
    {
        const string path = "Assets/Materials/M_SoldierSlow.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        material = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_GingerSoldier.mat"));
        material.SetColor("_BaseColor", new Color(0.55f, 0.8f, 1f));
        material.SetColor("_EmissionColor", new Color(0.08f, 0.35f, 0.65f));
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    internal static Sprite LoadSprite(string name)
    {
        string path = Folder + name + ".png";
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Prensesin yari saydam, morumsu hayalet hali.
    static Material LoadGhostMaterial(Texture texture)
    {
        const string path = "Assets/Materials/M_PrincessGhost.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color(0.85f, 0.75f, 1f, 0.35f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 1f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", texture);
        EditorUtility.SetDirty(material);
        return material;
    }
}
