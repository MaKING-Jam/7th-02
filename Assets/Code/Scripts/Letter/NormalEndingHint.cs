using TMPro;
using UnityEngine;

/// 노말엔딩 끝에 "편지 발견 3/5"를 표시한다. 텍스트 오브젝트에 붙인다.
/// 진엔딩 편지를 읽은 플레이어에게는 모은 유령 수도 보여 준다.
[RequireComponent(typeof(TMP_Text))]
public class NormalEndingHint : MonoBehaviour
{
    void Start()
    {
        GameManager gm = GameManager.I;
        int count = gm != null ? gm.LetterCount : 0;
        string text = $"편지 발견 {count}/{GameManager.TotalLetters}";

        if (gm != null && gm.TrueLetterRead)
            text += $"\n무대에 선 유령 {gm.GhostCount}/{GameManager.TotalGhosts}";

        GetComponent<TMP_Text>().text = text;
    }
}
