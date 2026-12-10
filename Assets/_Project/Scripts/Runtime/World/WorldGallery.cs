// u0.12.0 월드 프리팹 미리보기 (Scenes/World_Gallery.unity): 등록표(WorldPrefabs.asset)의 모든 프리팹을 한 줄로 늘어놓고
// 버튼으로 공격·피격·사망 연출을 바로 본다. u0.17.0 무기 넘겨보기: 무기 100종을 ◀ ▶로 바꿔 들고 공격.
// FeelSettings·HandRigFeel 값을 플레이 중 고치면 다음 버튼부터 반영된다.
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    public class WorldGallery : MonoBehaviour
    {
        [Tooltip("프리팹 사이 간격 (칸)")] public float Spacing = 2f;
        [Tooltip("한 줄에 몇 개")] public int PerRow = 10;
        readonly List<(string id, GameObject go)> items = new List<(string, GameObject)>();
        readonly List<(ActorView v, double tx, double ty)> actors = new List<(ActorView, double, double)>();
        FxPool pool;
        // u0.17.0 무기 넘겨보기
        ActorView wpnActor; HandRigView wpnRig; readonly RigState wpnState = new RigState { Aim = new Vec(1, 0.3), Face = new Vec(1, 0.3), Aiming = true };
        int wpnAt; double wpnAttackT = -1; System.Collections.Generic.List<string> wpnList;

        void Start() { Build(); ArtLib.StyleChanged += Rebuild; }
        void OnDestroy() { ArtLib.StyleChanged -= Rebuild; }
        /// <summary>u0.14.0 그림 스타일을 바꾼 뒤 다시 늘어놓는다</summary>
        public void Rebuild()
        {
            for (int c = transform.childCount - 1; c >= 0; c--) DestroyImmediate(transform.GetChild(c).gameObject);
            items.Clear(); actors.Clear(); pool = null; wpnActor = null; wpnRig = null; Build();
        }
        void Build()
        {
            var reg = WorldConfig.I.Prefabs;
            // 미리보기는 줄 전체가 보이게: 픽셀 퍼펙트 끄고 넓게
            var cam = Camera.main;
            if (cam != null)
            {
                var ppc = cam.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>(); if (ppc) ppc.enabled = false;
                cam.orthographic = true; cam.orthographicSize = 6.5f; cam.transform.position = new Vector3(0, -3.5f, -10);
            }
            if (pool == null) pool = new FxPool(transform);
            int i = 0;
            void Place(string id, GameObject prefab)
            {
                if (prefab == null) return;
                var go = Instantiate(prefab, transform); go.name = id;
                // 화면에서 가로 한 줄이 되도록 칸 좌표 (x+y 일정 = 같은 화면 높이)
                double col = (i % PerRow) * Spacing - PerRow * Spacing / 2, row = (i / PerRow) * Spacing * 1.5;
                double tx = row + col / 2, ty = row - col / 2;
                go.transform.position = Coords.Tile(tx, ty);
                Fill(id, go, tx, ty);
                items.Add((id, go)); i++;
            }
            foreach (var e in reg.Kinds)
            {
                if (e.Id == "Map" || e.Id == "TownBackdrop" || e.Id == "Audio" || e.Id == "ScreenFlash" || e.Id == "Group" || e.Id == "Gfx") continue;
                Place(e.Id, e.Prefab);
            }
            foreach (var e in reg.Monsters) Place("M:" + e.Id, e.Prefab);
            foreach (var e in reg.Fx) Place("Fx:" + e.Id, e.Prefab);
            BuildWeaponStand(reg);
        }

        /// <summary>u0.17.0 무기 넘겨보기: 줄 위쪽에 플레이어 하나 + 손 리그</summary>
        void BuildWeaponStand(WorldPrefabs reg)
        {
            wpnList = GameData.BASES.Where(b => b.Form != null).OrderBy(b => b.WeaponType).ThenBy(b => b.Form).ThenBy(b => b.Tier ?? 1).Select(b => b.Id).ToList();
            var prefab = reg.Kinds.FirstOrDefault(k => k.Id == "Player").Prefab;
            if (prefab == null || wpnList.Count == 0) return;
            var go = Instantiate(prefab, transform); go.name = "WeaponStand";
            var parts = go.GetComponent<ActorParts>(); var hp = go.GetComponent<HandRigParts>();
            if (parts == null || hp == null) { Destroy(go); return; }
            ArtLib.LoadChibi();
            wpnActor = new ActorView(parts, ArtLib.Chibi("idle_se_0") ?? ArtLib.Code("warrior"), 1.5);
            wpnRig = new HandRigView(wpnActor, hp, transform);
            items.Add(("WeaponStand", go));
            SetWeapon(wpnAt);
        }
        void SetWeapon(int i)
        {
            if (wpnRig == null || wpnList.Count == 0) return;
            wpnAt = (i % wpnList.Count + wpnList.Count) % wpnList.Count;
            var b = GameData.GetBase(wpnList[wpnAt]);
            wpnRig.SetEquipment(b.Id, b.WeaponType, null);
        }

        /// <summary>그림이 비어 있는 프리팹에 기본 코드 그림을 넣어 보이게 한다 (게임에서는 데이터가 정한다)</summary>
        void Fill(string id, GameObject go, double tx, double ty)
        {
            var parts = go.GetComponent<ActorParts>();
            if (parts != null)
            {
                // 몬스터: 등록표 변형 id(M:<몬스터 id>)면 그 그림, 아니면 대표 그림
                string key = id.StartsWith("M:") ? id.Substring(2) : id == "Boss" ? Game.Core.GameData.MONSTERS.Find(d => d.Boss != null)?.Id : id == "Breakable" ? null : id == "Player" ? null : "mummy_laborer";
                Sprite sp;
                if (id == "Player") sp = ArtLib.Chibi("idle_se_0") ?? ArtLib.Code("warrior");
                else if (id == "Breakable") { Game.Art.Textures.EnsureBreakable("jar", "#a08060"); sp = ArtLib.Code("brk_jar"); }
                else sp = (key != null ? ArtLib.Code(key) : null) ?? ArtLib.Code("mummy_laborer");
                actors.Add((new ActorView(parts, sp, 1, id != "Player", id, null), tx, ty));
                return;
            }
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite == null)
            {
                var key = id.StartsWith("Fx:") ? id.Substring(3) : id.ToLowerInvariant();
                sr.sprite = ArtLib.Code(key) ?? ArtLib.Code("spark");
            }
            if (id == "LabelBg") go.transform.localScale = new Vector3(Coords.U(60), Coords.U(16), 1);
            if (id == "ScreenFlash" || id == "Fx_Shell") go.transform.localScale = new Vector3(Coords.U(6), Coords.U(4), 1);
            var tm = go.GetComponent<TMPro.TextMeshPro>();
            if (tm != null) { tm.text = id == "DamageNumber" ? "123!" : id; foreach (var t in go.GetComponentsInChildren<TMPro.TextMeshPro>()) t.text = tm.text; }
            var lp = go.GetComponent<LootParts>();
            if (lp != null) { lp.Icon.sprite = ArtLib.Code("gold") ?? ArtLib.Code("spark"); lp.SetLabel("고대 유물", Color.yellow); }
        }

        void Update()
        {
            var now = Time.time * 1000.0;
            foreach (var (a, tx, ty) in actors) { a.SetPosition(tx, ty, now); a.Tick(Time.deltaTime); }
            if (wpnRig != null)
            {
                if (wpnAttackT >= 0) { wpnAttackT += Time.deltaTime; wpnState.AttackAnim = wpnRig.AttackAnim; wpnState.AttackTotal = 0.4; wpnState.AttackImpact = 0.18; wpnState.AttackProgress = wpnAttackT; if (wpnAttackT > 0.4) { wpnAttackT = -1; wpnState.AttackAnim = null; wpnState.AttackProgress = 0; } }
                wpnRig.Update(Time.deltaTime, wpnState);
                wpnActor.SetPosition(-6, -6, now); wpnActor.Tick(Time.deltaTime, wpnRig.BodySx, wpnRig.BodySy, wpnRig.BodyAngle);
            }
        }

        void Number(Vector3 at, bool crit)
        {
            var F = Tune.Feel;
            var t = pool.Text(crit ? "321!" : "42", crit ? F.CritSize : F.NumberSize, crit ? F.CritColor : F.NumberColor, 32000);
            t.transform.position = at + Vector3.up * 0.6f;
            StartCoroutine(Rise(t.gameObject, crit ? F.BigRise : F.NumberRise, crit ? F.BigDur : F.NumberDur));
        }
        System.Collections.IEnumerator Rise(GameObject go, double risePx, double dur)
        {
            var p0 = go.transform.position; float t = 0;
            while (t < dur) { t += Time.deltaTime; go.transform.position = p0 + Vector3.up * Coords.U(risePx * t / dur); yield return null; }
            pool.Release(go);
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(8, 8, 420, 260), GUI.skin.box);
            GUILayout.Label($"월드 프리팹 {items.Count}개 · Feel: {(WorldConfig.I.Feel ? WorldConfig.I.Feel.name : "기본값")}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("공격")) foreach (var x in actors) x.v.AttackLunge(1, 0);
            if (GUILayout.Button(ArtLib.IsCartoon ? "그림: Cartoon → Pixel" : "그림: Pixel → Cartoon")) ArtLib.SetStyle(ArtLib.IsCartoon ? ArtStyleKind.Pixel : ArtStyleKind.Cartoon);
            if (GUILayout.Button("피격")) foreach (var x in actors) { x.v.Flash(Tune.Feel.FlashMs); x.v.HitReact(1, false); Number(x.v.Root.transform.position, false); }
            if (GUILayout.Button("치명타")) foreach (var x in actors) { x.v.Flash(Tune.Feel.FlashMs); x.v.HitReact(1, true); Number(x.v.Root.transform.position, true); }
            if (GUILayout.Button("사망")) foreach (var x in actors) x.v.FallDown(600);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("다시 만들기")) { foreach (var (_, go) in items) Destroy(go); items.Clear(); actors.Clear(); Start(); }
            GUILayout.Label("FeelSettings 값을 고치면 다음 버튼부터 반영");
            if (wpnRig != null)
            {
                var b = GameData.GetBase(wpnList[wpnAt]);
                GUILayout.Label($"무기 {wpnAt + 1}/{wpnList.Count}: {b.Name} · {WeaponForms.Describe(b)}");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("◀")) SetWeapon(wpnAt - 1);
                if (GUILayout.Button("무기 공격")) wpnAttackT = 0;
                if (GUILayout.Button("▶")) SetWeapon(wpnAt + 1);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }
    }
}
