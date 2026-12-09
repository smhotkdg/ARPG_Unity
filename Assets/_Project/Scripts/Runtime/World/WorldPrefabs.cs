// u0.12.0 월드 프리팹 등록표: 종류 ID → 프리팹. 몬스터(데이터 id)·이펙트(그림 키)는 따로 변형을 꽂을 수 있고, 비어 있으면 종류 기본 프리팹.
// 그림 바꾸기: 프리팹 변형을 만들어 몸 SpriteRenderer에 그림을 넣고 Monsters 칸에 id와 함께 넣는다 (그림이 비어 있으면 코드 그림).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    [CreateAssetMenu(menuName = "Game/World Prefabs", fileName = "WorldPrefabs")]
    public class WorldPrefabs : ScriptableObject
    {
        [Serializable] public class Entry { public string Id; public GameObject Prefab; }

        /// <summary>종류 ID 목록 (코드가 찾는 이름) — 등록표 검사·갤러리가 쓴다</summary>
        public static readonly string[] KINDS =
        {
            "Player", "Monster", "Boss", "Breakable", "Projectile", "Trap", "Banner", "Turret", "Glow", "Field", "Loot",
            "Portal", "Exit", "Sealed", "TargetRing", "DamageNumber", "WorldLabel", "PileLabel", "LabelBg",
            "Fx_Sprite", "Fx_Warning", "Fx_WarningLine", "Fx_Beam", "Fx_Shell", "Fx_Afterimage", "Fx_WeaponTrail", "Fx_DroppedWeapon", "Fx_Lightning", "Fx_InkParticles", "Fx_Invert",
            "Gfx", "Map", "Wall", "Decor", "TownBackdrop", "Audio", "ScreenFlash", "Group",
        };

        [Tooltip("종류 ID → 기본 프리팹")] public List<Entry> Kinds = new List<Entry>();
        [Tooltip("몬스터 데이터 id(monsters.json) → 프리팹 변형. 비면 Monster/Boss/Breakable")] public List<Entry> Monsters = new List<Entry>();
        [Tooltip("이펙트 그림 키(spark·slash·ring…) → 프리팹 변형. 비면 Fx_Sprite")] public List<Entry> Fx = new List<Entry>();

        Dictionary<string, GameObject> kinds, monsters, fx;
        static Dictionary<string, GameObject> Map(List<Entry> l)
        {
            var d = new Dictionary<string, GameObject>();
            foreach (var e in l) if (e != null && !string.IsNullOrEmpty(e.Id) && e.Prefab != null) d[e.Id] = e.Prefab;
            return d;
        }
        void OnValidate() { kinds = monsters = fx = null; }

        public GameObject Kind(string id)
        {
            kinds ??= Map(Kinds);
            if (kinds.TryGetValue(id, out var p)) return p;
            throw new KeyError($"WorldPrefabs: 종류 '{id}' 프리팹이 없습니다 (World/WorldPrefabs.asset)");
        }
        public bool HasKind(string id) { kinds ??= Map(Kinds); return kinds.ContainsKey(id); }
        /// <summary>몬스터 데이터 id → 변형, 없으면 종류 기본</summary>
        public GameObject Monster(string dataId, string fallbackKind)
        {
            monsters ??= Map(Monsters);
            return dataId != null && monsters.TryGetValue(dataId, out var p) ? p : Kind(fallbackKind);
        }
        /// <summary>그림 키 → 이펙트 변형, 없으면 Fx_Sprite</summary>
        public GameObject FxFor(string artKey)
        {
            fx ??= Map(Fx);
            return artKey != null && fx.TryGetValue(artKey, out var p) ? p : Kind("Fx_Sprite");
        }

        /// <summary>풀 없이 하나 만들기 (지도·묶음·배경처럼 한 번 만들고 통째로 지우는 것)</summary>
        public GameObject Spawn(string kind, Transform parent, string name = null)
        {
            var go = Instantiate(Kind(kind), parent, false);
            if (name != null) go.name = name;
            return go;
        }

        public class KeyError : Exception { public KeyError(string m) : base(m) { } }
    }
}
