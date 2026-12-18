using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 박수 조절값 저장 (PlayerPrefs).
    ///  - "ClapThreshold": 박수로 인정하는 최소 소리 크기 (세기 0.1)
    ///  - "ClapLoudPeak" : 세기 1.0이 되는 소리 크기
    /// </summary>
    public static class ClapCalibrationStore
    {
        public const string ThresholdKey = "ClapThreshold";
        public const string LoudPeakKey = "ClapLoudPeak";

        public static bool HasSaved => PlayerPrefs.HasKey(ThresholdKey) || PlayerPrefs.HasKey(LoudPeakKey);

        /// <summary>저장된 값이 있으면 settings에 덮어씀.</summary>
        public static void LoadInto(ClapAnalyzerSettings settings)
        {
            if (PlayerPrefs.HasKey(ThresholdKey)) settings.threshold = PlayerPrefs.GetFloat(ThresholdKey);
            if (PlayerPrefs.HasKey(LoudPeakKey)) settings.loudClapPeak = PlayerPrefs.GetFloat(LoudPeakKey);
        }

        public static void SaveThreshold(float value) => PlayerPrefs.SetFloat(ThresholdKey, value);

        public static void SaveLoudPeak(float value) => PlayerPrefs.SetFloat(LoudPeakKey, value);

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(ThresholdKey);
            PlayerPrefs.DeleteKey(LoudPeakKey);
        }
    }
}
