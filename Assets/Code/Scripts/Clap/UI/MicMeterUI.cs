using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 게임 화면의 마이크 패널. 마이크가 켜졌는지와 막대 게이지 표시. 박수가 나면 막대 전체가 번쩍임.
    /// 마이크: 소리 크기만큼 올라감. 박수 기준값을 넘는 순간 첫 금색 막대가 켜짐.
    /// Space: 누른 시간만큼 올라감. 끝까지 차면 가장 강한 박수.
    /// 값은 알아서 읽으므로 씬에 놓기만 하면 됨.
    /// </summary>
    public sealed class MicMeterUI : MonoBehaviour
    {
        const float QuietRangeDb = 30f; // 기준값보다 이만큼 작은 소리부터 막대 표시

        [Header("화면 연결")]
        [Tooltip("왼쪽부터 순서대로.")]
        [SerializeField] Image[] bars;
        [SerializeField] TMP_Text label;
        [Tooltip("마이크를 안 쓸 때만 보이는 SPACE 표시.")]
        [SerializeField] GameObject spaceHint;

        [Header("막대")]
        [Tooltip("청록 막대 개수. 그다음 막대부터 금색.")]
        [SerializeField, Min(1)] int tealBars = 5;
        [Tooltip("막대가 내려가는 속도 (1초에 전체의 몇 배).")]
        [SerializeField] float fallPerSecond = 1.5f;
        [SerializeField] Color teal = new Color(0.31f, 0.82f, 0.77f);
        [SerializeField] Color gold = new Color(0.88f, 0.73f, 0.36f);
        [SerializeField] Color off = new Color(0.2f, 0.21f, 0.27f);

        [Header("글자")]
        [SerializeField] Color micOnColor = Color.white;
        [SerializeField] Color micOffColor = new Color(0.5f, 0.5f, 0.55f);

        [Header("박수 순간")]
        [SerializeField, Min(0.01f)] float flashSeconds = 0.15f;
        [Tooltip("패널이 커지는 배율.")]
        [SerializeField] float punchScale = 1.1f;

        float shown;                 // 막대 높이 0~1
        float clapTime = -100f;
        bool? shownMicOn;            // 화면에 표시 중인 상태. 바뀔 때만 글자 갱신
        Vector3 baseScale;

        /// <summary>
        /// 소리 크기 → 막대 높이(0~1). 데시벨 눈금.
        /// 박수 기준값이 항상 goldStart(금색이 시작되는 높이)에 오고, 1은 최대 소리.
        /// </summary>
        public static float LevelToHeight(float level, float threshold, float goldStart)
        {
            if (level <= 0f || threshold <= 0f) return 0f;
            if (level < threshold)
            {
                float belowDb = 20f * Mathf.Log10(threshold / level);
                return goldStart * Mathf.Clamp01(1f - belowDb / QuietRangeDb);
            }
            if (threshold >= 1f) return 1f;
            float ratio = Mathf.Log10(level / threshold) / Mathf.Log10(1f / threshold);
            return Mathf.Lerp(goldStart, 1f, ratio);
        }

        /// <summary>막대 높이(0~1) → 켜지는 막대 개수. 금색 시작 높이에 닿으면 첫 금색 막대까지 켜짐.</summary>
        public static int HeightToBars(float height, int barCount, int tealCount)
        {
            float goldStart = (float)tealCount / barCount;
            if (height < goldStart) return Mathf.RoundToInt(height * barCount);
            return Mathf.Min(barCount, Mathf.FloorToInt(height * barCount + 0.0001f) + 1);
        }

        /// <summary>Space를 누른 정도(0~1) → 켜지는 막대 개수. 누르자마자 1개, 끝까지 누르면 전부.</summary>
        public static int HoldToBars(float ratio, int barCount) =>
            Mathf.Clamp(Mathf.CeilToInt(ratio * barCount - 0.0001f), 0, barCount);

        // 켜기만 하고 소리를 못 받는 경우(권한 없음, 연결 끊김)는 꺼진 것으로 봄
        static bool IsMicOn()
        {
            var detector = MicClapDetector.Instance;
            return ClapInput.MicEnabled && detector != null && detector.IsRecording;
        }

        void Awake() => baseScale = transform.localScale;

        void OnEnable() => ClapInput.OnClap += HandleClap;

        void OnDisable()
        {
            ClapInput.OnClap -= HandleClap;
            clapTime = -100f;
            shown = 0f;
            transform.localScale = baseScale;
        }

        void HandleClap(float strength) => clapTime = Time.unscaledTime;

        void Update()
        {
            bool micOn = IsMicOn();
            ShowState(micOn);

            float sinceClap = (Time.unscaledTime - clapTime) / flashSeconds;
            bool flashing = sinceClap < 1f;
            float punch = flashing ? Mathf.Sin(sinceClap * Mathf.PI) : 0f; // 커졌다가 돌아옴
            transform.localScale = baseScale * Mathf.Lerp(1f, punchScale, punch);

            ShowBars(micOn, flashing);
        }

        void ShowState(bool micOn)
        {
            if (shownMicOn == micOn) return;
            shownMicOn = micOn;
            label.text = micOn ? "MIC\nON" : "MIC\nOFF";
            label.color = micOn ? micOnColor : micOffColor;
            spaceHint.SetActive(!micOn);
        }

        void ShowBars(bool micOn, bool flashing)
        {
            int lit;
            float falling = shown - fallPerSecond * Time.unscaledDeltaTime; // 내려갈 때만 천천히
            if (micOn)
            {
                var detector = MicClapDetector.Instance;
                float height = LevelToHeight(detector.CurrentLevel, detector.ActiveThreshold, (float)tealBars / bars.Length);
                shown = Mathf.Max(height, falling);
                lit = HeightToBars(shown, bars.Length, tealBars);
            }
            else
            {
                float hold = KeyboardClapSource.HoldRatio;
                shown = hold > 0f ? hold : Mathf.Max(0f, falling);
                lit = HoldToBars(shown, bars.Length);
            }

            for (int i = 0; i < bars.Length; i++)
            {
                if (flashing) bars[i].color = gold;
                else if (i >= lit) bars[i].color = off;
                else bars[i].color = i < tealBars ? teal : gold;
            }
        }
    }
}
