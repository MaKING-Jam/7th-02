#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 마이크 녹음 담당. 1초짜리 녹음을 계속 덮어쓰며 받고, 지난번 이후 새로 들어온 소리만 꺼내 줌.
    /// 웹 빌드는 Unity 마이크를 못 써서 브라우저 마이크 사용 (ClapMic.jslib). 웹용 처리는 이 파일에만 있음.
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
        // ClapMic.jslib의 state와 같은 순서
        enum MicState { Off, Waiting, Recording, NotAllowed, NoDevice, Failed }

        [DllImport("__Internal")] static extern int ClapMic_IsSupported();
        [DllImport("__Internal")] static extern void ClapMic_Start(int ringLength);
        [DllImport("__Internal")] static extern void ClapMic_Stop();
        [DllImport("__Internal")] static extern int ClapMic_GetState();
        [DllImport("__Internal")] static extern int ClapMic_GetSampleRate();
        [DllImport("__Internal")] static extern int ClapMic_Read(float[] buffer, out int dropped);

        bool started;

        MicState State => started ? (MicState)ClapMic_GetState() : MicState.Off;

        /// <summary>마이크 장치 이름. 브라우저는 허용 전에 이름을 알려 주지 않아 항상 같은 이름 사용.</summary>
        public static string DefaultDeviceName => "WebMic";

        /// <summary>마이크를 쓸 수 있는지. 안 되면 이유를 reason에 담음. 허용 여부는 켜 봐야 알 수 있음.</summary>
        public static bool IsAvailable(out string reason)
        {
            reason = ClapMic_IsSupported() != 0 ? null : "이 브라우저에서는 마이크를 쓸 수 없습니다.";
            return reason == null;
        }

        public bool IsRecording => State == MicState.Recording;

        /// <summary>켜는 중인지 (브라우저 허용 창의 응답을 기다림). 끝나면 IsRecording이 true가 되거나 FailReason이 생김.</summary>
        public bool IsWaiting => State == MicState.Waiting;

        /// <summary>켜는 데 실패한 이유. 실패하지 않았으면 null.</summary>
        public string FailReason => State switch
        {
            MicState.NotAllowed => "마이크가 허용되지 않았습니다. 쓰려면 브라우저에서 허용한 뒤 새로고침해 주세요.",
            MicState.NoDevice => "연결된 마이크가 없습니다.",
            MicState.Failed => "마이크를 켜지 못했습니다.",
            _ => null,
        };

        /// <summary>마이크 켜기. true여도 아직 허용을 기다리는 중일 수 있음 (IsWaiting).</summary>
        public bool TryStart(out string failReason)
        {
            failReason = null;
            if (started && (IsRecording || IsWaiting)) return true;
            if (!IsAvailable(out failReason)) return false;

            ClapMic_Start(ReadSize);
            started = true;
            failReason = FailReason;
            if (failReason != null) return false;
            SampleRate = ClapMic_GetSampleRate();
            return true;
        }

        public void Stop()
        {
            if (!started) return;
            started = false;
            ClapMic_Stop();
        }

        /// <summary>새로 들어온 소리를 읽고 개수를 돌려줌. 너무 많이 쌓이면 오래된 쪽은 버림. 버린 개수는 dropped.</summary>
        public int ReadNewSamples(out int offset, out int dropped)
        {
            offset = 0;
            dropped = 0;
            return started ? ClapMic_Read(buffer, out dropped) : 0;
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

        /// <summary>켜는 중인지. PC는 바로 켜지므로 항상 false.</summary>
        public bool IsWaiting => false;

        /// <summary>켜기 시작한 뒤 실패한 이유. PC는 TryStart에서 바로 알 수 있어 항상 null.</summary>
        public string FailReason => null;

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
