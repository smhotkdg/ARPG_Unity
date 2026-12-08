// 좌표 변환은 여기 한 곳에서만 한다.
// 웹 화면 좌표(px, y 아래로 +) = Iso.TileToScreen(tx, ty) → Unity 월드(유닛, y 위로 +) = (px/64, −py/64).
// 그리는 순서: 웹 depthOf(tx, ty, bias) → SortingGroup/SpriteRenderer.sortingOrder = round(depth × 8).
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    public static class Coords
    {
        public const float PPU = 64f;
        public const int FLOOR_ORDER = -32000;
        public static Vector3 Screen(double sx, double sy) => new Vector3((float)(sx / PPU), (float)(-sy / PPU), 0);
        public static Vector3 Tile(double tx, double ty) { Iso.TileToScreen(tx, ty, out var sx, out var sy); return Screen(sx, sy); }
        /// <summary>Unity 월드 → 웹 화면 px</summary>
        public static Vec ToScreen(Vector3 w) => new Vec(w.x * PPU, -w.y * PPU);
        public static int Order(double depth) => Mathf.Clamp((int)System.Math.Round(depth * 8), -31000, 32000);
        public static int OrderAt(double tx, double ty, double bias = 0) => Order(Iso.DepthOf(tx, ty, bias));
        /// <summary>웹 px 단위 크기 → 유닛</summary>
        public static float U(double px) => (float)(px / PPU);
        public static Color Col(uint c, float a = 1) => new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, a);
        public static Color Css(string css, float a = 1) => Col(Game.Art.ColorUtil.Hex(css), a);
    }
}
