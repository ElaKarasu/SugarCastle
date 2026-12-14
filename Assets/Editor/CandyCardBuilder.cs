using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Tools > Create Card Collection: 12 karti, acilma efektini ve isim etiketini kurar.
public static class CandyCardBuilder
{
    [MenuItem("Tools/Create Card Collection")]
    public static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Card Collection", "Once Play modundan cik.", "Tamam");
            return;
        }
        GameAudio audio = Object.FindAnyObjectByType<GameAudio>();
        if (audio == null)
        {
            Debug.LogError("Card Collection: once Tools > Create Story and Sounds calistir.");
            return;
        }
        Undo.RecordObject(audio, "Create Card Collection");
        audio.clips = CandyStoryBuilder.LoadClips();
        EditorUtility.SetDirty(audio);

        string[] names = Enum.GetNames(typeof(CardId));
        Sprite[] colored = names.Select(n => CandyPowerBuilder.LoadSprite("Card_" + n)).ToArray();
        Sprite[] silver = names.Select(n => CandyPowerBuilder.LoadSprite("Card_" + n + "_Silver")).ToArray();

        CardReveal reveal = CandyStoryBuilder.Recreate<CardReveal>("CardReveal");
        reveal.cards = colored;
        reveal.silverCards = silver;
        reveal.rays = CandyPowerBuilder.LoadSprite("FX_Rays");
        reveal.glow = CandyPowerBuilder.LoadSprite("FX_Glow");
        reveal.star = CandyPowerBuilder.LoadSprite("FX_Star");
        reveal.clock = CandyPowerBuilder.LoadSprite("Clock_Midnight");
        reveal.crown = CandyPowerBuilder.LoadSprite("Crown_1");

        CollectionScreen collection = CandyStoryBuilder.Recreate<CollectionScreen>("CollectionScreen");
        collection.cards = colored;
        collection.silverCards = silver;
        collection.button = CandyPowerBuilder.LoadSprite("HUD_Button");
        collection.box = CandyPowerBuilder.LoadSprite("Story_Box");
        collection.star = CandyPowerBuilder.LoadSprite("FX_Star");
        collection.glow = CandyPowerBuilder.LoadSprite("FX_Glow");
        collection.crown = CandyPowerBuilder.LoadSprite("Crown_1");
        collection.slipper = CandyPowerBuilder.LoadSprite("Badge_Slipper");

        CandyStoryBuilder.Recreate<NameTag>("NameTag");

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(audio.gameObject.scene);
        Debug.Log("Card Collection hazir. Kaydetmek icin Ctrl+S.");
    }

    // Denemeler: oyun oynanirken efekti gosterir, hicbir karti gercekten acmaz.
    [MenuItem("Tools/Cards/Preview Normal Card")]
    static void PreviewNormal()
    {
        Cards.NewCards.Enqueue((int)CardId.Boo);
    }

    [MenuItem("Tools/Cards/Preview Cinderella")]
    static void PreviewCinderella()
    {
        Cards.NewCards.Enqueue((int)CardId.Cinderella);
    }

    [MenuItem("Tools/Cards/Preview All 12 Cards")]
    static void PreviewAll()
    {
        Cards.NewCards.Enqueue(Cards.All.Length);
    }

    [MenuItem("Tools/Cards/Preview Normal Card", true)]
    [MenuItem("Tools/Cards/Preview Cinderella", true)]
    [MenuItem("Tools/Cards/Preview All 12 Cards", true)]
    static bool CanPreview()
    {
        return EditorApplication.isPlaying;
    }

    [MenuItem("Tools/Cards/Clear All Collections")]
    static void ClearAll()
    {
        if (!EditorUtility.DisplayDialog("Card Collection", "Butun oyuncularin kartlari silinsin mi?", "Sil", "Vazgec")) return;
        Cards.Clear();
        Debug.Log("Butun koleksiyonlar temizlendi.");
    }
}
