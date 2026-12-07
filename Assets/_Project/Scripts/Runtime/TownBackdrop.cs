// web TownScene.drawBackdrop: 베이스캠프 배경 — 모래 바닥 광장 + 모닥불 + 원정대원 + 천막 + 석관·항아리 + 포탈 (UI 뒤에 보인다)
using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    public class TownBackdrop : MonoBehaviour
    {
        const double CX = 640, CY = 165;
        SpriteRenderer glow, flame, portal;

        public static TownBackdrop Create(Transform parent)
        {
            var go = new GameObject("TownBackdrop"); go.transform.SetParent(parent, false);
            var b = go.AddComponent<TownBackdrop>(); b.Build(); return b;
        }
        SpriteRenderer Img(Sprite sp, double sx, double sy, int order, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingOrder = order;
            go.transform.position = Coords.Screen(sx, sy);
            return sr;
        }
        static Vec T(double x, double y) { var p = Iso.TileToScreen(x, y); return new Vec(CX + p.X, CY + p.Y); }

        void Build()
        {
            ArtLib.EnsureBiome(1);   // 사막 베이스캠프: 지하 1층 바이옴 바닥
            const int R = 7;
            for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++)
            {
                if (Math.Abs(x) + Math.Abs(y) > R + 3) continue;
                var p = T(x, y);
                var sr = Img(ArtLib.Code($"floor_b0_{(((x * 7 + y * 3) % 4) + 4) % 4}"), p.X, p.Y, -31000, "floor");
                sr.color = new Color(1, 1, 1, Mathf.Max(0.15f, 1 - (Math.Abs(x) + Math.Abs(y)) / (float)(R + 4)));
            }
            var f = T(1, 1);
            glow = Img(ArtLib.Code("disc"), f.X, f.Y, Coords.Order(-5000), "glow"); glow.color = Coords.Col(0xff8a2a, 0.35f); glow.transform.localScale = Vector3.one * 2.4f;
            flame = Img(ArtLib.Code("spark"), f.X, f.Y - 8, Coords.OrderAt(1, 1), "flame"); flame.color = Coords.Col(0xffa040); flame.transform.localScale = new Vector3(2.2f, 3, 1);
            var h = T(-0.5, 0.6);
            Img(ArtLib.Code("shadow"), h.X, h.Y, Coords.OrderAt(-0.5, 0.6, -1), "shadow");
            var hero = ArtLib.Chibi("idle_se_0") ?? ArtLib.Code("warrior");
            Img(hero, h.X, h.Y, Coords.OrderAt(-0.5, 0.6), "hero").transform.localScale = Vector3.one * 1.5f;
            var g = T(-4, 1); Img(ArtLib.Code("decor_jar"), g.X, g.Y, Coords.OrderAt(-4, 1), "jar");
            var g2 = T(3, -3); Img(ArtLib.Code("decor_sarcophagus"), g2.X, g2.Y, Coords.OrderAt(3, -3), "sarcophagus");
            // 원정대 천막 (삼각형 두 개)
            var tp = T(-5, 3);
            var tent = new Gfx(transform, "tent", Coords.OrderAt(-5, 3));
            tent.FillTriangle(tp.X - 46, tp.Y, tp.X + 46, tp.Y, tp.X, tp.Y - 56, 0xb8a070, 1);
            tent.FillTriangle(tp.X - 12, tp.Y, tp.X + 12, tp.Y, tp.X, tp.Y - 30, 0x8a7450, 1);
            tent.Apply();
            var pt = T(3, 2); portal = Img(ArtLib.Code("portal"), pt.X, pt.Y, Coords.OrderAt(3, 2), "portal");
        }

        void Update()
        {
            var t = Time.time;
            // 모닥불: 400ms 왕복 깜빡임, 불꽃 180ms 늘어남 · 포탈 900ms 숨쉬기 (web tweens)
            var a = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI / 0.4f);
            glow.color = Coords.Col(0xff8a2a, Mathf.Lerp(0.22f, 0.35f, a)); glow.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 2.4f, a);
            var b = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI / 0.18f);
            flame.transform.localScale = new Vector3(2.2f, Mathf.Lerp(3, 3.6f, b), 1); flame.color = Coords.Col(0xffa040, Mathf.Lerp(1, 0.8f, b));
            portal.color = new Color(1, 1, 1, Mathf.Lerp(0.7f, 1, 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI / 0.9f)));
        }

        /// <summary>카메라를 배경 가운데(웹 centerOn(640, 360))에 둔다</summary>
        public static void CenterCamera(CameraRig rig)
        {
            var p = Coords.Screen(640, 360); p.z = -10; rig.Snap(); rig.transform.position = p;
        }
    }
}
