using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// (선택) 일시정지 창의 편지함. 목록 패널에 붙이고 버튼 5개를 순서대로 연결한다.
/// 패널을 켜면 목록이 갱신된다.
public class LetterBoxUI : MonoBehaviour
{
    [Tooltip("편지 1~5 순서대로")]
    [SerializeField] Button[] letterButtons = new Button[GameManager.TotalLetters];

    void Awake()
    {
        for (int i = 0; i < letterButtons.Length; i++)
        {
            int letterId = i + 1;
            letterButtons[i].onClick.AddListener(() => Open(letterId));
        }
    }

    void OnEnable()
    {
        if (GameManager.I == null) return;

        for (int i = 0; i < letterButtons.Length; i++)
        {
            int letterId = i + 1;
            bool has = GameManager.I.HasLetter(letterId);
            letterButtons[i].interactable = has;

            TMP_Text label = letterButtons[i].GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = has ? GameManager.I.GetTitle(letterId) : "???";
        }
    }

    void Open(int letterId)
    {
        if (LetterUI.I == null) return;
        LetterUI.I.Show(GameManager.I.GetTitle(letterId), GameManager.I.GetBody(letterId));
    }
}
