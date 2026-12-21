// u0.19.2 플레이 점검 C5: 지금 떠 있는 적 경고(원·줄) 영역. 플레이어가 그 안에 서 있으면 플레이어를 경고 위에 그린다.
// 경고는 "항상 내 이펙트 위"라 빗금이 겹치면 캐릭터가 사라졌다. 화면 전용(판정은 Sim 그대로), 매 프레임 할당 없음.
using System.Collections.Generic;

namespace Game.Runtime
{
    public sealed class WarnZones
    {
        struct Zone { public bool Line; public int Key; public double X, Y, X2, Y2, R, Until; }
        readonly List<Zone> zones = new List<Zone>();
        public int Count => zones.Count;

        /// <summary>원 경고: 중심·반지름(타일), until = 사라지는 시각(초, FxView 시계)</summary>
        public void Circle(double x, double y, double r, double until) => zones.Add(new Zone { X = x, Y = y, R = r, Until = until });

        /// <summary>줄 경고: 두 끝·폭(타일). key가 있으면 같은 key의 이전 줄을 바꾼다. until이 무한이면 Clear(key)까지</summary>
        public void Line(int key, double ax, double ay, double bx, double by, double width, double until)
        {
            if (key != 0) Clear(key);
            zones.Add(new Zone { Line = true, Key = key, X = ax, Y = ay, X2 = bx, Y2 = by, R = width / 2, Until = until });
        }

        public void Clear(int key) { for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].Key == key) zones.RemoveAt(i); }
        public void ClearAll() => zones.Clear();

        /// <summary>시간이 지난 경고를 뺀다</summary>
        public void Tick(double now) { for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].Until <= now) zones.RemoveAt(i); }

        /// <summary>(x, y)가 어느 경고 안에 있는가. pad = 몸 반폭만큼 넓혀 본다(타일)</summary>
        public bool Contains(double x, double y, double pad)
        {
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i]; var r = z.R + pad;
                double dx, dy;
                if (!z.Line) { dx = x - z.X; dy = y - z.Y; }
                else
                {
                    double vx = z.X2 - z.X, vy = z.Y2 - z.Y, l2 = vx * vx + vy * vy;
                    var t = l2 <= 0 ? 0 : ((x - z.X) * vx + (y - z.Y) * vy) / l2;
                    if (t < 0) t = 0; else if (t > 1) t = 1;
                    dx = x - (z.X + vx * t); dy = y - (z.Y + vy * t);
                }
                if (dx * dx + dy * dy <= r * r) return true;
            }
            return false;
        }
    }
}
