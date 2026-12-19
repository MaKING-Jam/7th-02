using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 좌우 또는 위아래로 움직이는 벽. 벽에 부딪히면 반대쪽으로 방향을 바꿈.
/// 플레이어는 밀어내고, 플레이어가 벽 사이에 끼면 통과하지 않고 방향을 바꿈.
/// 처음 위치는 Transform의 Position(왼쪽 아래 모서리), 크기는 Size로 바꿈.
/// </summary>
[ExecuteAlways]
public class MovingWall : MovingWallBase
{
    public enum MoveAxis { [InspectorName("좌우")] Horizontal, [InspectorName("위아래")] Vertical }

    [Tooltip("움직이는 방향.")]
    [SerializeField] MoveAxis axis = MoveAxis.Horizontal;
    [Tooltip("켜면 오른쪽(위아래로 움직일 때는 위쪽)으로, 끄면 왼쪽(아래쪽)으로 출발.")]
    [FormerlySerializedAs("startRight")]
    [SerializeField] bool startRightOrUp;

    Vector2 direction;

    protected override void Awake()
    {
        base.Awake();
        direction = axis == MoveAxis.Horizontal ? Vector2.right : Vector2.up;
        if (!startRightOrUp) direction = -direction;
    }

    protected override void Move(float step)
    {
        if (IsBlocked(step, out float room))
        {
            body.MovePosition(body.position + direction * Mathf.Min(step, room)); // 벽 바로 앞까지 붙임
            direction = -direction;
            return;
        }
        body.MovePosition(body.position + direction * step);
    }

    // 이번에 움직일 만큼 앞에 벽이 있는지, 또는 앞의 플레이어가 더 밀려날 곳이 없는지 확인
    bool IsBlocked(float step, out float room)
    {
        room = 0f;
        int count = Cast(box.bounds, direction, step);
        bool blocked = false;
        float nearest = float.MaxValue;
        Rigidbody2D pushed = null;

        for (int i = 0; i < count; i++)
        {
            var other = hits[i].rigidbody;
            if (other == body) continue;
            if (other != null && other.bodyType == RigidbodyType2D.Dynamic)
            {
                pushed = other;
                continue;
            }
            blocked = true;
            nearest = Mathf.Min(nearest, hits[i].distance);
        }
        if (blocked)
        {
            room = Mathf.Max(0f, nearest - Inset - Gap);
            return true;
        }
        return pushed != null && IsTrapped(pushed, direction, step);
    }
}
