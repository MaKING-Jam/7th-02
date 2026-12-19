using System;
using UnityEngine;

// 게임 전체에서 쓰는 설정값. PlayerPrefs에 저장돼 다음 실행에도 유지된다.
// 오브젝트에 붙이지 않아도 된다.
// 박수 관련 값은 여기 없음. 감도와 보정값은 ClapCalibrationStore, 입력 방식은 ClapInput.MicEnabled 사용.
public static class GameSettings
{
    const string KeyBgm = "cc.bgm";
    const string KeySfx = "cc.sfx";

    static float bgm, sfx;

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        Changed = null;
        bgm = PlayerPrefs.GetFloat(KeyBgm, 0.8f);
        sfx = PlayerPrefs.GetFloat(KeySfx, 0.8f);
    }

    public static float BgmVolume
    {
        get => bgm;
        set { bgm = Mathf.Clamp01(value); SetFloat(KeyBgm, bgm); }
    }

    public static float SfxVolume
    {
        get => sfx;
        set { sfx = Mathf.Clamp01(value); SetFloat(KeySfx, sfx); }
    }

    public static void Save() => PlayerPrefs.Save();

    static void SetFloat(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        Changed?.Invoke();
    }
}
