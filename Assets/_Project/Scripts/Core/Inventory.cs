// inventory.ts — 크기 있는 아이템 인벤토리 그리드
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class InvEntry { public Item Item; public int X; public int Y; }
    public class GridPos { public int X; public int Y; }

    public class Inventory
    {
        public List<InvEntry> Entries = new List<InvEntry>();
        public int Cols, Rows;
        public Inventory(int cols = 10, int rows = 6) { Cols = cols; Rows = rows; }

        bool Overlaps(InvEntry e, int x, int y, int w, int h)
        {
            var s = Items.ItemSize(e.Item);
            return x < e.X + s.w && x + w > e.X && y < e.Y + s.h && y + h > e.Y;
        }
        public bool CanPlace(Item item, int x, int y, int? ignoreUid = null)
        {
            var (w, h) = Items.ItemSize(item);
            if (x < 0 || y < 0 || x + w > Cols || y + h > Rows) return false;
            return !Entries.Any(e => e.Item.Uid != ignoreUid && Overlaps(e, x, y, w, h));
        }
        /// <summary>왼쪽 위부터(열 우선) 빈 자리 탐색</summary>
        public GridPos FindSpace(Item item, int? ignoreUid = null)
        {
            for (int x = 0; x < Cols; x++) for (int y = 0; y < Rows; y++) if (CanPlace(item, x, y, ignoreUid)) return new GridPos { X = x, Y = y };
            return null;
        }
        public bool Add(Item item)
        {
            var s = FindSpace(item);
            if (s == null) return false;
            Entries.Add(new InvEntry { Item = item, X = s.X, Y = s.Y });
            return true;
        }
        public bool Place(Item item, int x, int y)
        {
            if (!CanPlace(item, x, y, item.Uid)) return false;
            Remove(item.Uid);
            Entries.Add(new InvEntry { Item = item, X = x, Y = y });
            return true;
        }
        public Item Remove(int uid)
        {
            var i = Entries.FindIndex(e => e.Item.Uid == uid);
            if (i < 0) return null;
            var it = Entries[i].Item; Entries.RemoveAt(i);
            return it;
        }
        public InvEntry Get(int uid) => Entries.FirstOrDefault(e => e.Item.Uid == uid);
        public InvEntry ItemAt(int x, int y) => Entries.FirstOrDefault(e => Overlaps(e, x, y, 1, 1));
        /// <summary>(x,y)에 놓을 때 겹치는 아이템 목록</summary>
        public List<InvEntry> Overlapping(Item item, int x, int y)
        {
            var (w, h) = Items.ItemSize(item);
            return Entries.Where(e => e.Item.Uid != item.Uid && Overlaps(e, x, y, w, h)).ToList();
        }
        /// <summary>크기 변경 (늘리기 전용)</summary>
        public void Resize(int cols, int rows) { Cols = Math.Max(Cols, cols); Rows = Math.Max(Rows, rows); }
        public List<Item> AllItems() => Entries.Select(e => e.Item).ToList();
        public List<Item> Clear() { var o = AllItems(); Entries = new List<InvEntry>(); return o; }
        public List<Item> Runes() => Entries.Where(e => e.Item is RuneItem).Select(e => e.Item).ToList();

        // ---------- 저장 형식 { cols, rows, entries: [{ item, x, y }] } ----------
        public JObject ToData() => new JObject
        {
            ["cols"] = Cols, ["rows"] = Rows,
            ["entries"] = new JArray(Entries.Select(e => new JObject { ["item"] = Game.Core.Items.SerializeItem(e.Item), ["x"] = e.X, ["y"] = e.Y })),
        };
        /// <summary>저장된 그리드 복원. 자리를 못 찾은 아이템은 overflow로 돌려준다</summary>
        public static (Inventory inv, List<Item> overflow) FromData(JToken d, int cols, int rows)
        {
            var dobj = d as JObject;
            int dc = dobj?["cols"] != null && dobj["cols"].Type != JTokenType.Null ? (int)dobj["cols"] : 0;
            int dr = dobj?["rows"] != null && dobj["rows"].Type != JTokenType.Null ? (int)dobj["rows"] : 0;
            var inv = new Inventory(Math.Max(cols, dc), Math.Max(rows, dr));
            var overflow = new List<Item>();
            if (dobj?["entries"] is JArray entries)
                foreach (var e in entries)
                {
                    var item = Game.Core.Items.DeserializeItem(e["item"]);
                    int x = (int)(double)e["x"], y = (int)(double)e["y"];
                    if (inv.CanPlace(item, x, y)) inv.Entries.Add(new InvEntry { Item = item, X = x, Y = y });
                    else if (!inv.Add(item)) overflow.Add(item);
                }
            return (inv, overflow);
        }
    }
}
