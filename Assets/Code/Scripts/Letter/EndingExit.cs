using UnityEngine;
using UnityEngine.SceneManagement;

/// 탈출구. 진엔딩 조건을 모두 채웠으면 진엔딩, 아니면 노말엔딩으로 간다.
/// 조건은 GameManager.CanSeeTrueEnding 참고.
[RequireComponent(typeof(Collider2D))]
public class EndingExit : MonoBehaviour
{
    [Tooltip("Build Settings에 등록된 씬 이름과 같아야 한다")]
    [SerializeField] string trueEndingScene = "TrueEnding";
    [SerializeField] string normalEndingScene = "NormalEnding";

    bool used;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        if (used || !c.CompareTag("Player")) return;
        used = true;

        bool isTrueEnding = GameManager.I != null && GameManager.I.CanSeeTrueEnding;
        SceneManager.LoadScene(isTrueEnding ? trueEndingScene : normalEndingScene);
    }
}
