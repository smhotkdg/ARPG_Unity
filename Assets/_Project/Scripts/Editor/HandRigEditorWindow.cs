// u0.13.0 Tools/Art/Hand Rig Editor — 손 리그 자세·동작을 끌어서 고치는 창.
//   방향 5개(s·se·e·ne·n) + 좌우 반전, 동작 고르기(쉬는 자세·서기·걷기·공격 동작·우클릭 자세), 타임라인 훑기,
//   주 손(빨강)·보조 손(파랑)·무기 끝(노랑)을 끌면 그 단계(키프레임)의 ma·mr / oa·or / w 값이 바뀐다.
//   저장 = Data/Overrides/handAnims.json (원본 handAnims.json과 다른 부분만). 저장 전에 차이를 보여 준다.
//   "플레이 중 바로 적용"을 켜면 고칠 때마다 HandAnims.HAND를 바꿔 실행 중인 리그에 바로 보인다 (rig 값은 다음 원정부터).
// 그림 계산은 게임과 같은 HandAnims.HandPos·PoseAngle·SampleAnim을 쓴다 (무기는 선으로 그린다).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using Game.Runtime;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Pose = Game.Core.Pose;

namespace Game.EditorTools
{
    public class HandRigEditorWindow : EditorWindow
    {
        const string BASE = "Assets/_Project/Data/handAnims.json";
        const string OVR = "Assets/_Project/Data/Overrides/handAnims.json";
        static readonly string[] SECTIONS = { "rest", "idle", "run", "anims", "holds" };
        static readonly string[] SECTION_NAMES = { "쉬는 자세 (rest)", "서기 (rig.idle)", "걷기 (rig.run)", "공격·동작 (anims)", "우클릭 자세 (holds)" };
        static readonly string[] DRAWS = { "s", "se", "e", "ne", "n" };
        static readonly double[] AIMS = { 90, 45, 0, -45, -90 };
        static readonly string[] GRIPS = { "one", "two", "pistol", "rifle", "none" };
        const float SCALE = 6, HANDLE = 9, WEAPON_LEN = 20;

        JObject baseJ, saved, work;
        int section = 3, keyIdx, phase, drawIdx = 1, gripIdx;
        bool flip, live, playing, showDiff;
        double t; double lastTime;
        string drag;
        Vector2 scroll, diffScroll;

        [MenuItem("Tools/Art/Hand Rig Editor")]
        public static void Open() => GetWindow<HandRigEditorWindow>("Hand Rig").minSize = new Vector2(820, 640);

        void OnEnable() { Load(); EditorApplication.update += Tick; }
        void OnDisable() { EditorApplication.update -= Tick; }

        void Load()
        {
            baseJ = JObject.Parse(File.ReadAllText(BASE));
            saved = (JObject)baseJ.DeepClone();
            if (File.Exists(OVR)) saved.Merge(JObject.Parse(File.ReadAllText(OVR)), new JsonMergeSettings { MergeArrayHandling = MergeArrayHandling.Replace });
            work = (JObject)saved.DeepClone();
            ArtLib.LoadChibi();
        }

        void Tick()
        {
            var now = EditorApplication.timeSinceStartup; var dt = now - lastTime; lastTime = now;
            if (playing || section == 1 || section == 2) { t += Math.Min(0.1, dt); Repaint(); }
        }

        // ---------------- 고를 것 ----------------
        string Section => SECTIONS[section];
        List<string> Keys()
        {
            switch (Section)
            {
                case "rest": return ((JObject)work["rest"]).Properties().Select(p => p.Name).ToList();
                case "anims": return ((JObject)work["anims"]).Properties().Select(p => p.Name).ToList();
                case "holds": return ((JObject)work["holds"]).Properties().Where(p => p.Value is JObject).Select(p => p.Name).ToList();
                default: return new List<string> { Section };
            }
        }
        string Key { get { var k = Keys(); keyIdx = Mathf.Clamp(keyIdx, 0, Math.Max(0, k.Count - 1)); return k.Count > 0 ? k[keyIdx] : null; } }
        JArray Phases => Section == "anims" ? (JArray)work["anims"][Key]["phases"] : null;

