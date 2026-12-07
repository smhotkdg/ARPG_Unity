// game/spawner.ts — 맵에 몬스터 무리 배치 (monsters.json의 spawns 설정)
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public static class Spawner
    {
        static Rng rng => GlobalRng.Instance;
        static Vec RandomIn(World w, Room room)
        {
            for (int i = 0; i < 20; i++)
            {
                var p = new Vec(rng.Int(room.X + 1, room.X + room.W - 2), rng.Int(room.Y + 1, room.Y + room.H - 2));
                if (w.Map.IsFloor(p.X, p.Y)) return p;
            }
            return null;
        }
        static double[] Arr(JToken t) => t.Select(x => (double)x).ToArray();

        public static void PopulateField(World w)
        {
            var cfg = (JObject)GameData.SPAWNS["field"];
            var rooms = w.Map.Rooms.Skip(1).ToList();
            var pk = Arr(cfg["packs"]); var ps = Arr(cfg["packSize"]);
            var packs = rng.Int(pk[0], pk[1]);
            var weights = ((JObject)cfg["weights"]).Properties().Select(p => new KeyValuePair<string, double>(p.Name, (double)p.Value)).ToList();
            for (int i = 0; i < packs; i++)
            {
                var room = rooms[i % rooms.Count];
                var center = RandomIn(w, room);
                if (center == null) continue;
                var id = rng.Weighted(weights);
                var def = GameData.GetMonster(id);
                var size = def.GroupSize != null ? rng.Int(def.GroupSize[0], def.GroupSize[1]) : rng.Int(ps[0], ps[1]);
                var eliteIdx = id != "scarab_swarm" && id != "blast_scarab" && rng.Chance((double)cfg["eliteChance"]) ? 0 : -1;
                var prefix = eliteIdx >= 0 ? w.RandomElitePrefix() : null;
                for (int k = 0; k < size; k++)
                {
                    var at = new Vec(center.X + rng.Range(-1.5, 1.5), center.Y + rng.Range(-1.5, 1.5));
                    if (!w.Map.WalkableR(at.X, at.Y, 0.3)) { at.X = center.X; at.Y = center.Y; }
                    w.SpawnMonster(id, at, k == eliteIdx ? prefix : null);
                }
            }
            var minElites = (double?)cfg["minElites"] ?? 0;
            for (var k = (double)w.Monsters.Count(m => m.IsElite); k < minElites; k++)
            {
                var pick = w.Monsters.Where(m => !m.IsElite && m.Breakable == null && m.Def.Behavior == "melee").ToList();
                var bas = pick.Count > 0 ? rng.Pick(pick) : null;
                if (bas == null) break;
                var at = new Vec(bas.X + 0.4, bas.Y + 0.4);
                w.SpawnMonster(bas.Def.Id, w.Map.WalkableR(at.X, at.Y, 0.3) ? at : new Vec(bas.X, bas.Y), w.RandomElitePrefix());
            }
            if (rng.Chance((double)cfg["goblinChance"]))
            {
                var rs = rooms.Skip(1).ToList();
                var room = rng.Pick(rs);
                var at = room != null ? RandomIn(w, room) : null;
                if (at != null) w.SpawnMonster("tomb_robber", at);
            }
        }
    }

    /// <summary>audio/sfx.ts의 소리 고르기 규칙</summary>
    public static class SfxRules
    {
        public static readonly JObject SFX = Db.Raw("sfx");
        public static (string swing, string hit, string shell) WeaponSounds(string weaponType, string baseId = null)
        {
            var W = (JObject)SFX["weapons"];
            var w = W[weaponType ?? "_unarmed"] ?? W["_unarmed"];
            var gun = baseId != null ? (string)SFX["gunByBase"][baseId] : null;
            return (gun ?? (string)w["swing"], (string)w["hit"], (string)w["shell"]);
        }
        public static string SkillSound(string id, string tag) => (string)SFX["skills"][id] ?? (string)SFX["skillDefault"][tag] ?? "skill";
    }
}
