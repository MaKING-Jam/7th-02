using UnityEngine;

/// 마지막(5번) 편지. Letter 대신 이 스크립트를 붙인다.
/// 줍는 순간 이전 편지 4장을 모두 모았는지에 따라 내용이 달라진다.
[RequireComponent(typeof(CircleCollider2D))]
public class FinalLetter : MonoBehaviour
{
    [Header("이전 편지를 다 모으지 못했을 때")]
    [SerializeField] string normalTitle = "루시앙의 편지";
    [TextArea(3, 10)]
    [SerializeField] string normalBody = "“박수는 한 사람만 받아야 해.”";

    [Header("이전 편지 4장을 모두 모았을 때")]
    [SerializeField] string trueTitle = "피로 얼룩진 마지막 편지";
    [TextArea(10, 25)]
    [SerializeField] string trueBody =
        "우리는 모두 루시앙의 피해자입니다.\n\n" +
        "엘레나는 첫 공연을 앞두고 무대에 서지 못했고,\n" +
        "테오는 진실을 밝히려다 입을 다물게 되었으며,\n" +
        "마리는 마지막 박수를 받기도 전에 목숨을 잃었습니다.\n\n" +
        "우리가 원했던 것은 단 하나,\n" +
        "마지막 무대에 함께 서서 우리의 박수를 받는 것이었습니다.\n\n" +
        "부디 흩어진 우리 세 사람을 찾아\n" +
        "마지막 무대에 모두 모아 주세요.\n\n" +
        "막이 오르고, 우리가 함께 박수를 받을 수 있게 되면\n" +
        "그때 극장을 빠져나가세요.\n\n" +
        "당신만 먼저 떠나서는 안 됩니다.\n" +
        "우리 모두를 마지막 무대에 모은 뒤 탈출해야 합니다.";

    bool taken;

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

        if (GameManager.I.HasLetter(GameManager.FinalLetterId)) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        if (taken || !c.CompareTag("Player")) return;
        if (GameManager.I == null) return;
        taken = true;
        AudioManager.PlayPaper();  

        bool isTrue = GameManager.I.HasAllPreviousLetters;
        string title = isTrue ? trueTitle : normalTitle;
        string body = isTrue ? trueBody : normalBody;

        GameManager.I.CollectLetter(GameManager.FinalLetterId, title, body);
        if (isTrue) GameManager.I.MarkTrueLetterRead();
        Debug.Log($"편지 수집: {GameManager.I.LetterCount}/5");
        Debug.Log($"유령 집결 해금: {GameManager.I.TrueLetterRead}");


        if (LetterUI.I != null) LetterUI.I.Show(title, body);
        else LetterDialogue.Show(title, body); // 스테이지에서는 대사창으로 보여 줌
        Destroy(gameObject);
    }
}
