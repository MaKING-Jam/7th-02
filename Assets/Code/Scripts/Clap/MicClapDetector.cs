using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 마이크 소리를 받아 박수인지 확인하고, 박수면 ClapInput으로 신호 보냄.
    /// ClapInput.MicEnabled에 맞춰 마이크를 켜고 끔. 마이크를 못 쓰면 경고 후 Space로 되돌림.
    /// 저장된 캘리브레이션 값과 감도를 읽어 쓰고, 저장값이 바뀌면 바로 다시 읽음.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MicClapDetector : MonoBehaviour
    {
        const int RequestedSampleRate = 44100;
        const float StallTimeoutSeconds = 2f; // 이 시간 동안 소리가 안 들어오면 마이크가 빠진 것으로 봄

        [SerializeField] ClapAnalyzerSettings settings = new ClapAnalyzerSettings();

        MicrophoneStream stream;
        ClapAnalyzer analyzer;
        bool running;
        float lastSampleTime;
        float inspectorThreshold;
        float inspectorSoftAverage;
        float inspectorLoudAverage;

        public static MicClapDetector Instance { get; private set; }

        /// <summary>박수로 인정하는 최소 소리 크기 (세기 0.1). 바꾸면 PlayerPrefs "ClapThreshold"에 저장.</summary>
        public float Threshold
        {
            get => settings.threshold;
            set
            {
                settings.threshold = Mathf.Clamp(value, 0.01f, 1f);
                ClapCalibrationStore.SaveThreshold(settings.threshold);
            }
        }

        /// <summary>세기 0.1이 되는 박수 평균 크기. 바꾸면 PlayerPrefs "ClapSoftAverage"에 저장.</summary>
        public float SoftClapAverage
        {
            get => settings.softClapAverage;
            set
            {
                settings.softClapAverage = Mathf.Clamp(value, 0.001f, 1f);
                ClapCalibrationStore.SaveSoftAverage(settings.softClapAverage);
            }
        }

        /// <summary>세기 1.0이 되는 박수 평균 크기. 바꾸면 PlayerPrefs "ClapLoudAverage"에 저장.</summary>
        public float LoudClapAverage
        {
            get => settings.loudClapAverage;
            set
            {
                settings.loudClapAverage = Mathf.Clamp(value, 0.001f, 1f);
                ClapCalibrationStore.SaveLoudAverage(settings.loudClapAverage);
            }
        }

        /// <summary>마지막으로 인정된 박수의 평균 크기. 디버그 화면용.</summary>
        public float LastClapAverage => running ? analyzer.LastClapAverage : 0f;

        /// <summary>실제로 판단에 쓰는 기준값 (Threshold × 감도). 레벨 미터 표시용.</summary>
        public float ActiveThreshold => settings.ActiveThreshold;

        /// <summary>주변 소음 크기.</summary>
        public float NoiseFloor => running ? analyzer.NoiseFloor : 0f;

        /// <summary>지금 들어오는 소리 크기 (0~1, 낮은 소리 거른 뒤). 박수 판단에 쓰는 값.</summary>
        public float CurrentLevel => running ? analyzer.CurrentLevel : 0f;

        /// <summary>지금 들어오는 원래 소리 크기 (0~1, 거르기 전). 마이크 상태 확인용.</summary>
        public float RawLevel => running ? analyzer.RawLevel : 0f;

        public bool IsRecording => running;

        /// <summary>큰 소리 하나를 판단할 때마다 호출. 디버그 화면용.</summary>
        public event System.Action<ClapAnalyzer.Report> SoundChecked;

        /// <summary>저장된 값을 지우고 인스펙터 값으로 되돌림.</summary>
        public void ResetCalibration()
        {
            ClapCalibrationStore.Clear();
            settings.threshold = inspectorThreshold;
            settings.softClapAverage = inspectorSoftAverage;
            settings.loudClapAverage = inspectorLoudAverage;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning($"[Clap] MicClapDetector가 이미 있습니다({Instance.name}). '{name}'의 컴포넌트를 제거합니다.", this);
                Destroy(this);
                return;
            }
            Instance = this;
            stream = new MicrophoneStream(RequestedSampleRate);
            inspectorThreshold = settings.threshold;
            inspectorSoftAverage = settings.softClapAverage;
            inspectorLoudAverage = settings.loudClapAverage;
            ClapCalibrationStore.LoadInto(settings);
        }

        void OnEnable()
        {
            if (Instance != this) return;
            ClapCalibrationStore.Changed += ReloadSaved;
            ClapInput.MicEnabledChanged += HandleMicEnabledChanged;
        }

        void OnDisable()
        {
            if (Instance != this) return;
            ClapCalibrationStore.Changed -= ReloadSaved;
            ClapInput.MicEnabledChanged -= HandleMicEnabledChanged;
            StopMic();
        }

        // 캘리브레이션 결과나 감도가 바뀌면 바로 반영
        void ReloadSaved() => ClapCalibrationStore.LoadInto(settings);

        // 꺼지면 다음 프레임을 기다리지 않고 바로 마이크 반납 (캘리브레이션 화면이 이어서 마이크를 씀)
        void HandleMicEnabledChanged(bool enabled)
        {
            if (!enabled) StopMic();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (ClapInput.MicEnabled && !running) StartMic();
            else if (!ClapInput.MicEnabled && running) StopMic();
            if (!running) return;

            // 게임이 멈췄다 돌아온 경우(창 전환, 버벅임)는 끊김으로 보지 않음
            if (Time.unscaledDeltaTime > StallTimeoutSeconds) lastSampleTime = Time.unscaledTime;
            if (stream.IsWaiting) // 웹에서 마이크 허용을 기다리는 동안은 끊김으로 보지 않음
            {
                lastSampleTime = Time.unscaledTime;
                return;
            }
            Pump();

            if (IsDisconnected())
            {
                string reason = stream.FailReason ?? "마이크 연결이 끊겼습니다.";
                Debug.LogWarning($"[Clap] {reason} Space 키로 바꿉니다.", this);
                StopMic();
                ClapInput.FallBackToKeyboard(reason);
            }
        }

        void StartMic()
        {
            if (!stream.TryStart(out string reason))
            {
                Debug.LogWarning($"[Clap] 마이크를 쓸 수 없어 Space 키로 바꿉니다: {reason}", this);
                ClapInput.FallBackToKeyboard(reason);
                return;
            }
            analyzer = new ClapAnalyzer(settings, stream.SampleRate);
            analyzer.SoundChecked += report => SoundChecked?.Invoke(report);
            lastSampleTime = Time.unscaledTime;
            running = true;
        }

        void StopMic()
        {
            if (!running) return;
            stream.Stop();
            running = false;
        }

        void Pump()
        {
            int count = stream.ReadNewSamples(out int offset, out int dropped);
            if (count == 0) return;

            lastSampleTime = Time.unscaledTime;
            if (dropped > 0) analyzer.Skip(dropped);
            if (analyzer.Process(stream.Buffer, offset, count, out _) && !ClapInput.IsMicIgnored)
                ClapInput.Raise(analyzer.AverageToStrength(analyzer.LastClapAverage));
        }

        bool IsDisconnected() =>
            !stream.IsRecording || Time.unscaledTime - lastSampleTime > StallTimeoutSeconds;
    }
}
