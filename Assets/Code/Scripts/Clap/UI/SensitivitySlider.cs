using UnityEngine;
using UnityEngine.UI;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 박수 감도 슬라이더. Slider에 붙이면 끝.
    /// 오른쪽으로 갈수록 민감 (작은 박수도 인식). 가운데가 기본값.
    /// 저장값은 기준값에 곱하는 배율 (PlayerPrefs "ClapSensitivity", 왼쪽 끝 1.5 ~ 오른쪽 끝 0.5).
    /// </summary>
    [RequireComponent(typeof(Slider))]
    public sealed class SensitivitySlider : MonoBehaviour
    {
        Slider slider;

        /// <summary>슬라이더 위치(0~1) → 배율. 오른쪽일수록 배율이 작아져 민감해짐.</summary>
        public static float SliderToScale(float value) =>
            Mathf.Lerp(ClapCalibrationStore.MaxSensitivity, ClapCalibrationStore.MinSensitivity, value);

        /// <summary>배율 → 슬라이더 위치(0~1).</summary>
        public static float ScaleToSlider(float scale) =>
            Mathf.InverseLerp(ClapCalibrationStore.MaxSensitivity, ClapCalibrationStore.MinSensitivity, scale);

        void Awake()
        {
            slider = GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
        }

        void OnEnable()
        {
            slider.SetValueWithoutNotify(ScaleToSlider(ClapCalibrationStore.Sensitivity));
            slider.onValueChanged.AddListener(Apply);
        }

        void OnDisable()
        {
            slider.onValueChanged.RemoveListener(Apply);
            PlayerPrefs.Save(); // 메뉴를 닫을 때 디스크에 기록
        }

        static void Apply(float value) => ClapCalibrationStore.Sensitivity = SliderToScale(value);
    }
}
