// World.syncViews 이식: Sim 엔티티(몬스터·투사체·덫·깃발·포탑·장판·전리품·포털) ↔ 화면 오브젝트를 id로 맞춘다.
// 생기면 만들고, 사라지면 치운다 (몬스터는 시체·잔해 연출 뒤에).
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime
{
    public partial class EntityViews
    {
        readonly Transform root;
        readonly GameSession s;
        World W => s.World;
        public readonly Dictionary<Monster, ActorView> Monsters = new Dictionary<Monster, ActorView>();
        readonly Dictionary<int, SpriteRenderer> proj = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> pproj = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> traps = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> banners = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> props = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, GameObject> fields = new Dictionary<int, GameObject>();
        public readonly Dictionary<int, LootView> Loot = new Dictionary<int, LootView>();
        readonly List<(GameObject go, double left, ActorView v)> dying = new List<(GameObject, double, ActorView)>();   // v = 번쩍임을 마저 풀 몸 (없으면 null)
        SpriteRenderer exitImg, sealedImg, targetRing; readonly List<SpriteRenderer> portalImgs = new List<SpriteRenderer>();
        TMPro.TextMeshPro exitLabel, sealedLabel; readonly List<TMPro.TextMeshPro> portalLabels = new List<TMPro.TextMeshPro>();
        readonly Dictionary<TMPro.TextMeshPro, Vector3> baseScale = new Dictionary<TMPro.TextMeshPro, Vector3>();
        double now;
        public bool ShowAllLabels;

        public class LootView { public GroundItem G; public LootParts Parts; public SpriteRenderer Sprite; public TMPro.TextMeshPro Label; public SpriteRenderer LabelBg; public double T; public bool PaperTag; public Vector3 LabelBase; }

        // u0.12.0: 화면 오브젝트는 등록표(WorldPrefabs) 프리팹에서 — 투사체·함정·깃발·설치물은 풀로 다시 쓴다
        readonly FxPool pool;
        public EntityViews(GameSession session, Transform parent)
        {
            s = session;
            root = WorldConfig.I.Prefabs.Spawn("Group", parent, "Entities").transform;
            pool = new FxPool(root);
        }

        /// <summary>종류 프리팹의 스프라이트 하나 (프리팹에 그림이 없으면 코드 그림 key)</summary>
        SpriteRenderer Img(string kind, string key, string name = null)
        {
            var sr = pool.Spawn(kind, null, name ?? key).GetComponent<SpriteRenderer>();
            var pi = sr.GetComponent<PoolItem>();
            if (pi == null || pi.Sprite == null) sr.sprite = ArtLib.Code(key);
            return sr;
        }
        SpriteRenderer PImg(string kind, string key, string name = null) => Img(kind, key, name);
        static void At(SpriteRenderer sr, double tx, double ty, double bias, double hPx = 0)
        {
            var p = Iso.TileToScreen(tx, ty); sr.transform.position = Coords.Screen(p.X, p.Y - hPx);
            sr.sortingOrder = Coords.Order(Iso.DepthOf(tx, ty, bias));
        }
        static double ScreenAng(double vx, double vy) { var v = Iso.TileToScreen(vx, vy); return Math.Atan2(v.Y, v.X) * 180 / Math.PI; }

        public ActorView MakeMonsterView(Monster m)
        {
            var isBoss = m.IsBoss; var elite = m.Elite;
            Sprite sp;
            if (m.Breakable != null) { Game.Art.Textures.EnsureBreakable(m.Breakable.Type, m.Def.Color ?? "#a08060"); sp = ArtLib.Code("brk_" + m.Breakable.Type); }
            else sp = ArtLib.Code(m.Def.Id) ?? ArtLib.Code("mummy_laborer");
            Color? tint = elite == null ? (Color?)null : elite.Id == "burning" ? Coords.Col(0xffb08a) : elite.Id == "hard" ? Coords.Col(0xb8c4ff) : elite.Id == "fast" ? Coords.Col(0xfff0a0) : (Color?)null;
            var scale = elite != null ? (double)GameData.ELITE["scale"] : 1;
            var kind = m.Breakable != null ? "Breakable" : isBoss ? "Boss" : "Monster";
            var parts = pool.Spawn(WorldConfig.I.Prefabs.Monster(m.Def.Id, kind), null, m.Def.Id).GetComponent<ActorParts>();
            var v = new ActorView(parts, sp, scale, hpBar: !isBoss && m.Breakable == null, labelText: elite != null ? $"{elite.Name} {m.Def.Name}" : null, labelColor: "#8fb4ff", tint: tint, flying: m.Def.Behavior == "swarm", bigShadow: m.Def.Id == "cursed_high_priest");
            // u0.16.1 개체별 고정 높이: 카툰 se 대기 프레임 기준 (프레임이 바뀌어도 체력바가 튀지 않게)
            if (m.Breakable == null && ArtLib.HasMonsterFrames(m.Def.Id)) v.RefreshHeight(ArtLib.CartoonMonster(m.Def.Id, "se", 0));
            Monsters[m] = v;
            return v;
        }

        public ActorView ViewOf(Actor a) => a is Monster m && Monsters.TryGetValue(m, out var v) ? v : null;

        // ---------------- u0.14.0 카툰 몬스터: se·ne × 대기·이동·공격 프레임, 이동하면 튀기 ----------------
        class CMotion { public double X, Y, T, Step; public string Dir = "se"; public bool Moving; }
        readonly Dictionary<Monster, CMotion> cmotion = new Dictionary<Monster, CMotion>();
        readonly HashSet<ActorView> poofing = new HashSet<ActorView>();
        void CartoonMonster(Monster m, ActorView v, double dt)
        {
            if (m.Breakable != null) return;
            if (!cmotion.TryGetValue(m, out var c)) { c = new CMotion { X = m.X, Y = m.Y }; cmotion[m] = c; }
            double dx = m.X - c.X, dy = m.Y - c.Y; c.X = m.X; c.Y = m.Y;
            var sp = dt > 0 ? Math.Sqrt(dx * dx + dy * dy) / dt : 0;
            c.Moving = sp > 0.3;
            var sdy = (dx + dy) * 16;   // 화면 세로 이동 (웹 px)
            if (Math.Abs(sdy) > 0.05 * dt * 60) c.Dir = sdy < 0 ? "ne" : "se";
            var F = Tune.Feel;
            if (c.Moving) { c.T += dt; c.Step += dt; } else { c.T = 0; }
            v.Bob = c.Moving ? Math.Abs(Math.Sin(c.T * F.MonsterBounceHz * Math.PI)) * F.MonsterBouncePx : 0;
            if (!ArtLib.HasMonsterFrames(m.Def.Id)) return;
            var step = (int)(c.Step / Math.Max(0.04, F.MonsterStepSec)) % 2 == 0;
            Sprite spr;
            if (ArtLib.HasMonsterAct(m.Def.Id))
            {
                // u0.19.2 동작 시트: 0 서기 · 1·2 걷기(왼발·오른발) · 맞으면 hit · 예비동작 windup
                if (v.ShowHit) spr = ArtLib.CartoonMonsterAct(m.Def.Id, c.Dir, "hit");
                else if (m.Windup > 0) spr = ArtLib.CartoonMonsterAct(m.Def.Id, c.Dir, "windup");
                else spr = ArtLib.CartoonMonster(m.Def.Id, c.Dir, c.Moving ? (step ? 1 : 2) : 0);
            }
            else spr = ArtLib.CartoonMonster(m.Def.Id, c.Dir, m.Windup > 0 ? 2 : c.Moving ? (step ? 1 : 0) : 0);
            if (spr != null) v.Body.sprite = spr;
        }

        public void Sync(double dt, FxView fx)
        {
            now += dt; var w = W; var nowMs = w.Time * 1000;
            // ---- 몬스터 ----
            var alive = aliveBuf; alive.Clear(); foreach (var m in w.Monsters) alive.Add(m);   // u0.13.0 매 프레임 새 집합 대신 재사용
            foreach (var m in w.Monsters)
            {
                if (!Monsters.TryGetValue(m, out var v)) v = MakeMonsterView(m);
                v.SetPosition(m.X, m.Y, nowMs);
                v.SetFacing(m.View.FacingSx);
                v.SetHp(m.Hp / m.MaxHp);
                var stg = Combat.IsStaggered(m.Stagger, w.Time);
                v.SetStatusTint(w.Time < m.FrozenUntil ? 0x8fd8ffu : stg ? 0xffe070u : w.Time < m.PoisonUntil ? 0xc0f080u : w.Time < m.SlowUntil ? 0xa8c8ffu : (uint?)null);
                if (m.Def.FrontBlock.HasValue && m.PatternData.Has("face")) v.SetShieldDir(m.PatternData["face"], m.Windup > 0 || w.Time < m.StunUntil);
                if (m.Stagger != null && !m.IsBoss) v.SetStagger(stg ? 1 : m.Stagger.Value / m.Stagger.Max, stg, nowMs);
                v.SetAlpha(m.View.Alpha);
                if (ArtLib.IsCartoon) CartoonMonster(m, v, dt);
                if (m.Breakable != null && ArtLib.IsCartoon) v.SetBaseTint(m == s.Ctrl.Hovered ? (Color?)null : InkStyle.BreakableTint);   // u0.20.0 깨지는 물건은 회색, 커서를 대면 원래 색
                v.Tick(dt);
            }
            goneBuf.Clear(); foreach (var k in Monsters.Keys) if (!alive.Contains(k)) goneBuf.Add(k);
            foreach (var m in goneBuf)
            {
                var v = Monsters[m]; var deadDir = cmotion.TryGetValue(m, out var cm) ? cm.Dir : "se"; Monsters.Remove(m); cmotion.Remove(m);
                var corpse = fx.Corpses.FirstOrDefault(e => e.Actor == m && e.Kind == FxKind.Corpse);
                var rubble = fx.Corpses.FirstOrDefault(e => e.Actor == m && e.Kind == FxKind.Rubble);
                fx.Corpses.RemoveAll(e => e.Actor == m);
                if (rubble != null && m.Breakable != null)
                {
                    v.Body.sprite = ArtLib.Code("brk_rubble_" + m.Breakable.Type); v.SetHp(0);
                    dying.Add((v.Root, 8, v));
                }
                else if (corpse != null && ArtLib.HasMonsterAct(m.Def.Id))
                {
                    // u0.19.2 사망 그림: 쓰러짐 → 누움 → 흐려짐 (연기는 그림에 있다)
                    var F = Tune.Feel; v.SetHp(0);
                    v.DieFrames(ArtLib.CartoonMonsterAct(m.Def.Id, deadDir, "death_0"), ArtLib.CartoonMonsterAct(m.Def.Id, deadDir, "death_1"), F.MonsterDeathFrameSec, F.MonsterDeathSec);
                    dying.Add((v.Root, F.MonsterDeathSec + 0.05, v)); poofing.Add(v);
                }
                else if (corpse != null && ArtLib.IsCartoon) { var sec = Tune.Feel.MonsterPoofSec; v.Poof(sec); fx.Poof(m.X, m.Y, m.IsBoss ? 2 : 1); dying.Add((v.Root, sec + 0.05, v)); poofing.Add(v); }
                else if (corpse != null) StartCorpse(v, corpse);
                else dying.Add((v.Root, 0.25, v));
            }
            for (int i = dying.Count - 1; i >= 0; i--)
            {
                var (go, left, dv) = dying[i]; left -= dt;
                if (!go) { dying.RemoveAt(i); continue; }
                if (left <= 0) { UnityEngine.Object.Destroy(go); dying.RemoveAt(i); if (dv != null) poofing.Remove(dv); }
                else { if (dv != null && poofing.Contains(dv)) dv.Tick(dt); else dv?.TickFlash(dt); dying[i] = (go, left, dv); }   // 맞아 죽은 순간의 흰색 번쩍임이 시체에 남지 않게
            }
            // ---- 몬스터 투사체 ----
            SyncSet(proj, w.Projectiles, p => p.Id, p => PImg("Projectile", "arrow"), (p, sr) => { At(sr, p.X, p.Y, 1.5, 30); sr.transform.rotation = ActorView.Rot(ScreenAng(p.Vx, p.Vy)); });
            SyncSet(pproj, w.PlayerProjectiles.Where(p => !p.Ended).ToList(), p => p.Id, p =>
            {
                var sr = PImg("Projectile", p.Texture ?? "arrow"); if (p.Tint.HasValue) sr.color = Coords.Col(p.Tint.Value);
                sr.transform.localScale = Vector3.one * (float)p.Scale; return sr;
            }, (p, sr) =>
            {
                At(sr, p.X, p.Y, 1.5, 30);
                var ang = p.Spin.HasValue ? now * p.Spin.Value * 180 / Math.PI : ScreenAng(p.Vx, p.Vy);
                sr.transform.rotation = ActorView.Rot(ang);
            });
            SyncSet(traps, w.Traps, t => t.Id, t => PImg("Trap", "trap"), (t, sr) => { At(sr, t.X, t.Y, -1); sr.sortingOrder = -28000; });
            SyncSet(banners, w.Banners, b => b.Id, b => PImg("Banner", "banner"), (b, sr) => At(sr, b.X, b.Y, 1));
            SyncSet(props, w.Props.Where(p => p.Alive).ToList(), p => p.Id, p =>
            {
                var sr = PImg(p.Kind == "turret" ? "Turret" : "Glow", p.Kind == "turret" ? "spike" : "glow", p.Kind); sr.color = Coords.Col(p.Color); return sr;
            }, (p, sr) => At(sr, p.X, p.Y, 1, p.Kind == "turret" ? 0 : 20 + Math.Sin(now * 4) * 4));
            SyncFields(w);
            SyncLoot(dt, fx);
            SyncPortals();
        }

        readonly HashSet<int> syncSeen = new HashSet<int>(); readonly List<int> syncGone = new List<int>();
        void SyncSet<T>(Dictionary<int, SpriteRenderer> views, IList<T> items, Func<T, int> id, Func<T, SpriteRenderer> make, Action<T, SpriteRenderer> place)
        {
            syncSeen.Clear();
            foreach (var it in items)
            {
                var k = id(it); syncSeen.Add(k);
                if (!views.TryGetValue(k, out var sr)) views[k] = sr = make(it);
                place(it, sr);
            }
            syncGone.Clear();
            foreach (var k in views.Keys) if (!syncSeen.Contains(k)) syncGone.Add(k);
            foreach (var k in syncGone) { var v = views[k]; if (v) pool.Release(v.gameObject); views.Remove(k); }
        }

        readonly HashSet<Monster> aliveBuf = new HashSet<Monster>(); readonly List<Monster> goneBuf = new List<Monster>(); readonly HashSet<int> fieldSeen = new HashSet<int>(), lootSeen = new HashSet<int>();
        void SyncFields(World w)
        {
            var seen = fieldSeen; seen.Clear();
            foreach (var f in w.Fields)
            {
                seen.Add(f.Id);
                if (fields.ContainsKey(f.Id)) continue;
                var fp = pool.Spawn("Field").GetComponent<FieldParts>(); var go = fp.gameObject;
                foreach (var p in f.Pts)
                {
                    var sr = fp.AddDisc(); var c = sr.gameObject;
                    if (sr.sprite == null) sr.sprite = ArtLib.Code("disc");
                    sr.color = Coords.Col(f.Color, 0.3f); sr.sortingOrder = -29400;
                    var sp = Iso.TileToScreen(p.X, p.Y); c.transform.position = Coords.Screen(sp.X, sp.Y);
                    c.transform.localScale = new Vector3((float)(f.R * 32 * Math.Sqrt(2) * 2 / 128), (float)(f.R * 16 * Math.Sqrt(2) * 2 / 64), 1);
                }
                fields[f.Id] = go;
            }
            foreach (var k in fields.Keys.Where(k => !seen.Contains(k)).ToList()) { if (fields[k]) UnityEngine.Object.Destroy(fields[k]); fields.Remove(k); }
        }

        void StartCorpse(ActorView v, FxEvent e)
        {
            // 시체: 넘어가며 사라짐 (over면 X2,Y2까지 날아간다)
            var go = v.Root; var dur = Math.Max(0.3, e.Ms / 1000);
            var from = go.transform.position; var to = e.Flag ? Coords.Tile(e.X2, e.Y2) : from;
            var c = v.Parts.Corpse; if (c == null) { dying.Add((go, 0.25, v)); return; }
            c.Init(v, from, to, (float)dur);
            dying.Add((go, dur + 0.6, v));
        }

        void SyncLoot(double dt, FxView fx)
        {
            var items = s.Loot.Items; var seen = lootSeen; seen.Clear();
            var player = W.Player;
            foreach (var g in items)
            {
                seen.Add(g.Id);
                if (!Loot.TryGetValue(g.Id, out var lv)) Loot[g.Id] = lv = MakeLoot(g);
                lv.T += dt;
                var p = Iso.TileToScreen(g.X, g.Y);
                if (!g.Landed && g.From != null)
                {
                    // u0.21.0 쏟아짐: 차례(Delay)가 오기 전에는 숨겨 두고, 좋은 것일수록 높이 튄다
                    var fp = Iso.TileToScreen(g.From.X, g.From.Y); var t0 = lv.T - g.Delay; var k = Math.Max(0, Math.Min(1, t0 / LootModel.LAND_TIME));
                    lv.Sprite.enabled = t0 >= 0;
                    var x = fp.X + (p.X - fp.X) * k; var top = Math.Min(fp.Y, p.Y) - (LootModel.Great(g) ? 90 : g.Notable && g.Drop.Type != "gold" ? 60 : 40);
                    var y = k < 0.5 ? fp.Y + (top - fp.Y) * (1 - (1 - k * 2) * (1 - k * 2)) : top + (p.Y - top) * ((k * 2 - 1) * (k * 2 - 1));
                    lv.Sprite.transform.position = Coords.Screen(x, y); lv.Sprite.transform.rotation = ActorView.Rot(g.Rot * 180 / Math.PI + 360 * k);
                }
                else { lv.Sprite.enabled = true; lv.Sprite.transform.position = Coords.Screen(p.X, p.Y); lv.Sprite.transform.rotation = ActorView.Rot(g.Rot * 180 / Math.PI); }
                lv.Sprite.sortingOrder = Coords.Order(Iso.DepthOf(g.X, g.Y, 0.2));
            }
            foreach (var k in Loot.Keys.Where(k => !seen.Contains(k)).ToList())
            {
                var lv = Loot[k]; if (lv.Parts) UnityEngine.Object.Destroy(lv.Parts.gameObject);
                Loot.Remove(k);
            }
            Labels(dt);
        }

        // ---------------- 전리품 라벨 배치 (web Loot.ts relayout · updateReveal) ----------------
        public int? Revealed; double hideT; LayoutResult layout = new LayoutResult { Piles = new List<Pile>(), Labels = new List<PlacedLabel>(), Collapsed = new List<PlacedLabel>() };
        readonly Dictionary<int, int> pileOf = new Dictionary<int, int>();
        readonly Dictionary<int, (TMPro.TextMeshPro t, SpriteRenderer bg)> collapsedTexts = new Dictionary<int, (TMPro.TextMeshPro, SpriteRenderer)>();
        Gfx labelLines, beamLines; bool labelsDirty = true; Vec layoutCam = new Vec(-1e9, -1e9); bool lastShowAll; long lastSig = long.MinValue;
        public int LayoutCount;
        public LayoutResult Layout => layout;

        static Rect4 Viewport()
        {
            var cam = Camera.main; if (cam == null) return new Rect4(-1e6, -1e6, 2e6, 2e6);
            var c = Coords.ToScreen(cam.transform.position); double h = cam.orthographicSize * 2 * Coords.PPU, w = h * cam.aspect;
            return new Rect4(c.X - w / 2, c.Y - h / 2, w, h);
        }
        void Labels(double dt)
        {
            LabelState((float)dt);   // u0.19.2 화면 크기 배율·전투 상태 (EntityViews.Labels.cs)
            var showAll = ShowAllLabels || s.Profile.Settings.AlwaysLabels;
            if (showAll != lastShowAll) { lastShowAll = showAll; labelsDirty = true; }
            // u0.8.0: 착지한 아이템 id 목록이 바뀌었는지 — 문자열 대신 해시 (매 프레임 할당 없음)
            long sig = 17; int n = 0;
            foreach (var v in Loot.Values) if (v.G.Landed) { sig = sig * 31 + v.G.Id; n++; }
            sig = sig * 31 + n;
            if (sig != lastSig) { lastSig = sig; labelsDirty = true; }
            UpdateReveal(dt);
            var v0 = Viewport();
            if (!(JsMath.Hypot(v0.X - layoutCam.X, v0.Y - layoutCam.Y) < LabelLayout.LABELS.RelayoutCameraPx)) labelsDirty = true;
            if (labelsDirty) Relayout(v0);
        }
        void UpdateReveal(double dt)
        {
            // u0.20.0 전투 중에는 커서를 대도 더미 라벨이 펼쳐지지 않는다 (몬스터를 노리는 커서 아래에 글자가 튀어나와 클릭을 가로챘다)
            if (lastCombat && !ShowAllLabels) { if (Revealed != null) { Revealed = null; hideT = 0; labelsDirty = true; } return; }
            var R = LabelLayout.LABELS.RevealRadius; var c = s.Ctrl.PointerWorld;
            GroundItem near = null; var bd = R * R;
            foreach (var lv in Loot.Values)
            {
                var gi = lv.G; if (!gi.Landed || gi.Drop.Type == "globe" || gi.Drop.Type == "crystal") continue;
                var p = Iso.TileToScreen(gi.X, gi.Y); double dx = p.X - c.X, dy = p.Y - c.Y; var d = dx * dx + dy * dy;
                if (d < bd) { bd = d; near = gi; }
            }
            int? pile = near != null && pileOf.TryGetValue(near.Id, out var pid) ? pid : (int?)null;
            if (pile != null && pile != Revealed) { Revealed = pile; hideT = 0; labelsDirty = true; return; }
            if (Revealed == null) return;
            if (pile == Revealed) { hideT = 0; return; }
            var pad = LabelLayout.LABELS.HidePad;
            var inside = layout.Labels.Any(l => l.Pile == Revealed && c.X >= l.X - pad && c.X <= l.X + l.W + pad && c.Y >= l.Y - pad && c.Y <= l.Y + l.H + pad);
            if (inside) { hideT = 0; return; }
            hideT += dt;
            if (hideT >= LabelLayout.LABELS.HideDelay) { Revealed = null; hideT = 0; labelsDirty = true; }
        }
        void Relayout(Rect4 v)
        {
            labelsDirty = false; LayoutCount++;
            layoutCam = new Vec(v.X, v.Y);
            var inputs = new List<LabelInput>();
            foreach (var lv in Loot.Values)
            {
                var gi = lv.G; if (!gi.Landed || gi.Drop.Type == "globe" || lv.Label == null) continue;
                var p = Iso.TileToScreen(gi.X, gi.Y); var (w, h) = LabelSizeK(lv.Label); var rank = s.Loot.Candidate(gi).Rank;
                inputs.Add(new LabelInput { Id = gi.Id, Tx = gi.X, Ty = gi.Y, Sx = p.X, Sy = p.Y, W = w, H = h, Rank = rank, Notable = LabelNotable(gi, rank) });
            }
            var res = LabelLayout.LayoutLabels(inputs, new LabelOptions { ShowAll = lastShowAll, Revealed = Revealed, CollapsedSize = CollapsedSize(), Viewport = v });
            DropPlainPiles(res);   // u0.19.2 전투 중 레어 없는 더미 라벨은 숨김 (EntityViews.Labels.cs)
            layout = res;
            pileOf.Clear(); foreach (var pl in res.Piles) foreach (var m in pl.Members) pileOf[m] = pl.Id;
            if (Revealed != null && !res.Piles.Any(pl => pl.Id == Revealed)) Revealed = null;
            var pos = res.Labels.ToDictionary(l => l.Id);
            foreach (var lv in Loot.Values)
            {
                if (lv.Label == null) continue;
                var show = pos.TryGetValue(lv.G.Id, out var l);
                lv.Label.gameObject.SetActive(show); lv.LabelBg.enabled = show;
                if (!show) continue;
                // 라벨 상자 (l.X,l.Y 왼쪽 위, 크기 l.W×l.H) — 글자는 가운데
                lv.LabelBg.transform.position = Coords.Screen(l.X, l.Y + l.H / 2);   // 흰 점 피벗 = 왼쪽 가운데
                if (lv.PaperTag) { lv.LabelBg.transform.localScale = Vector3.one; lv.LabelBg.size = new Vector2(Coords.U(l.W), Coords.U(l.H)); }
                else lv.LabelBg.transform.localScale = new Vector3(Coords.U(l.W), Coords.U(l.H), 1);
                lv.Label.transform.position = Coords.Screen(l.X + l.W / 2, l.Y + l.H / 2);
            }
            var keep = new HashSet<int>(res.Collapsed.Select(c => c.Id));
            foreach (var id in collapsedTexts.Keys.Where(id => !keep.Contains(id)).ToList()) { var (t, bg) = collapsedTexts[id]; if (t) UnityEngine.Object.Destroy(t.gameObject); if (bg) UnityEngine.Object.Destroy(bg.gameObject); collapsedTexts.Remove(id); }
            foreach (var c in res.Collapsed)
            {
                var cartoon = ArtLib.IsCartoon; var text = PileText(c, cartoon);
                if (!collapsedTexts.TryGetValue(c.Id, out var ct))
                {
                    var t = WorldText.Make(root, text, 13, cartoon ? InkStyle.C(InkStyle.UiDark ? InkStyle.DarkText : InkStyle.Ink) : Coords.Css("#e8d8b0"), InkStyle.WorldText + 5, shadow: false);
                    if (collapsedBase == Vector3.zero) collapsedBase = t.transform.localScale;
                    t.transform.localScale = collapsedBase * labelK;
                    var bg = pool.Spawn("LabelBg", null, "pileBg").GetComponent<SpriteRenderer>(); bg.sortingOrder = InkStyle.WorldText + 4;
                    if (cartoon) PilePaper(bg); else bg.color = new Color(30 / 255f, 22 / 255f, 12 / 255f, 0.9f);
                    collapsedTexts[c.Id] = ct = (t, bg);
                }
                WorldText.Set(ct.t, text);
                ct.t.transform.position = Coords.Screen(c.X + c.W / 2, c.Y + c.H / 2);
                ct.bg.transform.position = Coords.Screen(c.X, c.Y + c.H / 2);
                if (ct.bg.drawMode == SpriteDrawMode.Sliced) { ct.bg.transform.localScale = Vector3.one; ct.bg.size = new Vector2(Coords.U(c.W), Coords.U(c.H)); }
                else ct.bg.transform.localScale = new Vector3(Coords.U(c.W), Coords.U(c.H), 1);
            }
            if (labelLines == null) labelLines = Gfx.Make(root, "labelLines", InkStyle.WorldText + 3);
            labelLines.Clear();
            foreach (var l in res.Labels.Concat(res.Collapsed))
            {
                double fx = l.X + l.W / 2, fy = l.Y + l.H;
                if (JsMath.Hypot(fx - l.AnchorX, fy - l.AnchorY) > 16) labelLines.Line(fx, fy, l.AnchorX, l.AnchorY - 4, 1, 0xd8c8a0, 0.45);
            }
            labelLines.Apply();
            // u0.19.2 전투 중 / u0.21.0 평소 빛기둥 — 라벨 아래 층(글자를 가로지르지 않게), 흰 텍스처(원래 색)
            if (beamLines == null) beamLines = Gfx.Make(root, "beamLines", InkStyle.WorldText - 2).White();
            beamLines.Clear(); Beacons(beamLines, res); beamLines.Apply();
        }
        /// <summary>web Loot.itemAtScreen: 보이는 라벨 위(label) / 라벨이 숨은 아이템 그림 근처(sprite) / 둘 다(any)</summary>
        public GroundItem ItemAtScreen(double sx, double sy, string mode = "any", double radius = 0)
        {
            var pad = LabelLayout.LABELS.ClickPadY;
            if (mode != "sprite")
            {
                foreach (var l in layout.Labels)
                {
                    if (!Loot.TryGetValue(l.Id, out var lv) || lv.Label == null || !lv.Label.gameObject.activeSelf) continue;
                    var t = lv.G.Drop.Type; if (t == "globe" || t == "crystal") continue;
                    if (sx >= l.X && sx <= l.X + l.W && sy >= l.Y - pad && sy <= l.Y + l.H + pad) return lv.G;
                }
                if (mode == "label") return null;
            }
            var R = radius > 0 ? radius : (double)Controls.CONTROLS["spritePickRadius"];
            GroundItem best = null; var bd = R * R;
            foreach (var lv in Loot.Values)
            {
                var t = lv.G.Drop.Type; if (t == "globe" || t == "crystal") continue;
                if (mode == "sprite" && lv.Label != null && lv.Label.gameObject.activeSelf) continue;
                var p = Iso.TileToScreen(lv.G.X, lv.G.Y); double dx = p.X - sx, dy = p.Y - sy; var d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = lv.G; }
            }
            return best;
        }

        /// <summary>접힌 더미 라벨 아래의 더미 (클릭 → 공개)</summary>
        public Pile PileAtScreen(double sx, double sy)
        {
            var pad = LabelLayout.LABELS.ClickPadY;
            foreach (var c in layout.Collapsed) if (sx >= c.X && sx <= c.X + c.W && sy >= c.Y - pad && sy <= c.Y + c.H + pad) return layout.Piles.FirstOrDefault(p => p.Id == c.Id);
            return null;
        }

        LootView MakeLoot(GroundItem g)
        {
            var type = g.Drop.Type;
            var tex = type == "gold" ? "gold" : type == "globe" ? "globe" : type == "crystal" ? "shard" : type == "item" || type == "rune" ? "fragment" : "fragment";
            var parts = pool.Spawn("Loot", null, "loot").GetComponent<LootParts>();
            var sr = parts.Icon;
            sr.sprite = ArtLib.Code(tex);
            if (ArtLib.IsCartoon && (type == "gold" || type == "globe")) { var pk = PickupSprite(g, sr.sprite); if (pk) sr.sprite = pk; }   // u0.19.2 그림 골드·회복 병 (EntityViews.Labels.cs)
            // 장비·석판·소모품은 아이템 아이콘 그대로 (web ensureIconTexture)
            if ((type == "item" || type == "rune" || type == "consumable") && g.Drop.Item != null) sr.sprite = UI.ItemArt.Sprite(g.Drop.Item);
            sr.transform.localScale = Vector3.one * (float)g.Scale;
            if (type == "crystal") sr.color = Coords.Col(0xb080ff);
            var lv = new LootView { G = g, Parts = parts, Sprite = sr };
            var hasLabel = !string.IsNullOrEmpty(g.Text);
            parts.SetLabel(hasLabel ? g.Text : null, Coords.Css(g.Css ?? "#ffffff"));
            if (hasLabel) { lv.Label = parts.Label; lv.LabelBg = parts.LabelBg; if (ArtLib.IsCartoon) PaperLabel(lv); ScaleLabel(lv); }
            return lv;
        }

        static string Hex(uint c) => c.ToString("X6");

        void SyncPortals()
        {
            var ex = s.Exit; var pl = s.World.Player;
            var key = Keybinds.KeyLabel(GameRunner.Instance != null && GameRunner.Instance.Input.Keymap != null ? GameRunner.Instance.Input.Keymap.Get("interact") : "E");
            // web updateGateLabels: 가까우면 또렷하게 · 조금 크게
            void Hi(TMPro.TextMeshPro lab, double x, double y)
            {
                var near = JsMath.Hypot(pl.X - x, pl.Y - y) <= GameSession.INTERACT_R + 0.6;
                var c = lab.color; c.a = near ? 1 : 0.6f; lab.color = c;
                if (!baseScale.TryGetValue(lab, out var b0)) baseScale[lab] = b0 = lab.transform.localScale;
                lab.transform.localScale = b0 * (near ? 1.12f : 1f);
            }
            void Place(TMPro.TextMeshPro lab, double x, double y, double lift) { var p = Iso.TileToScreen(x, y); lab.transform.position = Coords.Screen(p.X, p.Y - lift); }
            if (ex != null)
            {
                var boss = s.Run.MapIndex + 1 == GameSession.BOSS_MAP;
                if (exitImg == null) { exitImg = Img("Exit", "portal", "exit"); if (boss) exitImg.color = Coords.Col(0xc080ff); }
                At(exitImg, ex.X, ex.Y, 0.5); FxBlend.Apply(exitImg);
                if (!ex.Open) exitImg.color = new Color(0.5f, 0.5f, 0.6f, 0.45f);
                var text = boss ? $"보스방 — 저주받은 대제사장 ({key})" : $"▼ 지하 {JsFmt.Num(s.Run.Depth)}층 다음 구역 ({key})";
                if (exitLabel == null) exitLabel = WorldText.Make(root, text, 14, Coords.Css(boss ? "#d8a0ff" : "#9fd0ff"), InkStyle.WorldText + 10);
                WorldText.Set(exitLabel, text);
                exitLabel.gameObject.SetActive(ex.Open);
                Place(exitLabel, ex.X, ex.Y, 96); if (ex.Open) Hi(exitLabel, ex.X, ex.Y);
            }
            if (s.Sealed != null)
            {
                if (sealedImg == null) { sealedImg = Img("Sealed", "ring", "sealed"); sealedImg.color = Coords.Col(0x7fd0ff, 0.8f); sealedImg.transform.localScale = Vector3.one * 1.6f; }
                var sp = Iso.TileToScreen(s.Sealed.X, s.Sealed.Y); sealedImg.transform.position = Coords.Screen(sp.X, sp.Y); sealedImg.sortingOrder = Coords.Order(-3600);
                var a = 0.6f + 0.2f * Mathf.Cos(Time.time * Mathf.PI / 1.1f); sealedImg.color = Coords.Col(0x7fd0ff, a);
                if (sealedLabel == null) sealedLabel = WorldText.Make(root, $"무너진 갱 [{key}]", 13, Coords.Css("#9fd0ff"), InkStyle.WorldText + 10);
                Place(sealedLabel, s.Sealed.X, s.Sealed.Y, 34);
            }
            while (portalImgs.Count < s.Portals.Count) portalImgs.Add(Img("Portal", "portal", "bossPortal"));
            for (int i = 0; i < s.Portals.Count; i++)
            {
                var p = s.Portals[i]; At(portalImgs[i], p.X, p.Y, 0.5); FxBlend.Apply(portalImgs[i]);
                portalImgs[i].color = p.Kind == "rope" ? Coords.Col(0xffe0a0) : Coords.Col(0xc0a0ff);
                var text = p.Kind == "rope" ? $"⌂ 탈출 밧줄 — 지상으로 ({key})" : $"✦ 심연의 균열 — 지하 {JsFmt.Num(s.Run.Depth + 1)}층 ({key})";
                if (portalLabels.Count <= i) portalLabels.Add(WorldText.Make(root, text, 14, Coords.Css(p.Kind == "rope" ? "#ffd090" : "#d0a0ff"), InkStyle.WorldText + 10));
                WorldText.Set(portalLabels[i], text);
                Place(portalLabels[i], p.X, p.Y, 96); Hi(portalLabels[i], p.X, p.Y);
            }
            // web updateTargetRing: 커서 아래 몬스터 발밑 붉은 링
            var m = s.Ctrl.Hovered;
            if (targetRing == null) { targetRing = Img("TargetRing", "ring", "targetRing"); targetRing.color = Coords.Col(0xff3a3a, 0.9f); targetRing.sortingOrder = Coords.Order(-3500); }
            var showRing = m != null && !m.Dead && !s.Modal;
            targetRing.enabled = showRing;
            if (showRing)
            {
                var mp = Iso.TileToScreen(m.X, m.Y); targetRing.transform.position = Coords.Screen(mp.X, mp.Y);
                var sc = (float)(m.Radius * 2.6 * (1 + Math.Sin(Time.time * 1000 / 90) * 0.06) * 0.75);
                targetRing.transform.localScale = new Vector3(sc, sc, 1);
            }
        }

        public void Destroy() { UnityEngine.Object.Destroy(root.gameObject); }
    }
}
