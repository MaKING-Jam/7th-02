using UnityEngine;

/// 마지막 무대 영역. 플레이어가 들어오면 따라오던 유령이 무대에 선다.
[RequireComponent(typeof(Collider2D))]
public class FinalStage : MonoBehaviour
{
    [Tooltip("엘레나, 테오, 마리 유령")]
    [SerializeField] Ghost[] ghosts = new Ghost[GameManager.TotalGhosts];

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        if (!c.CompareTag("Player")) return;
        foreach (Ghost ghost in ghosts)
            if (ghost != null) ghost.EnterStage();
    }
}
