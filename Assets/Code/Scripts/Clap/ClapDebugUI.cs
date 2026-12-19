using System.Collections.Generic;
using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 박수 테스트용 화면. 소리 크기 막대, 기준값 조절 버튼, 마이크 상태, 최근 소리 판단 결과,
    /// 박수 세기만큼 커지는 원 표시. 테스트 씬에서만 사용.
    /// </summary>
    public sealed class ClapDebugUI : MonoBehaviour
    {
        const float PanelWidth = 460f;
        const float BarHeight = 22f;
        const float Step = 0.01f;
        const int MaxReports = 6;

        [Tooltip("켜면 플레이 시작 때 마이크 사용으로 전환. 끄면 Space로 시작.")]
        [SerializeField] bool micOnStart = true;

        [Tooltip("화면 글자, 버튼 크기 배율.")]
        [SerializeField, Range(1f, 4f)] float uiScale = 2f;

        [Tooltip("소리 크기 막대가 꽉 차는 값 (1 = 최대 소리).")]
        [SerializeField, Range(0.05f, 1f)] float meterMax = 1f;

        [Tooltip("미리보기 원 반지름(픽셀). 세기 0일 때와 1일 때. 실제 시야 크기는 시야 담당이 정함.")]
        [SerializeField] float minRadius = 30f;
        [SerializeField] float maxRadius = 220f;
        [SerializeField] float circleFadeSeconds = 1f;

        readonly List<string> reports = new List<string>();
        MicClapDetector subscribedDetector;
        int clapCount;
        float lastStrength;
        float lastClapTime = -100f;
        float peakHold;
        float peakHoldTime;
        float rawPeakHold;
        float rawPeakHoldTime;
        Texture2D circleTexture;
        GUIStyle titleStyle;

        void OnEnable() => ClapInput.OnClap += HandleClap;

        void Start()
        {
            // 원래는 시작 화면에서 고르는 값. 테스트 씬에서는 바로 마이크로 시작
            if (micOnStart && MicClapDetector.Instance != null) ClapInput.MicEnabled = true;
        }

        void OnDisable()
        {
            ClapInput.OnClap -= HandleClap;
            Subscribe(null);
        }

        void OnDestroy()
        {
            if (circleTexture != null) Destroy(circleTexture);
        }

        void HandleClap(float strength)
        {
            clapCount++;
            lastStrength = strength;
            lastClapTime = Time.unscaledTime;
        }

        void HandleReport(ClapAnalyzer.Report report)
        {
            string text = report.Verdict switch
            {
                ClapAnalyzer.Verdict.Clap => $"박수 인정   크기 {report.Peak:0.000}   평균 크기 {report.Average:0.000}   길이 {report.LengthSeconds * 1000f:0}ms",
                ClapAnalyzer.Verdict.TooLong => $"무시: 너무 김 (말소리?)   크기 {report.Peak:0.000}",
                ClapAnalyzer.Verdict.Echo => $"무시: 직전 박수의 울림   크기 {report.Peak:0.000}",
                _ => $"무시: 직전 박수와 너무 가까움   크기 {report.Peak:0.000}",
            };
            if (report.GapSeconds < 1f) text += $"   간격 {report.GapSeconds * 1000f:0}ms";
            reports.Insert(0, $"{Time.unscaledTime:0.0}s  {text}");
            if (reports.Count > MaxReports) reports.RemoveAt(reports.Count - 1);
        }

        void Subscribe(MicClapDetector detector)
        {
            if (subscribedDetector == detector) return;
            if (subscribedDetector != null) subscribedDetector.SoundChecked -= HandleReport;
            subscribedDetector = detector;
            if (subscribedDetector != null) subscribedDetector.SoundChecked += HandleReport;
        }

        void Update()
        {
            var detector = MicClapDetector.Instance;
            Subscribe(detector); // 생성 순서와 상관없이 연결되도록 매 프레임 확인
            if (detector == null) return;

            UpdatePeakHold(detector.CurrentLevel, ref peakHold, ref peakHoldTime);
            UpdatePeakHold(detector.RawLevel, ref rawPeakHold, ref rawPeakHoldTime);
        }

        static void UpdatePeakHold(float level, ref float hold, ref float holdTime)
        {
            float now = Time.unscaledTime;
            if (level >= hold)
            {
                hold = level;
                holdTime = now;
            }
            else if (now - holdTime > 0.6f)
            {
                hold = Mathf.Max(level, hold - Time.unscaledDeltaTime * 0.5f);
            }
        }

        void OnGUI()
        {
            DrawCircle(); // 원은 화면 가운데 기준이라 배율 적용 전에 그림

            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));
            titleStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };

            var detector = MicClapDetector.Instance;
            GUILayout.BeginArea(new Rect(10f, 10f, PanelWidth, Screen.height / uiScale - 20f));
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("CLAP DEBUG", titleStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("입력 방식:");
            if (GUILayout.Toggle(ClapInput.MicEnabled, " 마이크", GUI.skin.button)) ClapInput.MicEnabled = true;
            if (GUILayout.Toggle(!ClapInput.MicEnabled, " Space (누른 시간 = 세기)", GUI.skin.button)) ClapInput.MicEnabled = false;
            GUILayout.EndHorizontal();
            GUILayout.Label(MicStatus(detector));

            if (detector != null)
            {
                GUILayout.Label($"원래 소리 {detector.RawLevel:0.000}   (최근 최대 {rawPeakHold:0.000})");
                DrawRawMeter(detector);
                GUILayout.Label($"판단용 소리 {detector.CurrentLevel:0.000}   (최근 최대 {peakHold:0.000})   소음 {detector.NoiseFloor:0.000}");
                DrawMeter(detector);
                GUILayout.Label(
                    $"Threshold {detector.Threshold:0.000} (노랑)   평균 크기 작게 {detector.SoftClapAverage:0.000} / 크게 {detector.LoudClapAverage:0.000}" +
                    (ClapCalibrationStore.HasSaved ? "   [저장됨]" : ""));

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Threshold −")) detector.Threshold -= Step;
                if (GUILayout.Button("Threshold +")) detector.Threshold += Step;
                if (GUILayout.Button("Loud −")) detector.LoudClapAverage /= 1.25f;
                if (GUILayout.Button("Loud +")) detector.LoudClapAverage *= 1.25f;
                GUILayout.EndHorizontal();
                if (GUILayout.Button("저장값 초기화 (인스펙터 값으로)")) detector.ResetCalibration();
            }

            GUILayout.Label($"박수 {clapCount}회   마지막 세기 {lastStrength:0.00}", titleStyle);

            GUILayout.Label("최근 큰 소리 판단", titleStyle);
            if (reports.Count == 0) GUILayout.Label("(아직 없음)");
            foreach (string line in reports) GUILayout.Label(line);

            GUILayout.EndVertical();
            GUILayout.EndArea();
            GUI.matrix = previousMatrix;
        }

        void DrawRawMeter(MicClapDetector detector)
        {
            Rect bar = GUILayoutUtility.GetRect(PanelWidth - 20f, BarHeight * 0.6f);
            FillRect(bar, new Color(0.12f, 0.12f, 0.12f, 1f));
            Rect fill = bar;
            fill.width = bar.width * Mathf.Clamp01(detector.RawLevel / meterMax);
            FillRect(fill, new Color(0.6f, 0.6f, 0.6f));
            DrawMarker(bar, rawPeakHold, Color.white);
        }

        void DrawMeter(MicClapDetector detector)
        {
            Rect bar = GUILayoutUtility.GetRect(PanelWidth - 20f, BarHeight);
            bool flashing = Time.unscaledTime - lastClapTime < 0.15f;

            FillRect(bar, flashing ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.12f, 0.12f, 0.12f, 1f));

            float level = detector.CurrentLevel;
            Rect fill = bar;
            fill.width = bar.width * Mathf.Clamp01(level / meterMax);
            FillRect(fill, level >= detector.ActiveThreshold ? new Color(1f, 0.3f, 0.2f) : new Color(0.3f, 0.85f, 0.4f));

            DrawMarker(bar, peakHold, Color.white);
            DrawMarker(bar, detector.NoiseFloor, Color.cyan);
            DrawMarker(bar, detector.ActiveThreshold, Color.yellow);
        }

        void DrawMarker(Rect bar, float value, Color color)
        {
            float x = bar.x + bar.width * Mathf.Clamp01(value / meterMax);
            FillRect(new Rect(x - 1f, bar.y - 3f, 2f, bar.height + 6f), color);
        }

        void DrawCircle()
        {
            float age = Time.unscaledTime - lastClapTime;
            if (age > circleFadeSeconds) return;

            if (circleTexture == null) circleTexture = CreateCircleTexture(128);
            float radius = Mathf.Lerp(minRadius, maxRadius, lastStrength);
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 0.95f, 0.7f, 0.6f * (1f - age / circleFadeSeconds));
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), circleTexture);
            GUI.color = previous;
        }

        static string MicStatus(MicClapDetector detector)
        {
            if (detector == null) return "Mic: MicClapDetector 없음 → Space만 동작";
            if (detector.IsRecording) return "Mic: 녹음 중 (Space 꺼짐)";
            if (ClapInput.MicEnabled) return "Mic: 시작 중…";
            if (ClapInput.MicFailReason != null) return $"Mic: 사용 불가 → Space로 전환됨 ({ClapInput.MicFailReason})";
            return "Mic: 꺼짐 → Space 사용 중";
        }

        static void FillRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        static Texture2D CreateCircleTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float alpha = Mathf.Clamp01(r - d); // 가장자리를 부드럽게
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
