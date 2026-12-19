using CurtainCall.Clap;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 스테이지를 시작할 때 마이크 맞추기 화면을 띄움. 플레이하는 동안 처음 한 번만 물어보고,
/// 다음 스테이지나 재시작에서는 고른 방식을 그대로 씀.
/// 프롤로그나 설정에서 이미 맞췄으면 묻지 않음. 스테이지 씬만 따로 실행했을 때를 위한 것.
/// </summary>
public class StageMicStart : MonoBehaviour
{
    static bool asked;

    void Start()
    {
        if (asked) return;
        ClapCalibration.Open(micOn => ClapInput.MicEnabled = micOn);
    }

    // 플레이 시작마다 이전 플레이의 값 지우기
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        asked = false;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    // 어디서 열었든 마이크 맞추기 화면이 한 번 뜨면 기록
    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == ClapCalibration.SceneName) asked = true;
    }
}
