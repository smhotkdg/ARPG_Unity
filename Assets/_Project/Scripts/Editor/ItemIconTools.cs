// u0.17.2 아이템 아이콘 도구.
//   Tools/Art/Item Icon Status            — 아이콘 키별 상태(그림 · 자동(무기) · 석판 합성 · 대체) → docs/art/icon-status.md
//   Tools/Capture/Item Icon Sheets (u0.17.2) — 플레이 없이 접촉 시트: 무기 100 · 석판 24 · 장비 바탕·유니크·유물 (등급 테두리 포함) → docs/screenshots/u0.17.2/icons/
//   Tools/Capture/Item Icons Play (u0.17.2)  — 플레이 중: 가방 가득(모든 부위) · 유니크 가방 · 유니크 툴팁 (화면 UI 포함)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Art;
using Game.Core;
using Game.Runtime;
using Game.Runtime.UI;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class ItemIconTools
    {
        public const string STATUS = "docs/art/icon-status.md";
        public const string VERSION = "u0.17.2";
        static string Dir => Path.Combine("docs", "screenshots", VERSION);

        static T Cartoon<T>(Func<T> f)
        {
            var before = ArtLib.Style;
            try { if (before != ArtStyleKind.Cartoon) ArtLib.SetStyle(ArtStyleKind.Cartoon); return f(); }
            finally { if (before != ArtStyleKind.Cartoon) ArtLib.SetStyle(before); }
        }

        [MenuItem("Tools/Art/Item Icon Status")]
        public static void StatusMenu() => Debug.Log("[Icons] " + WriteStatus(STATUS));

        /// <summary>상태 표를 쓰고 요약을 돌려준다</summary>
        public static string WriteStatus(string path)
        {
            return Cartoon(() =>
            {
                var rows = CartoonIcons.Catalog().Select(c => (c.group, c.label, src: CartoonIcons.Resolve(c.item))).ToList();
                var by = rows.GroupBy(r => r.src.Kind).ToDictionary(g => g.Key, g => g.Count());
                string Cnt(string k) => by.TryGetValue(k, out var n) ? n.ToString() : "0";
                var sb = new StringBuilder();
                sb.AppendLine("# 아이템 아이콘 상태 (u0.17.2~)");
                sb.AppendLine();
                sb.AppendLine($"> `Tools/Art/Item Icon Status`가 만든다 ({DateTime.Now:yyyy-MM-dd HH:mm}). 카툰 스타일에서만 쓰인다(도트 = 코드 아이콘).");
                sb.AppendLine("> 그림 = 아이콘 시트(`ArtSource/cartoon/icons/`) · 자동(무기) = 무기 그림을 칸에 맞게 돌림 · 석판 합성 = tablet_<등급> + glyph_<룬> · 대체 = 코드 아이콘.");
                sb.AppendLine("> 일반·소켓·석판·소모품이 아니면 그림 둘레에 등급 색 테두리를 두른다.");
                sb.AppendLine();
                sb.AppendLine($"| 합계 | 그림 {Cnt("그림")} | 자동(무기) {Cnt("자동(무기)")} | 석판 합성 {Cnt("석판 합성")} | 대체 {Cnt("대체")} |");
                sb.AppendLine("|---|---|---|---|---|");
                sb.AppendLine();
                sb.AppendLine("| 분류 | 아이템 | 상태 | 그림 키 |");
                sb.AppendLine("|---|---|---|---|");
                foreach (var r in rows) sb.AppendLine($"| {r.group} | `{r.label}` | {r.src.Kind} | `{r.src.Key}`{(r.src.Key2 != null ? $" + `{r.src.Key2}`" : "")} |");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, sb.ToString());
                return $"그림 {Cnt("그림")} · 자동(무기) {Cnt("자동(무기)")} · 석판 합성 {Cnt("석판 합성")} · 대체 {Cnt("대체")} → {path}";
            });
        }

        // ---------------- 접촉 시트 (플레이 없이) ----------------
        [MenuItem("Tools/Capture/Item Icon Sheets (u0.17.2)")]
        public static void SheetsMenu() => Debug.Log("[Icons] " + Sheets());

        public static string Sheets()
        {
            return Cartoon(() =>
            {
                var cat = CartoonIcons.Catalog();
                var dir = Path.Combine(Dir, "icons"); Directory.CreateDirectory(dir);
                var made = new List<string>();
                void Sheet(string name, IEnumerable<(string group, string label, Item item)> items, Func<Item, string> rarity = null, int perRow = 10)
                {
                    var imgs = new List<Img>();
                    foreach (var c in items)
                    {
                        var it = c.item;
                        if (rarity != null && it is EquipItem e && string.IsNullOrEmpty(e.UniqueId)) e.Rarity = rarity(it);
                        var src = CartoonIcons.Resolve(it); var (w, h) = Items.ItemSize(it);
                        var img = src.Kind == "대체" ? null : CartoonIcons.Build(it, src, w, h, Items.ItemColorKey(it));
                        imgs.Add(img ?? Placeholder(w, h));
                    }
                    File.WriteAllBytes(Path.Combine(dir, name + ".png"), Pack(imgs, perRow));
                    made.Add(name);
                }
                // 무기: 계열·형태별 (T1~T4) — 단계가 오를수록 희귀도를 바꿔 테두리도 본다
                var weapons = cat.Where(c => c.group == "무기 바탕").ToList();
                var rar = new[] { "normal", "magic", "rare", "unique" };
                Sheet("weapons_all", weapons, it => rar[Math.Min(3, Math.Max(0, (GameData.GetBase(((EquipItem)it).BaseId).Tier ?? 1) - 1))], 12);
                Sheet("tablets_24", cat.Where(c => c.group == "석판"), null, 8);
                Sheet("gear_bases", cat.Where(c => c.group == "장비 바탕"), null, 9);
                Sheet("gear_bases_rare", cat.Where(c => c.group == "장비 바탕").Select(c => (c.group, c.label, (Item)Items.CreateItem(((EquipItem)c.item).BaseId, "rare"))), null, 9);
                Sheet("uniques", cat.Where(c => c.group == "유니크"), null, 10);
                Sheet("relics", cat.Where(c => c.group == "유물"), null, 9);
                Sheet("consumables", cat.Where(c => c.group == "소모품"), null, 8);
                return "시트 " + string.Join(", ", made) + " → " + dir;
            });
        }
        static Img Placeholder(int w, int h)
        {
            var o = new Img(w * CartoonIcons.CELL_PX, h * CartoonIcons.CELL_PX);
            for (int i = 0; i < o.Px.Length; i += 4) { o.Px[i] = 255; o.Px[i + 1] = 80; o.Px[i + 2] = 80; o.Px[i + 3] = 90; }
            return o;
        }
        /// <summary>선반 쌓기: 칸 128px을 64px로 줄여 줄마다 perRow개, 칸마다 옅은 종이 바탕</summary>
        static byte[] Pack(List<Img> imgs, int perRow)
        {
            const int S = 64, G = 10;
            var small = imgs.Select(i => CartoonSheet.Resize(i, Math.Max(1, i.W * S / CartoonIcons.CELL_PX), Math.Max(1, i.H * S / CartoonIcons.CELL_PX))).ToList();
            int rows = (small.Count + perRow - 1) / perRow;
            var rowH = new int[rows]; var colW = 0;
            for (int i = 0; i < small.Count; i++) { rowH[i / perRow] = Math.Max(rowH[i / perRow], small[i].H); colW = Math.Max(colW, small[i].W); }
            int W = perRow * (colW + G) + G, H = rowH.Sum() + (rows + 1) * G;
            var o = new Img(W, H);
            for (int i = 0; i < o.Px.Length; i += 4) { o.Px[i] = 236; o.Px[i + 1] = 232; o.Px[i + 2] = 222; o.Px[i + 3] = 255; }
            int y = G;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < perRow; c++)
                {
                    var i = r * perRow + c; if (i >= small.Count) break;
                    var s = small[i]; int x = G + c * (colW + G);
                    // 칸 바탕 (아이템 칸 크기)
                    for (int yy = 0; yy < s.H; yy++) for (int xx = 0; xx < s.W; xx++) { var p = ((y + yy) * W + x + xx) * 4; o.Px[p] = 214; o.Px[p + 1] = 208; o.Px[p + 2] = 194; }
                    IconCompose.Over(o, s, x, y);
                }
                y += rowH[r] + G;
            }
            return Png.Encode(o.W, o.H, o.Px);
        }

        // ---------------- 플레이 중 (화면 UI 포함) ----------------
        static readonly Queue<(double wait, Action act)> steps = new Queue<(double, Action)>();
        static double until;
        static void Tick()
        {
            if (!EditorApplication.isPlaying) { steps.Clear(); EditorApplication.update -= Tick; return; }
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.timeSinceStartup < until) return;
            if (steps.Count == 0) { EditorApplication.update -= Tick; Debug.Log("[Icons] 플레이 캡처 끝 → " + Dir); return; }
            var (wait, act) = steps.Dequeue();
            try { act(); } catch (Exception e) { Debug.LogWarning("[Icons] " + e); }
            until = EditorApplication.timeSinceStartup + wait;
        }
        static void Shot(string name) { Directory.CreateDirectory(Dir); ScreenCapture.CaptureScreenshot(Path.Combine(Dir, name + ".png")); Debug.Log("[Icons] " + name); }

        /// <summary>가방을 비우고 목록을 순서대로 채운다 (들어간 수)</summary>
        public static int FillBag(IEnumerable<Item> items)
        {
            var g = GameRunner.Instance; var inv = g.Session.Run.Inventory;
            inv.Entries.Clear(); int n = 0;
            foreach (var it in items) if (inv.Add(it)) n++;
            g.Ui.Inventory?.Render();
            return n;
        }
        public static List<Item> GearMix()
        {
            var l = new List<Item>();
            string[] rar = { "normal", "magic", "rare" };
            int i = 0;
            // 작은 것부터 (가방 칸이 모자라도 모든 부위가 들어가게)
            foreach (var slot in new[] { "amulet", "ring", "belt", "helm", "gloves", "boots", "shield", "armor" })
                foreach (var bd in GameData.BASES.Where(x => x.Slot == slot).Take(slot == "amulet" || slot == "ring" ? 3 : 1)) l.Add(Items.CreateItem(bd.Id, rar[i++ % 3]));
            foreach (var r in GameData.RUNES.Where((_, k) => k % 8 == 0)) l.Add(Items.CreateRune(r.Id));
            foreach (var id in new[] { "kukri_t4" }) if (GameData.BASES.Any(bd => bd.Id == id)) l.Add(Items.CreateItem(id, "rare"));
            l.Add(Items.CreateConsumable("identify_scroll")); l.Add(Items.CreateConsumable("relic"));
            return l;
        }
        public static List<Item> UniqueMix() => CartoonIcons.Catalog().Where(c => c.group == "유니크" || c.group == "유물").Select(c => c.item).OrderBy(it => GameData.GetBase(((EquipItem)it).BaseId).Slot == "weapon" ? 1 : 0).ToList();

        [MenuItem("Tools/Capture/Item Icons Play (u0.17.2)")]
        public static void Play()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Icons] 플레이 중에만"); return; }
            steps.Clear();
            steps.Enqueue((3, () => { var g = GameRunner.Instance; if (g.Session == null) g.Depart(); }));
            steps.Enqueue((1, () => { var g = GameRunner.Instance; g.SetArtStyle(ArtStyleKind.Cartoon); TutorialsPresenter.ClearQueue(); g.Session.Paused = false; DebugHud.Panel?.SetOpen(false); }));
            steps.Enqueue((1.0, () => { Debug.Log("[Icons] 가방 " + FillBag(GearMix())); GameRunner.Instance.Ui.Inventory.Toggle(true); TutorialsPresenter.ClearQueue(); }));
            steps.Enqueue((0.6, () => Shot("bag_full")));
            steps.Enqueue((1.0, () => { Debug.Log("[Icons] 유니크 가방 " + FillBag(UniqueMix())); }));
            steps.Enqueue((0.6, () => Shot("bag_uniques")));
            steps.Enqueue((0.8, () =>
            {
                var g = GameRunner.Instance; var it = UniqueMix().First(x => ((EquipItem)x).UniqueId == "drowned_diver_suit");
                TooltipPresenter.Instance?.Show(ItemTooltip.Build(it, g.Ui.Ctx), ItemTooltip.Icon(it, g.Ui.Ctx), new Vector2(Screen.width * 0.25f, Screen.height * 0.55f));
            }));
            steps.Enqueue((0.6, () => Shot("tooltip_unique")));
            steps.Enqueue((0.8, () =>
            {
                var g = GameRunner.Instance; var it = UniqueMix().First(x => ((EquipItem)x).UniqueId == "tesla_harpoon");
                TooltipPresenter.Instance?.Show(ItemTooltip.Build(it, g.Ui.Ctx), ItemTooltip.Icon(it, g.Ui.Ctx), new Vector2(Screen.width * 0.25f, Screen.height * 0.55f));
            }));
            steps.Enqueue((0.6, () => Shot("tooltip_relic")));
            steps.Enqueue((0.2, () => TooltipPresenter.Instance?.Hide()));
            until = EditorApplication.timeSinceStartup; Application.runInBackground = true;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }
    }
}
