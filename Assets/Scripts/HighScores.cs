using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Oynayan herkesin en iyi suresini bilgisayarda saklar. Oyun kapansa da silinmez.
public static class HighScores
{
    [Serializable]
    public class Entry
    {
        public string name;
        public float time;
        public int round;
        public bool finished;
    }

    [Serializable]
    class SaveData
    {
        public List<Entry> entries = new List<Entry>();
    }

    const string Key = "SugarCastleScores";

    // Ilk 3 oyuncunun unvanlari.
    public static readonly string[] Titles = { "Ball Queen", "Ball Princess", "Ball Host" };

    // Bitirenler sureye gore, bitiremeyenler ulastigi tura gore siralanir.
    public static List<Entry> Load()
    {
        SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key, "{}"));
        return data.entries
            .OrderByDescending(e => e.finished)
            .ThenByDescending(e => e.finished ? 0 : e.round)
            .ThenBy(e => e.time).ToList();
    }

    // Kaydeder ve siradaki yerini dondurur (0 = birinci).
    public static int Save(string name, float time, int round, bool finished)
    {
        List<Entry> entries = Load();
        Entry old = entries.Find(e => IsSame(e.name, name));
        Entry current = new Entry { name = name, time = time, round = round, finished = finished };

        if (old == null || IsBetter(current, old))
        {
            entries.Remove(old);
            entries.Add(current);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new SaveData { entries = entries }));
            PlayerPrefs.Save();
        }
        return Load().FindIndex(e => IsSame(e.name, name));
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    // Sadece oyunu bitiren ilk 3 kisi unvan alir.
    public static string GetTitle(Entry entry, int rank)
    {
        return entry.finished && rank < Titles.Length ? Titles[rank] : "";
    }

    public static bool IsSame(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    public static string FormatTime(float time)
    {
        int seconds = Mathf.FloorToInt(time);
        return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }

    static bool IsBetter(Entry a, Entry b)
    {
        if (a.finished != b.finished) return a.finished;
        if (!a.finished && a.round != b.round) return a.round > b.round;
        return a.time < b.time;
    }
}
