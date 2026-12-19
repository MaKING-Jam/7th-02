using UnityEngine;
using UnityEngine.UI;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 마이크 소리 크기 막대. 소음 위치(파랑 선)와 박수 기준값 위치(노랑 선) 표시.
    /// 노랑 선을 넘으면 주황색, 박수로 인정되면 잠깐 하얗게 번쩍임.
    /// 눈금은 데시벨 기준(왼쪽 끝 −60dB, 오른쪽 끝 최대)이라 작은 소음도 보임.
    /// Read From Detector가 켜져 있으면 MicClapDetector 값을 알아서 읽음 (일시정지 메뉴용).
    /// 꺼져 있으면 <see cref="Show"/>로 값을 직접 넣음 (캘리브레이션 화면용).
    /// </summary>
    public sealed class MicLevelMeter : MonoBehaviour
    {
        [SerializeField] RectTransform fill;
        [SerializeField] Graphic fillGraphic;
        [SerializeField] RectTransform noiseMarker;
        [SerializeField] RectTransform thresholdMarker;

        [Tooltip("켜면 씬의 MicClapDetector 값을 알아서 표시. 끄면 Show()로 넣은 값을 표시.")]
        [SerializeField] bool readFromDetector = true;

        [Tooltip("막대 왼쪽 끝의 소리 크기(dB). 0dB가 최대 소리.")]
        [SerializeField, Range(-90f, -20f)] float minDb = -60f;

        [Tooltip("막대가 내려가는 속도 (1초에 막대 전체 길이의 몇 배).")]
        [SerializeField] float fallPerSecond = 1.5f;

        [SerializeField] Color normalColor = new Color(0.3f, 0.85f, 0.4f);
        [SerializeField] Color overThresholdColor = new Color(1f, 0.35f, 0.25f);

        [Tooltip("박수로 인정됐을 때 잠깐 바뀌는 색. 주황색(노란 선 넘음)과 구분용.")]
        [SerializeField] Color clapFlashColor = Color.white;
        [SerializeField] float clapFlashSeconds = 0.15f;

        float flashUntil = -1f;

        float level, noiseFloor, threshold;
        float shown;

        public bool ReadFromDetector
        {
            get => readFromDetector;
            set => readFromDetector = value;
        }

        /// <summary>표시할 값 직접 지정. 0 이하인 선은 숨김.</summary>
        public void Show(float currentLevel, float noise, float clapThreshold)
        {
            level = currentLevel;
            noiseFloor = noise;
            threshold = clapThreshold;
        }

        /// <summary>박수로 인정됐을 때 막대를 잠깐 번쩍이게 함.</summary>
        public void Flash() => flashUntil = Time.unscaledTime + clapFlashSeconds;

        // Read From Detector 모드에서는 게임 박수 신호에 맞춰 번쩍임
        void OnEnable() => ClapInput.OnClap += HandleClap;

        void OnDisable() => ClapInput.OnClap -= HandleClap;

        void HandleClap(float strength)
        {
            if (readFromDetector) Flash();
        }

        /// <summary>소리 크기(0~1) → 막대 위치(0~1). 데시벨 눈금.</summary>
        public static float ToPosition(float value, float minDb)
        {
            if (value <= 0f) return 0f;
            float db = 20f * Mathf.Log10(value);
            return Mathf.Clamp01((db - minDb) / -minDb);
        }

        void Update()
        {
            if (readFromDetector) ReadDetector();

            float target = ToPosition(level, minDb);
            shown = Mathf.Max(target, shown - fallPerSecond * Time.unscaledDeltaTime);

            if (fill != null) fill.anchorMax = new Vector2(shown, fill.anchorMax.y);
            if (fillGraphic != null)
                fillGraphic.color = Time.unscaledTime < flashUntil ? clapFlashColor
                                  : threshold > 0f && level >= threshold ? overThresholdColor
                                  : normalColor;
            PlaceMarker(noiseMarker, noiseFloor);
            PlaceMarker(thresholdMarker, threshold);
        }

        void ReadDetector()
        {
            var detector = MicClapDetector.Instance;
            if (detector == null || !detector.IsRecording)
            {
                Show(0f, 0f, detector != null ? detector.ActiveThreshold : 0f);
                return;
            }
            Show(detector.CurrentLevel, detector.NoiseFloor, detector.ActiveThreshold);
        }

        void PlaceMarker(RectTransform marker, float value)
        {
            if (marker == null) return;
            bool visible = value > 0f;
            if (marker.gameObject.activeSelf != visible) marker.gameObject.SetActive(visible);
            if (!visible) return;
            float x = ToPosition(value, minDb);
            marker.anchorMin = new Vector2(x, marker.anchorMin.y);
            marker.anchorMax = new Vector2(x, marker.anchorMax.y);
        }
    }
}
