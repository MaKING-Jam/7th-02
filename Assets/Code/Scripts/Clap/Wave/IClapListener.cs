using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 박수 소리를 듣는 쪽(적)이 구현할 것. 파동이 처음 닿은 순간 한 번 호출됨.
    /// 적 오브젝트에 Collider2D와 Enemy 레이어 필요.
    /// </summary>
    public interface IClapListener
    {
        /// <param name="clapPosition">박수를 친 위치 (월드 좌표).</param>
        void OnHearClap(Vector2 clapPosition);
    }
}
