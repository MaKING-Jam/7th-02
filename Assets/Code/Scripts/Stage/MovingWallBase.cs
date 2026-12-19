using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 움직이는 벽의 공통 부분. 크기에 맞춰 벽 그림과 충돌 범위를 만들고, 앞에 무엇이 있는지 확인함.
/// </summary>
[ExecuteAlways, DisallowMultipleComponent]
[RequireComponent(typeof(Tilemap), typeof(Rigidbody2D), typeof(BoxCollider2D))]
public abstract class MovingWallBase : MonoBehaviour
{
    protected const float Inset = 0.05f;  // 옆으로 맞닿은 벽을 부딪힌 것으로 보지 않도록 검사 범위를 줄이는 양
    protected const float Gap = 0.01f;    // 벽 앞에서 멈추는 간격

    [Tooltip("가로, 세로 칸 수.")]
    [SerializeField] protected Vector2Int size = new Vector2Int(4, 7);
    [Tooltip("1초에 움직이는 칸 수. 플레이어는 3.")]
    [SerializeField, Min(0f)] protected float speed = 2f;
    [SerializeField] TileBase wallTile;

    // 마지막으로 그린 크기. 씬을 열 때마다 다시 그리지 않도록 저장
    [SerializeField, HideInInspector] Vector2Int painted;

    protected static readonly RaycastHit2D[] hits = new RaycastHit2D[16];

    protected Rigidbody2D body;
    protected BoxCollider2D box;
    ContactFilter2D solid;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        solid.useTriggers = false;
    }

    void FixedUpdate()
    {
        if (Application.isPlaying) Move(speed * Time.fixedDeltaTime);
    }

    /// <summary>이번 물리 프레임에 step만큼 움직임.</summary>
    protected abstract void Move(float step);

    /// <summary>앞으로 밀렸을 때 더 갈 곳이 없는지 확인.</summary>
    protected bool IsTrapped(Rigidbody2D other, Vector2 direction, float step)
    {
        var otherCollider = other.GetComponent<Collider2D>();
        if (otherCollider == null) return false;

        int count = Cast(otherCollider.bounds, direction, step);
        for (int i = 0; i < count; i++)
            if (hits[i].rigidbody != other && hits[i].rigidbody != body) return true;
        return false;
    }

    /// <summary>bounds를 direction 쪽으로 움직일 때 닿는 것들을 hits에 담음.</summary>
    protected int Cast(Bounds bounds, Vector2 direction, float step) => Physics2D.BoxCast(
        bounds.center, (Vector2)bounds.size - Vector2.one * (Inset * 2f), 0f,
        direction, solid, hits, step + Inset + Gap);

#if UNITY_EDITOR
    void Update()
    {
        if (!Application.isPlaying && wallTile && size != painted) Rebuild();
    }
#endif

    /// <summary>크기에 맞춰 벽 그림과 충돌 범위를 다시 만듦.</summary>
    [ContextMenu("벽 다시 그리기")]
    public void Rebuild()
    {
        size = Vector2Int.Max(size, Vector2Int.one);

        var map = GetComponent<Tilemap>();
        map.ClearAllTiles();
        foreach (var cell in new RectInt(Vector2Int.zero, size).allPositionsWithin)
            map.SetTile((Vector3Int)cell, wallTile);
        map.CompressBounds();

        var area = GetComponent<BoxCollider2D>();
        area.size = size;
        area.offset = (Vector2)size * 0.5f;
        painted = size;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.EditorUtility.SetDirty(map);
            UnityEditor.EditorUtility.SetDirty(area);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}
