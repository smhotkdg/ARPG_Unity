// game/Loot.ts 의 로직 부분 — 바닥 아이템 목록·흩뿌리기·자동 줍기(골드·구급 상자·심연 파편·설정한 종류).
// 라벨 배치(core/labelLayout)·스프라이트·튀어나오는 연출은 Runtime(LootView)이 맡는다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    public class GroundItem
    {
        public int Id; public double X, Y; public Drop Drop;
        public string Text, Css, ColorKey;
        public bool Notable, Landed;
        /// <summary>튀어나온 자리 (없으면 바로 착지)</summary>
        public Vec From;
        /// <summary>착지까지 남은 실제 시간 (웹 트윈 380ms)</summary>
        public double LandLeft;
        public bool AutoBlocked;
        /// <summary>스프라이트 배율·회전 (웹 finishSpawn)</summary>
        public double Scale = 1, Rot;
        /// <summary>u0.21.0 쏟아짐: 튀어나오기 전까지 기다리는 시간 (보이는 연출만)</summary>
        public double Delay;
    }

    public class LootModel
    {
        public const double LAND_TIME = 0.38;
        [ResetOnPlay(1)] static int gid = 1;
        public readonly List<GroundItem> Items = new List<GroundItem>();
        readonly World w;
        /// <summary>자동 줍기 처리기 (GameSession.TryPickup)</summary>
        public Func<GroundItem, bool> OnAutoPickup;
        /// <summary>구급 상자를 벨트에 보관 (true면 보관됨)</summary>
        public Func<bool> OnGlobe;
        public event Action<GroundItem> Spawned, Landed, Removed;
        public event Action<double> GoldPicked, CrystalPicked;
        /// <summary>바뀜 표시 (Runtime 라벨 재배치)</summary>
        public bool Dirty = true;

        public LootModel(World w) { this.w = w; }

        static Dictionary<string, string> RARITY_CSS = new Dictionary<string, string>
        {
            ["normal"] = "#d8d8d8", ["magic"] = "#6f8cff", ["rare"] = "#ffe14a", ["unique"] = "#c8853c", ["relic"] = "#ff5ad0",
            ["runeword"] = "#d4af37", ["rune"] = "#ff8c1a", ["socket"] = "#a8a8a8", ["consumable"] = "#5fd08a", ["set"] = "#46d84a",
        };
        public static string RarityCss(string key) => key != null && RARITY_CSS.TryGetValue(key, out var c) ? c : "#d8d8d8";

        /// <summary>stagger: u0.21.0 보스·고블린 쏟아짐 — i번째 드랍은 i × stagger초 늦게 튀어나온다 (controls.json dropStagger)</summary>
        public void SpawnDrops(double x, double y, List<Drop> drops, List<AvoidCircle> avoid = null, double stagger = 0)
        {
            avoid = avoid ?? new List<AvoidCircle>();
            var spots = LabelLayout.SpreadDrops(x, y, drops.Count, Items.Select(g => new Vec(g.X, g.Y)).ToList(), (px, py) => w.Map.WalkableR(px, py, 0.2) && !Portals.InAvoid(px, py, avoid));
            // 쏟아질 때는 좋은 것이 마지막에 (등급 낮은 것부터 튀어나와 끝에 터진다)
            var order = Enumerable.Range(0, drops.Count).ToList();
            if (stagger > 0) order = order.OrderBy(i => DropRank(drops[i])).ThenBy(i => i).ToList();
            for (int n = 0; n < order.Count; n++) { var i = order[n]; var gi = Spawn(drops[i], spots[i], new Vec(x, y)); gi.LandLeft += n * stagger; gi.Delay = n * stagger; }
        }
        static double DropRank(Drop d) => d.Type == "item" || d.Type == "rune" || d.Type == "consumable" ? Controls.PICK_RANK.Get(Game.Core.Items.ItemColorKey(d.Item), 1) : Controls.PICK_RANK.Get(d.Type, 0);
        /// <summary>u0.21.0 범주별 쏟아짐 간격 (controls.json dropStagger, 없으면 0)</summary>
        public static double StaggerFor(string category) => (double?)Controls.CONTROLS["dropStagger"]?[category ?? ""] ?? 0;
        static double CR(string k, double d) => (double?)Controls.CONTROLS[k] ?? d;

        /// <summary>한 줄 표시 이름 (★ 빌드 연결 표시는 Runtime이 덧붙인다)</summary>
        public GroundItem Spawn(Drop drop, Vec at, Vec from = null)
        {
            string text, css, key = null; bool notable = true; double scale = 1, rot = 0;
            switch (drop.Type)
            {
                case "consumable":
                    key = "consumable"; text = Game.Core.Items.ItemDisplayName(drop.Item); css = RarityCss("consumable"); scale = 0.55; break;
                case "crystal":
                    text = $"심연 파편 ×{JsFmt.Num(drop.Amount ?? 0)}"; css = "#c8a0ff"; scale = 1.6; break;
                case "item": case "rune":
                    key = Game.Core.Items.ItemColorKey(drop.Item);
                    text = Game.Core.Items.ItemDisplayName(drop.Item);
                    if (drop.Type == "item" && drop.Item is EquipItem ei)
                    {
                        if (ei.Sockets > 0) text += " " + new string('●', ei.Socketed.Count) + new string('○', (int)ei.Sockets - ei.Socketed.Count);
                        if (ei.Unid == true) text = "? " + text;
                    }
                    css = RarityCss(key);
                    notable = new[] { "rare", "unique", "runeword", "rune", "relic", "set" }.Contains(key);
                    scale = drop.Type == "item" ? 0.5 : 0.7; rot = drop.Type == "item" ? -0.9 : 0;
                    break;
                case "gold": text = $"{JsFmt.Num(drop.Amount ?? 0)} 골드"; css = "#e8d070"; break;
                case "globe": text = ""; css = "#ff6060"; notable = false; break;
                default: text = "해독 노트"; css = "#e0c890"; break;
            }
            var gi = new GroundItem { Id = gid++, X = at.X, Y = at.Y, Drop = drop, Text = text, Css = css, ColorKey = key, Notable = notable, From = from, LandLeft = from != null ? LAND_TIME : 0, Scale = scale, Rot = rot };
            Items.Add(gi);
            Dirty = true;
            Spawned?.Invoke(gi);
            if (from == null) Land(gi);
            return gi;
        }

        void Land(GroundItem gi)
        {
            gi.Landed = true; Dirty = true;
            var d = gi.Drop;
            if (d.Type == "gold") w.Fx.Sfx("gold");
            else if (d.Type == "crystal") w.Fx.Sfx("dropRare");
            else if (d.Type == "consumable" && (d.Item as ConsumableItem)?.Cid == "sealed_chest") { w.Fx.Sfx("dropRare"); w.Fx.Shake(0.002, 80); }
            else if (d.Type != "globe")
            {
                w.Fx.Sfx("drop");
                var snd = DropSound(gi);
                if (snd != null) { w.Fx.Sfx(snd); w.Fx.Shake(snd == "dropGreat" ? 0.004 : 0.002, snd == "dropGreat" ? 160 : 80); }
            }
            Landed?.Invoke(gi);
        }

        /// <summary>u0.21.0 드랍 소리 단계: 레어 → 석판 → 유니크·세트 → 대박(유물·고대 주문·상급 석판·고대의)</summary>
        public static string DropSound(GroundItem gi)
        {
            var k = gi.ColorKey; if (k == null) return null;
            if (Great(gi)) return "dropGreat";
            if (k == "unique" || k == "set") return "dropUnique";
            if (k == "rune") return "dropRune";
            if (k == "rare") return "dropRare";
            return null;
        }
        /// <summary>대박 드랍: 유물·고대 주문·상급 석판·고대의 장비</summary>
        public static bool Great(GroundItem gi)
        {
            var k = gi.ColorKey;
            if (k == "relic" || k == "runeword") return true;
            if (gi.Drop.Item is RuneItem ri) return GameData.GetRune(ri.RuneId)?.Tier == "greater";
            return gi.Drop.Item is EquipItem e && e.Ancient == true;
        }

        public void Remove(GroundItem gi)
        {
            if (!Items.Remove(gi)) return;
            Dirty = true;
            Removed?.Invoke(gi);
        }

        public PickCandidate Candidate(GroundItem gi)
        {
            var d = gi.Drop;
            var kind = d.Type;
            var rank = d.Type == "item" || d.Type == "rune" || d.Type == "consumable" ? Controls.PICK_RANK.Get(Game.Core.Items.ItemColorKey(d.Item), 1) : Controls.PICK_RANK.Get(d.Type, 0);
            return new PickCandidate { Id = gi.Id, X = gi.X, Y = gi.Y, Kind = kind, Rank = rank };
        }
        public GroundItem ById(int id) => Items.FirstOrDefault(g => g.Id == id);

        /// <summary>착지 진행 + 자동 줍기. dt = 실제 경과 시간</summary>
        public void Update(double dt)
        {
            foreach (var gi in Items.ToList()) if (!gi.Landed) { gi.LandLeft -= dt; if (gi.LandLeft <= 0) Land(gi); }
            var p = w.Player;
            foreach (var gi in Items.ToList())
            {
                if (gi.Drop.Type == "globe" && gi.Landed && JsMath.Hypot(gi.X - p.X, gi.Y - p.Y) < 1.1 && !p.Dead)
                {
                    if (OnGlobe?.Invoke() == true) { w.Fx.Sfx("pickup"); Remove(gi); continue; }
                    var heal = JsMath.Round(p.MaxHp * (double)GameData.DROPTABLES.HealthGlobe["healPct"] / 100);
                    w.HealPlayer(heal);
                    w.Fx.FloatingText(p.X, p.Y, p.View.Height, $"+{JsFmt.Num(heal)}", "#60ff60", 16);
                    w.Fx.Ring(p.X, p.Y, 1, 0xff4040, 300, true);
                    w.Fx.Sfx("pickup");
                    Remove(gi);
                    continue;
                }
                if (gi.Drop.Type == "crystal" && gi.Landed && JsMath.Hypot(gi.X - p.X, gi.Y - p.Y) < 1.0)
                {
                    CrystalPicked?.Invoke(gi.Drop.Amount ?? 0);
                    w.Fx.FloatingText(gi.X, gi.Y, 14, $"+{JsFmt.Num(gi.Drop.Amount ?? 0)} 심연 파편", "#c8a0ff", 14);
                    w.Fx.Sfx("pickup");
                    Remove(gi);
                    continue;
                }
                if (gi.Landed && !p.Dead && OnAutoPickup != null && Controls.AutoPickKinds(w.Settings.AutoPickup).Contains(Candidate(gi).Kind))
                {
                    var d = JsMath.Hypot(gi.X - p.X, gi.Y - p.Y);
                    if (gi.AutoBlocked) { if (d > 1.6) gi.AutoBlocked = false; }
                    else if (d < (double)Controls.CONTROLS["autoPickupRadius"]) { if (!OnAutoPickup(gi)) gi.AutoBlocked = true; continue; }
                }
                if (gi.Drop.Type == "gold" && gi.Landed && JsMath.Hypot(gi.X - p.X, gi.Y - p.Y) < CR("goldPickupRadius", 1.0))
                {
                    GoldPicked?.Invoke(gi.Drop.Amount ?? 0);
                    w.Fx.FloatingText(gi.X, gi.Y, 10, $"+{JsFmt.Num(gi.Drop.Amount ?? 0)}", "#e8d070", 13);
                    Remove(gi);
                }
            }
        }
    }
}