        /// <summary>지금 고치는 자세 JSON (단계·자세·쉬는 자세)</summary>
        JObject EditPose()
        {
            switch (Section)
            {
                case "rest": return (JObject)work["rest"][Key];
                case "holds": return (JObject)(work["holds"][Key]["pose"] ??= new JObject());
                case "anims": var ph = Phases; if (ph == null || ph.Count == 0) return null; phase = Mathf.Clamp(phase, 0, ph.Count - 1); return (JObject)(ph[phase]["pose"] ??= new JObject());
                default: return (JObject)work["rest"][GRIPS[gripIdx]];
            }
        }

        Pose Rest()
        {
            var p = HandAnims.WithPose(HandAnims.ZERO_POSE, HandAnims.PartOf(work["rest"][GRIPS[gripIdx]]));
            return p;
        }

        /// <summary>미리보기 자세 (게임과 같은 계산)</summary>
        Pose PreviewPose()
        {
            var rest = Rest();
            switch (Section)
            {
                case "rest": return HandAnims.WithPose(HandAnims.ZERO_POSE, HandAnims.PartOf(work["rest"][Key]));
                case "holds": return HandAnims.WithPose(rest, HandAnims.PartOf(work["holds"][Key]["pose"]));
                case "anims":
                    var def = Json.To<AnimDef>(work["anims"][Key]); if (def.Phases.Count == 0) return rest;
                    var durs = def.Phases.Select(p => p.Dur).ToList();
                    if (!playing)
                    {   // 멈춰 있을 때 고른 단계보다 앞이면 그 단계 끝(키프레임)을 보여 준다 — 끌면 그 단계가 바뀌므로
                        phase = Mathf.Clamp(phase, 0, durs.Count - 1);
                        var end = durs.Take(phase + 1).Sum(); t = Math.Min(t, durs.Sum());
                        if (t < end - durs[phase] + 1e-4) t = end;
                    }
                    return HandAnims.SampleAnim(def, durs, playing ? t % Math.Max(0.01, durs.Sum() + 0.3) : t, rest, rest).Pose;
                default: return rest;
            }
        }

