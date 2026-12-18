using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 키를 눌러 박수 내기. 마이크가 없을 때 대신 사용.
    /// 나중에 입력 방식(예: 새 Input System)을 바꾸면 이 파일만 고치면 됨.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KeyboardClapSource : MonoBehaviour
    {
        [SerializeField] KeyCode key = KeyCode.Space;
        [SerializeField, Range(0f, 1f)] float strength = 1f;

        void Update()
        {
            if (Input.GetKeyDown(key))
                ClapInput.Raise(strength);
        }
    }
}
