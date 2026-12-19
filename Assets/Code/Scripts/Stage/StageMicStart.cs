using CurtainCall.Clap;
using UnityEngine;

/// <summary>
/// 스테이지를 시작할 때 마이크 맞추기 화면을 띄움. 플레이하는 동안 처음 한 번만 물어보고,
/// 다음 스테이지나 재시작에서는 고른 방식을 그대로 씀.
/// </summary>
public class StageMicStart : MonoBehaviour
{
    static bool asked;

    void Start()
    {
        if (asked) return;
        asked = true;
        ClapCalibration.Open(micOn => ClapInput.MicEnabled = micOn);
    }

    // 플레이 시작마다 이전 플레이의 값 지우기
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => asked = false;
}
