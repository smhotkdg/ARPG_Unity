// runewords.ts — 석판 각인 홈 장착 · 고대 주문 판정 · 고대 주문 수치 굴림
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public class SocketResult { public bool Ok; public RunewordDef Runeword; public string Reason; }
    public class SocketPreviewResult { public string Kind, Text; }

    public static class Runewords
    {
        /// <summary>각인 홈이 전부 정확한 순서로 채워졌을 때 해당 고대 주문</summary>
        public static RunewordDef MatchRuneword(EquipItem item)
        {
            if (item.Rarity != "normal" || item.Sockets == 0 || item.Socketed.Count != item.Sockets) return null;
            var slot = GameData.GetBase(item.BaseId).Slot;
            return GameData.RUNEWORDS.FirstOrDefault(rw => rw.Slot == slot && rw.Sockets == item.Sockets && rw.Runes.Count == item.Socketed.Count
                && rw.Runes.Select((r, i) => r == item.Socketed[i]).All(x => x));
        }
        /// <summary>고대 주문 효과 하나의 굴림 범위 (품질 하한 반영)</summary>
        public static (double lo, double hi) RollRange(EquipItem item, int effectIndex)
        {
            var e = GameData.GetRuneword(item.Runeword).Effects[effectIndex];
            double lo = e.Value[0], hi = e.Value[1];
            var floor = GameData.GetQuality(item.Quality).RwFloor;
            return (Math.Min(hi, Math.Ceiling(lo + (hi - lo) * floor)), hi);
        }
        /// <summary>고대 주문 수치 굴림 (완성·재련 시)</summary>
        public static void RollRunewordValues(EquipItem item, Rng r = null)
        {
            r ??= GlobalRng.Instance;
            if (string.IsNullOrEmpty(item.Runeword)) return;
            var n = GameData.GetRuneword(item.Runeword).Effects.Count;
            var rolls = new List<double>();
            for (int i = 0; i < n; i++) { var (lo, hi) = RollRange(item, i); rolls.Add(r.Int(lo, hi)); }
            item.RwRolls = rolls;
        }
        /// <summary>모든 수치가 최대값</summary>
        public static bool IsPerfectRuneword(EquipItem item)
        {
            if (string.IsNullOrEmpty(item.Runeword) || item.RwRolls == null) return false;
            var effs = GameData.GetRuneword(item.Runeword).Effects;
            for (int i = 0; i < effs.Count; i++) if (!(i < item.RwRolls.Count && item.RwRolls[i] >= effs[i].Value[1])) return false;
            return true;
        }

        /// <summary>석판을 다음 빈 각인 홈에 박는다. 박은 석판은 빼낼 수 없다(대장간 해체로만)</summary>
        public static SocketResult SocketRune(EquipItem item, string runeId, Rng r = null)
        {
            r ??= GlobalRng.Instance;
            GameData.GetRune(runeId);
            SocketResult Fail(string why) => new SocketResult { Ok = false, Reason = why };
            if (item.Supply == true) return Fail("보급품에는 석판을 박을 수 없습니다 (석판 낭비 방지)");
            if (item.Rarity != "normal") return Fail("각인 홈은 일반 등급 아이템에만 있습니다");
            if (!string.IsNullOrEmpty(item.Runeword)) return Fail("이미 고대 주문이 완성되었습니다");
            if (item.Socketed.Count >= item.Sockets) return Fail("빈 각인 홈이 없습니다");
            item.Socketed.Add(runeId);
            var rw = MatchRuneword(item);
            if (rw != null) { item.Runeword = rw.Id; item.Name = rw.Name; RollRunewordValues(item, r); }
            return new SocketResult { Ok = true, Runeword = rw };
        }

        /// <summary>v0.13.0 석판을 끌어다 놓을 때 미리보기</summary>
        public static SocketPreviewResult SocketPreview(EquipItem item, string runeId, List<string> codex, JsDict<double> hints)
        {
            var slot = GameData.GetBase(item.BaseId).Slot;
            var seq = new List<string>(item.Socketed) { runeId };
            var cands = GameData.RUNEWORDS.Where(rw => rw.Slot == slot && rw.Sockets == item.Sockets && seq.Select((r, i) => i < rw.Runes.Count && rw.Runes[i] == r).All(x => x)).ToList();
            var known = cands.FirstOrDefault(rw => codex.Contains(rw.Id));
            if (known != null) return seq.Count == known.Sockets
                ? new SocketPreviewResult { Kind = "done", Text = $"{known.Name} {seq.Count}/{known.Sockets} — 완성!" }
                : new SocketPreviewResult { Kind = "progress", Text = $"{known.Name} {seq.Count}/{known.Sockets}" };
            var hinted = JsSort.Sort(cands.Select(rw => (rw, lv: hints.Get(rw.Id, 0))).Where(x => x.lv > 0).ToList(), (a, b) => b.lv - a.lv).FirstOrDefault();
            if (hinted.rw != null) return new SocketPreviewResult { Kind = "unknown", Text = hinted.lv >= 3 ? $"미지의 주문 {seq.Count}/{hinted.rw.Sockets}" : $"미지의 주문 (힌트 {JsFmt.Num(hinted.lv)}단계)" };
            var anyKnownForSlot = GameData.RUNEWORDS.Any(rw => rw.Slot == slot && rw.Sockets == item.Sockets && codex.Contains(rw.Id));
            if (anyKnownForSlot) return new SocketPreviewResult { Kind = "mismatch", Text = "알려진 주문과 맞지 않음" };
            return new SocketPreviewResult { Kind = "plain", Text = $"각인 홈 {seq.Count}/{item.Sockets}" };
        }
    }
}
