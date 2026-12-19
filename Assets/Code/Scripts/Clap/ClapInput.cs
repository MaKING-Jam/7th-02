using System;
using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 박수 신호가 모이는 곳. 마이크 박수와 Space 모두 여기로 들어옴.
    /// 다른 기능(파동 시야, 적 AI, 출구)은 <see cref="OnClap"/>만 구독하면 됨.
    /// 입력 방식은 마이크와 Space 중 하나만 사용. <see cref="MicEnabled"/>로 전환.
    /// </summary>
    public static class ClapInput
    {
        /// <summary>박수가 났을 때 호출. 인자는 박수 세기 0~1.</summary>
        public static event Action<float> OnClap;

        /// <summary>입력 방식이 바뀌었을 때 호출. 인자는 바뀐 뒤의 MicEnabled.</summary>
        public static event Action<bool> MicEnabledChanged;

        static bool micEnabled;

        /// <summary>
        /// 입력 방식. true면 마이크만, false면 Space만 사용. 시작값 false.
        /// 시작 화면이나 설정 버튼에서 바꾸면 됨.
        /// 켰는데 마이크를 못 쓰거나 도중에 끊기면 자동으로 false가 되고 <see cref="MicFailReason"/>에 이유가 남음.
        /// </summary>
        public static bool MicEnabled
        {
            get => micEnabled;
            set
            {
                if (micEnabled == value) return;
                micEnabled = value;
                if (value) MicFailReason = null;
                MicEnabledChanged?.Invoke(value);
            }
        }

        /// <summary>마이크가 자동으로 꺼진 이유. 문제없으면 null. 설정 화면 안내 문구용.</summary>
        public static string MicFailReason { get; private set; }

        /// <summary>
        /// 지금 마이크를 쓸 수 있는지. 시작 화면에서 마이크 선택지를 보여 줄지 정할 때 사용.
        /// 마이크 없음, 권한 없음이면 false. 웹 빌드는 켤 때 허용을 물어보므로, 브라우저가 마이크를 지원하면 true.
        /// </summary>
        public static bool CanUseMic(out string reason) => MicrophoneStream.IsAvailable(out reason);

        /// <summary>
        /// true면 박수 신호를 보내지 않음. 캘리브레이션 화면이 떠 있는 동안 게임 쪽으로 박수가 새지 않게 막는 용도.
        /// 일시정지 메뉴 등에서도 사용 가능.
        /// </summary>
        public static bool Blocked { get; set; }

        static float micIgnoredUntil = float.NegativeInfinity;

        /// <summary>지금 마이크 박수를 무시하는 중인지.</summary>
        public static bool IsMicIgnored => Time.unscaledTime < micIgnoredUntil;

        /// <summary>
        /// 지금부터 이 시간(초) 동안 마이크 박수 무시. 스피커로 나온 효과음이 박수로 잡히는 것 방지용.
        /// 이미 무시하는 중이면 더 늦게 끝나는 쪽 적용. Space 박수는 그대로 동작.
        /// </summary>
        public static void IgnoreMicFor(float seconds) =>
            micIgnoredUntil = Mathf.Max(micIgnoredUntil, Time.unscaledTime + seconds);

        /// <summary>박수 신호 보내기. 마이크, 키보드 쪽에서 호출.</summary>
        public static void Raise(float strength)
        {
            if (Blocked) return;
            strength = Mathf.Clamp01(strength);
            Debug.Log("Clap");
            OnClap?.Invoke(strength);
        }

        /// <summary>마이크를 못 쓰게 됐을 때 Space로 되돌리기. MicClapDetector에서 호출.</summary>
        internal static void FallBackToKeyboard(string reason)
        {
            MicFailReason = reason;   // 이벤트를 받는 쪽에서 이유를 읽을 수 있게 먼저 기록
            MicEnabled = false;
        }

        // 플레이 시작마다 이전 플레이의 값 지우기 (에디터 설정에 따라 남아 있을 수 있음)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            OnClap = null;
            MicEnabledChanged = null;
            micEnabled = false;
            MicFailReason = null;
            Blocked = false;
            micIgnoredUntil = float.NegativeInfinity;
        }
    }
}
