using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CurtainCall.Clap
{
    /// <summary>마이크 모드를 고를 때 캘리브레이션이 필요한지.</summary>
    public enum CalibrationStatus
    {
        Unavailable,  // 마이크를 쓸 수 없음 (마이크 없음, 권한 없음, 지원 안 하는 브라우저). Space만 가능
        Required,     // 캘리브레이션 필수 (처음이거나 마이크가 바뀜)
        Optional,     // 저장값 있음. "다시 맞추기 / 그대로 하기" 선택
    }

    /// <summary>
    /// 시작 화면, 설정 화면에서 쓰는 캘리브레이션 입구.
    /// 사용 예: 마이크 버튼을 누르면 <c>ClapCalibration.Open(micOn => { ... });</c>
    /// Calibration 씬을 위에 겹쳐 열고, 끝나면 닫은 뒤 콜백 호출. 콜백 인자는 마이크를 쓰게 됐는지.
    /// Optional이면 화면 안에서 "다시 맞추기 / 그대로 하기"를 물어봄. 부르는 쪽은 Open만 부르면 됨.
    /// </summary>
    public static class ClapCalibration
    {
        public const string SceneName = "ceb-Calibration";

        static Action<bool> onFinished;

        /// <summary>Open으로 연 캘리브레이션 화면이 떠 있는지. 씬을 단독 실행한 경우는 false.</summary>
        public static bool IsOpen { get; private set; }

        public static CalibrationStatus GetStatus()
        {
            bool canUseMic = ClapInput.CanUseMic(out _);
            return Decide(canUseMic, ClapCalibrationStore.HasCalibration,
                          ClapCalibrationStore.SavedMicName, MicrophoneStream.DefaultDeviceName);
        }

        /// <summary>상태 판단 규칙. 테스트용으로 분리.</summary>
        public static CalibrationStatus Decide(bool canUseMic, bool hasSaved, string savedMic, string currentMic)
        {
            if (!canUseMic) return CalibrationStatus.Unavailable;
            if (!hasSaved || savedMic != currentMic) return CalibrationStatus.Required;
            return CalibrationStatus.Optional;
        }

        /// <summary>
        /// 캘리브레이션 화면 열기 (Calibration 씬을 지금 씬 위에 겹쳐 염).
        /// 끝나면 화면을 닫고 onFinished(마이크 사용 여부) 호출. 이미 열려 있으면 무시.
        /// Calibration 씬이 Build Settings에 등록돼 있어야 함.
        /// </summary>
        public static void Open(Action<bool> finished = null)
        {
            if (IsOpen) return;
            IsOpen = true;
            onFinished = finished;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        /// <summary>캘리브레이션 화면이 끝났을 때 컨트롤러가 호출.</summary>
        internal static void Finish(bool micEnabled)
        {
            if (!IsOpen) return;
            IsOpen = false;
            var callback = onFinished;
            onFinished = null;
            SceneManager.UnloadSceneAsync(SceneName);
            callback?.Invoke(micEnabled);
        }

        // 플레이 시작마다 이전 플레이의 값 지우기
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsOpen = false;
            onFinished = null;
        }
    }
}
