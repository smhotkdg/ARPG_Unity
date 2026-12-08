// 미리보기 샘플 데이터 (Assets/_Project/UI/Samples/*.asset): 갤러리·프리팹 Preview Sample·UiPrefabTests가 쓴다.
// 깨지기 쉬운 경우(가방 가득·긴 이름·최대 수치·빈 상태)를 하나씩 에셋으로 둔다. 게임 실행에는 쓰지 않는다.
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.UI
{
    [CreateAssetMenu(menuName = "Game/UI Sample", fileName = "Sample")]
    public class UiSample : ScriptableObject
    {
        [Tooltip("이 샘플을 받는 View 타입 이름 (예: TooltipView). 비우면 모든 View")]
        public string View = "";
        [Tooltip("제목 (긴 이름 확인용으로 길게 써도 됨)")]
        public string Title = "샘플 제목";
        [Tooltip("부제·보조 글자")]
        public string Sub = "";
        [Tooltip("문서 줄. 한 줄에 하나:  스타일|글자  ·  키=값 (표 줄)  ·  - (구분선)  ·  [버튼]  ·  그냥 글자")]
        [TextArea(4, 30)] public string Lines = "Section|구역\n키=값\n- \n보통 글자";
        [Tooltip("반복 요소 수 (아이템·카드·메뉴 줄·탭…). 0 = 빈 상태")]
        [Min(0)] public int Count = 3;
        [Tooltip("비율 값 (체력·바 0~1)")]
        [Range(0, 1)] public float Value = 0.6f;
        [Tooltip("큰 수 (골드·피해 등 최대 수치 확인용)")]
        public double Number = 1234;

        /// <summary>Lines → 문서 블록</summary>
        public List<Blk> Doc()
        {
            var d = new List<Blk>();
            foreach (var raw in (Lines ?? "").Split('\n'))
            {
                var l = raw.TrimEnd('\r');
                if (l.Length == 0) continue;
                if (l.Trim() == "-") { d.Add(Blk.T(" ", "Body")); continue; }
                if (l.Trim().StartsWith("[") && l.Trim().EndsWith("]")) continue;
                int bar = l.IndexOf('|'), eq = l.IndexOf('=');
                if (bar > 0 && bar < 14) { d.Add(Blk.T(l.Substring(bar + 1), l.Substring(0, bar))); continue; }
                if (eq > 0 && (l.IndexOf((char)60) < 0 || eq < l.IndexOf((char)60))) { d.Add(Blk.Kv(l.Substring(0, eq), l.Substring(eq + 1))); continue; }
                d.Add(Blk.T(l, "Body"));
            }
            return d;
        }
        /// <summary>[버튼] 줄 → 버튼 데이터</summary>
        public List<BtnData> Buttons()
        {
            var b = new List<BtnData>();
            foreach (var raw in (Lines ?? "").Split('\n'))
            {
                var l = raw.Trim();
                if (l.StartsWith("[") && l.EndsWith("]")) b.Add(new BtnData(l.Substring(1, l.Length - 2), null, null, b.Count == 0 ? "go" : null));
            }
            return b;
        }
        /// <summary>문서 줄 중 글자만 (메뉴 항목 등)</summary>
        public List<string> Texts()
        {
            var t = new List<string>();
            foreach (var raw in (Lines ?? "").Split('\n'))
            {
                var l = raw.Trim(); if (l.Length == 0 || l == "-" || l.StartsWith("[")) continue;
                int bar = l.IndexOf('|'); t.Add(bar > 0 && bar < 14 ? l.Substring(bar + 1) : l);
            }
            return t;
        }
        static readonly Color[] RARITY = { new Color(0.78f, 0.75f, 0.69f), new Color(0.49f, 0.59f, 1f), new Color(1f, 0.88f, 0.29f), new Color(1f, 0.6f, 0.16f) };
        /// <summary>격자에 Count개 아이템 (1×1, 셋째마다 1×2) — 가방 가득·빈 가방 확인용</summary>
        public void FillGrid(ItemGridView g, int cols, int rows)
        {
            if (!g) return;
            g.SetSize(cols, rows, ItemArt.CELL); g.Clear();
            var used = new bool[cols, rows]; int n = 0;
            for (int y = 0; y < rows && n < Count; y++)
                for (int x = 0; x < cols && n < Count; x++)
                {
                    if (used[x, y]) continue;
                    int h = n % 3 == 2 && y + 1 < rows && !used[x, y + 1] ? 2 : 1;
                    for (int k = 0; k < h; k++) used[x, y + k] = true;
                    var d = new ItemCellData { W = 1, H = h, Rarity = RARITY[n % RARITY.Length], Locked = n % 7 == 6 };
                    d.Glyphs.Add(new IconGlyph { Text = ((char)(0x16A0 + n % 20)).ToString(), Pos = new Vector2(ItemArt.CELL / 2f, ItemArt.CELL * h / 2f), Size = 22, Color = Color.white });
                    g.Add(d, x, y); n++;
                }
        }
        public bool Fits(ViewBase v) => string.IsNullOrEmpty(View) || v.GetType().Name == View;
    }
}
