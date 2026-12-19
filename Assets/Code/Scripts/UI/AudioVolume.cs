using UnityEngine;

// AudioSource가 있는 오브젝트에 붙이면 설정 창의 음량을 따라간다.
[RequireComponent(typeof(AudioSource))]
public class AudioVolume : MonoBehaviour
{
    public enum Kind { Bgm, Sfx }
    public Kind kind;

    private AudioSource source;
    private float baseVolume;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        baseVolume = source.volume;
    }

    void OnEnable()
    {
        GameSettings.Changed += Apply;
        Apply();
    }

    void OnDisable()
    {
        GameSettings.Changed -= Apply;
    }

    void Apply()
    {
        source.volume = baseVolume *
            (kind == Kind.Bgm ? GameSettings.BgmVolume : GameSettings.SfxVolume);
    }
}
