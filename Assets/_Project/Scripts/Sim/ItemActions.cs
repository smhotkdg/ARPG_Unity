// web ui/ItemBoard.ts 장착 규칙(equipFrom·unequipTo) + GameScene의 아이템 처리
// (socket·celebrateRuneword·checkResonances·onCodexGrew·nearbyRows·nearbyClick·pickAllNearby·equipFromGround·weaponSwapTooltip).
// UI(ItemBoard)와 헤드리스 테스트가 같은 규칙을 쓴다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    /// <summary>판 중·창고에서 쓰는 격자 하나 (web BoardGrid)</summary>
    public class BoardGrid { public string Id; public Inventory Inv; public Func<Item, bool> Accept; }

    public static class EquipRules
    {
        /// <summary>그리드 아이템 장착 (기존 장비는 같은 그리드로)</summary>
        public static bool EquipFrom(Equipment eq, BoardGrid g, EquipItem item, Action<string> toast, string toSlot = null)
        {
            var bslot = GameData.GetBase(item.BaseId).Slot;
            var slot = toSlot != null && Slots.FitsSlot(bslot, toSlot) ? toSlot : Slots.EquipSlotFor(bslot, eq);
            var entry = g.Inv.Get(item.Uid);
            if (entry == null) return false;
            if (slot == "shield" && Weapons.IsTwoHanded(eq.Get("weapon"))) { toast?.Invoke("양손 무기를 든 상태에서는 보조구를 장착할 수 없습니다"); return false; }
            if (slot == "weapon" && Weapons.IsTwoHanded(item) && eq.Get("shield") != null)
            {
                var sh = eq.Get("shield");
                g.Inv.Remove(item.Uid);
                if (!g.Inv.Add(sh)) { g.Inv.Place(item, entry.X, entry.Y); toast?.Invoke("보조구를 넣을 공간이 없어 양손 무기를 장착할 수 없습니다"); return false; }
                eq["shield"] = null;
                toast?.Invoke("양손 무기 — 보조구를 가방으로 옮겼습니다");
            }
            var prev = eq.Get(slot);
            g.Inv.Remove(item.Uid);
            eq[slot] = item;
            if (prev != null)
            {
                if (g.Inv.CanPlace(prev, entry.X, entry.Y)) g.Inv.Place(prev, entry.X, entry.Y);
                else if (!g.Inv.Add(prev)) { eq[slot] = prev; if (!g.Inv.Place(item, entry.X, entry.Y)) g.Inv.Add(item); return false; }
            }
            return true;
        }
        public static bool UnequipTo(Equipment eq, string slot, BoardGrid g, GridPos at = null)
        {
            var it = eq.Get(slot);
            if (it == null || g == null || (g.Accept != null && !g.Accept(it))) return false;
            if (at != null) { if (!g.Inv.CanPlace(it, at.X, at.Y)) return false; g.Inv.Place(it, at.X, at.Y); }
            else if (!g.Inv.Add(it)) return false;
            eq[slot] = null;
            return true;
        }
        public static bool CanTakeRune(EquipItem it) => it.Rarity == "normal" && it.Sockets > 0 && it.Socketed.Count < it.Sockets && it.Runeword == null;
    }

    /// <summary>web NearbyRow</summary>
    public class NearbyRow { public int Id; public string Name, Color, Size, Glyph; public Item Item; public bool Equip; }

    public partial class GameSession
    {
        public event Action CodexChanged;
        public event Action<string, string> FeedLine;   // 주운 것 (글자, 색)

        BoardGrid BagGrid => new BoardGrid { Id = "bag", Inv = Run.Inventory };

        /// <summary>석판 박기 / 현장 감정 키트</summary>
        public bool Socket(Item rune, EquipItem target)
        {
            var p = World.Player;
            if (rune is ConsumableItem ci && ci.Cid == "identify_scroll")
            {
                if (target.Unid != true) return false;
                Gamble.Appraise(Profile, target);
                var q = Items.IdentifyQuality(target);
                World.Fx.Sfx(q == "great" ? "jackpot" : "runeword");
                World.Fx.Ring(p.X, p.Y, q == "great" ? 3 : 1.6, q == "great" ? 0xffd040u : 0x9fd0ffu, 500, true);
                Banner?.Invoke("감정 완료", $"{target.Name} — 옵션 {target.Affixes.Count}줄{(target.SkillMod != null ? " · 스킬 옵션" : "")}", 2600, q == "great" ? "#ffd040" : "#9fd0ff");
                World.RefreshStats();
                return true;
            }
            if (!(rune is RuneItem ri)) return false;
            var res = Runewords.SocketRune(target, ri.RuneId);
            if (!res.Ok) { Toast?.Invoke(res.Reason, 2200); return false; }
            World.Fx.Sfx("socket");
            World.Fx.Ring(p.X, p.Y, 1, 0xff8c1a, 300);
            if (res.Runeword != null) CelebrateRuneword(res.Runeword.Id);
            else if (target.Socketed.Count == target.Sockets) Toast?.Invoke("석판 순서가 맞지 않아 개별 석판 효과만 적용됩니다", 2200);
            return true;
        }

        public void CelebrateRuneword(string id)
        {
            var rw = GameData.GetRuneword(id);
            var before = Resonance.CodexCount(Profile);
            var isNew = Save.DiscoverRuneword(Profile, id);
            Persist();
            if (isNew) OnCodexGrew(before);
            Run.RunewordsCompleted.Add(id);
            World.Fx.Sfx("runeword");
            var p = World.Player; var fx = World.Fx;
            fx.Ring(p.X, p.Y, 3.5, 0xd4af37, 700, true);
            fx.Ring(p.X, p.Y, 2.2, 0xfff0b0, 500);
            World.Schedule(0.15, () => fx.Ring(p.X, p.Y, 4.5, 0xd4af37, 800));
            fx.LightBeam(p.X, p.Y, 0xd4af37);
            fx.Shake(0.006, 250);
            Banner?.Invoke($"고대 주문 완성 — {rw.Name}", isNew ? "✦ 도감에 새로 등록되었습니다! ✦" : rw.Description, 3200, null);
            CodexChanged?.Invoke();
        }

        /// <summary>활성 공명 중 처음 발동한 것을 도감에 등록</summary>
        public void CheckResonances()
        {
            foreach (var r in Resonance.ActiveResonances(Run.Equipment))
            {
                var before = Resonance.CodexCount(Profile);
                if (!Resonance.DiscoverResonance(Profile, r.Id)) continue;
                Persist();
                var p = World.Player; var fx = World.Fx;
                fx.Sfx("runeword");
                fx.Ring(p.X, p.Y, 3, 0xb080ff, 700, true);
                World.Schedule(0.14, () => fx.Ring(p.X, p.Y, 4.2, 0xfff0b0, 800));
                fx.ScreenFlash(0xc8a0ff, 0.18, 220);
                fx.Shake(0.006, 260);
                Banner?.Invoke($"주문 공명 — {r.Name}", $"✦ 도감에 등록되었습니다 ✦ {r.Description}", 3400, "#c8a0ff");
                CodexChanged?.Invoke();
                OnCodexGrew(before);
            }
        }
        /// <summary>도감 등록 수가 늘었을 때 마일스톤 해금</summary>
        public void OnCodexGrew(int before)
        {
            var opened = Resonance.ApplyMilestones(Profile, before);
            if (opened.Count == 0) return;
            Persist();
            Run.SafePouch.Resize(Profile.SafePouch.Cols, Profile.SafePouch.Rows);
            EquipmentChanged?.Invoke();
            foreach (var m in opened) { var mm = m; World.Schedule(3.6, () => Toast?.Invoke($"📖 도감 마일스톤 {JsFmt.Num(mm.Count)}종 달성 — {mm.Text}", 4000)); }
        }

        // ---------------- 주변 아이템 (TAB/인벤토리 왼쪽) ----------------
        public List<NearbyRow> NearbyRows()
        {
            var p = World.Player;
            var byId = Loot.Items.ToDictionary(g => g.Id);
            return Controls.SortNearby(Loot.Items.Where(g => g.Landed).Select(g => Loot.Candidate(g)), p.Pos).Select(c =>
            {
                var gi = byId[c.Id]; var d = gi.Drop;
                if (d.Type == "item" || d.Type == "rune" || d.Type == "consumable")
                {
                    var sz = Items.ItemSize(d.Item);
                    return new NearbyRow { Id = gi.Id, Name = Items.ItemDisplayName(d.Item), Color = LootModel.RarityCss(Items.ItemColorKey(d.Item)), Size = $"{sz.w}×{sz.h}", Item = d.Item, Equip = d.Type == "item" };
                }
                if (d.Type == "gold") return new NearbyRow { Id = gi.Id, Name = $"{JsFmt.Num(d.Amount ?? 0)} 골드", Color = "#e8d070", Size = "", Glyph = "◎" };
                return new NearbyRow { Id = gi.Id, Name = "해독 노트", Color = "#e0c890", Size = "", Glyph = "✎" };
            }).ToList();
        }
        public void NearbyClick(int id, bool ctrl, bool shift)
        {
            var gi = Loot.ById(id); if (gi == null) return;
            if (ctrl && gi.Drop.Type == "item") { EquipFromGround(gi); return; }
            TryPickup(gi, shift ? "safe" : "bag", true);
        }
        public void PickAllNearby(bool skipEquip)
        {
            foreach (var r in NearbyRows())
            {
                if (skipEquip && r.Equip) continue;
                var gi = Loot.ById(r.Id);
                if (gi != null && !TryPickup(gi, "bag", true, true)) { BagFullNotice(); break; }
            }
        }
        /// <summary>바닥에서 치우기 (끌어다 가방 칸에 놓은 뒤)</summary>
        public void TakeFromGround(int id) { var gi = Loot.ById(id); if (gi != null) AfterTake(gi); }
        /// <summary>바닥 장비를 바로 장착 (기존 장비는 가방, 가방이 가득 차면 바닥으로)</summary>
        public bool EquipFromGround(GroundItem gi)
        {
            if (gi.Drop.Type != "item" || !(gi.Drop.Item is EquipItem it)) return false;
            var eq = Run.Equipment;
            if (Run.Inventory.Add(it))
            {
                if (EquipRules.EquipFrom(eq, BagGrid, it, t => Toast?.Invoke(t, 2200))) { Loot.Remove(gi); OnEquipmentChanged(); World.Fx.Sfx("pickup"); return true; }
                Run.Inventory.Remove(it.Uid);
                return false;
            }
            var slot = Slots.EquipSlotFor(GameData.GetBase(it.BaseId).Slot, eq);
            var prev = eq.Get(slot);
            if (Weapons.IsTwoHanded(it) && eq.Get("shield") != null) { DropItemToGround(eq.Get("shield")); eq["shield"] = null; }
            if (slot == "shield" && Weapons.IsTwoHanded(eq.Get("weapon"))) { Toast?.Invoke("양손 무기를 든 상태에서는 보조구를 장착할 수 없습니다", 2200); return false; }
            eq[slot] = it;
            Loot.Remove(gi);
            if (prev != null) DropItemToGround(prev);
            OnEquipmentChanged(); World.Fx.Sfx("pickup");
            return true;
        }
        public bool EquipFromGroundId(int id) { var gi = Loot.ById(id); return gi != null && EquipFromGround(gi); }

        /// <summary>가방의 무기 툴팁: 바꾸면 주력·잠기는 스킬·다시 켜지는 카드 (리치 텍스트 줄)</summary>
        public List<string> WeaponSwapLines(Item it, string where)
        {
            var o = new List<string>();
            if (where != "grid" || !(it is EquipItem e) || Weapons.WeaponTypeOf(e) == null) return o;
            var pv = Weapons.SwapPreview(Run.Equipment, e, Run.Skills, Run.Cards);
            o.Add(pv.MainChanges ? $"주력 변경: {GameData.GetSkill(pv.CurMain).Name} → <b>{GameData.GetSkill(pv.NextMain).Name}</b>" : $"주력 유지: {GameData.GetSkill(pv.NextMain).Name}");
            if (pv.RestoredCards > 0) o.Add($"<color=#9fe39f>보관 중인 주력 카드 {JsFmt.Num(pv.RestoredCards)}장이 다시 켜집니다</color>");
            if (pv.Locked.Count > 0) o.Add($"<color=#ff8080>잠기는 스킬 {pv.Locked.Count}개: {string.Join(", ", pv.Locked.Select(s => GameData.GetSkill(s).Name))}</color>");
            return o;
        }
    }
}
