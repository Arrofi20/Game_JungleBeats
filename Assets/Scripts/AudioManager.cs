using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Musik latar dan efek suara. Daftar suara diisi otomatis oleh JungleBeatsSceneBuilder (tetap tersimpan di scene
/// walau builder dihapus). Bisa juga diisi/diganti manual lewat Inspector: nama harus sama dengan yang dipanggil skrip.
public class AudioManager : MonoBehaviour
{
    [Serializable]
    public class NamedClip
    {
        public string name;
        public AudioClip clip;
    }

    public static AudioManager I;

    [Header("Suara")]
    public AudioClip musicClip;
    public List<NamedClip> clips = new List<NamedClip>();

    [Header("Pengaturan")]
    [Range(0f, 1f)] public float sfxVolume = 0.85f;
    [Range(0f, 1f)] public float musicVolume = 0.28f;
    public bool musicOn = true;

    Dictionary<string, AudioClip> map = new Dictionary<string, AudioClip>();
    AudioSource music;
    AudioSource[] pool;
    int next;

    void Awake()
    {
        I = this;
        foreach (NamedClip c in clips)
            if (c != null && c.clip != null && !string.IsNullOrEmpty(c.name)) map[c.name] = c.clip;

        pool = new AudioSource[16];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
        }
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.clip = musicClip;
        ApplyMusic();
        if (music.clip != null) music.Play();
    }

    /// Memutar efek suara berdasarkan nama. Mengembalikan AudioSource-nya (agar bisa dipotong).
    public AudioSource Play(string clipName, float pitch = 1f, float vol = 1f)
    {
        AudioClip c;
        if (!map.TryGetValue(clipName, out c) || c == null)
        {
            Debug.LogWarning("Suara tidak ditemukan: " + clipName + " (isi di AudioManager > Clips)");
            return null;
        }
        AudioSource s = pool[next];
        next = (next + 1) % pool.Length;
        s.Stop();
        s.clip = c;
        s.pitch = pitch;
        s.volume = vol * sfxVolume;
        s.Play();
        return s;
    }

    public void StopAfter(AudioSource s, float seconds)
    {
        if (s != null) StartCoroutine(StopRoutine(s, seconds));
    }

    IEnumerator StopRoutine(AudioSource s, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (s != null) s.Stop();
    }

    public void SetMusic(bool on)
    {
        musicOn = on;
        ApplyMusic();
    }

    void ApplyMusic()
    {
        if (music != null) music.volume = musicOn ? musicVolume : 0f;
    }
}
