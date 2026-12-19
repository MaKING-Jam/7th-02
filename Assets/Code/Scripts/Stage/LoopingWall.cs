using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 네모난 길을 따라 계속 도는 벽. 무엇에 부딪혀도 방향을 바꾸지 않음.
/// 플레이어는 밀어내고, 플레이어가 벽 사이에 끼면 갇히지 않도록 그 위를 지나감.
/// 처음 위치는 Transform의 Position(왼쪽 아래 모서리). 플레이하면 길 위의 가장 가까운 곳에서 출발.
/// </summary>
[ExecuteAlways]
public class LoopingWall : MovingWallBase
{
    [Header("도는 길 (벽의 가운데가 지나가는 네모)")]
    [Tooltip("길의 왼쪽 아래 모서리.")]
    [SerializeField] Vector2 pathMin;
    [Tooltip("길의 오른쪽 위 모서리.")]
    [SerializeField] Vector2 pathMax = new Vector2(10f, 10f);
    [Tooltip("켜면 시계방향, 끄면 반시계방향.")]
    [SerializeField] bool clockwise;

    readonly List<Collider2D> passing = new List<Collider2D>(); // 지금 위를 지나가고 있는 것들
    float travelled;

    Vector2 Half => (Vector2)size * 0.5f;
    float Width => Mathf.Max(0f, pathMax.x - pathMin.x);
    float Height => Mathf.Max(0f, pathMax.y - pathMin.y);
    float Length => 2f * (Width + Height);

    void Start()
    {
        if (!Application.isPlaying) return;
        travelled = NearestOnPath((Vector2)transform.position + Half);
        body.position = PointAt(travelled) - Half;
    }

    protected override void Move(float step)
    {
        if (Length <= 0f) return;
        StopPassing();

        travelled = Mathf.Repeat(travelled + (clockwise ? -step : step), Length);
        Vector2 next = PointAt(travelled) - Half;
        PassOverTrapped((next - body.position).normalized, step);
        body.MovePosition(next);
    }

    // 왼쪽 위에서 시작해 아래, 오른쪽, 위, 왼쪽으로 도는 반시계방향 길
    Vector2 PointAt(float distance)
    {
        if (distance < Height) return new Vector2(pathMin.x, pathMax.y - distance);
        distance -= Height;
        if (distance < Width) return new Vector2(pathMin.x + distance, pathMin.y);
        distance -= Width;
        if (distance < Height) return new Vector2(pathMax.x, pathMin.y + distance);
        distance -= Height;
        return new Vector2(pathMax.x - distance, pathMax.y);
    }

    float NearestOnPath(Vector2 point)
    {
        float x = Mathf.Clamp(point.x - pathMin.x, 0f, Width);
        float y = Mathf.Clamp(point.y - pathMin.y, 0f, Height);
        float best = 0f, bestDistance = float.MaxValue;
        foreach (float candidate in new[] { Height - y, Height + x, Height + Width + y, 2f * Height + Width + Width - x })
        {
            float d = (PointAt(Mathf.Repeat(candidate, Mathf.Max(Length, 0.01f))) - point).sqrMagnitude;
            if (d >= bestDistance) continue;
            bestDistance = d;
            best = candidate;
        }
        return best;
    }

    // 앞의 플레이어가 더 밀려날 곳이 없으면 충돌을 잠깐 끄고 지나감
    void PassOverTrapped(Vector2 direction, float step)
    {
        int count = Cast(box.bounds, direction, step);
        var pushed = new List<Collider2D>();
        for (int i = 0; i < count; i++)
            if (hits[i].rigidbody != null && hits[i].rigidbody.bodyType == RigidbodyType2D.Dynamic)
                pushed.Add(hits[i].collider);

        foreach (var other in pushed)
        {
            if (passing.Contains(other) || !IsTrapped(other.attachedRigidbody, direction, step)) continue;
            Physics2D.IgnoreCollision(box, other, true);
            passing.Add(other);
        }
    }

    // 완전히 지나간 뒤에 다시 부딪히게 함
    void StopPassing()
    {
        for (int i = passing.Count - 1; i >= 0; i--)
        {
            if (passing[i] != null)
            {
                if (box.bounds.Intersects(passing[i].bounds)) continue;
                Physics2D.IgnoreCollision(box, passing[i], false);
            }
            passing.RemoveAt(i);
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube((pathMin + pathMax) * 0.5f, new Vector3(Width, Height, 0f));
    }
#endif
}
