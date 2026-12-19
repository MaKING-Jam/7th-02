using System;
using UnityEngine;

// 게임 전체에서 쓰는 설정값. PlayerPrefs에 저장돼 다음 실행에도 유지된다.
// 오브젝트에 붙이지 않아도 된다.
public static class GameSettings
{
    const string KeySensitivity = "cc.sensitivity";
    const string KeyUseMic = "cc.useMic";
    const string KeyNoise = "cc.noise";
    const string KeyClap = "cc.clap";
    const string KeyBgm = "cc.bgm";
    const string KeySfx = "cc.sfx";

    static float sensitivity, noise, clap, bgm, sfx;
    static bool useMic;

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        Changed = null;
        sensitivity = PlayerPrefs.GetFloat(KeySensitivity, 50f);
        useMic = PlayerPrefs.GetInt(KeyUseMic, 1) == 1;
        noise = PlayerPrefs.GetFloat(KeyNoise, 0.005f);
        clap = PlayerPrefs.GetFloat(KeyClap, 0.2f);
        bgm = PlayerPrefs.GetFloat(KeyBgm, 0.8f);
        sfx = PlayerPrefs.GetFloat(KeySfx, 0.8f);
    }

    // 0~100. 높을수록 작은 소리도 박수로 인정
    public static float Sensitivity
    {
        get => sensitivity;
        set { sensitivity = Mathf.Clamp(value, 0f, 100f); SetFloat(KeySensitivity, sensitivity); }
    }

    // true = 마이크, false = Space
    public static bool UseMic
    {
        get => useMic;
        set
        {
            useMic = value;
            PlayerPrefs.SetInt(KeyUseMic, value ? 1 : 0);
            Changed?.Invoke();
        }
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

    // 타이틀에서 "보정 다시 하기 / 바로 시작"을 띄울지 판단할 때 사용
    public static bool HasCalibration => PlayerPrefs.HasKey(KeyClap);

    // 보정 때 기록한 내 박수 크기
    public static float LoudClapPeak => clap;

    // 이 값을 넘으면 박수. 감도 50 = 보정값 그대로, 0 = 3배 둔감, 100 = 3배 민감
    public static float ClapThreshold
    {
        get
        {
            float calibrated = Mathf.Lerp(noise, clap, 0.4f);
            float scaled = calibrated * Mathf.Pow(3f, (50f - sensitivity) / 50f);
            return Mathf.Max(scaled, noise * 1.5f); // 주변 소음보다는 항상 높게
        }
    }

    public static void SaveCalibration(float noiseLevel, float clapLevel)
    {
        noise = noiseLevel;
        clap = clapLevel;
        PlayerPrefs.SetFloat(KeyNoise, noise);
        SetFloat(KeyClap, clap);
        PlayerPrefs.Save();
    }

    public static void Save() => PlayerPrefs.Save();

    static void SetFloat(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        Changed?.Invoke();
    }
}