        // ---------------- 화면 ----------------
        void OnGUI()
        {
            if (work == null) Load();
            EditorGUILayout.BeginHorizontal();
            // 왼쪽: 고르기 + 미리보기
            EditorGUILayout.BeginVertical(GUILayout.Width(420));
            var ns = EditorGUILayout.Popup("동작 종류", section, SECTION_NAMES); if (ns != section) { section = ns; keyIdx = 0; phase = 0; t = 0; }
            var keys = Keys();
            if (keys.Count > 1) keyIdx = EditorGUILayout.Popup("항목", keyIdx, keys.Select(k => Label(k)).ToArray());
            gripIdx = EditorGUILayout.Popup("무기 쥐는 법 (쉬는 자세 기준)", gripIdx, GRIPS);
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < DRAWS.Length; i++) if (GUILayout.Toggle(drawIdx == i, DRAWS[i], "Button")) drawIdx = i;
            flip = GUILayout.Toggle(flip, "좌우 반전", "Button");
            var cartoon = GUILayout.Toggle(ArtLib.IsCartoon, "카툰 몸통", "Button");
            if (cartoon != ArtLib.IsCartoon) ArtLib.SetStyle(cartoon ? ArtStyleKind.Cartoon : ArtStyleKind.Pixel);
            EditorGUILayout.EndHorizontal();
            // u0.16.1 카툰 손 크기 (Settings/Feel/HandRigFeel.asset — 플레이 중 바로 반영)
            var feel = Tune.Rig;
            if (feel != null)
            {
                EditorGUI.BeginChangeCheck();
                var hs = EditorGUILayout.Slider("카툰 손 크기 (몸통 높이 비율)", feel.CartoonHandScale, 0.08f, 0.5f);
                if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(feel, "카툰 손 크기"); feel.CartoonHandScale = hs; EditorUtility.SetDirty(feel); }
            }
            BodyAnchorsGui();
            var rect = GUILayoutUtility.GetRect(420, 380);
            Preview(rect);
            Timeline();
            EditorGUILayout.EndVertical();
            // 오른쪽: 값
            EditorGUILayout.BeginVertical();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            Fields();
            EditorGUILayout.EndScrollView();
            SaveBar();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        // ---------------- u0.16.2 몸 기준점 (카툰 몸통 세트) ----------------
        bool anchorsOpen;
        static string BodyOverridePath => Path.Combine(Application.dataPath, "_Project", "Data", "Overrides", "bodyAnchors.json");
        /// <summary>지금 방향 대기 0번 키의 얼굴·머플러 끝·가슴을 고친다 (결과 그림 px). 저장 = Data/Overrides/bodyAnchors.json (그 키만)</summary>
        void BodyAnchorsGui()
        {
            var set = CartoonBody.Current; if (set == null) return;
            anchorsOpen = EditorGUILayout.Foldout(anchorsOpen, "카툰 몸 기준점 (얼굴·머플러·가슴)", true);
            if (!anchorsOpen) return;
            var key = CartoonBody.RestKey(DRAWS[drawIdx]);
            var src = Path.Combine(ArtLib.CartoonDir, "player", key + ".json");
            if (!File.Exists(src)) { EditorGUILayout.HelpBox(key + ".json 없음", MessageType.Info); return; }
            var raw = (JObject)JObject.Parse(File.ReadAllText(src))["anchors"];
            var all = File.Exists(BodyOverridePath) ? JObject.Parse(File.ReadAllText(BodyOverridePath)) : new JObject();
            var ov = all[key] as JObject; var cur = (JObject)raw.DeepClone(); if (ov != null) cur.Merge(ov);
            EditorGUILayout.LabelField(key + (ov != null ? " (덮어씀)" : " (자동 측정값)"), EditorStyles.miniLabel);
            EditorGUI.BeginChangeCheck();
            var f = cur["face"] as JArray; var face = f != null ? new Rect((float)f[0], (float)f[1], (float)f[2], (float)f[3]) : new Rect();
            face = EditorGUILayout.RectField("얼굴 상자 (x y w h)", face);
            var t = cur["scarfTip"] as JArray; var tip = t != null ? new Vector2((float)t[0], (float)t[1]) : Vector2.zero;
            tip = EditorGUILayout.Vector2Field("머플러 끝", tip);
            var chest = EditorGUILayout.FloatField("가슴 높이 (y)", (float)(double)cur["chest"]);
            if (EditorGUI.EndChangeCheck())
            {
                var o = new JObject();
                if (face.width > 0) o["face"] = new JArray(face.x, face.y, face.width, face.height);
                if (t != null || tip != Vector2.zero) o["scarfTip"] = new JArray(tip.x, tip.y);
                o["chest"] = chest;
                all[key] = o; Directory.CreateDirectory(Path.GetDirectoryName(BodyOverridePath));
                File.WriteAllText(BodyOverridePath, all.ToString()); CartoonBody.ReloadOverrides(); Repaint();
            }
            if (ov != null && GUILayout.Button("이 키 되돌리기 (자동 측정값)")) { all.Remove(key); File.WriteAllText(BodyOverridePath, all.ToString()); CartoonBody.ReloadOverrides(); }
        }

        string Label(string k) { var l = (string)work[Section == "rest" ? "rest" : Section]?[k]?["label"]; return l != null ? $"{k} — {l}" : k; }

        double Aim => flip ? 180 - AIMS[drawIdx] : AIMS[drawIdx];
        bool Mirrored => Math.Cos(Aim * Math.PI / 180) < -1e-6;
        double YS => (double)work["rig"]["ySquash"];

