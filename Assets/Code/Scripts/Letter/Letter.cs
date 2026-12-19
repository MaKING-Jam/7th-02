using UnityEngine;

/// 맵에 배치하는 편지 아이템
[RequireComponent(typeof(CircleCollider2D))]
public class Letter : MonoBehaviour
{
    [Range(1, GameManager.TotalLetters)]
    [SerializeField] int letterId = 1;
    [SerializeField] string title = "편지 제목";
    [TextArea(3, 10)]
    [SerializeField] string body = "(본문 준비 중)";

    bool taken;

    // 컴포넌트를 처음 붙일 때 자동으로 Is Trigger를 켠다
    void Reset()
    {
        GetComponent<CircleCollider2D>().isTrigger = true;
    }

    void Start()
    {
        if (GameManager.I == null)
        {
            Debug.LogError("씬에 GameManager가 없습니다.", this);
            return;
        }

        // 이미 확정된 편지는 맵에 나오지 않는다
        if (GameManager.I.HasLetter(letterId)) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        if (taken || !c.CompareTag("Player")) return;
        if (GameManager.I == null) return;

        taken = true; // 플레이어 콜라이더가 여러 개여도 한 번만 처리
        AudioManager.PlayPaper();  
        GameManager.I.CollectLetter(letterId, title, body);
        if (LetterUI.I != null) LetterUI.I.Show(title, body);
        else LetterDialogue.Show(title, body); // 스테이지에서는 대사창으로 보여 줌
        Destroy(gameObject);
    }
}
