using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>파동 테스트용. 키를 누르면 마이크/Space 전환. 테스트 씬에서만 사용.</summary>
    public sealed class ClapWaveTestInput : MonoBehaviour
    {
        [SerializeField] KeyCode toggleKey = KeyCode.M;

        void Update()
        {
            if (Input.GetKeyDown(toggleKey)) ClapInput.MicEnabled = !ClapInput.MicEnabled;
        }
    }
}
