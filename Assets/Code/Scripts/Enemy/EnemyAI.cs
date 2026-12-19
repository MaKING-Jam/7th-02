using System;
using CurtainCall.Clap;
using UnityEngine;

/// <summary>
/// 벽을 통과해 쫓아오는 적. Enemy 프리팹을 씬에 놓아 사용.
/// 평소에는 제자리에 있다가 파동이 닿으면 박수 위치로 이동. 플레이어가 추격 거리 안에 있으면 언제든 추격, 벗어나면 그 자리에 멈춤.
/// 닿았을 때 피해는 PlayerHealth에서 처리.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class EnemyAI : MonoBehaviour, IClapListener
{
    /// <summary>파동이 닿을 때마다 발생. 추격 중에도 발생, 무대 연출 중에는 제외.</summary>
    public event Action HeardClap;

    private enum State { Idle, GoToClap, Chase, GoToStage, Stopped }

    [Tooltip("박수 위치로 갈 때와 플레이어를 쫓을 때의 속도 (1초에 움직이는 칸). 플레이어(3)보다 느리게 설정.")]
    [SerializeField, Min(0f)] private float chaseSpeed = 2.2f;
    [Tooltip("플레이어를 쫓는 거리 (칸, 서로의 중심 기준). 가장 약한 파동(3)보다 훨씬 작게 설정. 이 안에 들어오면 박수가 없어도 추격, 벗어나면 중단.")]
    [SerializeField, Min(0f)] private float chaseRange = 1.5f;
    [Tooltip("이동 방향별 그림 8장. 동쪽부터 반시계 방향 (동, 북동, 북, 북서, 서, 남서, 남, 남동).")]
    [SerializeField] private Sprite[] directionSprites;
    [Header("스테이지 7 무대 연출")]
    [Tooltip("이 영역 안에 적의 중심이 들어오면 무대 연출 시작.")]
    [SerializeField] private Collider2D stageArea;
    [Tooltip("무대에 올라온 뒤 이동해서 멈출 위치.")]
    [SerializeField] private Transform stagePoint;
    [Tooltip("무대에 올라왔을 때 진엔딩 조건에 기록할 유령. 셋이 서로 달라야 함.")]
    [SerializeField] private GhostId ghostId;


    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Transform player;
    private State state = State.Idle;
    private Vector2 clapPoint;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        PlayerMovement movement = FindObjectOfType<PlayerMovement>();
        if (movement != null) player = movement.transform;
        else Debug.LogWarning("EnemyAI: 씬에 PlayerMovement가 없어 추격 불가", this);
    }

    /// <summary>파동이 닿았을 때 ClapWave에서 호출. 추격 중이면 계속 추격.</summary>
    public void OnHearClap(Vector2 clapPosition)
    {
        if (state == State.GoToStage || state == State.Stopped) return;

        HeardClap?.Invoke();
        if (state == State.Chase) return;
        clapPoint = clapPosition;
        state = State.GoToClap;
    }

    private void FixedUpdate()
    {
        if (state == State.Stopped) return;

        if (state == State.GoToStage)
        {
            if (MoveTo(stagePoint.position)) state = State.Stopped;
            return;
        }

        if (stageArea != null && stagePoint != null && stageArea.OverlapPoint(rb.position))
        {
            state = State.GoToStage;
            if (GameManager.I != null) GameManager.I.GatherGhost(ghostId);
            return;
        }

        if (IsPlayerNear())
        {
            state = State.Chase;
            MoveTo(player.position);
        }
        else if (state == State.Chase) // 방금 추격 거리를 벗어남
        {
            state = State.Idle;
        }
        else if (state == State.GoToClap && MoveTo(clapPoint))
        {
            state = State.Idle;
        }

        if (state != State.Idle) AudioManager.KeepChase(); // 움직이는 동안 따라오는 소리 유지
    }

    private bool IsPlayerNear() =>
        player != null && Vector2.Distance(rb.position, player.position) <= chaseRange;

    // 벽과 상관없이 직선으로 이동. 도착하면 true
    private bool MoveTo(Vector2 target)
    {
        FaceTo(target - rb.position);

        Vector2 next = Vector2.MoveTowards(rb.position, target, chaseSpeed * Time.fixedDeltaTime);
        rb.MovePosition(next);
        return next == target;
    }

    // 이동 방향과 가장 가까운 8방향 그림으로 교체. 멈추면 마지막 방향 유지
    private void FaceTo(Vector2 direction)
    {
        if (directionSprites.Length != 8 || direction.sqrMagnitude < 0.01f) return; // 거의 겹쳤을 때 깜빡임 방지

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        sr.sprite = directionSprites[Mathf.RoundToInt(angle / 45f) & 7]; // 음수 각도도 0~7로 변환
    }

    // 씬 화면에서 추격 거리 미리보기
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
    }
}
