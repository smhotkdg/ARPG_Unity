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
    public class EntityViews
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
        readonly List<(GameObject go, double left)> dying = new List<(GameObject, double)>();
        SpriteRenderer exitImg, sealedImg; readonly List<SpriteRenderer> portalImgs = new List<SpriteRenderer>();
        double now;
        public bool ShowAllLabels;

        public class LootView { public GroundItem G; public SpriteRenderer Sprite; public TextMesh Label; public SpriteRenderer LabelBg; public double T; }

        public EntityViews(GameSession session, Transform parent)
        {
            s = session; root = new GameObject("Entities").transform; root.SetParent(parent, false);
        }

        SpriteRenderer Img(string key, string name = null)
        {
            var go = new GameObject(name ?? key); go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = ArtLib.Code(key); return sr;
        }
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
            var v = new ActorView(root, m.Def.Id, sp, scale, hpBar: !isBoss && m.Breakable == null, labelText: elite != null ? $"{elite.Name} {m.Def.Name}" : null, labelColor: "#8fb4ff", tint: tint, flying: m.Def.Behavior == "swarm", bigShadow: m.Def.Id == "cursed_high_priest");
            Monsters[m] = v;
            return v;
        }

        public ActorView ViewOf(Actor a) => a is Monster m && Monsters.TryGetValue(m, out var v) ? v : null;

        public void Sync(double dt, FxView fx)
        {
            now += dt; var w = W; var nowMs = w.Time * 1000;
            // ---- 몬스터 ----
            var alive = new HashSet<Monster>(w.Monsters);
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
                v.Tick(dt);
            }
            foreach (var m in Monsters.Keys.Where(k => !alive.Contains(k)).ToList())
            {
                var v = Monsters[m]; Monsters.Remove(m);
                var corpse = fx.Corpses.FirstOrDefault(e => e.Actor == m && e.Kind == FxKind.Corpse);
                var rubble = fx.Corpses.FirstOrDefault(e => e.Actor == m && e.Kind == FxKind.Rubble);
                fx.Corpses.RemoveAll(e => e.Actor == m);
                if (rubble != null && m.Breakable != null)
                {
                    v.Body.sprite = ArtLib.Code("brk_rubble_" + m.Breakable.Type); v.SetHp(0);
                    dying.Add((v.Root, 8));
                }
                else if (corpse != null) StartCorpse(v, corpse);
                else dying.Add((v.Root, 0.25));
            }
            for (int i = dying.Count - 1; i >= 0; i--)
            {
                var (go, left) = dying[i]; left -= dt;
                if (!go) { dying.RemoveAt(i); continue; }
                if (left <= 0) { UnityEngine.Object.Destroy(go); dying.RemoveAt(i); }
                else dying[i] = (go, left);
            }
            // ---- 몬스터 투사체 ----
            SyncSet(proj, w.Projectiles, p => p.Id, p => Img("arrow"), (p, sr) => { At(sr, p.X, p.Y, 1.5, 30); sr.transform.rotation = ActorView.Rot(ScreenAng(p.Vx, p.Vy)); });
            SyncSet(pproj, w.PlayerProjectiles.Where(p => !p.Ended).ToList(), p => p.Id, p =>
            {
                var sr = Img(p.Texture ?? "arrow"); if (p.Tint.HasValue) sr.color = Coords.Col(p.Tint.Value);
                sr.transform.localScale = Vector3.one * (float)p.Scale; return sr;
            }, (p, sr) =>
            {
                At(sr, p.X, p.Y, 1.5, 30);
                var ang = p.Spin.HasValue ? now * p.Spin.Value * 180 / Math.PI : ScreenAng(p.Vx, p.Vy);
                sr.transform.rotation = ActorView.Rot(ang);
            });
            SyncSet(traps, w.Traps, t => t.Id, t => Img("trap"), (t, sr) => { At(sr, t.X, t.Y, -1); sr.sortingOrder = -28000; });
            SyncSet(banners, w.Banners, b => b.Id, b => Img("banner"), (b, sr) => At(sr, b.X, b.Y, 1));
            SyncSet(props, w.Props.Where(p => p.Alive).ToList(), p => p.Id, p =>
            {
                var sr = Img(p.Kind == "turret" ? "spike" : "glow", p.Kind); sr.color = Coords.Col(p.Color); return sr;
            }, (p, sr) => At(sr, p.X, p.Y, 1, p.Kind == "turret" ? 0 : 20 + Math.Sin(now * 4) * 4));
            SyncFields(w);
            SyncLoot(dt, fx);
            SyncPortals();
        }

        void SyncSet<T>(Dictionary<int, SpriteRenderer> views, IList<T> items, Func<T, int> id, Func<T, SpriteRenderer> make, Action<T, SpriteRenderer> place)
        {
            var seen = new HashSet<int>();
            foreach (var it in items)
            {
                var k = id(it); seen.Add(k);
                if (!views.TryGetValue(k, out var sr)) views[k] = sr = make(it);
                place(it, sr);
            }
            foreach (var k in views.Keys.Where(k => !seen.Contains(k)).ToList()) { if (views[k]) UnityEngine.Object.Destroy(views[k].gameObject); views.Remove(k); }
        }

        void SyncFields(World w)
        {
            var seen = new HashSet<int>();
            foreach (var f in w.Fields)
            {
                seen.Add(f.Id);
                if (fields.ContainsKey(f.Id)) continue;
                var go = new GameObject("field"); go.transform.SetParent(root, false);
                foreach (var p in f.Pts)
                {
                    var c = new GameObject("disc"); c.transform.SetParent(go.transform, false);
                    var sr = c.AddComponent<SpriteRenderer>(); sr.sprite = ArtLib.Code("disc"); sr.color = Coords.Col(f.Color, 0.3f); sr.sortingOrder = -29400;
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
            var c = go.AddComponent<CorpseAnim>(); c.Init(v, from, to, (float)dur);
            dying.Add((go, dur + 0.6));
        }

        void SyncLoot(double dt, FxView fx)
        {
            var items = s.Loot.Items; var seen = new HashSet<int>();
            var player = W.Player;
            foreach (var g in items)
            {
                seen.Add(g.Id);
                if (!Loot.TryGetValue(g.Id, out var lv)) Loot[g.Id] = lv = MakeLoot(g);
                lv.T += dt;
                var p = Iso.TileToScreen(g.X, g.Y);
                if (!g.Landed && g.From != null)
                {
                    var fp = Iso.TileToScreen(g.From.X, g.From.Y); var k = Math.Min(1, lv.T / 0.38);
                    var x = fp.X + (p.X - fp.X) * k; var top = Math.Min(fp.Y, p.Y) - 40;
                    var y = k < 0.5 ? fp.Y + (top - fp.Y) * (1 - (1 - k * 2) * (1 - k * 2)) : top + (p.Y - top) * ((k * 2 - 1) * (k * 2 - 1));
                    lv.Sprite.transform.position = Coords.Screen(x, y); lv.Sprite.transform.rotation = ActorView.Rot(g.Rot * 180 / Math.PI + 360 * k);
                }
                else { lv.Sprite.transform.position = Coords.Screen(p.X, p.Y); lv.Sprite.transform.rotation = ActorView.Rot(g.Rot * 180 / Math.PI); }
                lv.Sprite.sortingOrder = Coords.Order(Iso.DepthOf(g.X, g.Y, 0.2));
                if (lv.Label != null)
                {
                    var near = Iso.Dist(player.Pos, new Vec(g.X, g.Y)) < 2.5;
                    var show = g.Landed && !string.IsNullOrEmpty(g.Text) && (g.Notable || ShowAllLabels || near || s.Profile.Settings.AlwaysLabels);
                    lv.Label.gameObject.SetActive(show); lv.LabelBg.enabled = show;
                    if (show)
                    {
                        lv.Label.transform.position = Coords.Screen(p.X, p.Y - 30);
                        var b = lv.Label.GetComponent<MeshRenderer>().bounds;
                        lv.LabelBg.transform.position = new Vector3(b.center.x, b.center.y, 0);
                        lv.LabelBg.transform.localScale = new Vector3(b.size.x + Coords.U(10), b.size.y + Coords.U(4), 1);
                    }
                }
            }
            foreach (var k in Loot.Keys.Where(k => !seen.Contains(k)).ToList())
            {
                var lv = Loot[k]; if (lv.Sprite) UnityEngine.Object.Destroy(lv.Sprite.gameObject); if (lv.Label) UnityEngine.Object.Destroy(lv.Label.gameObject); if (lv.LabelBg) UnityEngine.Object.Destroy(lv.LabelBg.gameObject);
                Loot.Remove(k);
            }
        }
        LootView MakeLoot(GroundItem g)
        {
            var type = g.Drop.Type;
            var tex = type == "gold" ? "gold" : type == "globe" ? "globe" : type == "crystal" ? "shard" : type == "item" || type == "rune" ? "fragment" : "fragment";
            var sr = Img(tex, "loot");
            sr.transform.localScale = Vector3.one * (float)(type == "item" || type == "rune" ? 1 : g.Scale);
            if (type == "crystal") sr.color = Coords.Col(0xb080ff);
            if (type == "item" || type == "rune") sr.color = Coords.Css(g.Css ?? "#ffffff");
            var lv = new LootView { G = g, Sprite = sr };
            if (!string.IsNullOrEmpty(g.Text))
            {
                lv.Label = WorldText.Make(root, g.Text, 13, Coords.Css(g.Css ?? "#ffffff"), 30500, shadow: false);
                lv.LabelBg = Img("px", "labelBg"); lv.LabelBg.sprite = ActorView.White; lv.LabelBg.color = new Color(0, 0, 0, 0.78f); lv.LabelBg.sortingOrder = 30499;
                lv.LabelBg.transform.SetParent(root, false);
            }
            return lv;
        }

        void SyncPortals()
        {
            var ex = s.Exit;
            if (ex != null)
            {
                if (exitImg == null) exitImg = Img("portal", "exit");
                At(exitImg, ex.X, ex.Y, 0.5);
                exitImg.color = ex.Open ? Color.white : new Color(0.5f, 0.5f, 0.6f, 0.45f);
            }
            if (s.Sealed != null)
            {
                if (sealedImg == null) { sealedImg = Img("portal", "sealed"); sealedImg.color = new Color(0.4f, 0.3f, 0.3f, 0.5f); }
                At(sealedImg, s.Sealed.X, s.Sealed.Y, 0.5);
            }
            while (portalImgs.Count < s.Portals.Count) portalImgs.Add(Img("portal", "bossPortal"));
            for (int i = 0; i < s.Portals.Count; i++)
            {
                var p = s.Portals[i]; At(portalImgs[i], p.X, p.Y, 0.5);
                portalImgs[i].color = p.Kind == "rope" ? Coords.Col(0xffe0a0) : Coords.Col(0xc0a0ff);
            }
        }

        public void Destroy() { UnityEngine.Object.Destroy(root.gameObject); }
    }

    /// <summary>시체: 몸이 넘어지며 흐려진다 (멀리 날려가면 그 자리까지 포물선)</summary>
    public class CorpseAnim : MonoBehaviour
    {
        ActorView v; Vector3 from, to; float dur, t;
        public void Init(ActorView view, Vector3 f, Vector3 x, float d) { v = view; from = f; to = x; dur = d; v.SetHp(0); }
        void Update()
        {
            t += Time.deltaTime; var k = Mathf.Clamp01(t / dur);
            var p = Vector3.Lerp(from, to, 1 - (1 - k) * (1 - k)); p.y += Mathf.Sin(k * Mathf.PI) * (to != from ? 0.5f : 0);
            transform.position = p;
            var side = v.Body.flipX ? -1 : 1;
            v.Body.transform.localRotation = ActorView.Rot(78 * side * Mathf.Min(1, t / 0.15f));
            v.SetAlpha(Mathf.Clamp01(1 - (t - dur) / 0.6f));
        }
    }
}
