// u0.16.1 편집 모드 확인 그림: 플레이 없이 지금 씬 바깥 먼 곳에 손 리그·몬스터를 임시로 세워 한 장(접촉 시트)으로 찍는다. 씬은 저장하지 않는다.
//   Tools/Capture/Rig Sheets/Hands   — 무기 5계열 × 조준 8방향 × 대기·공격 → docs/screenshots/<버전>/hands/<무기>_<스타일>.png
//   Tools/Capture/Rig Sheets/Hp Bars — 몬스터 8종 × 대기·이동·공격, 카툰·도트 → docs/screenshots/<버전>/hpbar/<스타일>.png
using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Runtime;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class RigCaptureTools
    {
        public static string Version = "u0.16.1";
        static readonly Vector3 ORIGIN = new Vector3(5000, 5000, 0);
        public static readonly string[] WEAPONS = { "rusty_machete", "rusty_cleaver", "dig_pickaxe", "harpoon", "six_shooter" };
        static readonly string[] MONS = { "mummy_laborer", "sand_jackal", "cursed_marksman", "scarab_swarm", "shield_mummy", "blast_scarab", "tomb_robber", "cursed_high_priest" };

        /// <summary>임시 오브젝트 + 카메라. 끝나면 모두 지운다</summary>
        sealed class Stage : IDisposable
        {
            public readonly List<GameObject> Made = new List<GameObject>();
            public Camera Cam;
            public GameObject Add(GameObject g) { Made.Add(g); return g; }
            public Stage(float orthoUnits, float cx, float cy)
            {
                var go = Add(new GameObject("~CaptureCam"));
                Cam = go.AddComponent<Camera>(); Cam.orthographic = true; Cam.orthographicSize = orthoUnits; Cam.enabled = false;
                Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = new Color(0.89f, 0.87f, 0.84f, 1);
                go.transform.position = ORIGIN + new Vector3(cx, cy, -10);
            }
            public void Dispose() { foreach (var g in Made) if (g) UnityEngine.Object.DestroyImmediate(g); }
            public void Save(string path, int w, int h)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
                Cam.targetTexture = rt; Cam.aspect = w / (float)h; Cam.Render(); Cam.targetTexture = null;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
                File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("[Capture] " + path);
            }
        }

        /// <summary>고정 높이 다시 재기 (u0.16.1 전 코드에는 없다 — 전후 비교 그림을 같은 도구로 찍으려고 리플렉션)</summary>
        static void Refresh(ActorView v, Sprite sp) => typeof(ActorView).GetMethod("RefreshHeight")?.Invoke(v, new object[] { sp });
        static void WithStyle(ArtStyleKind k, Action a) { var prev = ArtLib.Style; ArtLib.SetStyle(k); try { a(); } finally { ArtLib.SetStyle(prev); } }

        [MenuItem("Tools/Capture/Rig Sheets/Hands")]
        public static void Hands() { foreach (var st in new[] { ArtStyleKind.Cartoon, ArtStyleKind.Pixel }) foreach (var w in WEAPONS) WithStyle(st, () => HandSheet(w, Path.Combine("docs", "screenshots", Version, "hands", $"{w}_{(st == ArtStyleKind.Cartoon ? "cartoon" : "pixel")}.png"))); }

        /// <summary>한 무기: 8방향(열) × 대기·공격(행)</summary>
        public static void HandSheet(string weaponBase, string path, string extraBaseForType = null)
        {
            var def = GameData.BASES.Find(b => b.Id == weaponBase); if (def == null) { Debug.LogWarning("[Capture] 바탕 없음 " + weaponBase); return; }
            const float cell = 2.2f;   // 유닛
            using (var s = new Stage(cell * 1.05f, cell * 3.5f, -cell * 0.5f))
            {
                ArtLib.LoadChibi();
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 8; i++)
                    {
                        var go = s.Add(WorldConfig.I.Prefabs.Spawn("Player", null, "~cap"));
                        go.transform.position = ORIGIN + new Vector3(i * cell, -row * cell - cell * 0.15f, 0);
                        var v = new ActorView(go.GetComponent<ActorParts>(), ArtLib.Chibi("idle_se_0"), 1.5);
                        Refresh(v, ArtLib.CartoonBody("s", 0) ?? ArtLib.Chibi("idle_s_0"));
                        var fx = s.Add(new GameObject("~fx"));
                        var rig = new HandRigView(v, go.GetComponent<HandRigParts>(), fx.transform);
                        rig.SetEquipment(weaponBase, def.WeaponType, null);
                        var a = i * 45.0 * Math.PI / 180;
                        var st = new RigState { Aim = new Vec(Math.Cos(a), Math.Sin(a)), Aiming = true };
                        for (int k = 0; k < 6; k++) rig.Update(0.05, st);
                        if (row == 1) { st.AttackAnim = rig.AttackAnim; st.AttackTotal = 0.4; st.AttackImpact = 0.18; for (int k = 0; k <= 5; k++) { st.AttackProgress = k * 0.09; rig.Update(0.036, st); } }
                        v.SetPosition(0, 0, 0); go.transform.position = ORIGIN + new Vector3(i * cell, -row * cell - cell * 0.15f, 0);
                        v.Tick(0, rig.BodySx, rig.BodySy, rig.BodyAngle);
                        v.SetLabel(null);
                    }
                s.Save(path, 1600, 440);
            }
        }

        [MenuItem("Tools/Capture/Rig Sheets/Hp Bars")]
        public static void HpBars()
        {
            foreach (var st in new[] { ArtStyleKind.Cartoon, ArtStyleKind.Pixel })
                WithStyle(st, () => HpSheet(Path.Combine("docs", "screenshots", Version, "hpbar", (st == ArtStyleKind.Cartoon ? "cartoon" : "pixel") + ".png")));
        }
        /// <summary>몬스터 8종(열) × 대기·이동(튀기)·공격(준비 + 돌진)(행). 체력 60%로 바를 보인다</summary>
        public static void HpSheet(string path)
        {
            const float cell = 2.0f;
            using (var s = new Stage(cell * 2.2f, cell * 3.5f, -cell * 1.4f))
            {
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < MONS.Length; i++)
                    {
                        var id = MONS[i];
                        var go = s.Add(UnityEngine.Object.Instantiate(WorldConfig.I.Prefabs.Monster(id, "Monster")));
                        var v = new ActorView(go.GetComponent<ActorParts>(), ArtLib.Code(id), 1, hpBar: true, labelText: row == 0 && i % 2 == 0 ? "정예" : null, labelColor: "#8fb4ff");
                        if (ArtLib.HasMonsterFrames(id)) Refresh(v, ArtLib.CartoonMonster(id, "se", 0));
                        if (row == 1) { v.Bob = 5; var f = ArtLib.CartoonMonster(id, "se", 1); if (f != null) v.Body.sprite = f; }
                        if (row == 2) { var f = ArtLib.CartoonMonster(id, "se", 2); if (f != null) v.Body.sprite = f; v.Windup(200); v.AttackLunge(1, 0, 10, 90); v.Tick(0.06); }
                        v.SetHp(0.6); v.SetStagger(0.4, false, 0);
                        v.SetPosition(0, 0, 0); go.transform.position = ORIGIN + new Vector3(i * cell, -row * cell * 1.5f - cell * 0.3f, 0);
                        v.Tick(0);
                    }
                s.Save(path, 1600, 880);
            }
        }
    }
}