        void Preview(Rect r)
        {
            EditorGUI.DrawRect(r, new Color(0.12f, 0.11f, 0.1f));
            var draw = DRAWS[drawIdx];
            var origin = new Vector2(r.center.x, r.y + r.height * 0.78f);   // 발 위치
            ArtLib.LoadChibi();   // 플레이를 멈춘 뒤면 다시 읽는다
            var meta = ArtLib.ChibiMeta; var foot = meta?["foot"];
            double fx = foot != null ? (double)foot[0] : 24, fy = foot != null ? (double)foot[1] : 46;
            var ch = meta?["chest"]?[draw]; double cx = ch != null ? (double)ch["x"] : 24, cy = ch != null ? (double)ch["y"] : 27;
            // u0.14.0 카툰이면 카툰 몸통(없으면 칩 몸체를 부드럽게 키운 것). 크기는 스프라이트 PPU로 도트 px에 맞춘다
            var sp = ArtLib.CartoonBody(draw, 0) ?? ArtLib.Chibi($"idle_{draw}_0");
            if (sp != null)
            {
                var tr = sp.textureRect; var tex = sp.texture; var k = Game.Runtime.Coords.PPU / sp.pixelsPerUnit;
                var size = new Vector2(tr.width, tr.height) * k * SCALE;
                var pvx = sp.pivot.x * k; var pvy = (tr.height - sp.pivot.y) * k;
                var left = origin.x - (float)(flip ? (tr.width * k - pvx) : pvx) * SCALE; var top = origin.y - (float)pvy * SCALE;
                var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                if (flip) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
                GUI.DrawTextureWithTexCoords(new Rect(left, top, size.x, size.y), tex, uv);
            }
            var chest = origin + new Vector2((float)((cx - fx) * (flip ? -1 : 1)), (float)(cy - fy)) * SCALE;
            // u0.16.2 카툰 몸통 세트: 가슴 = 기준점, 기준점 표시 (얼굴 상자 분홍 · 머플러 끝 빨강 · 가슴 파랑)
            var ban = CartoonBody.Current != null ? CartoonBody.Anchor(CartoonBody.RestKey(draw)) : null;
            if (ban != null)
            {
                Vector2 Ap(double x, double y) => origin + new Vector2((float)(x * (flip ? -1 : 1)), (float)y) * SCALE;
                chest = Ap(0, ban.ChestY);
                Handles.color = new Color(0.3f, 0.5f, 1f); Handles.DrawLine(Ap(ban.SideL, ban.ChestY), Ap(ban.SideR, ban.ChestY));
                if (ban.Face is Rect fr) { Handles.color = Color.magenta; var a0 = Ap(fr.xMin, fr.yMin); var a1 = Ap(fr.xMax, fr.yMax); Handles.DrawSolidRectangleWithOutline(Rect.MinMaxRect(Math.Min(a0.x, a1.x), a0.y, Math.Max(a0.x, a1.x), a1.y), Color.clear, Color.magenta); }
                if (ban.ScarfTip is Vector2 st) { var q = Ap(st.x, st.y); EditorGUI.DrawRect(new Rect(q.x - 3, q.y - 3, 6, 6), Color.red); }
            }
            var P = PreviewPose();
            if (Section == "idle") { var k = Math.Round(Math.Sin(t * Math.PI * 2 * (double)work["rig"]["idle"]["breathHz"]) * (double)work["rig"]["idle"]["handPx"]); P["mz"] -= k; P["oz"] -= k; }
            Vector2 Px(Vec v) => chest + new Vector2((float)v.X, (float)v.Y) * SCALE;
            var main = Px(HandAnims.HandPos(Aim, P["ma"], P["mr"], P["mz"], Mirrored, YS));
            var off = Px(HandAnims.HandPos(Aim, P["oa"], P["or"], P["oz"], Mirrored, YS));
            if (Section == "run") { var sw = Math.Sin(t * Math.PI * 2 * (double)work["rig"]["run"]["fps"] / 4) * (double)work["rig"]["run"]["swingPx"] * SCALE; var a = Aim * Math.PI / 180; var d = new Vector2((float)(Math.Cos(a) * sw), (float)(Math.Sin(a) * YS * sw)); main += d; off -= d; }
            var wAng = HandAnims.PoseAngle(Aim, P["w"], Mirrored) * Math.PI / 180;
            var tip = main + new Vector2((float)Math.Cos(wAng), (float)Math.Sin(wAng)) * WEAPON_LEN * SCALE;
            Handles.BeginGUI();
            Handles.color = new Color(1, 0.85f, 0.3f); Handles.DrawAAPolyLine(4, main, tip);
            Handles.color = new Color(1, 1, 1, 0.25f); Handles.DrawWireDisc(chest, Vector3.forward, 4);
            Handles.EndGUI();
            Dot(chest, new Color(1, 1, 1, 0.5f), 3);
            Dot(off, new Color(0.35f, 0.6f, 1f), HANDLE); Dot(main, new Color(1f, 0.35f, 0.3f), HANDLE); Dot(tip, new Color(1f, 0.85f, 0.3f), HANDLE * 0.8f);
            GUI.Label(new Rect(r.x + 6, r.y + 4, r.width, 18), $"조준 {Aim:0}°{(Mirrored ? " (거울)" : "")}  ● 빨강 주 손 · 파랑 보조 손 · 노랑 무기 끝 — 끌어서 고치기", EditorStyles.miniLabel);
            HandleDrag(r, chest, main, off, tip);
        }

        static void Dot(Vector2 p, Color c, float rad) { EditorGUI.DrawRect(new Rect(p.x - rad, p.y - rad, rad * 2, rad * 2), c); }

