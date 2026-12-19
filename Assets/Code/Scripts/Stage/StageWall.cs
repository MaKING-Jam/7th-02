using UnityEngine;

/// <summary>
/// 벽 하나. Inspector에서 위치와 크기를 칸 단위로 바꾸면 부모의 StageWalls가 다시 그림.
/// Scene 화면에서 이동 도구로 옮겨도 됨.
/// </summary>
[ExecuteAlways, DisallowMultipleComponent]
public class StageWall : MonoBehaviour
{
    [Tooltip("왼쪽 아래 칸의 좌표.")]
    public Vector2Int position;
    [Tooltip("가로, 세로 칸 수.")]
    public Vector2Int size = Vector2Int.one;

    // 마지막으로 Transform과 맞춘 값. 어느 쪽이 바뀌었는지 구분하는 데 사용
    [SerializeField, HideInInspector] Vector2Int syncedPosition;
    [SerializeField, HideInInspector] Vector2Int syncedSize;

    public RectInt Rect => new RectInt(position, size);

    Vector3 Center => new Vector3(position.x + size.x * 0.5f, position.y + size.y * 0.5f, 0f);

    public void Set(RectInt rect)
    {
        position = rect.position;
        size = rect.size;
        Sync();
    }

    /// <summary>위치, 크기 값과 Transform을 서로 맞춤.</summary>
    public void Sync()
    {
        size = Vector2Int.Max(size, Vector2Int.one);

        bool fieldsChanged = position != syncedPosition || size != syncedSize;
        if (!fieldsChanged)
        {
            Vector3 local = transform.localPosition;
            Vector3 scale = transform.localScale;

            // Transform의 Scale을 바꾸면 벽 크기로 바꿔 줌 (드래그 중에는 기다림)
            if (scale != Vector3.one && !IsDragging)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    UnityEditor.Undo.RecordObjects(new Object[] { this, transform }, "Resize Wall");
#endif
                size = Vector2Int.Max(Vector2Int.one, Vector2Int.RoundToInt(
                    new Vector2(size.x * Mathf.Abs(scale.x), size.y * Mathf.Abs(scale.y))));
            }

            if (local != Center)
                position = new Vector2Int(Mathf.RoundToInt(local.x - size.x * 0.5f),
                                          Mathf.RoundToInt(local.y - size.y * 0.5f));
        }

        syncedPosition = position;
        syncedSize = size;

        if (IsDragging && !fieldsChanged) return;
        if (transform.localPosition != Center) transform.localPosition = Center;
        if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;
        if (transform.localRotation != Quaternion.identity) transform.localRotation = Quaternion.identity;
    }

    static bool IsDragging
    {
        get
        {
#if UNITY_EDITOR
            return GUIUtility.hotControl != 0;
#else
            return false;
#endif
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        // 투명한 상자를 그려서 Scene 화면에서 벽을 클릭해 고를 수 있게 함
        Gizmos.matrix = transform.parent ? transform.parent.localToWorldMatrix : Matrix4x4.identity;
        Gizmos.color = Color.clear;
        Gizmos.DrawCube(Center, new Vector3(size.x, size.y, 0.01f));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.parent ? transform.parent.localToWorldMatrix : Matrix4x4.identity;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(Center, new Vector3(size.x, size.y, 0f));
    }
#endif
}
