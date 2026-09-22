using UnityEngine;
using UnityEngine.UI;

/// <summary>Relie un Toggle au mute global du MusicManager.</summary>
[RequireComponent(typeof(Toggle))]
public class MuteToggle : MonoBehaviour
{
    Toggle toggle;

    void Awake()
    {
        toggle = GetComponent<Toggle>();
        toggle.onValueChanged.AddListener(OnChanged);
    }

    void Start()
    {
        if (MusicManager.Instance != null) toggle.SetIsOnWithoutNotify(MusicManager.Instance.Muted);
    }

    void OnChanged(bool muted)
    {
        if (MusicManager.Instance != null) MusicManager.Instance.SetMuted(muted);
    }
}
