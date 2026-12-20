using System;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 캘리브레이션 화면 흐름. Calibration 씬에 하나.
    /// 화면이 떠 있는 동안 마이크는 이 화면이 직접 씀. 박수 신호(ClapInput)는 막아 둬서 게임으로 새지 않음.
    /// 끝나면 ClapCalibration.Open으로 열린 경우 콜백, 단독 실행이면 nextSceneName 씬으로 이동.
    /// </summary>
    public sealed class CalibrationController : MonoBehaviour
    {
        const float StallTimeoutSeconds = 2f;

        [Header("측정")]
        [Tooltip("낮은 소리 거르기, 박수 길이 등 판단 조건. 게임 쪽 MicClapDetector와 같게 둘 것.")]
        [SerializeField] ClapAnalyzerSettings settings = new ClapAnalyzerSettings();
        [SerializeField] CalibrationOptions options = new CalibrationOptions();
        [Tooltip("\"그대로 하기\"를 골랐을 때 주변 소음을 다시 재는 시간(초).")]
        [SerializeField] float quickCheckSeconds = 1f;

        [Header("끝난 뒤")]
        [Tooltip("이 씬을 단독으로 실행했을 때 끝나고 넘어갈 씬. 비우면 그대로 머묾. ClapCalibration.Open으로 열었으면 무시.")]
        [SerializeField] string nextSceneName = "";

        [Header("화면 연결")]
        [SerializeField] Text titleText;
        [SerializeField] Text bodyText;
        [SerializeField] Text progressText;
        [SerializeField] MicLevelMeter meter;
        [SerializeField] Button primaryButton;
        [SerializeField] Button secondaryButton;
        [SerializeField] Button keyboardButton;

        enum Page { Unavailable, WaitingMic, Choice, QuickCheck, QuickNoisy, Intro, Measuring, Finished }

        Page page;
        MicrophoneStream stream;
        CalibrationSession session;
        NoiseMeter quickMeter;
        Action primaryAction;
        Action secondaryAction;
        Action afterMicReady; // 마이크가 허용되면 이어서 할 일
        bool previousBlocked;
        bool finished;
        float lastSampleTime;
        string testClapText;
        CalibrationSession.Step? loggedStep;

        void Awake()
        {
            primaryButton.onClick.AddListener(() => Press(primaryAction));
            secondaryButton.onClick.AddListener(() => Press(secondaryAction));
            keyboardButton.onClick.AddListener(() => Press(PlayWithKeyboard));
            if (meter != null) meter.ReadFromDetector = false;
        }

        void Start()
        {
            EnsureEventSystem();

            previousBlocked = ClapInput.Blocked;
            ClapInput.Blocked = true;      // 화면이 떠 있는 동안 박수 신호가 게임으로 가지 않게 막음
            ClapInput.MicEnabled = false;  // 게임 쪽 감지기가 마이크를 바로 내려놓음

            switch (ClapCalibration.GetStatus())
            {
                case CalibrationStatus.Unavailable:
                    ClapInput.CanUseMic(out string reason);
                    ShowUnavailable(reason);
                    break;
                case CalibrationStatus.Optional:
                    ShowChoice();
                    break;
                default:
                    ShowIntro();
                    break;
            }
        }

        void OnDestroy()
        {
            // 끝내기 전에 씬이 닫힌 경우에도 마이크와 박수 막기를 되돌림
            if (finished) return;
            stream?.Stop();
            ClapInput.Blocked = previousBlocked;
        }

        void Update()
        {
            if (finished) return;

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if (primaryButton.gameObject.activeSelf) Press(primaryAction);
            }
            else if (Input.GetKeyDown(KeyCode.Tab) && keyboardButton.gameObject.activeSelf)
            {
                Press(PlayWithKeyboard);
            }

            if (page == Page.WaitingMic) CheckMicReady();
            else if (stream != null && stream.IsRecording) Pump();
        }

        // ---------- 마이크 ----------

        // 마이크가 준비됐으면 true. 웹에서 허용을 기다려야 하면 안내 화면을 띄우고, 허용된 뒤 next 실행
        bool EnsureMic(Action next)
        {
            if (stream != null && stream.IsRecording) return true;
            stream ??= new MicrophoneStream();
            if (!stream.TryStart(out string reason))
            {
                ShowUnavailable(reason);
                return false;
            }
            lastSampleTime = Time.unscaledTime;
            if (!stream.IsWaiting) return true;

            afterMicReady = next;
            ShowWaitingMic();
            return false;
        }

        void CheckMicReady()
        {
            if (stream.IsWaiting) return;
            if (stream.IsRecording)
            {
                lastSampleTime = Time.unscaledTime;
                afterMicReady();
                return;
            }
            string reason = stream.FailReason ?? "마이크 연결이 끊겼습니다.";
            StopMic();
            ShowUnavailable(reason);
        }

        void StopMic() => stream?.Stop();

        void Pump()
        {
            int count = stream.ReadNewSamples(out int offset, out int dropped);
            if (count == 0)
            {
                if (Time.unscaledTime - lastSampleTime > StallTimeoutSeconds)
                {
                    StopMic();
                    ShowUnavailable("마이크 연결이 끊겼습니다.");
                }
                return;
            }
            lastSampleTime = Time.unscaledTime;

            if (page == Page.QuickCheck)
            {
                quickMeter.Feed(stream.Buffer, offset, count);
                meter?.Show(quickMeter.CurrentLevel, ClapCalibrationStore.SavedNoiseFloor,
                            ClapCalibrationStore.SavedThreshold * ClapCalibrationStore.Sensitivity);
                if (quickMeter.Elapsed >= quickCheckSeconds) FinishQuickCheck();
                return;
            }

            if (page == Page.Measuring)
            {
                int countedBefore = session.SoftClaps.Count + session.LoudClaps.Count;
                if (dropped > 0) session.Skip(dropped);
                session.Feed(stream.Buffer, offset, count);
                if (session.SoftClaps.Count + session.LoudClaps.Count > countedBefore) meter?.Flash(); // 박수로 셌을 때만 번쩍
                RefreshMeasuring();
            }
        }

        // 마이크로 플레이할 때 조용한 곳을 권하는 안내 (프롤로그 대사에서 옮겨 옴)
        const string QuietTip = "(마이크로 플레이할 경우 조용한 곳에서 플레이하는 것을 권장합니다.)";

        // ---------- 화면 ----------

        void ShowUnavailable(string reason)
        {
            page = Page.Unavailable;
            SetTexts("마이크를 쓸 수 없어요",
                     $"{reason}\nSpace 키로 박수를 칩니다. 누른 시간만큼 박수가 커져요.", "");
            SetButtons("확인 (Enter)", PlayWithKeyboard, null, null, showKeyboard: false);
            meter?.Show(0f, 0f, 0f);
        }

        void ShowWaitingMic()
        {
            page = Page.WaitingMic;
            SetTexts("마이크를 허용해 주세요", "브라우저에 뜬 창에서 \"허용\"을 눌러 주세요.", "");
            SetButtons(null, null, null, null);
        }

        void ShowChoice()
        {
            page = Page.Choice;
            SetTexts("저장된 마이크 설정이 있어요", "지난번과 같은 마이크예요. 그대로 쓸까요?\n" + QuietTip, "");
            SetButtons("그대로 하기 (Enter)", StartQuickCheck, "다시 맞추기", ShowIntro);
        }

        void StartQuickCheck()
        {
            if (!EnsureMic(StartQuickCheck)) return;
            page = Page.QuickCheck;
            quickMeter = new NoiseMeter(settings, stream.SampleRate);
            SetTexts("주변 소리 확인 중…", "잠시 조용히 해 주세요.", "");
            SetButtons(null, null, null, null);
        }

        void FinishQuickCheck()
        {
            float activeThreshold = ClapCalibrationStore.SavedThreshold * ClapCalibrationStore.Sensitivity;
            bool noisier = CalibrationSession.IsNoisierThanSaved(
                quickMeter.NoiseFloor, quickMeter.NoisePeak, ClapCalibrationStore.SavedNoiseFloor, activeThreshold);
            Debug.Log($"[Clap] 주변 소리 확인: 평소 소음 {quickMeter.NoiseFloor:0.000}, 튀는 소음 {quickMeter.NoisePeak:0.000}, " +
                      $"저장된 소음 {ClapCalibrationStore.SavedNoiseFloor:0.000}, 기준값 {activeThreshold:0.000}");
            if (!noisier)
            {
                FinishWith(micEnabled: true);
                return;
            }
            page = Page.QuickNoisy;
            SetTexts("주변이 시끄러워졌어요", "다시 맞출까요?", "");
            SetButtons("다시 맞추기 (Enter)", ShowIntro, "그대로 하기", () => FinishWith(micEnabled: true));
        }

        void ShowIntro()
        {
            page = Page.Intro;
            SetTexts("마이크를 맞춥니다",
                     $"{options.noiseSeconds:0}초 동안 조용히 해 주세요.\n" +
                     $"그다음 작게 박수 {options.softClaps}번, 크게 박수 {options.loudClaps}번을 칩니다.\n" +
                     QuietTip, "");
            SetButtons("시작 (Enter)", StartSession, null, null);
            meter?.Show(0f, 0f, 0f);
        }

        void StartSession()
        {
            if (!EnsureMic(StartSession)) return;
            page = Page.Measuring;
            testClapText = null;
            session = new CalibrationSession(settings, stream.SampleRate, options);
            session.TestClapHeard += strength =>
            {
                testClapText = $"방금 박수 세기 {strength:0.00}";
                meter?.Flash();
            };
            session.SoundChecked += LogSound;
            loggedStep = null;
            SetButtons(null, null, null, null);
            RefreshMeasuring();
        }

        // 현장 확인용 기록: 큰 소리마다 판단 결과를 Console에 남김
        static void LogSound(CalibrationSession.Step step, ClapAnalyzer.Report report)
        {
            string verdict = report.Verdict switch
            {
                ClapAnalyzer.Verdict.Clap => "박수로 셈",
                ClapAnalyzer.Verdict.TooLong => "무시: 너무 김",
                ClapAnalyzer.Verdict.Echo => "무시: 직전 박수의 울림",
                _ => "무시: 직전 박수와 너무 가까움",
            };
            string gap = report.GapSeconds < 1f ? $", 간격 {report.GapSeconds * 1000f:0}ms" : "";
            Debug.Log($"[Clap] 캘리브레이션 {StepName(step)}: {verdict}, 크기 {report.Peak:0.000}, 평균 크기 {report.Average:0.000}, 길이 {report.LengthSeconds * 1000f:0}ms{gap}");
        }

        static string StepName(CalibrationSession.Step step) => step switch
        {
            CalibrationSession.Step.SoftClaps => "작은 박수",
            CalibrationSession.Step.LoudClaps => "큰 박수",
            _ => step.ToString(),
        };

        void LogStepChange(CalibrationSession.Step step)
        {
            if (loggedStep == step) return;
            loggedStep = step;
            if (step == CalibrationSession.Step.Noise) return;
            Debug.Log($"[Clap] 캘리브레이션 단계 {step}: 평소 소음 {session.NoiseFloor:0.000}, 튀는 소음 {session.NoisePeak:0.000}, " +
                      $"박수 세는 기준 {session.CountingThreshold:0.000}");
            if (step == CalibrationSession.Step.Done)
                Debug.Log($"[Clap] 캘리브레이션 결과 (완료를 누르면 저장): {Describe(session.Result)}");
        }

        static string Describe(CalibrationResult r) =>
            $"기준값 {r.Threshold:0.000}, 평균 크기 작게 {r.SoftAverage:0.000} / 크게 {r.LoudAverage:0.000}, " +
            $"평소 소음 {r.NoiseFloor:0.000}, 튀는 소음 {r.NoisePeak:0.000}, 작은 박수 {r.SoftMedian:0.000}, 큰 박수 {r.LoudMedian:0.000}";

        void RefreshMeasuring()
        {
            var step = session.CurrentStep;
            LogStepChange(step);
            float markerThreshold = 0f;

            switch (step)
            {
                case CalibrationSession.Step.Noise:
                    int left = Mathf.Max(1, Mathf.CeilToInt(options.noiseSeconds - session.StepElapsed));
                    SetTexts("조용히 해 주세요", "주변 소음을 재고 있어요.", left.ToString());
                    break;

                case CalibrationSession.Step.SoftClaps:
                    markerThreshold = session.CountingThreshold;
                    SetTexts($"작게 박수 {options.softClaps}번",
                             $"소리가 날 정도로만 작게 쳐 주세요. (남은 시간 {TimeLeft()}초)",
                             ClapMarks(session.SoftClaps.Count, options.softClaps));
                    break;

                case CalibrationSession.Step.LoudClaps:
                    markerThreshold = session.CountingThreshold;
                    SetTexts($"크게 박수 {options.loudClaps}번",
                             $"힘껏 크게 쳐 주세요. (남은 시간 {TimeLeft()}초)",
                             ClapMarks(session.LoudClaps.Count, options.loudClaps));
                    break;

                case CalibrationSession.Step.Done:
                    markerThreshold = session.Result.Threshold;
                    string doneBody = testClapText ?? "한 번 더 쳐 보세요. 박수 세기를 보여 드려요.";
                    SetTexts("인식 완료", doneBody,
                             $"작게 {session.SoftClaps.Count} / {options.softClaps}  ·  크게 {session.LoudClaps.Count} / {options.loudClaps}");
                    SetButtons("완료 (Enter)", SaveAndFinish, "다시 하기", StartSession);
                    break;

                case CalibrationSession.Step.ClapTimeout:
                    if (session.NoiseIsHigh)
                        SetTexts("주변이 시끄러워요", "조용한 곳에서 다시 하거나 Space를 쓰세요.", "");
                    else
                        SetTexts("박수가 다 인식되지 않았어요", "조금 더 또렷하게 쳐 주세요.", "");
                    SetButtons("다시 하기 (Enter)", StartSession, null, null);
                    break;

                case CalibrationSession.Step.TooNoisy:
                    SetTexts("주변이 시끄러워요", "조용한 곳에서 다시 하거나 Space를 쓰세요.", "");
                    SetButtons("다시 하기 (Enter)", StartSession, null, null);
                    break;

                case CalibrationSession.Step.RangeTooNarrow:
                    SetTexts("작은 박수와 큰 박수 차이가 작아요",
                             "작게, 크게를 더 확실히 나눠 쳐 주세요.\n이대로 진행하면 박수 세기 차이가 덜 나요.", "");
                    SetButtons("다시 하기 (Enter)", StartSession, "이대로 진행", session.AcceptNarrowRange);
                    break;
            }

            meter?.Show(session.CurrentLevel, session.NoiseFloor, markerThreshold);
        }

        int TimeLeft() => Mathf.Max(0, Mathf.CeilToInt(options.clapTimeoutSeconds - session.StepElapsed));

        static string ClapMarks(int done, int total)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < total; i++)
            {
                if (i > 0) sb.Append("  ");
                sb.Append(i < done ? "짝" : "○");
            }
            return sb.ToString();
        }

        // "완료"를 눌렀을 때만 저장. 그냥 나가거나 다시 하면 이전 저장값 유지
        void SaveAndFinish()
        {
            var r = session.Result;
            ClapCalibrationStore.SaveCalibration(r.Threshold, r.SoftAverage, r.LoudAverage, r.NoiseFloor, MicrophoneStream.DefaultDeviceName);
            Debug.Log($"[Clap] 캘리브레이션 저장: {Describe(r)}");
            FinishWith(micEnabled: true);
        }

        // ---------- 끝내기 ----------

        void PlayWithKeyboard() => FinishWith(micEnabled: false);

        void FinishWith(bool micEnabled)
        {
            if (finished) return;
            finished = true;
            page = Page.Finished;

            StopMic();                          // 이 화면이 먼저 마이크를 내려놓고
            ClapInput.Blocked = previousBlocked;
            ClapInput.MicEnabled = micEnabled;  // 그다음 게임 쪽 감지기가 마이크를 켬

            if (ClapCalibration.IsOpen)
            {
                ClapCalibration.Finish(micEnabled);
                return;
            }
            if (!string.IsNullOrEmpty(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
                return;
            }
            SetTexts("끝", micEnabled ? "마이크로 플레이합니다." : "Space로 플레이합니다.", "");
            SetButtons(null, null, null, null, showKeyboard: false);
        }

        // ---------- 화면 부품 ----------

        void SetTexts(string title, string body, string progress)
        {
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (progressText != null) progressText.text = progress;
        }

        void SetButtons(string primaryLabel, Action primary, string secondaryLabel, Action secondary, bool showKeyboard = true)
        {
            primaryAction = primary;
            secondaryAction = secondary;
            SetButton(primaryButton, primaryLabel);
            SetButton(secondaryButton, secondaryLabel);
            keyboardButton.gameObject.SetActive(showKeyboard);
        }

        static void SetButton(Button button, string label)
        {
            bool visible = !string.IsNullOrEmpty(label);
            button.gameObject.SetActive(visible);
            if (!visible) return;
            var text = button.GetComponentInChildren<Text>();
            if (text != null) text.text = label;
        }

        void Press(Action action)
        {
            // 클릭한 버튼이 선택된 채로 남으면 Enter가 두 번 눌리므로 선택 해제
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            action?.Invoke();
        }

        void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(go, gameObject.scene); // 화면을 닫을 때 같이 사라지게 함
        }
    }
}
