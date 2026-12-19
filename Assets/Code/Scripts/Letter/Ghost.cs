using UnityEngine;

/// 엘레나·테오·마리의 유령.
/// 진엔딩 편지를 읽은 뒤 닿으면 플레이어를 따라오고, 마지막 무대에 도착하면 자기 자리에 선다.
[RequireComponent(typeof(Collider2D))]
public class Ghost : MonoBehaviour
{
    enum State { Waiting, Following, OnStage }

    [SerializeField] GhostId ghostId;
    [Tooltip("마지막 무대에서 설 자리 (빈 오브젝트)")]
    [SerializeField] Transform stageSpot;
    [SerializeField] float speed = 4f;
    [Tooltip("유령끼리 겹치지 않게 1, 2, 3처럼 다르게 준다")]
    [SerializeField] float followDistance = 1.5f;

    State state = State.Waiting;
    Transform player;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Start()
    {
        // 이미 무대에 모은 유령이면 처음부터 자기 자리에 세운다
        if (GameManager.I == null || !GameManager.I.HasGhost(ghostId)) return;
        state = State.OnStage;
        if (stageSpot != null) transform.position = stageSpot.position;
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        if (state != State.Waiting || !c.CompareTag("Player")) return;
        if (GameManager.I == null || !GameManager.I.TrueLetterRead) return;

        player = c.transform;
        state = State.Following;
    }

    /// 플레이어가 마지막 무대에 들어왔을 때 FinalStage가 호출한다.
    public void EnterStage()
    {
        if (state != State.Following) return;
        state = State.OnStage;
        GameManager.I.GatherGhost(ghostId);
    }

    void Update()
    {
        if (state == State.Following && player != null)
        {
            if (Vector2.Distance(transform.position, player.position) > followDistance)
                MoveTo(player.position);
        }
        else if (state == State.OnStage && stageSpot != null)
        {
            MoveTo(stageSpot.position);
        }
    }

    void MoveTo(Vector3 target)
    {
        target.z = transform.position.z;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }
}
