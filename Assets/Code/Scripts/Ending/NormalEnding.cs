using System.Collections;
using UnityEngine;

/// <summary>
/// 노멀엔딩. 진엔딩 조건을 채우지 못하고 탈출했을 때 재생.
/// 열린 문 → 아침 거리로 나감 → 극장을 돌아봄 → 루시앙 포스터 → 대사 → 막이 내려옴 → 마지막 대사.
/// </summary>
public class NormalEnding : EndingCutscene
{
    [Header("1. 문밖으로 나감")]
    [SerializeField] private Sprite doorPicture;
    [SerializeField] private float doorHoldTime = 1.5f;
    [Tooltip("확대할 위치 (1920x1080 그림의 중앙 기준).")]
    [SerializeField] private Vector2 doorFocus = new Vector2(60f, 20f);
    [SerializeField, Min(1f)] private float doorZoom = 1.5f;
    [SerializeField] private float walkOutTime = 4f;
    [Tooltip("하얀 빛으로 덮이는 시간 (초). 나가는 시간의 끝부분에 겹침.")]
    [SerializeField] private float whiteTime = 1.5f;

    [Header("2. 극장을 돌아봄")]
    [SerializeField] private Sprite theaterPicture;
    [SerializeField] private float theaterShowTime = 1.5f;
    [SerializeField] private float theaterHoldTime = 1.5f;
    [Tooltip("포스터 위치 (1920x1080 그림의 중앙 기준). 아래쪽은 대사창에 가려지므로 조금 낮게 설정.")]
    [SerializeField] private Vector2 posterFocus = new Vector2(352f, 0f);
    [SerializeField, Min(1f)] private float posterZoom = 1.9f;
    [SerializeField] private float posterZoomTime = 4f;

    [Header("3. 대사")]
    [SerializeField, TextArea] private string[] lines =
    {
        "주인공: 극장은 빠져나왔다.\n그런데 내가 본 것들은 대체 뭐였지?",
    };

    [Header("4. 막이 내려온 뒤 대사")]
    [SerializeField, TextArea] private string[] lastLines =
    {
        "주인공: 뭔가 찝찝하다.\n아직 숨겨진 이야기가 있는 것 같다.",
    };

    protected override IEnumerator Play()
    {
        ShowPicture(doorPicture);
        AudioManager.PlayBreath();
        yield return new WaitForSeconds(doorHoldTime);

        Coroutine walkOut = StartCoroutine(Zoom(doorFocus, doorZoom, walkOutTime));
        yield return new WaitForSeconds(Mathf.Max(0f, walkOutTime - whiteTime));
        yield return CoverWith(Color.white, whiteTime);
        yield return walkOut; // 그림을 바꾼 뒤까지 확대가 이어지지 않게 함

        ShowPicture(theaterPicture);
        yield return Uncover(theaterShowTime);
        yield return new WaitForSeconds(theaterHoldTime);
        yield return Zoom(posterFocus, posterZoom, posterZoomTime);

        yield return ShowDialogue(lines);
        yield return LowerCurtain();
        yield return ShowDialogue(lastLines);
        yield return ShadeCurtain();
        yield return ShowEndingText();
    }
}
