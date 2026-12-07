// 골든 장면 2: mapgen · pathfinding · labels · progression
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using static Game.Core.Tests.Golden.G;

namespace Game.Core.Tests.Golden
{
    public static partial class Scenarios
    {
        static JObject MapOut(GameMap m)
        {
            var sb = new StringBuilder(m.Tiles.Length); foreach (var t in m.Tiles) sb.Append((char)('0' + t));
            double bfs = 0; foreach (var d in MapGen.BfsDistances(m, m.Start)) bfs += d;
            return new JObject
            {
                ["w"] = m.Width, ["h"] = m.Height, ["tiles"] = sb.ToString(), ["rooms"] = J(m.Rooms), ["start"] = V(m.Start), ["exit"] = V(m.Exit), ["extract"] = V(m.Extract),
                ["corridors"] = J(m.Corridors), ["deco"] = new JArray(m.Rooms.Select(rr => J(MapGen.DecorationSpots(m, rr)))), ["bfs"] = bfs,
            };
        }
        static Dictionary<string, JToken> MapgenS()
        {
            var o = new Dictionary<string, JToken>();
            for (int seed = 1; seed <= 50; seed++)
            {
                var m = MapGen.GenerateField(new Rng(seed));
                var res = MapOut(m);
                if (seed <= 12)
                {
                    int depth = 1 + (seed % 4);
                    res["traps"] = J(Traps.PlaceTraps(m, new Rng(seed + 100), depth));
                    res["breakables"] = J(Breakables.PlaceBreakables(m, new Rng(seed + 200), depth, new List<Vec> { new Vec(m.Start.X + 2, m.Start.Y) }));
                    res["edge"] = new JArray(m.Rooms.Select(rr => J(Breakables.EdgeSpots(m, rr))));
                    var dr = new Rng(seed + 300);
                    res["digPlan"] = J(Dig.DigPlanForFloor(dr, depth));
                    res["digSites"] = J(Dig.PlaceDigSites(m, dr, 4));
                    res["extract2"] = V(MapGen.PickExtractSpot(m));
                }
                o[$"map_{seed}"] = res;
            }
            o["boss"] = MapOut(MapGen.GenerateBossArena());
            return o;
        }

        static Dictionary<string, JToken> PathS()
        {
            var o = new Dictionary<string, JToken>();
            for (int seed = 1; seed <= 10; seed++)
            {
                var m = MapGen.GenerateField(new Rng(seed)); var fl = m.FloorTiles(); var r = new Rng(seed + 50); var res = new JArray();
                for (int k = 0; k < 20; k++)
                {
                    var a = r.Pick(fl); var b = r.Pick(fl);
                    var fx = a.X + r.Range(-0.4, 0.4); var fy = a.Y + r.Range(-0.4, 0.4); var from = new Vec(fx, fy);
                    var tx = b.X + r.Range(-2, 2); var ty = b.Y + r.Range(-2, 2); var to = new Vec(tx, ty);
                    var path = Pathfinding.FindPath(m, from, to);
                    res.Add(new JObject
                    {
                        ["from"] = V(from), ["to"] = V(to), ["path"] = path == null ? null : new JArray(path.Select(V)), ["line"] = Pathfinding.LineWalkable(m, from, to),
                        ["near"] = V(Pathfinding.NearestFloor(m, JsMath.Round(to.X) + 3, JsMath.Round(to.Y), 3)),
                    });
                }
                var col = new JArray();
                for (int k = 0; k < 40; k++)
                {
                    var a = r.Pick(fl); var x = a.X + r.Range(-1.2, 1.2); var y = a.Y + r.Range(-1.2, 1.2);
                    var rw = Collision.ResolveWalls(m, x, y, 0.35);
                    var dx = r.Range(-2, 2); var dy = r.Range(-2, 2);
                    col.Add(new JObject { ["x"] = x, ["y"] = y, ["res"] = V(rw), ["sweep"] = V(Collision.SweepCircle(m, x, y, dx, dy, 0.3)), ["w"] = m.WalkableR(x, y, 0.3) });
                }
                o[$"path_{seed}"] = new JObject { ["res"] = res, ["col"] = col };
            }
            return o;
        }

