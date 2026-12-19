using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 마이크 녹음 담당. 1초짜리 녹음을 계속 덮어쓰며 받고, 지난번 이후 새로 들어온 소리만 꺼내 줌.
    /// WebGL은 마이크를 못 써서, WebGL용 처리는 이 파일에만 있음.
    /// </summary>
    public sealed class MicrophoneStream
    {
        /// <summary>한 번에 읽는 샘플 개수 (약 186ms 분량). 프레임이 느려도 소리를 버리지 않을 만큼 넉넉하게 잡음.</summary>
        public const int ReadSize = 8192;

        readonly int requestedSampleRate;
        readonly float[] buffer = new float[ReadSize];

        public MicrophoneStream(int sampleRate = 44100)
        {
            requestedSampleRate = sampleRate;
        }

        /// <summary>읽어 온 소리. 새로 들어온 부분은 offset부터 count개.</summary>
        public float[] Buffer => buffer;

        public int SampleRate { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>마이크 장치 이름. WebGL은 없음.</summary>
        public static string DefaultDeviceName => null;

        /// <summary>마이크를 쓸 수 있는지. 안 되면 이유를 reason에 담음.</summary>
        public static bool IsAvailable(out string reason)
        {
            reason = "WebGL 빌드에서는 마이크를 지원하지 않습니다.";
            return false;
        }

        public bool IsRecording => false;

        public bool TryStart(out string failReason) => IsAvailable(out failReason);

        public void Stop() { }

        public int ReadNewSamples(out int offset, out int dropped)
        {
            offset = ReadSize;
            dropped = 0;
            return 0;
        }
#else
        AudioClip clip;
        int lastPosition;

        /// <summary>
        /// 마이크 장치 이름. 마이크가 없으면 null. 캘리브레이션 때 같은 마이크인지 비교하는 용도.
        /// 녹음은 시스템 기본 마이크로 하는데, Unity가 기본 마이크 이름을 따로 알려 주지 않아 목록 첫 번째로 대신함.
        /// </summary>
        public static string DefaultDeviceName
        {
            get
            {
                string[] devices = Microphone.devices;
                return devices.Length > 0 ? devices[0] : null;
            }
        }

        /// <summary>마이크를 쓸 수 있는지. 안 되면 이유를 reason에 담음.</summary>
        public static bool IsAvailable(out string reason)
        {
            reason = null;
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
                reason = "마이크 권한이 없습니다.";
            else if (Microphone.devices.Length == 0)
                reason = "연결된 마이크가 없습니다.";
            return reason == null;
        }

        public bool IsRecording => clip != null && Microphone.IsRecording(null);

        public bool TryStart(out string failReason)
        {
            failReason = null;
            if (clip != null) return true;
            if (!IsAvailable(out failReason)) return false;

            clip = Microphone.Start(null, true, 1, requestedSampleRate);
            if (clip == null)
            {
                failReason = "Microphone.Start가 실패했습니다.";
                return false;
            }

            SampleRate = clip.frequency;
            lastPosition = 0;
            return true;
        }

        public void Stop()
        {
            if (clip == null) return;
            Microphone.End(null);
            Object.Destroy(clip);
            clip = null;
        }

        /// <summary>
        /// 가장 최근 소리 ReadSize개를 읽고, 그중 새로 들어온 개수를 돌려줌.
        /// 게임이 버벅여 새 소리가 너무 많이 쌓이면 오래된 쪽은 버림. 버린 개수는 dropped.
        /// </summary>
        public int ReadNewSamples(out int offset, out int dropped)
        {
            offset = ReadSize;
            dropped = 0;
            if (clip == null) return 0;

            int position = Microphone.GetPosition(null);
            int length = clip.samples;
            int fresh = position - lastPosition;
            if (fresh < 0) fresh += length;
            lastPosition = position;
            if (fresh == 0) return 0;

            if (fresh > ReadSize)
            {
                dropped = fresh - ReadSize;
                fresh = ReadSize;
            }

            int start = position - ReadSize;
            if (start < 0) start += length;
            clip.GetData(buffer, start); // 녹음 끝에 닿으면 처음부터 이어서 읽힘

            offset = ReadSize - fresh;
            return fresh;
        }
#endif
    }
}
