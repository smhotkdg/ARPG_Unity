// 아이템 아이콘 (Game.Art.Icons → Texture2D) + UI 요소: 그림 · 글자(석판 문양) · 각인 홈 · 잠금
using System.Collections.Generic;
using Game.Art;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public static class ItemIcons
    {
        public const int CELL = Icons.CELL;
        static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        public static Texture2D Texture(Item item)
        {
            var art = Icons.Of(item);
            if (tex.TryGetValue(art.Key, out var t) && t != null) return t;
            t = new Texture2D(art.Canvas.W, art.Canvas.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "icon_" + art.Key };
            t.LoadRawTextureData(art.Canvas.ToBytes(flipY: true)); t.Apply();
            tex[art.Key] = t;
            return t;
        }
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        /// <summary>바닥 아이템용 (1px = 웹 1px)</summary>
        public static Sprite Sprite(Item item)
        {
            var key = Icons.IconKey(item);
            if (sprites.TryGetValue(key, out var sp) && sp != null) return sp;
            var t = Texture(item);
            sp = UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), (float)Coords.PPU);
            sprites[key] = sp; return sp;
        }

        static readonly Dictionary<string, string> TIER_BORDER = new Dictionary<string, string> { ["lesser"] = "#d8b070", ["middle"] = "#40c8c0", ["greater"] = "#b080ff" };

        /// <summary>아이콘 요소 (px = 1칸 픽셀). 글자·각인 홈까지</summary>
        public static VisualElement Make(Item item, float px = CELL, bool sockets = true, Settings settings = null)
        {
            var (w, h) = Items.ItemSize(item);
            var art = Icons.Of(item);
            var root = new VisualElement { pickingMode = PickingMode.Ignore };
            root.style.width = w * px; root.style.height = h * px;
            var img = new Image { image = Texture(item), scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            img.style.position = Position.Absolute; img.style.left = 0; img.style.top = 0; img.style.right = 0; img.style.bottom = 0;
            root.Add(img);
            var k = px / CELL;
            foreach (var t in art.Texts)
            {
                var size = (float)t.Size * k;
                var l = new Label(t.Text) { pickingMode = PickingMode.Ignore };
                l.style.position = Position.Absolute; l.style.fontSize = size;
                l.style.color = new Color(t.Color.R, t.Color.G, t.Color.B, t.Color.A);
                if (t.Bold) l.style.unityFontStyleAndWeight = FontStyle.Bold;
                l.style.unityTextAlign = TextAnchor.MiddleCenter;
                l.style.width = size * 2; l.style.height = size * 1.3f;
                var y = t.Baseline == "middle" ? (float)t.Y * k - size * 0.65f : (float)t.Y * k - size * 1.05f;
                l.style.left = (float)t.X * k - size; l.style.top = y;
                l.style.paddingLeft = 0; l.style.paddingRight = 0; l.style.paddingTop = 0; l.style.paddingBottom = 0;
                if (t.Shadow != null) l.style.textShadow = new TextShadow { color = El.Css(t.Shadow), blurRadius = 6, offset = Vector2.zero };
                root.Add(l);
            }
            if (sockets && item is EquipItem e && e.Sockets > 0) root.Add(SocketLayer(e, px, settings));
            if (item.Locked == true) { var lb = El.Text("lock-badge", root, "🔒"); }
            return root;
        }

        /// <summary>web SocketOverlay.socketLayerHtml: 빈 홈 = 어두운 원, 채운 홈 = 석판 문양 + 등급색 테두리, 고대 주문 = 금색 선</summary>
        public static VisualElement SocketLayer(EquipItem item, float px, Settings settings)
        {
            var (w, h) = Items.ItemSize(item);
            var pos = SocketLayout.SocketPositions(w, h, item.Sockets); var d = (float)SocketLayout.SocketDiameter(w, h, item.Sockets) * px;
            var ov = El.Div("sock-ov" + (settings?.SocketDisplay == "hover" ? " only-hover" : "") + (item.Runeword != null ? " rw" : ""));
            ov.style.position = Position.Absolute; ov.style.left = 0; ov.style.top = 0; ov.style.right = 0; ov.style.bottom = 0;
            if (item.Runeword != null && pos.Count > 1)
            {
                var lines = new VisualElement { pickingMode = PickingMode.Ignore }; lines.style.position = Position.Absolute; lines.style.left = 0; lines.style.top = 0; lines.style.right = 0; lines.style.bottom = 0;
                lines.generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D; p.strokeColor = El.Css("#d4af37", 0.85f); p.lineWidth = 2;
                    p.BeginPath(); p.MoveTo(new Vector2((float)pos[0].X * px, (float)pos[0].Y * px));
                    for (int i = 1; i < pos.Count; i++) p.LineTo(new Vector2((float)pos[i].X * px, (float)pos[i].Y * px));
                    p.Stroke();
                };
                ov.Add(lines);
            }
            for (int i = 0; i < pos.Count; i++)
            {
                var hole = El.Text("sk-hole", ov, "");
                hole.name = "hole" + i;
                hole.style.left = (float)pos[i].X * px - d / 2; hole.style.top = (float)pos[i].Y * px - d / 2;
                hole.style.width = d; hole.style.height = d; hole.style.fontSize = Mathf.Max(7, d * 0.62f);
                hole.style.borderTopLeftRadius = hole.style.borderTopRightRadius = hole.style.borderBottomLeftRadius = hole.style.borderBottomRightRadius = d / 2;
                if (i < item.Socketed.Count)
                {
                    var rd = GameData.GetRune(item.Socketed[i]);
                    hole.AddToClassList("full"); hole.text = rd.Glyph;
                    var bc = El.Css(rd.Tier != null && TIER_BORDER.TryGetValue(rd.Tier, out var c) ? c : "#d8b070");
                    hole.style.borderTopColor = hole.style.borderBottomColor = hole.style.borderLeftColor = hole.style.borderRightColor = bc;
                }
            }
            return ov;
        }
        /// <summary>작은 목록용: ●○</summary>
        public static string SocketDots(Item item) => item is EquipItem e && e.Sockets > 0 ? " <color=#c8bfa8>" + new string('●', e.Socketed.Count) + new string('○', e.Sockets - e.Socketed.Count) + "</color>" : "";
    }
}
