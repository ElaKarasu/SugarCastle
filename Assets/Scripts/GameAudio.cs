using UnityEngine;

// Butun sesler: GameAudio.Play("Click") diye her yerden calinir.
// Sesler Assets/Audio klasorunden, dosya adiyla bulunur.
public class GameAudio : MonoBehaviour
{
    public AudioClip[] clips;
    [Range(0f, 1f)] public float effectVolume = 0.6f;
    [Range(0f, 1f)] public float voiceVolume = 1f;
    [Range(0f, 1f)] public float musicVolume = 0.4f;

    static GameAudio instance;

    AudioSource effects;
    AudioSource voice;
    AudioSource music;

    void Awake()
    {
        instance = this;
        effects = gameObject.AddComponent<AudioSource>();
        voice = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
    }

    public static void Play(string clipName, float volume = 1f)
    {
        AudioClip clip = Find(clipName);
        if (clip != null) instance.effects.PlayOneShot(clip, volume * instance.effectVolume);
    }

    // Konusmayi baslatir, kac saniye surecegini dondurur. Ses yoksa 0.
    public static float Say(string clipName)
    {
        StopVoice();
        AudioClip clip = Find(clipName);
        if (clip == null) return 0f;
        instance.voice.clip = clip;
        instance.voice.volume = instance.voiceVolume;
        instance.voice.Play();
        return clip.length;
    }

    public static void StopVoice()
    {
        if (instance != null) instance.voice.Stop();
    }

    public static void PlayMusic(string clipName)
    {
        AudioClip clip = Find(clipName);
        if (clip == null) return;
        instance.music.clip = clip;
        instance.music.volume = instance.musicVolume;
        instance.music.Play();
    }

    static AudioClip Find(string clipName)
    {
        if (instance == null) return null;
        foreach (AudioClip clip in instance.clips)
        {
            if (clip != null && clip.name == clipName) return clip;
        }
        return null;
    }
}
