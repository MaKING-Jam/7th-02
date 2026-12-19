// CURTAIN CALL - 스테이지 CSV → 크기, 위치를 바꿀 수 있는 벽 오브젝트
// 사용: 씬을 열고 메뉴 Tools > CURTAIN CALL > Stage Builder
// CSV 형식 (Assets/Level/Maps/*.csv): x,y,kind,...   kind = wall | floor | start | exit, y는 아래가 0
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public class StageTilemapBuilder : EditorWindow
{
    const string WallTilePath = "Assets/Level/Tiles/AutoWall.asset";
    const string FloorTilePath = "Assets/Level/Tiles/floor_floor_night_32x32.asset";

    TextAsset csv;

    [MenuItem("Tools/CURTAIN CALL/Stage Builder")]
    static void Open() => GetWindow<StageTilemapBuilder>("Stage Builder");

    void OnGUI()
    {
        csv = (TextAsset)EditorGUILayout.ObjectField("Stage CSV", csv, typeof(TextAsset), false);
        EditorGUILayout.HelpBox("지금 열린 씬의 Grid/Walls에 벽 오브젝트를 만듭니다. 이미 있는 벽 오브젝트는 새로 바뀝니다.", MessageType.Info);
        using (new EditorGUI.DisabledScope(!csv))
            if (GUILayout.Button("스테이지 만들기", GUILayout.Height(32)) &&
                EditorUtility.DisplayDialog("Stage Builder", "지금 씬의 벽을 CSV 내용으로 바꿀까요?", "만들기", "취소"))
                Build(csv);
    }

    public static void Build(TextAsset csv)
    {
        var wallTile = AssetDatabase.LoadAssetAtPath<TileBase>(WallTilePath);
        var floorTile = AssetDatabase.LoadAssetAtPath<TileBase>(FloorTilePath);
        if (!wallTile || !floorTile)
        {
            Debug.LogError($"[StageBuilder] 타일이 없음: {WallTilePath}, {FloorTilePath}");
            return;
        }

        var wallCells = new HashSet<Vector2Int>();
        var markers = new List<(string kind, Vector2Int cell)>();
        var lines = csv.text.Split('\n');
        for (int i = 1; i < lines.Length; i++)
        {
            var c = lines[i].Trim().Split(',');
            if (c.Length < 3) continue;
            var cell = new Vector2Int(int.Parse(c[0]), int.Parse(c[1]));
            if (c[2] == "wall") wallCells.Add(cell);
            else if (c[2] == "start" || c[2] == "exit") markers.Add((c[2], cell));
        }

        var grid = FindFirstObjectByType<Grid>();
        if (!grid) grid = new GameObject("Grid", typeof(Grid)).GetComponent<Grid>();
        var floorMap = GetMap(grid, "Floor", -10);
        var wallMap = GetMap(grid, "Walls", 1);

        var go = wallMap.gameObject;
        GetOrAdd<Rigidbody2D>(go).bodyType = RigidbodyType2D.Static;
        var tileCollider = GetOrAdd<TilemapCollider2D>(go);
        GetOrAdd<CompositeCollider2D>(go).geometryType = CompositeCollider2D.GeometryType.Polygons;
        tileCollider.usedByComposite = true;

        foreach (var old in go.GetComponentsInChildren<StageWall>(true)) DestroyImmediate(old.gameObject);
        int number = 1;
        foreach (var rect in SplitToRects(wallCells))
        {
            var wall = new GameObject($"Wall_{number++:00}").AddComponent<StageWall>();
            wall.transform.SetParent(go.transform, false);
            wall.Set(rect);
        }

        var stage = GetOrAdd<StageWalls>(go);
        stage.Setup(wallTile, floorMap, floorTile);
        stage.Rebuild();

        // 시작, 출구 위치 표시. 이미 있으면 그대로 둠
        string rootName = "StageMarkers_" + csv.name;
        if (!GameObject.Find(rootName))
        {
            var root = new GameObject(rootName).transform;
            foreach (var (kind, cell) in markers)
            {
                var marker = new GameObject((kind == "start" ? "PlayerStart" : "Exit") + $"_{cell.x}_{cell.y}").transform;
                marker.SetParent(root);
                marker.position = wallMap.GetCellCenterWorld((Vector3Int)cell);
            }
        }

        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log($"[StageBuilder] {csv.name}: 벽 오브젝트 {number - 1}개 (벽 {wallCells.Count}칸)");
    }

    static Tilemap GetMap(Grid grid, string name, int order)
    {
        var child = grid.transform.Find(name);
        if (child) return child.GetComponent<Tilemap>();

        var map = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer)).GetComponent<Tilemap>();
        map.transform.SetParent(grid.transform, false);
        var tilemapRenderer = map.GetComponent<TilemapRenderer>();
        tilemapRenderer.sortingOrder = order;
        tilemapRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        return map;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component =>
        go.TryGetComponent(out T component) ? component : go.AddComponent<T>();

    /// <summary>벽 칸들을 사각형으로 나눔. 큰 사각형부터 고르고, 서로 겹쳐도 됨.</summary>
    static List<RectInt> SplitToRects(HashSet<Vector2Int> cells)
    {
        var left = new HashSet<Vector2Int>(cells);
        var result = new List<RectInt>();
        while (left.Count > 0)
        {
            RectInt best = default;
            int bestNew = 0;
            foreach (var origin in cells)
            {
                int maxWidth = int.MaxValue;
                for (int h = 1; cells.Contains(origin + new Vector2Int(0, h - 1)); h++)
                {
                    int w = 0;
                    while (w < maxWidth && cells.Contains(origin + new Vector2Int(w, h - 1))) w++;
                    maxWidth = w;

                    var rect = new RectInt(origin, new Vector2Int(w, h));
                    int added = 0;
                    foreach (var cell in rect.allPositionsWithin) if (left.Contains(cell)) added++;
                    // 새로 덮는 칸이 같으면 겹침이 적은 작은 쪽을 고름
                    if (added > bestNew || added == bestNew && added > 0 && Area(rect) < Area(best))
                    {
                        best = rect;
                        bestNew = added;
                    }
                }
            }
            result.Add(best);
            foreach (var cell in best.allPositionsWithin) left.Remove(cell);
        }
        return result;
    }

    static int Area(RectInt rect) => rect.width * rect.height;
}
