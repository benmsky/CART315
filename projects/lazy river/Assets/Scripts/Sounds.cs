using System.Collections.Generic;
using UnityEngine;

// every sound in the game goes through here. clips live in Assets/Resources/Sounds
// river noise loops the whole time, boss music fades in while you're in his room
// makes itself when the scene loads, so it doesn't need to be in the scene
public class Sounds : MonoBehaviour
{
    private static Sounds instance;

    private AudioSource effects;  // one-off sounds
    private AudioSource river;
    private AudioSource music;
    private bool bossFight;
    private Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    private const float RiverVolume = 0.5f;
    private const float MusicVolume = 0.6f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        if (FindFirstObjectByType<FloatGuy>() == null) return; // not the river scene
        instance = new GameObject("Sounds").AddComponent<Sounds>();
    }

    void Awake()
    {
        effects = gameObject.AddComponent<AudioSource>();
        river = Loop("river", RiverVolume);
        music = Loop("boss_music", 0f);
    }

    AudioSource Loop(string name, float volume)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = Clip(name);
        source.loop = true;
        source.volume = volume;
        source.Play();
        return source;
    }

    void Update()
    {
        // music fades in for the fight, the river gets quieter under it. unscaled so it still works behind the title menu
        float step = Time.unscaledDeltaTime / 1.5f;
        music.volume = Mathf.MoveTowards(music.volume, bossFight ? MusicVolume : 0f, step);
        river.volume = Mathf.MoveTowards(river.volume, bossFight ? RiverVolume * 0.4f : RiverVolume, step);
    }

    AudioClip Clip(string name)
    {
        if (!clips.ContainsKey(name)) clips[name] = Resources.Load<AudioClip>("Sounds/" + name);
        return clips[name];
    }

    // play a sound once. a bit of random pitch so the same one over and over doesn't get annoying
    // false if there's no sound with that name in the folder
    public static bool Play(string name, float volume = 1f, float pitchWobble = 0.1f, float pitch = 1f)
    {
        if (instance == null) return false;
        AudioClip clip = instance.Clip(name);
        if (clip == null) return false;
        instance.effects.pitch = pitch + Random.Range(-pitchWobble, pitchWobble);
        instance.effects.PlayOneShot(clip, volume);
        return true;
    }

    // the boss calls this every frame with whether you're in his room
    public static void BossFight(bool on)
    {
        if (instance == null) return;
        instance.bossFight = on;
    }
}
