using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>파동 테스트용 적. 박수를 들으면 콘솔에 출력. 테스트 씬에서만 사용.</summary>
    public sealed class ClapWaveTestEnemy : MonoBehaviour, IClapListener
    {
        public void OnHearClap(Vector2 clapPosition) =>
            Debug.Log($"적이 들음: {name}, 박수 위치 {clapPosition}", this);
    }
}
