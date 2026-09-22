using UnityEngine;

/// <summary>
/// Volume musique / effets sonores, persistant (PlayerPrefs) et survivant aux changements de scène.
/// Aucun clip n'est assigné par défaut : glissez une piste sur l'AudioSource quand vous en aurez une,
/// le volume et le mute déjà réglés par le joueur s'appliqueront automatiquement.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    const string MusicKey = "Options.MusicVolume";
    const string SfxKey = "Options.SfxVolume";
    const string MuteKey = "Options.Muted";
    const float DefaultVolume = 0.8f;

    AudioSource source;

    public float MusicVolume { get; private set; } = DefaultVolume;
    public float SfxVolume { get; private set; } = DefaultVolume;
    public bool Muted { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = GetComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = true;

        MusicVolume = PlayerPrefs.GetFloat(MusicKey, DefaultVolume);
        SfxVolume = PlayerPrefs.GetFloat(SfxKey, DefaultVolume);
        Muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
        Apply();
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        Apply();
    }

    /// <summary>Volume des effets sonores : juste stocké pour l'instant, à utiliser quand un système de SFX existera.</summary>
    public void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxKey, SfxVolume);
    }

    public void SetMuted(bool muted)
    {
        Muted = muted;
        PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
        Apply();
    }

    void Apply()
    {
        AudioListener.pause = Muted;
        source.volume = MusicVolume;
    }
}