        void HandleDrag(Rect r, Vector2 chest, Vector2 main, Vector2 off, Vector2 tip)
        {
            var e = Event.current; var pose = EditPose();
            if (pose == null || Section == "idle" || Section == "run") return;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition))
            {
                drag = Near(e.mousePosition, tip) ? "w" : Near(e.mousePosition, main) ? "m" : Near(e.mousePosition, off) ? "o" : null;
                if (drag != null) { playing = false; e.Use(); }
            }
            else if (e.type == EventType.MouseDrag && drag != null)
            {
                var q = e.mousePosition;
                if (drag == "w")
                {
                    var a = Math.Atan2(q.y - main.y, q.x - main.x) * 180 / Math.PI;
                    Set(pose, "w", HandAnims.NormDeg(Mirrored ? -(a - Aim) : a - Aim));
                }
                else
                {
                    var z = (double?)pose[drag == "m" ? "mz" : "oz"] ?? 0;
                    double rx = (q.x - chest.x) / SCALE, ry = ((q.y - chest.y) / SCALE + z) / YS;
                    var a = Math.Atan2(ry, rx) * 180 / Math.PI;
                    Set(pose, drag == "m" ? "ma" : "oa", HandAnims.NormDeg(Mirrored ? -(a - Aim) : a - Aim));
                    Set(pose, drag == "m" ? "mr" : "or", Math.Sqrt(rx * rx + ry * ry));
                }
                e.Use();
            }
            else if (e.type == EventType.MouseUp) drag = null;
        }
        static bool Near(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < (HANDLE + 4) * (HANDLE + 4);

        void Set(JObject o, string k, double v) { o[k] = Math.Round(v, 1); Changed(); }
        void Changed()
        {
            if (live && EditorApplication.isPlaying) HandAnims.HAND = (JObject)work.DeepClone();
            Repaint();
        }

        void Timeline()
        {
            if (Section != "anims") return;
            var ph = Phases; if (ph == null) return;
            var durs = ph.Select(p => (double?)p["dur"] ?? 0).ToList(); var total = durs.Sum();
            EditorGUILayout.BeginHorizontal();
            playing = GUILayout.Toggle(playing, playing ? "■ 멈춤" : "▶ 재생", "Button", GUILayout.Width(70));
            var nt = EditorGUILayout.Slider((float)Math.Min(t, total), 0, (float)total);
            if (!playing && Math.Abs(nt - t) > 1e-6) { t = nt; double acc = 0; for (int i = 0; i < durs.Count; i++) { if (t <= acc + durs[i] + 1e-9) { phase = i; break; } acc += durs[i]; } }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < ph.Count; i++)
                if (GUILayout.Toggle(phase == i, $"{i + 1}. {(string)ph[i]["name"] ?? "단계"} {durs[i]:0.00}s", "Button")) { if (phase != i) { phase = i; t = durs.Take(i + 1).Sum(); playing = false; } }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("단계를 고르면 그 단계가 끝나는 자세(키프레임)를 보여 주고, 끌면 그 단계의 pose가 바뀐다. 빈 값은 쉬는 자세를 따른다.", MessageType.None);
        }

        // ---------------- 값 칸 ----------------
        void Fields()
        {
            if (Section == "idle" || Section == "run")
            {
                EditorGUILayout.LabelField($"rig.{Section}", EditorStyles.boldLabel);
                NumberFields((JObject)work["rig"][Section]);
                return;
            }
            if (Section == "anims")
            {
                var ph = Phases; if (ph != null && ph.Count > 0)
                {
                    var p = (JObject)ph[phase];
                    EditorGUILayout.LabelField($"단계 {phase + 1}: {(string)p["name"]}", EditorStyles.boldLabel);
                    var d = EditorGUILayout.DoubleField("길이 (초)", (double?)p["dur"] ?? 0); if (Math.Abs(d - ((double?)p["dur"] ?? 0)) > 1e-9) { p["dur"] = Math.Max(0, Math.Round(d, 3)); Changed(); }
                    var e = EditorGUILayout.TextField("이징", (string)p["ease"] ?? ""); if (e != ((string)p["ease"] ?? "")) { p["ease"] = e; Changed(); }
                }
            }
            var pose = EditPose(); if (pose == null) return;
            EditorGUILayout.LabelField("자세 (pose)", EditorStyles.boldLabel);
            NumberFields(pose);
            var missing = Pose.KEYS.Where(k => pose[k] == null).ToArray();
            if (missing.Length > 0)
            {
                var add = EditorGUILayout.Popup("값 추가", -1, missing);
                if (add >= 0) { pose[missing[add]] = Math.Round(Rest()[missing[add]], 1); Changed(); }
            }
        }

        void NumberFields(JObject o)
        {
            foreach (var p in o.Properties().ToList())
            {
                if (p.Value.Type != JTokenType.Integer && p.Value.Type != JTokenType.Float) continue;
                EditorGUILayout.BeginHorizontal();
                var v = EditorGUILayout.DoubleField(p.Name, (double)p.Value);
                if (Math.Abs(v - (double)p.Value) > 1e-9) { o[p.Name] = v; Changed(); }
                if (o != work["rig"]?[Section] && GUILayout.Button("×", GUILayout.Width(22))) { p.Remove(); Changed(); }
                EditorGUILayout.EndHorizontal();
            }
        }

        // ---------------- 저장 ----------------
        void SaveBar()
        {
            var changes = DiffLines(saved, work, "");
            EditorGUILayout.Space();
            live = EditorGUILayout.ToggleLeft("플레이 중 바로 적용 (저장 안 해도 실행 중인 리그에 보인다)", live);
            EditorGUILayout.BeginHorizontal();
            GUI.enabled = changes.Count > 0;
            if (GUILayout.Button($"차이 보기 ({changes.Count})")) showDiff = !showDiff;
            if (GUILayout.Button("되돌리기")) { work = (JObject)saved.DeepClone(); Changed(); }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            if (showDiff && changes.Count > 0)
            {
                diffScroll = EditorGUILayout.BeginScrollView(diffScroll, GUILayout.Height(140));
                EditorGUILayout.HelpBox(string.Join("\n", changes), MessageType.None);
                EditorGUILayout.EndScrollView();
                if (GUILayout.Button("이대로 저장 → Data/Overrides/handAnims.json")) Save();
            }
        }

        void Save()
        {
            var ovr = Diff(baseJ, work) ?? new JObject();
            Directory.CreateDirectory(Path.GetDirectoryName(OVR));
            ovr.AddFirst(new JProperty("_comment", "Tools/Art/Hand Rig Editor가 쓴 덮어쓰기 — 원본 handAnims.json과 다른 부분만 (배열은 통째로)"));
            File.WriteAllText(OVR, ovr.ToString(Formatting.Indented) + "\n", new UTF8Encoding(false));
            AssetDatabase.ImportAsset(OVR);
            saved = (JObject)work.DeepClone(); showDiff = false;
            HandAnims.HAND = (JObject)work.DeepClone();   // 플레이 중이면 바로, 아니면 다음 실행부터 (파일)
            Debug.Log($"[HandRig] 저장: {OVR}");
        }

        /// <summary>a → b 덮어쓰기 (객체는 깊게, 배열·값은 통째로). 같으면 null</summary>
        public static JObject Diff(JObject a, JObject b)
        {
            var o = new JObject();
            foreach (var p in b.Properties())
            {
                if (p.Name == "_comment") continue;
                var av = a[p.Name];
                if (av is JObject ao && p.Value is JObject bo) { var d = Diff(ao, bo); if (d != null) o[p.Name] = d; }
                else if (!JToken.DeepEquals(av, p.Value)) o[p.Name] = p.Value.DeepClone();
            }
            return o.Count > 0 ? o : null;
        }

        /// <summary>바뀐 곳 목록 (경로: 전 → 후)</summary>
        public static List<string> DiffLines(JToken a, JToken b, string path)
        {
            var o = new List<string>();
            if (a is JObject ao && b is JObject bo)
            {
                foreach (var p in bo.Properties()) o.AddRange(DiffLines(ao[p.Name], p.Value, path.Length == 0 ? p.Name : path + "." + p.Name));
                foreach (var p in ao.Properties()) if (bo[p.Name] == null) o.Add($"{path}.{p.Name}: {Short(p.Value)} → (지움)");
            }
            else if (a is JArray aa && b is JArray ba && aa.Count == ba.Count)
                for (int i = 0; i < aa.Count; i++) o.AddRange(DiffLines(aa[i], ba[i], $"{path}[{i}]"));
            else if (!JToken.DeepEquals(a, b)) o.Add($"{path}: {Short(a)} → {Short(b)}");
            return o;
        }
        static string Short(JToken t) { if (t == null) return "(없음)"; var s = t.ToString(Formatting.None); return s.Length > 60 ? s.Substring(0, 57) + "…" : s; }
    }
}