        static Dictionary<string, JToken> LabelsS()
        {
            var o = new Dictionary<string, JToken>();
            for (int i = 0; i < 100; i++)
            {
                int seed = 1300 + i; var r = new Rng(seed); int n = 1 + (i % 25); var items = new List<LabelInput>();
                for (int k = 0; k < n; k++)
                {
                    double tx = r.Range(0, 8), ty = r.Range(0, 8); var s = Iso.TileToScreen(tx, ty); var rank = r.Int(0, 9);
                    items.Add(new LabelInput { Id = 10 + k * 3, Tx = tx, Ty = ty, Sx = s.X, Sy = s.Y, W = r.Int(60, 180), H = 18, Rank = rank, Notable = rank >= 6 });
                }
                var piles = LabelLayout.BuildPiles(items);
                var opt = new LabelOptions
                {
                    ShowAll = i % 4 == 0,
                    Revealed = i % 3 == 0 && piles.Count > 0 ? piles[i % piles.Count].Id : (int?)null,
                    CollapsedSize = i % 5 == 0 ? new Rect4(0, 0, 120, 20) : null,
                    Viewport = i % 2 == 0 ? new Rect4(-100, -60, 500, 300) : null,
                };
                o[$"lbl_{i}"] = new JObject { ["piles"] = J(piles), ["layout"] = J(LabelLayout.LayoutLabels(items, opt)) };
            }
            {
                var m = MapGen.GenerateField(new Rng(1));
                for (int i = 0; i < 20; i++)
                {
                    var r = new Rng(1400 + i); var fl = m.FloorTiles(); var c = r.Pick(fl); var ex = new List<Vec>();
                    for (int k = 0; k < i % 6; k++) { var x = c.X + r.Range(-1, 1); var y = c.Y + r.Range(-1, 1); ex.Add(new Vec(x, y)); }
                    o[$"spread_{i}"] = new JArray(LabelLayout.SpreadDrops(c.X, c.Y, 1 + (i % 8), ex, (x, y) => m.WalkableR(x, y, 0.2)).Select(V));
                }
            }
            var sock = new JArray();
            for (int w = 1; w <= 2; w++) for (int h = 1; h <= 4; h++) for (int n = 0; n <= 6; n++)
                        sock.Add(new JObject { ["w"] = w, ["h"] = h, ["n"] = n, ["pos"] = new JArray(SocketLayout.SocketPositions(w, h, n).Select(V)), ["d"] = SocketLayout.SocketDiameter(w, h, n) });
            o["sockets"] = sock;
            return o;
        }

        static BuildState CloneState(BuildState s) => new BuildState { Skills = new List<string>(s.Skills), Slots = new List<string>(s.Slots), Cards = new CardStacks(s.Cards), MainSkill = s.MainSkill, Tag = s.Tag };
        static JObject StateOut(BuildState s) => new JObject { ["skills"] = J(s.Skills), ["slots"] = J(s.Slots), ["cards"] = J(s.Cards), ["mainSkill"] = s.MainSkill, ["tag"] = s.Tag };
        static Dictionary<string, JToken> ProgressionS()
        {
            var o = new Dictionary<string, JToken>();
            var wts = GameData.WEAPON_TYPES.KeysInOrder();
            for (int i = 0; i < 300; i++)
            {
                int seed = 1500 + i; var r = new Rng(seed);
                var wt = wts[i % wts.Count]; var tag = GameData.WEAPON_TYPES[wt].Tag; var main = GameData.WEAPON_TYPES[wt].Mains.KeysInOrder()[0];
                var usable = GameData.SKILLS.Where(s => s.Kind != "main" && Weapons.SkillUsable(s.Id, tag) && s.Hidden != true).ToList();
                var skills = new List<string>(); foreach (var s in usable) if (r.Chance(i % 4 == 0 ? 0 : 0.25)) skills.Add(s.Id);
                var actives = skills.Where(s => GameData.GetSkill(s).Kind == "active").ToList();
                var slots = Enumerable.Range(0, 4).Select(k => k < actives.Count ? actives[k] : null).ToList();
                var cards = new CardStacks();
                foreach (var c in GameData.CARDS) if ((c.Skill == main || skills.Contains(c.Skill)) && r.Chance(0.2)) cards[c.Id] = 1;
                var st = new BuildState { Skills = skills, Slots = slots, Cards = cards, MainSkill = main, Tag = tag };
                var ch = Progression.RollChoices(r, st);
                var after = CloneState(st);
                int idx = ch.Count > 0 ? Progression.ApplyChoice(after, ch[0], i % 4) : -2;
                o[$"lv_{i}"] = new JObject
                {
                    ["choices"] = J(ch), ["applied"] = idx, ["state"] = StateOut(after),
                    ["info"] = new JArray(ch.Select(c => { var x = Progression.ChoiceInfo(c); return new JObject { ["skillId"] = x.SkillId, ["card"] = x.Card?.Id }; })),
                };
            }
            return o;
        }
    }
}
