// u0.16.2 몸통 프레임 처리 (엔진 비의존): 한 벌(같은 캐릭터의 모든 방향·상태) 안에서 같은 배율·같은 발 기준선으로 자르고, 몸 기준점을 잰다.
//   ProcessSet: 프레임마다 (번짐 지우기) → 여백 자르기 → 공통 배율 k로 줄이기 → 피벗 = 발 기준점(anchor)
//   Measure:   top(머리·모자 윗변) · foot(발 기준점) · chest(발에서 키의 45%) · sideL·sideR(가슴 높이 좌우 가장자리, 빨강 제외)
//              face(눈·입: 큰 외곽선과 떨어진 작은 검은 덩어리 모음) · scarfTip(빨강 픽셀 중 몸 가운데에서 가장 먼 점)
// 좌표 = 결과 그림 px (왼쪽 위 0,0, y 아래 +).
using System;
using System.Collections.Generic;

namespace Game.Art
{
    public sealed class FrameIn { public Img Image; public double AnchorX, AnchorY; public string Name; }

    public sealed class BodyAnchors
    {
        public double TopY, FootX, FootY, ChestY, SideL, SideR;
        public double[] Face;      // x, y, w, h (없으면 null)
        public double[] ScarfTip;  // x, y (없으면 null)
        public int RedPixels;
    }

    public static class BodyFrames
    {
        /// <summary>보이는 키(px): 가장 위 불투명 줄 ~ 발 기준점</summary>
        public static double VisibleHeight(Img img, double anchorY)
        {
            var b = CartoonSheet.OpaqueBounds(img); if (!b.HasValue) return 0;
            return anchorY - b.Value.Y;
        }

        /// <summary>한 벌 처리. k = 공통 배율(결과 px / 원본 px). 반환 순서 = 입력 순서 (빈 칸은 Empty)</summary>
        public static List<CellOut> ProcessSet(IList<FrameIn> frames, double k, int pad = 2, bool cleanHalo = true)
        {
            var o = new List<CellOut>();
            foreach (var f in frames)
            {
                var src = cleanHalo ? f.Image.Copy() : f.Image;
                if (cleanHalo) CartoonSheet.CleanHalo(src);
                var b = CartoonSheet.OpaqueBounds(src);
                if (!b.HasValue) { o.Add(new CellOut { Empty = true }); continue; }
                var r = b.Value;
                var crop = CartoonSheet.Crop(src, new IRect(r.X - pad, r.Y - pad, r.W + pad * 2, r.H + pad * 2));
                int ow = Math.Max(1, (int)Math.Round(crop.W * k)), oh = Math.Max(1, (int)Math.Round(crop.H * k));
                var img = CartoonSheet.Resize(crop, ow, oh);
                // 피벗 = 발 기준점 (자른 그림 안 비율). 크기를 반올림해도 비율은 그대로라 발 기준선 오차 < 1px
                double px = (f.AnchorX - (r.X - pad)) / crop.W, py = (f.AnchorY - (r.Y - pad)) / crop.H;
                o.Add(new CellOut { Image = img, PivotX = px, PivotY = py, Src = r });
            }
            return o;
        }

        static bool Red(Img s, int i) { var p = i * 4; return s.Px[p + 3] > 128 && s.Px[p] > 150 && s.Px[p + 1] < 110 && s.Px[p + 2] < 110 && s.Px[p] - s.Px[p + 1] > 70; }
        static bool Dark(Img s, int i) => CartoonSheet.IsLine(s, i);

        /// <summary>몸 기준점 재기 (결과 그림 + 피벗 비율). face는 detectFace일 때만(앞·옆 방향)</summary>
        public static BodyAnchors Measure(Img s, double pivotX, double pivotY, bool detectFace)
        {
            var a = new BodyAnchors { FootX = pivotX * s.W, FootY = pivotY * s.H };
            var b = CartoonSheet.OpaqueBounds(s);
            a.TopY = b.HasValue ? b.Value.Y : 0;
            var H = Math.Max(1, a.FootY - a.TopY);
            a.ChestY = a.FootY - H * 0.45;
            // 가슴 높이 좌우 가장자리 (빨강 머플러 제외)
            int cy = Clamp((int)Math.Round(a.ChestY), 0, s.H - 1); int l = -1, rr = -1;
            for (int x = 0; x < s.W; x++) { var i = cy * s.W + x; if (s.Px[i * 4 + 3] > 128 && !Red(s, i)) { if (l < 0) l = x; rr = x; } }
            a.SideL = l < 0 ? a.FootX - H * 0.3 : l; a.SideR = rr < 0 ? a.FootX + H * 0.3 : rr + 1;
            // 빨강 (머플러)
            double best = -1; int n = 0;
            for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++)
            {
                var i = y * s.W + x; if (!Red(s, i)) continue; n++;
                var d = Math.Abs(x - a.FootX) + 0.25 * Math.Abs(y - a.ChestY);
                if (d > best) { best = d; a.ScarfTip = new double[] { x, y }; }
            }
            a.RedPixels = n; if (n < 30) a.ScarfTip = null;
            if (detectFace) a.Face = Face(s, a);
            return a;
        }

