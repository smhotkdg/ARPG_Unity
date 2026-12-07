// 골든 장면 4: save(마이그레이션) · handAnims · misc(combat·rightClick·facing·controls·keybinds·portals·resonance)
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using static Game.Core.Tests.Golden.G;

namespace Game.Core.Tests.Golden
{
    public static partial class Scenarios
    {
        // ===================== save =====================
        static string Old(Dictionary<string, string> t, int i) { var ks = t.Keys.ToList(); return ks[i % ks.Count]; }
        static string Str(JToken t) => t.ToString(Formatting.None);
        static Dictionary<string, JToken> SaveS()
        {
            var o = new Dictionary<string, JToken>();
            var T = IdMap.TABLET_IDS; var I = IdMap.INCANTATION_IDS; var B = IdMap.BASE_IDS; var U = IdMap.UNIQUE_IDS; var RS = IdMap.RESONANCE_IDS; var W = IdMap.WEAPON_TYPE_IDS;
            for (int i = 0; i < 8; i++)
            {
                var sword = new JObject { ["kind"] = "equip", ["baseId"] = Old(B, i), ["rarity"] = "normal", ["name"] = "x", ["affixes"] = new JArray(), ["sockets"] = 2, ["socketed"] = new JArray(Old(T, i), Old(T, i + 1)) };
                if (i % 2 != 0) sword["runeword"] = Old(I, i);
                if (i % 4 == 1) sword["rwRolls"] = new JArray(10, 9);
                var uniq = new JObject { ["kind"] = "equip", ["baseId"] = Old(B, i + 3), ["rarity"] = "unique", ["name"] = "u", ["uniqueId"] = Old(U, i), ["affixes"] = new JArray(), ["sockets"] = 0, ["socketed"] = new JArray() };
                var v2 = new JObject
                {
                    ["version"] = 2, ["runeStorage"] = new JObject { [Old(T, i)] = 2, [Old(T, i + 2)] = 1 }, ["pouch"] = new JArray(Old(T, i + 4)), ["codex"] = new JArray(Old(I, i), Old(I, i + 1)),
                    ["hints"] = new JObject { [Old(I, i + 2)] = 2 }, ["fragments"] = 3, ["gold"] = 777,
                    ["resonances"] = new JArray(Old(RS, i)), ["resonanceHints"] = new JObject { [Old(RS, i + 1)] = 1 },
                    ["stash"] = new JObject { ["cols"] = 10, ["rows"] = 8, ["entries"] = new JArray(new JObject { ["item"] = uniq.DeepClone(), ["x"] = 0, ["y"] = 0 }, new JObject { ["item"] = new JObject { ["kind"] = "rune", ["runeId"] = Old(T, i + 5) }, ["x"] = 3, ["y"] = 0 }) },
                    ["safePouch"] = new JObject { ["cols"] = 2, ["rows"] = 2, ["entries"] = new JArray() }, ["loadout"] = new JObject { ["weapon"] = sword, ["helm"] = null },
                    ["collector"] = new JArray(new JObject { ["type"] = "runes", ["rune"] = Old(T, i + 6), ["count"] = 3 }, new JObject { ["type"] = "mainSkill", ["skill"] = "x", ["weaponType"] = Old(W, i) }),
                    ["gallery"] = new JArray(uniq.DeepClone()), ["stats"] = new JObject { ["runs"] = 5, ["maxDepth"] = 3 }, ["settings"] = new JObject { ["shake"] = 3, ["unknownKey"] = "keep" },
                };
                Reseed(4000 + i);
                var kv = new MemorySaveStore(); kv.SetItem(Save.SAVE_KEY_V2, Str(v2));
                var p = Save.LoadProfile(kv);
                o[$"v2_{i}"] = new JObject { ["profile"] = ProfileOut(p), ["written"] = kv.GetItem(Save.SAVE_KEY) != null, ["migrated"] = IdMap.MigrateSaveV2toV3((JObject)v2.DeepClone()) };
            }
            for (int i = 0; i < 4; i++)
            {
                var v1 = new JObject
                {
                    ["runeStorage"] = new JObject { [Old(T, i)] = 3 }, ["pouch"] = new JArray(Old(T, i + 1), Old(T, i + 1)), ["codex"] = new JArray(Old(I, i)), ["hints"] = new JObject { [Old(I, i + 3)] = 1 },
                    ["fragments"] = 4 + i, ["stats"] = new JObject { ["runs"] = 9, ["deaths"] = 2 }, ["settings"] = new JObject { ["autoPickup"] = false },
                };
                Reseed(4100 + i);
                var kv = new MemorySaveStore(); kv.SetItem(Save.SAVE_KEY_V1, Str(v1));
                o[$"v1_{i}"] = new JObject { ["profile"] = ProfileOut(Save.LoadProfile(kv)) };
            }
            for (int i = 0; i < 6; i++)
            {
                var p = RichProfile(4200 + i);
                p.Settings.Keybinds = new JsDict<JsDict<string>> { ["action"] = new JsDict<string> { ["dash"] = "F" } }; p.Settings.TutorialsSeen = new List<string> { "a" };
                p.JunkCart = i % 2 != 0 ? new JunkCart { Offers = new List<JunkOffer> { new JunkOffer { Slot = "helm", Rarity = "magic", Left = 2 } }, ArrivedAt = 3 } : null;
                var saved = Save.ToSaved(p);
                if (i % 2 == 0)
                {
                    saved.Remove("supplyMigrated");
                    foreach (var e in (JArray)saved["stash"]["entries"]) if ((string)e["item"]["kind"] == "equip") { ((JObject)e["item"]).Remove("rwRolls"); ((JObject)e["item"]).Remove("mainSkill"); }
                }
                if (i == 3) saved["settings"]["shakeV11"] = false;
                var json = Str(saved);
                Reseed(4300 + i);
                var kv = new MemorySaveStore(); kv.SetItem(Save.SAVE_KEY, json);
                o[$"v3_{i}"] = new JObject { ["profile"] = ProfileOut(Save.LoadProfile(kv)) };
            }
            {
                var kv = new MemorySaveStore(); kv.SetItem(Save.SAVE_KEY, "{broken");
                o["broken"] = new JObject { ["profile"] = ProfileOut(Save.LoadProfile(kv)) };
            }
            o["items"] = new JArray(
                IdMap.MigrateItemIds(new JObject { ["kind"] = "rune", ["runeId"] = Old(T, 0) }),
                IdMap.MigrateItemIds(new JObject { ["kind"] = "equip", ["baseId"] = Old(B, 2), ["socketed"] = new JArray(Old(T, 3)), ["runeword"] = Old(I, 1), ["uniqueId"] = "nope" }),
                IdMap.MigrateItemIds(new JObject { ["kind"] = "consumable", ["cid"] = "relic" }));
            return o;
        }

