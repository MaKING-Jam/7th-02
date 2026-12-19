using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 플레이를 시작하면 전체 조명을 어둡게 함. 편집할 때는 맵이 잘 보이도록 밝게 둘 수 있음.
/// Global Light 2D에 붙여서 사용.
/// </summary>
[RequireComponent(typeof(Light2D))]
public class StageDarkness : MonoBehaviour
{
    [Tooltip("플레이 중 전체 밝기. 0이면 박수로 밝힌 곳만 보임.")]
    [SerializeField, Range(0f, 1f)] float playIntensity = 0f;

    void Awake() => GetComponent<Light2D>().intensity = playIntensity;
}
