using System;
using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 박수 신호가 모이는 곳. 마이크 박수와 Space 모두 여기로 들어옴.
    /// 다른 기능(파동 시야, 적 AI, 출구)은 <see cref="OnClap"/>만 구독하면 됨.
    /// </summary>
    public static class ClapInput
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        const bool DefaultMicEnabled = false; // WebGL은 마이크를 못 써서 Space만 사용
#else
        const bool DefaultMicEnabled = true;
#endif

        /// <summary>박수가 났을 때 호출. 인자는 박수 세기 0~1 (Space는 1.0).</summary>
        public static event Action<float> OnClap;

        /// <summary>
        /// 마이크 사용 여부. 꺼도 Space는 동작.
        /// 마이크가 없거나 권한이 없으면 자동으로 false가 됨.
        /// </summary>
        public static bool MicEnabled { get; set; } = DefaultMicEnabled;

        /// <summary>박수 신호 보내기. 마이크, 키보드 쪽에서 호출.</summary>
        public static void Raise(float strength)
        {
            strength = Mathf.Clamp01(strength);
            Debug.Log("Clap");
            OnClap?.Invoke(strength);
        }

        // 플레이 시작마다 이전 플레이의 구독자 지우기 (에디터 설정에 따라 남아 있을 수 있음)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            OnClap = null;
            MicEnabled = DefaultMicEnabled;
        }
    }
}