        /// <summary>눈·입: 펜 선 연결 요소 중 가장 큰 것(외곽선)을 빼고, 몸 위쪽 가운데의 작은 덩어리들을 모은 사각형 (20% 넓혀서)</summary>
        static double[] Face(Img s, BodyAnchors a)
        {
            int w = s.W, h = s.H; var lab = new int[w * h]; var comps = new List<(int area, int x0, int y0, int x1, int y1, bool red)>();
            var st = new Stack<int>();
            for (int i = 0; i < w * h; i++)
            {
                if (lab[i] != 0 || !Dark(s, i)) continue;
                var id = comps.Count + 1; lab[i] = id; st.Push(i);
                int area = 0, x0 = w, y0 = h, x1 = -1, y1 = -1; bool red = false;
                while (st.Count > 0)
                {
                    var c = st.Pop(); area++; int cx = c % w, cy = c / w;
                    if (cx < x0) x0 = cx; if (cx > x1) x1 = cx; if (cy < y0) y0 = cy; if (cy > y1) y1 = cy;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        var j = ny * w + nx;
                        if (Red(s, j)) red = true;
                        if (lab[j] == 0 && Dark(s, j)) { lab[j] = id; st.Push(j); }
                    }
                }
                comps.Add((area, x0, y0, x1, y1, red));
            }
            if (comps.Count == 0) return null;
            int big = 0; for (int i = 1; i < comps.Count; i++) if (comps[i].area > comps[big].area) big = i;
            double H = a.FootY - a.TopY, total = (double)w * h;
            double fx0 = double.MaxValue, fy0 = double.MaxValue, fx1 = -1, fy1 = -1; int found = 0;
            for (int i = 0; i < comps.Count; i++)
            {
                if (i == big) continue; var c = comps[i];
                if (c.red || c.area < total * 0.0004 || c.area > total * 0.03) continue;
                double mx = (c.x0 + c.x1) / 2.0, my = (c.y0 + c.y1) / 2.0;
                if (my < a.TopY + H * 0.15 || my > a.TopY + H * 0.52) continue;   // 눈·입 띠 (배 아래 아이콘·나침반 제외)
                if (c.y1 - c.y0 > H * 0.14) continue;
                if (Math.Abs(mx - (a.SideL + a.SideR) / 2) > (a.SideR - a.SideL) * 0.42) continue;
                if (c.x1 - c.x0 > (a.SideR - a.SideL) * 0.6) continue;   // 모자 챙 같은 긴 선
                fx0 = Math.Min(fx0, c.x0); fy0 = Math.Min(fy0, c.y0); fx1 = Math.Max(fx1, c.x1 + 1); fy1 = Math.Max(fy1, c.y1 + 1); found++;
            }
            if (found < 2) return null;
            double fw = fx1 - fx0, fh = fy1 - fy0, ex = fw * 0.1, ey = fh * 0.08;
            if (fh > H * 0.3 || fw > (a.SideR - a.SideL) * 0.95) return null;   // 너무 크면 잘못 잡은 것 → 게임이 같은 방향 대기 프레임 얼굴을 빌린다
            return new[] { fx0 - ex, fy0 - ey, fw + ex * 2, fh + ey * 2 };
        }
        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        // ---------------- 걷기·대기 프레임 고르기 (엔진 비의존 — 테스트) ----------------
        /// <summary>걷기 프레임 목록: 걷기 전용 시트가 있으면 0…N−1 전부, 기본 시트(0 = 대기)면 1…N−1</summary>
        public static int[] WalkCycle(int n, bool separateSheet)
        {
            if (n <= 0) return new int[0];
            if (separateSheet) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = i; return a; }
            if (n == 1) return new[] { 0 };
            var o = new int[n - 1]; for (int i = 1; i < n; i++) o[i - 1] = i; return o;
        }
        /// <summary>이동 거리(px) → 걷기 순환 안의 위치 (CartoonStridePx마다 한 칸)</summary>
        public static int WalkIndex(double distancePx, double stridePx, int cycleLen) => cycleLen <= 0 ? 0 : (int)Math.Floor(distancePx / Math.Max(1e-3, stridePx)) % cycleLen;
        /// <summary>발소리 프레임 기본값: 걷기 칸 수의 절반 간격 2개 (0, N/2)</summary>
        public static int[] DefaultStepFrames(int cycleLen) => cycleLen < 2 ? new[] { 0 } : new[] { 0, cycleLen / 2 };
        /// <summary>양발이 붙은 프레임 = 발소리 프레임 사이 가운데</summary>
        public static int[] TogetherFrames(int cycleLen, int[] steps)
        {
            if (cycleLen < 2 || steps == null || steps.Length == 0) return new[] { 0 };
            var o = new List<int>();
            for (int i = 0; i < steps.Length; i++) { int a = steps[i], b = i + 1 < steps.Length ? steps[i + 1] : steps[0] + cycleLen; o.Add(((a + b) / 2) % cycleLen); }
            return o.ToArray();
        }
        /// <summary>순환 안에서 가장 가까운 양발 붙은 프레임</summary>
        public static int NearestTogether(int idx, int cycleLen, int[] together)
        {
            int best = idx, bd = int.MaxValue;
            foreach (var t in together) { var d = Math.Abs(t - idx); d = Math.Min(d, cycleLen - d); if (d < bd) { bd = d; best = t; } }
            return best;
        }
        /// <summary>공격 진행(0~1) → 프레임: hit 프레임이 impact(0~1)에 오게 두 구간으로 나눈다</summary>
        public static int AttackFrame(double progress, double impact, int n, int hit)
        {
            if (n <= 1) return 0; hit = Clamp(hit, 0, n - 1); impact = Math.Max(0.01, Math.Min(0.99, impact)); progress = Math.Max(0, Math.Min(1, progress));
            double f = progress < impact ? progress / impact * hit : hit + (progress - impact) / (1 - impact) * (n - 1 - hit);
            return Clamp((int)Math.Floor(f + 1e-9), 0, n - 1);
        }
    }
}