        // ===================== handAnims =====================
        static JObject SampleOut(AnimSample s) => new JObject { ["pose"] = s.Pose.ToJson(), ["phase"] = s.Phase, ["phaseT"] = s.PhaseT, ["done"] = s.Done, ["trail"] = s.Trail };
        static Dictionary<string, JToken> HandAnimsS()
        {
            var o = new Dictionary<string, JToken>();
            var eases = new[] { "quadIn", "quadOut", "cubicIn", "cubicOut", "sineInOut", "bounceOut", "linear", null };
            var ts = new[] { -0.2, 0, 0.1, 0.25, 0.36, 0.5, 0.72, 0.9, 0.95, 1, 1.3 };
            o["ease"] = new JArray(eases.Select(e => new JArray(ts.Select(t => (object)HandAnims.Ease(e, t)))));
            foreach (var prop in ((JObject)HandAnims.HAND["anims"]).Properties())
            {
                var def = HandAnims.Anim(prop.Name);
                var rest = HandAnims.RestPose("one", null); var start = HandAnims.RestPose("two", "shield");
                var scheds = new[] { new[] { 0.5, 0.2 }, new[] { 0.3, 0.05 }, new[] { 1.2, 0.6 }, new[] { 0.2, 0 }, new[] { 0.4, 0.4 } }.Select(a => HandAnims.AttackSchedule(def, a[0], a[1])).ToList();
                var scaled = new[] { HandAnims.ScaledSchedule(def), HandAnims.ScaledSchedule(def, 0.9), HandAnims.ScaledSchedule(def, 0) };
                var samples = new JArray(); var durs = scheds[0];
                for (double t = -0.05; t <= 0.8; t += 0.037) samples.Add(SampleOut(HandAnims.SampleAnim(def, durs, t, start, rest)));
                o[$"anim_{prop.Name}"] = new JObject { ["base"] = HandAnims.BaseDuration(def), ["scheds"] = J(scheds), ["scaled"] = J(scaled), ["samples"] = samples };
            }
            var grips = A(HandAnims.GripClass(false), HandAnims.GripClass(true, false), HandAnims.GripClass(true, true), HandAnims.GripClass(true, false, "shoot"), HandAnims.GripClass(true, true, "shoot"));
            var rests = new JArray(); foreach (var c in new[] { "one", "two", "pistol", "rifle", "none" }) foreach (var off in new[] { null, "shield", "lantern" }) rests.Add(HandAnims.RestPose(c, off).ToJson());
            var animFor = new JArray(new[] { "slash", "heavy", "shoot", "cast", "nope", "kick", "dig", "roll" }.Select(a => A(HandAnims.AnimFor(a), HandAnims.AnimFor(a, true))));
            var ang = new JArray();
            for (double a = -400; a <= 400; a += 13.7)
            {
                WeaponFrameInfo f1 = HandAnims.WeaponFrame(a, true), f2 = HandAnims.WeaponFrame(a, false);
                ang.Add(A(HandAnims.NormDeg(a), HandAnims.HandsInFront(a, true), HandAnims.HandsInFront(a, false), HandAnims.WeaponFlipped(a, true), HandAnims.WeaponFlipped(a, false),
                    HandAnims.RotFrame(a), HandAnims.RotFrame(a, 16), J(f1), J(f2), HandAnims.LerpDeg(a, -a * 0.7, 0.3), HandAnims.PoseAngle(a, 20, a > 0), V(HandAnims.HandPos(a, 15, 9, 2, a > 90))));
            }
            var carry = new JArray(new[] { "one", "two", "pistol", "rifle", "none", "x" }.Select(c => A(HandAnims.CarryAngle(c, false).HasValue ? (object)HandAnims.CarryAngle(c, false).Value : null, HandAnims.CarryAngle(c, true).HasValue ? (object)HandAnims.CarryAngle(c, true).Value : null)));
            var rp = new JArray(); for (int d = 0; d < 32; d += 3) rp.Add(V(HandAnims.RotPoint(24, 10, 40, 32, d, new Vec(3, 7))));
            o["misc"] = new JObject { ["grips"] = grips, ["rests"] = rests, ["animFor"] = animFor, ["ang"] = ang, ["carry"] = carry, ["rp"] = rp, ["lerp"] = HandAnims.LerpPose(HandAnims.ZERO_POSE, HandAnims.RestPose("rifle", null), 0.37).ToJson() };
            return o;
        }

