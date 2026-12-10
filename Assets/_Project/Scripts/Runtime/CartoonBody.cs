// u0.16.2 카툰 몸통 한 벌 (Art/Cartoon/player/body_index.json — Tools/Art/Process Cartoon Sources 결과).
//   세트 = clips(idle·walk·attack, animations.json) → 없으면 default(body_<dir>_<i>, 0 = 대기 · 1… = 걷기).
//   크기: 기준 키(s 대기 0번)의 보이는 키가 HandRigFeel.CartoonBodyHeight 유닛이 되게, 세트 안 모든 키에 같은 PPU (프레임마다 원래 키 그대로).
//   기준점(anchors, 결과 그림 px): top·foot·chest·sideL·sideR·face·scarfTip → 리그 px(도트 px 단위, 발 기준, BaseScale 곱하기 전)로 바꿔 쓴다.
using System;
using Game.Core;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Runtime
{
    public static class CartoonBody
    {
        public sealed class State { public double Fps; public int? Hit; public int[] StepFrames; public Dictionary<string, int> Frames = new Dictionary<string, int>(); }
        public sealed class Set
        {
            public string Name, KeyFormat, RefKey; public double RefVisiblePx; public bool Scarf, Face;
            public Dictionary<string, State> States = new Dictionary<string, State>();
            public string Key(string dir, string state, int i) => KeyFormat.Replace("{dir}", dir).Replace("{state}", state).Replace("{i}", i.ToString());
            public int Count(string dir, string state) => States.TryGetValue(state, out var s) && s.Frames.TryGetValue(dir, out var n) ? n : 0;
            public bool Has(string state) => States.ContainsKey(state);
        }
        /// <summary>몸 기준점 (리그 px: 발 = 0,0, y 아래 +, 몸 좌우 반전 전)</summary>
        public sealed class Anchors { public double Top, ChestY, SideL, SideR; public Rect? Face; public Vector2? ScarfTip; }

        static Set set; static bool loaded;
        static readonly Dictionary<string, Anchors> anchors = new Dictionary<string, Anchors>();
        public static void Clear() { set = null; loaded = false; anchors.Clear(); heightCache = null; }
        /// <summary>u0.17.1 플레이 시작: 몸통 세트·기준점 덮어쓰기를 다시 읽는다</summary>
        [ResetOnPlay] static void ResetOnPlay() { Clear(); overrides = null; ovrLoaded = false; }

        /// <summary>지금 몸통 세트 (카툰이 아니거나 처리 결과가 없으면 null)</summary>
        public static Set Current
        {
            get
            {
                if (!ArtLib.IsCartoon) return null;
                if (loaded) return set;
                loaded = true; set = null;
                var p = Path.Combine(ArtLib.CartoonDir, "player", "body_index.json");
                if (!File.Exists(p)) return null;
                try
                {
                    var sets = (JObject)JObject.Parse(File.ReadAllText(p))["sets"];
                    var j = (sets?["clips"] ?? sets?["default"] ?? sets?["roles"]) as JObject; if (j == null) return null;
                    var s = new Set { Name = ((JProperty)j.Parent).Name, KeyFormat = (string)j["key"], RefKey = (string)j["refKey"], RefVisiblePx = (double?)j["refVisiblePx"] ?? 384, Scarf = (bool?)j["scarf"] ?? false, Face = (bool?)j["face"] ?? false };
                    foreach (var sp in ((JObject)j["states"]).Properties())
                    {
                        var o = (JObject)sp.Value; var st = new State { Fps = (double?)o["fps"] ?? 0, Hit = (int?)o["hit"] };
                        if (o["stepFrames"] is JArray sf) st.StepFrames = sf.ToObject<int[]>();
                        foreach (var f in ((JObject)o["frames"]).Properties()) st.Frames[f.Name] = (int)f.Value;
                        s.States[sp.Name] = st;
                    }
                    if (s.KeyFormat != null && s.RefKey != null) set = s;
                }
                catch (Exception e) { Debug.LogWarning("[Cartoon] body_index.json: " + e.Message); }
                return set;
            }
        }

        /// <summary>몸통 월드 키(유닛): HandRigFeel.CartoonBodyHeight, 0이면 자동 = 도트 칩 키 × max(1, 새 그림 세로/가로 ÷ 도트 세로/가로)</summary>
        public static double HeightUnits
        {
            get
            {
                var f = Tune.Rig.CartoonBodyHeight; if (f > 0) return f;
                if (heightCache.HasValue) return heightCache.Value;
                ArtLib.LoadChibi();
                double dotH = (double?)ArtLib.ChibiMeta?["height"]?["s"] ?? 40, dotW = (double?)ArtLib.ChibiMeta?["width"]?["s"] ?? 23;
                double ratio = 1;
                var raw = RawAnchors(Current?.RefKey);   // 결과 그림 px 그대로 (비율만 쓰므로 배율 무관 — Anchor를 부르면 PxScale과 서로 부른다)
                if (raw != null)
                {
                    double top = (double)raw["top"], fy = (double)raw["foot"][1], w = (double)raw["sideR"] - (double)raw["sideL"];
                    if (w > 1) ratio = Math.Max(1, ((fy - top) / w) / (dotH / dotW));
                }
                heightCache = dotH / Coords.PPU * ratio; return heightCache.Value;
            }
        }
        /// <summary>결과 그림 px → 리그 px (도트 px 단위)</summary>
        public static double PxScale => Current == null ? 1 : HeightUnits * Coords.PPU / Math.Max(1, Current.RefVisiblePx);
        /// <summary>도트 몸 키 ↔ 카툰 몸 키 비율 (HandAnims 키프레임 환산)</summary>
        public static double DotRatio { get { ArtLib.LoadChibi(); var dotH = (double?)ArtLib.ChibiMeta?["height"]?["s"] ?? 40; return HeightUnits * Coords.PPU / dotH; } }

        public static Sprite Sprite(string key)
        {
            var c = Current; if (c == null || key == null) return null;
            return ArtLib.CartoonSpritePpu(key, c.RefVisiblePx / HeightUnits);
        }
        public static Sprite Frame(string dir, string state, int i) { var c = Current; return c == null ? null : Sprite(c.Key(dir, state, i)); }
        /// <summary>대기 0번 (기준) 프레임: clips면 idle_0, default면 0</summary>
        public static string RestKey(string dir) { var c = Current; if (c == null) return null; return c.Has("idle") ? c.Key(dir, "idle", 0) : c.Key(dir, "default", 0); }

        /// <summary>키의 기준점 (리그 px). 덮어쓰기: Data/Overrides/bodyAnchors.json { "&lt;키&gt;": { "face": [x,y,w,h], "scarfTip": [x,y], … } } (결과 그림 px)</summary>
        public static Anchors Anchor(string key)
        {
            if (key == null) return null;
            if (anchors.TryGetValue(key, out var a)) return a;
            a = null;
            var p = Path.Combine(ArtLib.CartoonDir, "player", key + ".json");
            if (File.Exists(p))
            {
                try
                {
                    var j = JObject.Parse(File.ReadAllText(p)); var an = (JObject)j["anchors"];
                    var ovr = Overrides?[key] as JObject; if (ovr != null) { an = (JObject)an.DeepClone(); an.Merge(ovr); }
                    var pv = (JArray)j["pivot"];
                    var size = ImageSize(key);
                    double fx = (double)pv[0] * size.x, fy = (double)pv[1] * size.y;
                    double k = PxScale;
                    a = new Anchors { Top = ((double)an["top"] - fy) * k, ChestY = ((double)an["chest"] - fy) * k, SideL = ((double)an["sideL"] - fx) * k, SideR = ((double)an["sideR"] - fx) * k };
                    if (an["face"] is JArray f) a.Face = new Rect((float)(((double)f[0] - fx) * k), (float)(((double)f[1] - fy) * k), (float)((double)f[2] * k), (float)((double)f[3] * k));
                    if (an["scarfTip"] is JArray t) a.ScarfTip = new Vector2((float)(((double)t[0] - fx) * k), (float)(((double)t[1] - fy) * k));
                }
                catch (Exception e) { Debug.LogWarning($"[Cartoon] {p}: {e.Message}"); }
            }
            anchors[key] = a; return a;
        }
        static JObject RawAnchors(string key)
        {
            if (key == null) return null;
            var p = Path.Combine(ArtLib.CartoonDir, "player", key + ".json");
            try { return File.Exists(p) ? JObject.Parse(File.ReadAllText(p))["anchors"] as JObject : null; } catch { return null; }
        }
        static double? heightCache;
        static Vector2 ImageSize(string key) { var s = Sprite(key); return s == null ? new Vector2(1, 1) : new Vector2(s.texture.width, s.texture.height); }

        [Game.Core.KeepOnReload] static JObject overrides; static bool ovrLoaded;
        static JObject Overrides
        {
            get
            {
                if (ovrLoaded) return overrides; ovrLoaded = true;
                var p = Path.Combine(Application.dataPath, "_Project", "Data", "Overrides", "bodyAnchors.json");
                try { overrides = File.Exists(p) ? JObject.Parse(File.ReadAllText(p)) : null; } catch { overrides = null; }
                return overrides;
            }
        }
        public static void ReloadOverrides() { ovrLoaded = false; anchors.Clear(); }
    }
}
