using TMPro;
using UnityEngine;

/// <summary>스테이지 제목. 왼쪽 위에 항상 보이고, 다음 스테이지로 넘어올 때 GameClearScreen이 이 글자를 화면 중앙에 크게 보여줌.</summary>
public class StageTitle : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;

    public string Title => titleText.text;
}
