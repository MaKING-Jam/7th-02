using System;
using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 박수 조절값 저장 (PlayerPrefs).
    ///  - "ClapThreshold"  : 박수로 인정하는 최소 소리 크기
    ///  - "ClapSoftAverage" : 세기 0.1이 되는 박수 평균 크기
    ///  - "ClapLoudAverage" : 세기 1.0이 되는 박수 평균 크기
    ///  - "ClapNoiseFloor" : 캘리브레이션 때 잰 주변 소음
    ///  - "ClapMicName"    : 캘리브레이션 때 쓴 마이크 이름
    ///  - "ClapSensitivity": 감도 배율 0.5~1.5. 기준값에 곱함. 클수록 덜 민감
    /// </summary>
    public static class ClapCalibrationStore
    {
        public const string ThresholdKey = "ClapThreshold";
        public const string SoftAverageKey = "ClapSoftAverage";
        public const string LoudAverageKey = "ClapLoudAverage";
        public const string NoiseFloorKey = "ClapNoiseFloor";
        public const string MicNameKey = "ClapMicName";
        public const string SensitivityKey = "ClapSensitivity";
        const string OldLoudPeakKey = "ClapLoudPeak"; // 예전 버전 값. 지울 때만 사용

        public const float MinSensitivity = 0.5f;
        public const float MaxSensitivity = 1.5f;

        /// <summary>저장값이 바뀌었을 때 호출. 박수 감지기가 새 값을 다시 읽음.</summary>
        public static event Action Changed;

        /// <summary>기준값을 손으로든 캘리브레이션으로든 저장한 적이 있는지.</summary>
        public static bool HasSaved =>
            PlayerPrefs.HasKey(ThresholdKey) || PlayerPrefs.HasKey(SoftAverageKey) || PlayerPrefs.HasKey(LoudAverageKey);

        /// <summary>캘리브레이션을 끝까지 마친 적이 있는지. 박수 평균 크기 저장 전의 예전 캘리브레이션은 안 친 것으로 봄.</summary>
        public static bool HasCalibration => PlayerPrefs.HasKey(MicNameKey) && PlayerPrefs.HasKey(LoudAverageKey);

        public static string SavedMicName => PlayerPrefs.GetString(MicNameKey, null);

        public static float SavedNoiseFloor => PlayerPrefs.GetFloat(NoiseFloorKey, 0f);

        /// <summary>저장된 박수 기준값 (감도 배율 적용 전). 저장값이 없으면 0.</summary>
        public static float SavedThreshold => PlayerPrefs.GetFloat(ThresholdKey, 0f);

        /// <summary>감도 배율. 저장값이 없으면 1.</summary>
        public static float Sensitivity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);
            set
            {
                PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, MinSensitivity, MaxSensitivity));
                Changed?.Invoke();
            }
        }

        /// <summary>저장된 값이 있으면 settings에 덮어씀. 감도는 항상 반영.</summary>
        public static void LoadInto(ClapAnalyzerSettings settings)
        {
            if (PlayerPrefs.HasKey(ThresholdKey)) settings.threshold = PlayerPrefs.GetFloat(ThresholdKey);
            if (PlayerPrefs.HasKey(SoftAverageKey)) settings.softClapAverage = PlayerPrefs.GetFloat(SoftAverageKey);
            if (PlayerPrefs.HasKey(LoudAverageKey)) settings.loudClapAverage = PlayerPrefs.GetFloat(LoudAverageKey);
            settings.thresholdScale = Sensitivity;
        }

        public static void SaveThreshold(float value) => PlayerPrefs.SetFloat(ThresholdKey, value);

        public static void SaveSoftAverage(float value) => PlayerPrefs.SetFloat(SoftAverageKey, value);

        public static void SaveLoudAverage(float value) => PlayerPrefs.SetFloat(LoudAverageKey, value);

        /// <summary>캘리브레이션 결과 저장. 디스크에 바로 기록.</summary>
        public static void SaveCalibration(float threshold, float softAverage, float loudAverage, float noiseFloor, string micName)
        {
            PlayerPrefs.SetFloat(ThresholdKey, threshold);
            PlayerPrefs.SetFloat(SoftAverageKey, softAverage);
            PlayerPrefs.SetFloat(LoudAverageKey, loudAverage);
            PlayerPrefs.SetFloat(NoiseFloorKey, noiseFloor);
            PlayerPrefs.SetString(MicNameKey, micName ?? "");
            PlayerPrefs.DeleteKey(OldLoudPeakKey);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>캘리브레이션 값 지우기. 감도는 남김.</summary>
        public static void Clear()
        {
            PlayerPrefs.DeleteKey(ThresholdKey);
            PlayerPrefs.DeleteKey(SoftAverageKey);
            PlayerPrefs.DeleteKey(LoudAverageKey);
            PlayerPrefs.DeleteKey(NoiseFloorKey);
            PlayerPrefs.DeleteKey(MicNameKey);
            PlayerPrefs.DeleteKey(OldLoudPeakKey);
        }

        // 플레이 시작마다 이전 플레이의 구독자 지우기
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Changed = null;
    }
}
