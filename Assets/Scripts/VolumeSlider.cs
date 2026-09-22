using UnityEngine;
using UnityEngine.UI;

/// <summary>Relie un Slider au volume musique ou effets sonores du MusicManager.</summary>
[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    public enum Target { Music, Sfx }

    public Target target;

    Slider slider;

    void Awake()
    {
        slider = GetComponent<Slider>();
        slider.onValueChanged.AddListener(OnChanged);
    }

    void Start()
    {
        if (MusicManager.Instance == null) return;
        float current = target == Target.Music ? MusicManager.Instance.MusicVolume : MusicManager.Instance.SfxVolume;
        slider.SetValueWithoutNotify(current);
    }

    void OnChanged(float value)
    {
        if (MusicManager.Instance == null) return;
        if (target == Target.Music) MusicManager.Instance.SetMusicVolume(value);
        else MusicManager.Instance.SetSfxVolume(value);
    }
}
