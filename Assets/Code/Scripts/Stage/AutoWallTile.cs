using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 주변 8칸을 보고 알맞은 테두리 그림을 스스로 고르는 벽 타일.
/// </summary>
[CreateAssetMenu(menuName = "CURTAIN CALL/Auto Wall Tile")]
public class AutoWallTile : TileBase
{
    const int N = 1, E = 2, S = 4, W = 8, NE = 16, SE = 32, SW = 64, NW = 128;

    [Tooltip("벽 모양 47개. Masks 순서와 같아야 함.")]
    public Sprite[] sprites;

    static List<int> masks;

    /// <summary>서로 다른 벽 모양 47개의 번호 (작은 수부터).</summary>
    public static IReadOnlyList<int> Masks
    {
        get
        {
            if (masks != null) return masks;
            masks = new List<int>();
            for (int m = 0; m < 256; m++)
                if (Simplify(m) == m) masks.Add(m);
            return masks;
        }
    }

    // 대각선 칸은 양옆이 모두 벽일 때만 모양에 영향을 줌
    static int Simplify(int m)
    {
        if ((m & N) == 0 || (m & E) == 0) m &= ~NE;
        if ((m & S) == 0 || (m & E) == 0) m &= ~SE;
        if ((m & S) == 0 || (m & W) == 0) m &= ~SW;
        if ((m & N) == 0 || (m & W) == 0) m &= ~NW;
        return m;
    }

    public override void RefreshTile(Vector3Int position, ITilemap tilemap)
    {
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                tilemap.RefreshTile(position + new Vector3Int(x, y, 0));
    }

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        int Bit(int x, int y, int bit) =>
            tilemap.GetTile(position + new Vector3Int(x, y, 0)) == this ? bit : 0;

        int mask = Simplify(Bit(0, 1, N) | Bit(1, 0, E) | Bit(0, -1, S) | Bit(-1, 0, W)
                          | Bit(1, 1, NE) | Bit(1, -1, SE) | Bit(-1, -1, SW) | Bit(-1, 1, NW));
        int index = ((List<int>)Masks).BinarySearch(mask);

        tileData.sprite = sprites != null && index < sprites.Length ? sprites[index] : null;
        tileData.color = Color.white;
        tileData.transform = Matrix4x4.identity;
        tileData.flags = TileFlags.LockAll;
        tileData.colliderType = Tile.ColliderType.Grid;
    }
}