        // ===================== misc =====================
        static JObject StaggerOut(StaggerState s) => (JObject)J(s);
        static Dictionary<string, JToken> MiscS()
        {
            var o = new Dictionary<string, JToken>();
            // combat
            {
                var mana = new JArray();
                for (int i = 0; i < 8; i++) { double got = 0; for (int k = 0; k < 6; k++) { var v = Combat.ManaFromHit(k, got, i % 2 == 1, i * 15); mana.Add(v); got += v; } }
                var stg = new JArray();
                foreach (var kind in new[] { "elite", "boss" })
                {
                    var s = Combat.NewStagger(1000, kind);
                    for (double t = 0; t < 30; t += 0.7)
                    {
                        var added = Combat.AddStagger(s, 90 + (t * 10) % 50, t, kind);
                        stg.Add(A(added, StaggerOut(s)));
                        Combat.DecayStagger(s, t + 0.35, 0.35);
                        var so = StaggerOut(s); so["st"] = Combat.IsStaggered(s, t + 0.4); stg.Add(so);
                    }
                }
                var tiers = new JArray(); for (int d = 0; d <= 60; d += 3) tiers.Add(A(Combat.HitTier(d, 100), Combat.HitTier(d, 100, strong: true), Combat.HitTier(d, 100, canFall: false), Combat.IsOverkill(d, 20)));
                var reacts = new JArray();
                for (int m = 0; m < 128; m += 5) for (int h = 0; h < 64; h += 7)
                    {
                        var S = new StatusSet { Frozen = (m & 1) != 0, Bleed = (m & 2) != 0, Burn = (m & 4) != 0, Poison = (m & 8) != 0, Stun = (m & 16) != 0, Staggered = (m & 32) != 0, Knockdown = (m & 64) != 0 };
                        var H = new HitFlags { Strong = (h & 1) != 0, Crit = (h & 2) != 0, Execute = (h & 4) != 0, Trap = (h & 8) != 0, Fire = (h & 16) != 0, Poison = (h & 32) != 0 };
                        reacts.Add(A(m, h, J(Combat.ReactionsFor(S, H).Select(x => x.Id).ToList())));
                    }
                var dm = new DamageMerger(); var merges = new JArray();
                for (int k = 0; k < 40; k++)
                {
                    var r = dm.Add(k % 3, 5 + k, k * 0.12, k % 7 == 0, k % 9 == 0 ? "reaction" : null);
                    merges.Add(A(r.Action, J(r.Entry)));
                    if (k % 10 == 9) dm.Prune(k * 0.12);
                }
                var shows = new JArray();
                foreach (var mode in new[] { "all", "merged", "crit", "off" })
                {
                    shows.Add(Combat.ShowDamageNumber(mode)); shows.Add(Combat.ShowDamageNumber(mode, crit: true)); shows.Add(Combat.ShowDamageNumber(mode, kind: "reaction"));
                    shows.Add(Combat.ShowDamageNumber(mode, kind: "normal")); shows.Add(Combat.ShowDamageNumber(mode, player: true));
                }
                var mc = new MassacreChain(); var mas = new JArray();
                foreach (var t in new[] { 0, 0.5, 1, 1.4, 2, 5, 5.1, 5.2, 9, 9.5 }) { mas.Add(mc.Kill(t)); var ex = mc.Expire(t + 1.5); mas.Add(ex.HasValue ? new JValue(ex.Value) : JValue.CreateNull()); }
                o["combat"] = new JObject { ["mana"] = mana, ["stg"] = stg, ["tiers"] = tiers, ["reacts"] = reacts, ["merges"] = merges, ["shows"] = shows, ["mas"] = mas };
            }
            // rightClick
            {
                var rcs = new JArray();
                var wts = new List<string> { null }; wts.AddRange(GameData.WEAPON_TYPES.KeysInOrder());
                foreach (var dig in new[] { true, false }) foreach (var wt in wts) foreach (var two in new[] { false, true }) foreach (var off in new[] { null, "shield", "lantern" })
                                rcs.Add(RightClick.ResolveRightClick(new RcContext { DigInReach = dig, WeaponType = wt, TwoHanded = two, Offhand = off }));
                var offs = J(GameData.BASES.Where(b => b.Slot == "shield").Select(b => RightClick.OffhandKind(new EquipItem { BaseId = b.Id })).ToList());
                var nums = new JArray(); var kinds = new[] { "normal", "elite", "boss" };
                for (double t = -0.1; t <= 2.5; t += 0.09)
                    nums.Add(A(RightClick.IsParry(0.3, 0.3 + t), RightClick.InFrontArc(0.2, t * 3), RightClick.BlockedDamage(100 * t, t * 10), RightClick.ChargeStage(t, (t * 30) % 40),
                        J(RightClick.ChargeStrike((int)JsMath.Round(t * 2))), RightClick.AimSwayAmp(t), RightClick.AimSway(t), J(RightClick.AimBonus(t, 12)),
                        J(RightClick.PullPlan(t * 4, JsList.At(kinds, (int)JsMath.Round(t * 10) % 3)))));
                o["rightClick"] = new JObject { ["rcs"] = rcs, ["offs"] = offs, ["nums"] = nums };
            }
            // facing
            {
                var fc = new JArray(); string prev = null; double since = 0;
                for (int k = 0; k < 120; k++)
                {
                    var a = Math.Sin(k * 0.37) * 200 + k * 3; var d = Facing.PickDir(a, prev, since);
                    since = d == prev ? since + 0.05 : 0; prev = d;
                    fc.Add(A(a, d, Facing.NearestDir(a), Facing.AngDiff(a, k * 7)));
                }
                var drawnSets = new[] { new[] { "s", "se", "e", "ne", "n" }, new[] { "se", "e" }, new[] { "s" }, new[] { "n", "ne" }, new string[0] };
                var res = new JArray(); foreach (var dr in drawnSets) foreach (var d in Facing.DIR8) res.Add(J(Facing.ResolveDir(d, new HashSet<string>(dr))));
                var ta = new JArray(); for (int k = 0; k < 30; k++) ta.Add(A(Facing.ScreenAngle(k - 15, 7 - k), Facing.TileAngle(k * 3 - 40, 20 - k * 2)));
                o["facing"] = new JObject { ["fc"] = fc, ["res"] = res, ["ta"] = ta };
            }
            // controls
            {
                var pr = new Rng(2600); var items = new List<PickCandidate>();
                var kinds = new[] { "item", "rune", "consumable", "gold", "fragment", "globe", "crystal" };
                for (int k = 0; k < 40; k++) { var x = pr.Range(-6, 6); var y = pr.Range(-6, 6); items.Add(new PickCandidate { Id = k + 1, X = x, Y = y, Kind = kinds[k % kinds.Length], Rank = pr.Int(0, 9) }); }
                var picks = new JArray();
                for (int k = 0; k < 20; k++)
                {
                    var px = pr.Range(-5, 5); var py = pr.Range(-5, 5); var p = new Vec(px, py);
                    var at = Controls.AssistTarget(items, p, c => new Vec(c.X, c.Y));
                    picks.Add(A(J(Controls.QuickPickTarget(items, p)), J(Controls.SortNearby(items, p).Select(x => x.Id).ToList()), at?.Id,
                        Controls.InReach(new Reachable { X = px, Y = py, Radius = 0.4 }, new Reachable { X = items[k].X, Y = items[k].Y, Radius = 0.5 }, 1.6)));
                }
                var clicks = new JArray(); for (int m = 0; m < 16; m++) clicks.Add(Controls.ActionClick((m & 1) != 0, (m & 2) != 0, (m & 4) != 0, (m & 8) != 0));
                o["controls"] = new JObject { ["picks"] = picks, ["clicks"] = clicks, ["auto"] = A(Controls.AutoPickKinds(true), Controls.AutoPickKinds(false)) };
            }
            // keybinds
            {
                var ov = new JsDict<JsDict<string>>(); var kb = new JArray();
                var keys = new[] { "Q", "W", "E", "R", "SPACE", "F", "G", "MOUSE2", "SHIFT", "ESCAPE", "A", "TAB", "I" };
                for (int k = 0; k < 40; k++)
                {
                    var mode = k % 3 != 0 ? "action" : "classic"; var action = Keybinds.BIND_ACTIONS[k % Keybinds.BIND_ACTIONS.Count]; var key = keys[(k * 5) % keys.Length];
                    var rb = J(Keybinds.Rebind(ov, mode, action, key)); var ovs = J(ov).DeepClone();
                    kb.Add(A(mode, action, key, rb, ovs, Keybinds.ActionOfKey(Keybinds.KeymapOf(mode, ov), key)));
                    if (k == 30) Keybinds.ResetKeybinds(ov, "classic");
                }
                var codes = J(new[] { "KeyA", "Digit5", "Numpad3", "F11", "Space", "ShiftRight", "Backslash", "ArrowUp", "Quote", "Fn" }.Select(Keybinds.CodeToKey).ToList());
                var mb = J(Enumerable.Range(0, 6).Select(Keybinds.MouseButtonKey).ToList()); var lab = J(keys.Select(Keybinds.KeyLabel).ToList());
                o["keybinds"] = new JObject { ["kb"] = kb, ["codes"] = codes, ["mb"] = mb, ["lab"] = lab, ["maps"] = A(J(Keybinds.KeymapOf("action", ov)), J(Keybinds.KeymapOf("classic", ov))) };
            }
            // portals
            {
                var pts = new JArray();
                for (int k = 0; k < 20; k++)
                {
                    var room = new Room(3 + k, 5, 10 + (k % 6), 9 + (k % 5)); var death = new Vec(room.X + (k % room.W), room.Y + room.H / 2);
                    int kk = k;
                    Func<double, double, bool> walk = (x, y) => (x + y + kk) % 7 > 0.6;
                    var (a, b) = k % 2 != 0 ? Portals.PickPortalSpots(room, death, walk, lootR: 2, minApart: 4) : Portals.PickPortalSpots(room, death, walk);
                    pts.Add(new JArray(V(a), V(b)));
                }
                var (n, rare) = Portals.LeftoverSummary(new[] { new LeftoverCandidate { Rank = 7, Kind = "item" }, new LeftoverCandidate { Rank = 2, Kind = "gold" }, new LeftoverCandidate { Rank = 6, Kind = "rune" }, new LeftoverCandidate { Rank = 1, Kind = "consumable" } });
                var ask = new JArray(); foreach (var m in new[] { "always", "rare", "never" }) foreach (var x in new[] { 0, 2 }) ask.Add(Portals.ShouldAskExit(m, x));
                var exp = Portals.ExploredPct(new double[] { 1, 0, 1, 1, 0, 0, 1, 0, 0, 1 }, i => i % 3 != 0);
                var avoid = new[] { new AvoidCircle { X = 0, Y = 0, R = 2 }, new AvoidCircle { X = 3, Y = 1, R = 0.5 } };
                var av = A(Portals.InAvoid(1, 1, avoid), Portals.InAvoid(5, 5, avoid), Portals.InAvoid(2.9, 1, avoid));
                o["portals"] = new JObject { ["pts"] = pts, ["left"] = new JObject { ["n"] = n, ["rare"] = rare }, ["ask"] = ask, ["exp"] = exp, ["av"] = av };
            }
            // resonance
            {
                var ms = new JArray();
                for (int n = 0; n <= 14; n += 2)
                {
                    var p = Save.DefaultProfile();
                    p.Codex = GameData.RUNEWORDS.Take(n).Select(x => x.Id).ToList(); p.Resonances = Resonance.RESONANCES.Take(n % 3).Select(x => x.Id).ToList();
                    p.StashUpgrades = n % 4; p.Facilities["stash"] = n % 3;
                    var row = new JArray();
                    row.Add(Resonance.CodexCount(p)); row.Add(Resonance.CodexTotal());
                    var nm = Resonance.NextMilestone(p); row.Add(nm != null ? new JValue(nm.Count) : JValue.CreateNull());
                    var mb = Resonance.GetMilestoneBonuses(p);
                    row.Add(new JObject { ["safePouch"] = new JObject { ["cols"] = mb.SafeCols, ["rows"] = mb.SafeRows }, ["runePouch"] = mb.RunePouch, ["stashRows"] = mb.StashRows, ["title"] = mb.Title });
                    row.Add(J(Resonance.ApplyMilestones(p, n - 3).Select(m => m.Count).ToList()));
                    row.Add(p.Stash.Rows); row.Add(p.SafePouch.Cols); row.Add(p.SafePouch.Rows); row.Add(p.Title);
                    row.Add(Resonance.DiscoverResonance(p, Resonance.RESONANCES[0].Id));
                    ms.Add(row);
                }
                o["resonance"] = ms;
            }
            return o;
        }
    }
}
