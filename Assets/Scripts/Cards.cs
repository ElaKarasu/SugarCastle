using System;
using System.Collections.Generic;
using UnityEngine;

// Koleksiyondaki kartlar. Resimler de bu siraya ve bu isimlere gore yuklenir.
public enum CardId
{
    SweetStart, Boo, SnailParty, Splash, CatchMe, FriendCollector,
    LuckyHearts, SugarRush, CleanShoes, LastHeart, Untouchable, Cinderella
}

// Basarimlar: her oyuncunun kart ilerlemesini ismiyle bilgisayarda saklar.
public static class Cards
{
    public class Info
    {
        public readonly string title;
        public readonly string task;
        public readonly int goal;

        public Info(string title, string task, int goal)
        {
            this.title = title;
            this.task = task;
            this.goal = goal;
        }
    }

    // En zor gorevin suresi (saniye). 100 = 1 dakika 40 saniye.
    public const float CinderellaTime = 100f;
    // Bir turda 5 dostu toplama suresi (saniye).
    public const float RushTime = 15f;
    // Oyunu bitirme kartlari sadece tam oyunda (5 tur) acilir.
    public const int FullGame = 5;

    public static readonly Info[] All =
    {
        new Info("Sweet Start", "Finish the game and save the ball", 1),
        new Info("Boo!", "Become the ghost princess 3 times in one game", 3),
        new Info("Snail Party", "Slow down the soldiers 10 times", 10),
        new Info("Splash!", "Drop soldiers from the bridge 15 times", 15),
        new Info("Catch Me!", "Escape from chasing soldiers 10 times", 10),
        new Info("Best Friends", "Find 100 candy friends", 100),
        new Info("Lucky Hearts", "Finish 3 rounds in a row without losing a life", 3),
        new Info("Sugar Rush", "Find all 5 friends in 15 seconds", 1),
        new Info("Clean Shoes", "Finish the game without stepping in sticky candy", 1),
        new Info("Last Heart", "Finish the game with only 1 life left", 1),
        new Info("Untouchable", "Finish the game 3 times without getting caught", 3),
        new Info("Cinderella", "Finish all 5 rounds in " + HighScores.FormatTime(CinderellaTime) + " or less", 1)
    };

    [Serializable]
    class Player
    {
        public string name;
        public int[] progress;
    }

    [Serializable]
    class SaveData
    {
        public List<Player> players = new List<Player>();
    }

    const string Key = "SugarCastleCards";

    // Yeni acilan ve henuz gosterilmeyen kartlar. All.Length = "hepsi tamam" kutlamasi.
    public static readonly Queue<int> NewCards = new Queue<int>();

    static string current = "";

    public static string CurrentPlayer
    {
        get { return current; }
    }

    // Her oyunun basinda cagrilir.
    public static void Begin(string playerName)
    {
        current = playerName;
        NewCards.Clear();
    }

    // Ilerlemeyi arttirir.
    public static void Add(CardId id, int amount = 1)
    {
        SetProgress((int)id, GetProgress(current, (int)id) + amount);
    }

    // Ilerlemeyi bu degere cikarir (daha buyukse dokunmaz).
    public static void Reach(CardId id, int value)
    {
        if (value > GetProgress(current, (int)id)) SetProgress((int)id, value);
    }

    static void SetProgress(int index, int value)
    {
        if (current == "" || IsOpen(current, index)) return;

        SaveData data = Load();
        Player player = data.players.Find(p => HighScores.IsSame(p.name, current));
        if (player == null)
        {
            player = new Player { name = current, progress = new int[All.Length] };
            data.players.Add(player);
        }
        player.progress[index] = Mathf.Min(value, All[index].goal);
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));

        if (player.progress[index] < All[index].goal) return;
        PlayerPrefs.Save();
        NewCards.Enqueue(index);
        if (Count(current) == All.Length) NewCards.Enqueue(All.Length);
    }

    public static int GetProgress(string playerName, int index)
    {
        Player player = Load().players.Find(p => HighScores.IsSame(p.name, playerName));
        return player == null ? 0 : player.progress[index];
    }

    public static bool IsOpen(string playerName, int index)
    {
        return GetProgress(playerName, index) >= All[index].goal;
    }

    public static int Count(string playerName)
    {
        Player player = Load().players.Find(p => HighScores.IsSame(p.name, playerName));
        if (player == null) return 0;
        int count = 0;
        for (int i = 0; i < All.Length; i++)
        {
            if (player.progress[i] >= All[i].goal) count++;
        }
        return count;
    }

    public static bool HasAll(string playerName)
    {
        return Count(playerName) == All.Length;
    }

    // Ozel unvan: butun kartlar > Cinderella > yok.
    public static string GetTitle(string playerName)
    {
        if (HasAll(playerName)) return "One of a Kind";
        return IsOpen(playerName, (int)CardId.Cinderella) ? "Cinderella" : "";
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    static SaveData Load()
    {
        return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key, "{}"));
    }
}
