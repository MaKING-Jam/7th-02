using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 자식 StageWall들을 모아 벽 Tilemap을 그림. 벽을 바꾸거나 복제하거나 지우면 자동으로 다시 그림.
/// 이 Tilemap에 직접 칠한 벽은 다시 그릴 때 지워지므로, 벽은 StageWall 오브젝트로 추가할 것.
/// </summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Tilemap))]
public class StageWalls : MonoBehaviour
{
    [SerializeField] TileBase wallTile;
    [Header("바닥 (벽 전체를 둘러싼 범위의 빈칸을 자동으로 채움)")]
    [SerializeField] Tilemap floorMap;
    [SerializeField] TileBase floorTile;

    // 마지막으로 그린 벽 상태. 씬을 열 때마다 다시 그리지 않도록 저장
    [SerializeField, HideInInspector] List<RectInt> painted = new List<RectInt>();

    readonly List<StageWall> walls = new List<StageWall>();
    readonly List<RectInt> rects = new List<RectInt>();

    public void Setup(TileBase wall, Tilemap floor, TileBase floorTileAsset)
    {
        wallTile = wall;
        floorMap = floor;
        floorTile = floorTileAsset;
    }

#if UNITY_EDITOR
    void Update()
    {
        if (!wallTile) return;
        Collect();
        if (!Same(rects, painted)) Paint();
    }
#endif

    [ContextMenu("벽 다시 그리기")]
    public void Rebuild()
    {
        Collect();
        Paint();
    }

    void Collect()
    {
        GetComponentsInChildren(false, walls);
        rects.Clear();
        foreach (var wall in walls)
        {
            if (!wall.enabled) continue;
            wall.Sync();
            rects.Add(wall.Rect);
        }
    }

    static bool Same(List<RectInt> a, List<RectInt> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (!a[i].Equals(b[i])) return false;
        return true;
    }

    void Paint()
    {
        var map = GetComponent<Tilemap>();
        map.ClearAllTiles();
        foreach (var rect in rects)
            foreach (var cell in rect.allPositionsWithin)
                map.SetTile((Vector3Int)cell, wallTile);
        map.CompressBounds();

        PaintFloor();

        // 벽 충돌 모양을 바로 계산. 안 하면 빈 모양으로 씬에 저장되어 벽을 통과하게 됨
        if (TryGetComponent(out TilemapCollider2D tileCollider)) tileCollider.ProcessTilemapChanges();
        if (TryGetComponent(out CompositeCollider2D composite)) composite.GenerateGeometry();

        painted.Clear();
        painted.AddRange(rects);

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.EditorUtility.SetDirty(map);
            if (floorMap) UnityEditor.EditorUtility.SetDirty(floorMap);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    void PaintFloor()
    {
        if (!floorMap || !floorTile || rects.Count == 0) return;

        Vector2Int min = rects[0].min, max = rects[0].max;
        foreach (var rect in rects)
        {
            min = Vector2Int.Min(min, rect.min);
            max = Vector2Int.Max(max, rect.max);
        }
        var area = new RectInt(min, max - min);

        // 범위 밖의 자동 바닥만 지움. 다른 바닥 타일은 건드리지 않음
        foreach (var cell in floorMap.cellBounds.allPositionsWithin)
            if (!area.Contains((Vector2Int)cell) && floorMap.GetTile(cell) == floorTile)
                floorMap.SetTile(cell, null);
        foreach (var cell in area.allPositionsWithin)
            if (!floorMap.HasTile((Vector3Int)cell))
                floorMap.SetTile((Vector3Int)cell, floorTile);
        floorMap.CompressBounds();
    }
}
