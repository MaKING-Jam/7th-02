using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 키를 눌러 박수 내기. 입력 방식이 Space일 때(ClapInput.MicEnabled == false)만 동작.
    /// 누른 시간만큼 세기 증가. 키를 떼면 발동, 최대 시간까지 누르면 그 자리에서 발동.
    /// 나중에 입력 방식(예: 새 Input System)을 바꾸면 이 파일만 고치면 됨.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KeyboardClapSource : MonoBehaviour
    {
        [SerializeField] KeyCode key = KeyCode.Space;

        [Tooltip("이 시간(초)만큼 누르면 세기 1.0. 더 누를 필요 없이 바로 발동.")]
        [SerializeField, Range(0.1f, 5f)] float maxHoldSeconds = 2f;

        float pressedAt = -1f;   // 누르기 시작한 시각. 안 누르는 중이면 -1

        /// <summary>키를 누른 정도 0~1 (1 = 최대 시간). 안 누르는 중이면 0. 게이지 표시용.</summary>
        public static float HoldRatio { get; private set; }

        /// <summary>누른 시간을 세기로 변환. 짧게 톡 눌러도 최소 세기는 마이크 박수와 같은 0.1.</summary>
        public static float HoldToStrength(float heldSeconds, float maxSeconds)
        {
            if (maxSeconds <= 0f) return 1f;
            float t = Mathf.Clamp01(heldSeconds / maxSeconds);
            return Mathf.Lerp(ClapAnalyzer.MinStrength, 1f, t);
        }

        void Update()
        {
            HoldRatio = 0f;
            if (ClapInput.MicEnabled)   // 마이크 사용 중에는 키 입력 무시
            {
                pressedAt = -1f;
                return;
            }

            float now = Time.unscaledTime;

            if (Input.GetKeyDown(key))
                pressedAt = now;

            if (pressedAt < 0f) return;

            float held = now - pressedAt;
            if (Input.GetKeyUp(key) || held >= maxHoldSeconds)
            {
                pressedAt = -1f;
                ClapInput.Raise(HoldToStrength(held, maxHoldSeconds));
                return;
            }
            HoldRatio = Mathf.Clamp01(held / maxHoldSeconds);
        }

        void OnDisable()
        {
            pressedAt = -1f;
            HoldRatio = 0f;
        }
    }
}
