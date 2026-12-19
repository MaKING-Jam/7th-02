using UnityEngine;
using CurtainCall.Clap;

// 테스트용: 씬이 시작되면 캘리브레이션 화면을 띄워 마이크로 전환
public class MicTestStarter : MonoBehaviour
{
    private void Start()
    {
        ClapCalibration.Open(micOn =>
        {
            ClapInput.MicEnabled = micOn;
            Debug.Log($"[MicTest] 마이크 사용: {micOn}");
        });
    }
}