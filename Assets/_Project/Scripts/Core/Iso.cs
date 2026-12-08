// iso.ts — 아이소메트릭 2:1 마름모 좌표 변환. 월드 좌표는 "타일 단위 실수"(tx, ty).
namespace Game.Core
{
    /// <summary>{ x, y } — JS 객체처럼 참조형 (같은 객체인지 비교하는 곳이 있다)</summary>
    public class Vec
    {
        public double X;
        public double Y;
        public Vec() { }
        public Vec(double x, double y) { X = x; Y = y; }
        public Vec Copy() => new Vec(X, Y);
        public override string ToString() => $"({JsFmt.Num(X)}, {JsFmt.Num(Y)})";
    }

    public static class Iso
    {
        public const double TILE_W = 64;
        public const double TILE_H = 32;

        /// <summary>타일 좌표(실수 허용) → 화면(월드 픽셀) 좌표. 타일 (0,0)의 중심이 (0,0)</summary>
        public static Vec TileToScreen(double tx, double ty) => new Vec((tx - ty) * (TILE_W / 2), (tx + ty) * (TILE_H / 2));
        /// <summary>u0.13.0 같은 계산, Vec을 만들지 않는다 (매 프레임 쓰는 곳)</summary>
        public static void TileToScreen(double tx, double ty, out double sx, out double sy) { sx = (tx - ty) * (TILE_W / 2); sy = (tx + ty) * (TILE_H / 2); }

        /// <summary>화면(월드 픽셀) 좌표 → 타일 좌표(실수)</summary>
        public static Vec ScreenToTile(double sx, double sy)
        {
            var a = sx / (TILE_W / 2);
            var b = sy / (TILE_H / 2);
            return new Vec((a + b) / 2, (b - a) / 2);
        }

        /// <summary>화면 좌표 → 정수 타일 인덱스 (마름모 중심 기준 반올림)</summary>
        public static Vec ScreenToTileIndex(double sx, double sy)
        {
            var t = ScreenToTile(sx, sy);
            return new Vec(JsMath.Round(t.X), JsMath.Round(t.Y));
        }

        /// <summary>y 기준 깊이 정렬 값. 화면 y가 클수록 앞</summary>
        public static double DepthOf(double tx, double ty, double bias = 0) => (tx + ty) * (TILE_H / 2) + bias;

        public static double Dist(Vec a, Vec b) => JsMath.Hypot(a.X - b.X, a.Y - b.Y);
    }
}
