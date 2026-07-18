// IsoGridUtil.cs
//
// Same isometric projection formula used in farm_shop_prototype.html:
//   x = (col - row) * tileWidth/2
//   y = (col + row) * tileHeight/2
//
// Farm plots use columns 0-2 (see GameState.MaxPlots / 3 = up to 3 rows).
// Pasture/bakery/creamery/shop sit in an extra "building column" (col 3),
// exactly like in the web version.
//
// TileW/TileH here are Unity world units, not pixels — tune them to whatever
// looks right for your sprites. The 2:1 ratio (TileW = 2 * TileH) is what
// gives the classic diamond-tile isometric look; keep that ratio even if you
// change the absolute size.

using UnityEngine;

public static class IsoGridUtil {
    public const int IsoCols = 3;
    public const int BuildingCol = 3;

    public const float TileW = 2f;
    public const float TileH = 1f;

    public static Vector2 CenterForColRow(int col, int row) {
        float x = (col - row) * (TileW / 2f);
        // Negative so higher (col+row) tiles sit lower on screen — matches
        // the web version where cy grows downward with (col+row).
        float y = -(col + row) * (TileH / 2f);
        return new Vector2(x, y);
    }

    public static Vector2 CenterForPlotIndex(int idx) {
        int col = idx % IsoCols;
        int row = idx / IsoCols;
        return CenterForColRow(col, row);
    }

    // Building slots, matching the web prototype's layout:
    //   row 0 = pasture, row 1 = bakery, row 2 = creamery, row 3 = shop
    public static Vector2 PastureCenter() { return CenterForColRow(BuildingCol, 0); }
    public static Vector2 BakeryCenter() { return CenterForColRow(BuildingCol, 1); }
    public static Vector2 CreameryCenter() { return CenterForColRow(BuildingCol, 2); }
    public static Vector2 ShopCenter() { return CenterForColRow(BuildingCol, 3); }
}
